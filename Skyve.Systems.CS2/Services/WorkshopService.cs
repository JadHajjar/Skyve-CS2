using Extensions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

using PDX.SDK.Contracts;
using PDX.SDK.Contracts.Configuration;
using PDX.SDK.Contracts.Credential;
using PDX.SDK.Contracts.Enums;
using PDX.SDK.Contracts.Errors;
using PDX.SDK.Contracts.Results;
using PDX.SDK.Contracts.Service.Mods.Enums;
using PDX.SDK.Contracts.Service.Mods.Interfaces;
using PDX.SDK.Contracts.Service.Mods.Models;
using PDX.SDK.Contracts.Service.Mods.Results;

using Skyve.Domain;
using Skyve.Domain.CS2.Content;
using Skyve.Domain.CS2.Notifications;
using Skyve.Domain.CS2.Paradox;
using Skyve.Domain.CS2.Utilities;
using Skyve.Domain.Enums;
using Skyve.Domain.Systems;
using Skyve.Systems.CS2.Managers;
using Skyve.Systems.CS2.Systems;
using Skyve.Systems.CS2.Utilities;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using PdxPlatform = PDX.SDK.Contracts.Enums.Platform;
using Platform = Extensions.Platform;

namespace Skyve.Systems.CS2.Services;

public class WorkshopService : IWorkshopService
{
	public event Action? OnLogin;
	public event Action? OnLogout;
	public event Action? OnContextAvailable;

	private readonly ILogger _logger;
	private readonly ISettings _settings;
	private readonly INotifier _notifier;
	private readonly ICitiesManager _citiesManager;
	private readonly INotificationsService _notificationsService;
	private readonly IInterfaceService _interfaceService;
	private readonly IServiceProvider _serviceProvider;
	private readonly IDlcManager _dlcManager;
	private readonly ISkyveDataManager _skyveDataManager;
	private readonly UserService _userService;
	private readonly PdxLogUtil _pdxLogUtil;
	private readonly PdxModProcessor _modProcessor;
	private readonly PdxUserProcessor _userProcessor;
	private readonly Regex _modIdRegex = new(@"(\d+)_(\d+)?", RegexOptions.Compiled);

	private bool errorPromptOpen;
	private bool loginWaitingConnection;
	private List<IWorkshopTag>? cachedTags;

	internal IContext? Context { get; set; }
	public bool IsLoggedIn { get; private set; }
	public bool IsLoginPending { get; set; } = true;
	public bool IsAvailable => Context is not null;
	public bool IsReady => Context is not null && IsLoggedIn && !Context.Mods.IsSyncOngoing;
	public IGameDataResult? GameData { get; private set; }

	public WorkshopService(ILogger logger, ISettings settings, INotifier notifier, IUserService userService, ICitiesManager citiesManager, INotificationsService notificationsService, IInterfaceService interfaceService, IServiceProvider serviceProvider, PdxLogUtil pdxLogUtil, SaveHandler saveHandler, IDlcManager dlcManager, ISkyveDataManager skyveDataManager)
	{
		_logger = logger;
		_settings = settings;
		_notifier = notifier;
		_citiesManager = citiesManager;
		_notificationsService = notificationsService;
		_interfaceService = interfaceService;
		_serviceProvider = serviceProvider;
		_pdxLogUtil = pdxLogUtil;
		_userService = (UserService)userService;
		_modProcessor = new PdxModProcessor(this, saveHandler, _notifier);
		_userProcessor = new PdxUserProcessor(this, saveHandler, _notifier);

		_dlcManager = dlcManager;
		_skyveDataManager = skyveDataManager;

		_citiesManager.GameOpened += CitiesManager_GameOpened;
	}

	public async Task Initialize()
	{
		if (Context is not null)
		{
			return;
		}

		_logger.Info("Starting PDX SDK..");

		if (!Directory.Exists(_settings.FolderSettings.AppDataPath))
		{
			IsLoginPending = false;

			throw new Exception("FolderSettings AppData folder does not exist");
		}

		var environment = BackendEnvironment.Live;
		var junction = JunctionHelper.GetJunctionState(_settings.FolderSettings.AppDataPath).IfEmpty(_settings.FolderSettings.AppDataPath);
		var @namespace = "cities_skylines_2";
		var pdxSdkPath = CrossIO.Combine(junction, ".pdxsdk");
		var platform = CrossIO.CurrentPlatform switch { Platform.MacOSX => PdxPlatform.MacOS, Platform.Linux => PdxPlatform.Linux, _ => PdxPlatform.Windows };
		var ecoSystem = _settings.FolderSettings.GamingPlatform switch { GamingPlatform.Epic => Ecosystem.Epic, GamingPlatform.Microsoft => Ecosystem.Microsoft_Store, _ => Ecosystem.Steam };

		//// For sandbox testing
		//@namespace = "pdx_sdk_cs";
		//junction = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "Paradox", "PDXSDKCSHARP", "Skyve");
		//pdxSdkPath = CrossIO.Combine(junction, ".pdxsdk");
		//environment = BackendEnvironment.Sandbox;

		////@namespace = "mods_test_game2";
		////pdxSdkPath = junction = @"C:\Users\jad.hajjar\AppData\LocalLow\ParadoxInteractive\ModsUI_Unity\Paradox\mods_test_game2";

		if (!string.IsNullOrWhiteSpace(_settings.FolderSettings.UserIdentifier))
		{
			pdxSdkPath = CrossIO.Combine(pdxSdkPath, _settings.FolderSettings.UserIdentifier);
		}
		else
		{
			if (CrossIO.FileExists(CrossIO.Combine(pdxSdkPath, "LastUserId.txt")))
			{
				_settings.FolderSettings.UserIdentifier = File.ReadAllText(CrossIO.Combine(pdxSdkPath, "LastUserId.txt"));

				pdxSdkPath = CrossIO.Combine(pdxSdkPath, _settings.FolderSettings.UserIdentifier);
			}
			else
			{
				return;
			}
		}

		var config = new Config
		{
			Language = Language.en,
			Logger = _pdxLogUtil,
			DiskIORoot = pdxSdkPath,
			Environment = environment,
			DisplayName = "Skyve",
			GameVersion = _citiesManager.GameVersion,
			Ecosystem = ecoSystem,
			Telemetry = new TelemetryConfig
			{
				UserId = _settings.FolderSettings.UserIdentifier,
				UserIdType = _settings.FolderSettings.UserIdType.IfEmpty("steam"),
				StandardTelemetryEnabled = false,
				TelemetryDebugEnabled = false,
				UnityEventTelemetryEnable = false,
			},
#if DEBUG
			LogLevel = LogLevel.L1_Debug,
			DefaultHeaders = new Dictionary<string, string>() { { "User-Agent", $"Skyve/9999" } },
#else
			LogLevel = LogLevel.L2_Warning,
			DefaultHeaders = new Dictionary<string, string>() { { "User-Agent", $"Skyve/{typeof(WorkshopService).Assembly.GetName().Version}" } },
#endif
		};

		config.Mods.UsePatching = true;
		config.Mods.RootPath = CrossIO.Combine(junction, ".cache", "Mods");

		//if (Enum.TryParse<Language>(LocaleHelper.CurrentCulture.IetfLanguageTag.Substring(0, 2).ToLower(), out var lang))
		//{
		//	config.Language = lang;
		//}

		try
		{
			var result = await PDX.SDK.Context.Create(
				platform: platform,
				@namespace: @namespace,
				config: config);

			Context = result.Context;

			if (result.Success == ResultStatus.Failure)
			{
				_notificationsService.SendNotification(new ParadoxContextFailedNotification(this));

				_logger.Exception(result.Error.ToString(), memberName: "Failed to create PDX Context");

				return;
			}

			_logger.Info("SDK Created");

			if (_notifier.Context is not SkyveContext.Service)
			{
				GameData = await Context.Mods.GetGameData();

				var codeTag = GameData.Filters.Tags?.FirstOrDefault(x => x.TagName == "Code Mod");
				if (codeTag is not null)
				{
					codeTag.Order = 1;
				}

				var assetTag = GameData.Filters.Tags?.FirstOrDefault(x => x.TagName == "Prefab");
				if (assetTag is not null)
				{
					assetTag.Order = 2;
					assetTag.DisplayName = "Asset";
				}
			}

			(_serviceProvider.GetService<ISubscriptionsManager>() as SubscriptionsManager)!.RegisterModsCallbacks(Context);

			OnContextAvailable?.Invoke();
		}
		catch (Exception ex)
		{
			_notificationsService.SendNotification(new ParadoxContextFailedNotification(this));

			_logger.Exception(ex, memberName: "Failed to create PDX Context");
		}
	}

	public async Task<bool> Login()
	{
		try
		{
			if (Context is null || IsLoggedIn)
			{
				return false;
			}

			_logger.Info("Logging in...");

			var startupResult = await ProcessResult(await Context.Account.Startup());

			if (!startupResult.IsLoggedIn)
			{
				_logger.Info("Existing session failed to log in.");

				if (!ConnectionHandler.IsConnected)
				{
					if (loginWaitingConnection)
					{
						return false;
					}

					_logger.Info("Waiting for internet connection to log in...");

					loginWaitingConnection = true;

					_notificationsService.RemoveNotificationsOfType<ParadoxLoginWaitingConnectionNotification>();
					_notificationsService.RemoveNotificationsOfType<ParadoxLoginRequiredNotification>();
					_notificationsService.SendNotification(new ParadoxLoginWaitingConnectionNotification(this));

					await ConnectionHandler.WhenConnected(Login);

					return false;
				}

				loginWaitingConnection = false;

				if (!TryGetCredentials(out var credentials))
				{
					_logger.Info("No existing credentials to log in with.");

					_notificationsService.RemoveNotificationsOfType<ParadoxLoginWaitingConnectionNotification>();
					_notificationsService.RemoveNotificationsOfType<ParadoxLoginRequiredNotification>();
					_notificationsService.SendNotification(new ParadoxLoginRequiredNotification(false, _interfaceService));

					return false;
				}

				var loginResult = await ProcessResult(await Context.Account.Login(credentials));

				if (!loginResult.Success)
				{
					_logger.Info("Login attempt with existing credentials failed.");

					_notificationsService.RemoveNotificationsOfType<ParadoxLoginWaitingConnectionNotification>();
					_notificationsService.RemoveNotificationsOfType<ParadoxLoginRequiredNotification>();
					_notificationsService.SendNotification(new ParadoxLoginRequiredNotification(true, _interfaceService));

					return false;
				}
			}

			IsLoggedIn = true;

			var userName = (await Context.Profile.Get()).Social?.DisplayName;

			if (string.IsNullOrEmpty(userName))
			{
				userName = (await Context.Account.GetDetails())?.Email.RegexReplace(@"\*+", "***") ?? "N/A";
			}

			_userService.SetLoggedInUser(userName);

			_logger.Info("Logged in with " + userName);

			_notificationsService.RemoveNotificationsOfType<ParadoxLoginWaitingConnectionNotification>();
			_notificationsService.RemoveNotificationsOfType<ParadoxLoginRequiredNotification>();

			OnLogin?.Invoke();
		}
		finally
		{
			IsLoginPending = false;
		}

		return true;
	}

	public async Task<bool> Login(string email, string password, bool rememberMe)
	{
		if (Context is null)
		{
			return false;
		}

		var loginResult = await ProcessResult(await Context.Account.Login(new EmailAndPasswordCredential(email, password)));

		if (rememberMe && loginResult.Success)
		{
			using var key = Registry.CurrentUser.CreateSubKey("Software\\Skyve");

			key.SetValue("Email", Encryption.Encrypt(email, KEYS.SALT));
			key.SetValue("Password", Encryption.Encrypt(password, KEYS.SALT));
		}

		if (loginResult.Success)
		{
			_notificationsService.RemoveNotificationsOfType<ParadoxLoginWaitingConnectionNotification>();
			_notificationsService.RemoveNotificationsOfType<ParadoxLoginRequiredNotification>();

			IsLoggedIn = true;

			_userService.SetLoggedInUser((await Context.Profile.Get()).Social?.DisplayName);

			OnLogin?.Invoke();
		}

		return loginResult.Success;
	}

	private bool TryGetCredentials(out ICredential credential)
	{
		try
		{
			using var key = Registry.CurrentUser.OpenSubKey("Software\\Skyve");

			credential = new EmailAndPasswordCredential(Encryption.Decrypt(key.GetValue("Email").ToString(), KEYS.SALT), Encryption.Decrypt(key.GetValue("Password").ToString(), KEYS.SALT));

			return true;
		}
		catch
		{
			credential = new EmailAndPasswordCredential(string.Empty, string.Empty);
			return false;
		}
	}

	public async Task<bool> Logout()
	{
		if (Context is null || !IsLoggedIn)
		{
			return false;
		}

		var result = await ProcessResult(await Context.Account.Logout());

		if (result.Success)
		{
			try
			{
				Registry.CurrentUser.DeleteSubKey("Software\\Skyve");
			}
			catch { }

			IsLoggedIn = false;

			_notificationsService.RemoveNotificationsOfType<ParadoxLoginRequiredNotification>();
			_notificationsService.SendNotification(new ParadoxLoginRequiredNotification(false, _interfaceService));

			_userService.SetLoggedInUser(null);

			OnLogout?.Invoke();
		}

		return result.Success;
	}

	public async Task ClearCache()
	{
		_modProcessor.Clear();
		_userProcessor.Clear();

		if (Context is not null)
			await Context.Mods.ClearDetailsCache();
	}

	public IWorkshopInfo? GetInfo(IPackageIdentity identity)
	{
		if (identity.Source != SourceType.PdxMods || !uint.TryParse(identity.Id, out _) || identity is IDlcInfo)
		{
			return null;
		}

		return _modProcessor.Get($"{identity.Id}_{identity.Version}", false).Result;
	}

	public async Task<IWorkshopInfo?> GetInfoAsync(IPackageIdentity identity)
	{
		if (identity.Source != Defaults.WORKSHOP_SOURCE || !uint.TryParse(identity.Id, out _) || identity is IDlcInfo)
		{
			return null;
		}

		return await _modProcessor.Get($"{identity.Id}_{identity.Version}", true);
	}

	public bool IsInfoQueued(IPackageIdentity identity)
	{
		if (identity.Source != Defaults.WORKSHOP_SOURCE || !uint.TryParse(identity.Id, out _) || identity is IDlcInfo)
		{
			return false;
		}

		return _modProcessor.IsQueued($"{identity.Id}_{identity.Version}");
	}

	/// <summary>
	/// Gets the mod's details from PDX Mods directly, skipping the SDK's local cache.
	/// The local cache is filled from the subscribed mods list, which does not include everything
	/// (e.g. collaborators and the AI disclosure), so pages showing those need the online details.
	/// </summary>
	public async Task<PdxModDetails?> GetOnlineInfoAsync(string id, string? version = null)
	{
		if (Context is null || !int.TryParse(id, out var modId) || modId <= 0 || _dlcManager.TryGetDlc((ulong)modId, true) is not null)
		{
			return null;
		}

		var platform = CrossIO.CurrentPlatform switch { Platform.MacOSX => ModPlatform.MacOS, Platform.Linux => ModPlatform.Linux, _ => ModPlatform.Windows };
		var result = await Context.Mods.GetDetails(id, version.IfEmpty(null), platform);

		if (!result.Success || result.Mod is null)
		{
			return null;
		}

		return new PdxModDetails(result.Mod)
		{
			Requirements = result.Mod.Dependencies?.Where(x => x.Type is not DependencyType.Dlc).ToArray(x => new PdxModsRequirement(x)) ?? [],
			DlcRequirements = result.Mod.Dependencies?.Where(x => x.Type is DependencyType.Dlc && x.DisplayName != "Beach Properties").ToArray(x => new PdxModsDlcRequirement(_dlcManager.TryGetDlc(x.DisplayName)!)) ?? []
		};
	}

	internal async Task<PdxModDetails?> GetInfoAsync(string id)
	{
		var rgx = _modIdRegex.Match(id);

		if (!rgx.Success)
		{
			return null;
		}

		var modId = int.Parse(rgx.Groups[1].Value);

		if (Context is null)
		{
			return null;
		}

		if (_dlcManager.TryGetDlc((ulong)modId, true) is not null)
		{
			return null;
		}

		var result = await Context.Mods.GetLocalModDetails(id);

		if (!result.Success || result?.Mod is null || result.Mod.Id.SmartParse() <= 0)
		{
			var platform = CrossIO.CurrentPlatform switch { Platform.MacOSX => ModPlatform.MacOS, Platform.Linux => ModPlatform.Linux, _ => ModPlatform.Windows };
			result = await Context.Mods.GetDetails(rgx.Groups[1].Value, rgx.Groups[2].Value.IfEmpty(null), platform);
		}
		else
		{
			result.Mod.HasLiked = _modProcessor.Get(id, false).Result?.HasVoted ?? false;
		}

		if (result.Success && result?.Mod is not null)
		{
			return new PdxModDetails(result.Mod)
			{
				Requirements = result.Mod.Dependencies?.Where(x => x.Type is not DependencyType.Dlc).ToArray(x => new PdxModsRequirement(x)) ?? [],
				DlcRequirements = result.Mod.Dependencies?.Where(x => x.Type is DependencyType.Dlc && x.DisplayName != "Beach Properties").ToArray(x => new PdxModsDlcRequirement(_dlcManager.TryGetDlc(x.DisplayName)!)) ?? []
			};
		}

		return null;
	}

	public IAuthor? GetUser(IUser? user)
	{
		return string.IsNullOrEmpty(user?.Id?.ToString()) ? null : _userProcessor.Get(user!.Id!.ToString()).Result;
	}

	public async Task<IAuthor?> GetUserAsync(IUser? user)
	{
		return string.IsNullOrEmpty(user?.Id?.ToString()) ? null : await _userProcessor.Get(user!.Id!.ToString());
	}

	internal async Task<PdxUser?> GetUserAsync(string username)
	{
		if (Context is null || string.IsNullOrEmpty(username) || !IsLoggedIn)
		{
			return null;
		}

		var result = await Context.Mods.GetModCreatorProfile(username);

		await ProcessResult(result);

		return result?.CreatorProfile is not null ? new PdxUser(result.CreatorProfile) : new PdxUser(username);
	}

	public IEnumerable<IUser> GetKnownUsers()
	{
		return _userProcessor.GetCache();
	}

	public IPackage GetPackage(IPackageIdentity identity)
	{
		return GetInfo(identity) as IPackage ?? new PdxModIdentityPackage(identity);
	}

	public async Task<IPackage> GetPackageAsync(IPackageIdentity identity)
	{
		return await GetInfoAsync(identity) as IPackage ?? new PdxModIdentityPackage(identity);
	}

	public async Task<(IEnumerable<IWorkshopInfo> Mods, int TotalCount)> GetWorkshopItemsByUserAsync(object userId, WorkshopQuerySorting sorting = WorkshopQuerySorting.DateCreated, string? query = null, string[]? requiredTags = null, bool all = false, int? limit = null, int? page = null, string[]? excludedTags = null, bool includeCreditedMods = true, WorkshopFeed feed = WorkshopFeed.All)
	{
		if (Context is null)
		{
			return ([], 0);
		}

		if (all)
		{
			return await GetAllFilesAsync(sorting, query, requiredTags, userId, excludedTags, includeCreditedMods, feed);
		}

		var result = await Context.Mods.Search(new SearchData
		{
			Author = userId.ToString(),
			SortBy = GetPdxSorting(sorting),
			SearchQuery = query,
			Tags = requiredTags?.ToList(),
			ExcludedTags = excludedTags?.ToList(),
			IncludeCreditedMods = includeCreditedMods,
			OnlyModsByFollowedCreators = GetOnlyFollowedCreators(feed),
			OrderBy = GetPdxOrder(sorting),
			Page = page,
			PageSize = limit ?? 100
		});

		await ProcessResult(result);

		return (result.Success ? result.Mods?.ToList(x => new PdxPackage(x)) ?? [] : (IEnumerable<IWorkshopInfo>)[], result.TotalCount);
	}

	public async Task<(IEnumerable<IWorkshopInfo> Mods, int TotalCount)> QueryFilesAsync(WorkshopQuerySorting sorting, WorkshopSearchTime searchTime = WorkshopSearchTime.AllTime, string? query = null, string[]? requiredTags = null, bool all = false, int? limit = null, int? page = null, string[]? excludedTags = null, WorkshopFeed feed = WorkshopFeed.All, bool includeCreditedMods = true)
	{
		if (Context is null)
		{
			return ([], 0);
		}

		if (all)
		{
			return await GetAllFilesAsync(sorting, query, requiredTags, excludedTags: excludedTags, includeCreditedMods: includeCreditedMods, feed: feed);
		}

		var result = await Context.Mods.Search(new SearchData
		{
			SortBy = GetPdxSorting(sorting),
			SearchQuery = query?.Length > 128 ? query.Substring(0, 128) : query,
			Tags = requiredTags?.ToList(),
			ExcludedTags = excludedTags?.ToList(),
			OnlyModsByFollowedCreators = GetOnlyFollowedCreators(feed),
			IncludeCreditedMods = GetOnlyFollowedCreators(feed) is true ? includeCreditedMods : null,
			Time = sorting == WorkshopQuerySorting.Best ? (SearchTime)(int)searchTime : null,
			OrderBy = GetPdxOrder(sorting),
			Page = page,
			PageSize = limit ?? 100
		});

		await ProcessResult(result);

		return (result.Success ? result.Mods?.ToList(x => new PdxPackage(x)) ?? [] : (IEnumerable<IWorkshopInfo>)[], result.TotalCount);
	}

	private bool? GetOnlyFollowedCreators(WorkshopFeed feed)
	{
		// Followed creators belong to the logged in user, the search is left unfiltered otherwise
		return feed is WorkshopFeed.FollowedCreators && IsLoggedIn ? true : null;
	}

	public async Task<(IEnumerable<IWorkshopInfo> Mods, int TotalCount)> GetAllFilesAsync(WorkshopQuerySorting sorting, string? query = null, string[]? requiredTags = null, object? userId = null, string[]? excludedTags = null, bool includeCreditedMods = true, WorkshopFeed feed = WorkshopFeed.All)
	{
		if (Context is null)
		{
			return ([], 0);
		}

		var items = new List<IWorkshopInfo>();

		for (var page = 0; ; page++)
		{
			var result = await Context.Mods.Search(new SearchData
			{
				Author = userId?.ToString(),
				SortBy = GetPdxSorting(sorting),
				SearchQuery = query,
				Tags = requiredTags?.ToList(),
				ExcludedTags = excludedTags?.ToList(),
				IncludeCreditedMods = userId is not null || GetOnlyFollowedCreators(feed) is true ? includeCreditedMods : null,
				OnlyModsByFollowedCreators = GetOnlyFollowedCreators(feed),
				OrderBy = GetPdxOrder(sorting),
				Page = page,
				PageSize = 100
			});

			await ProcessResult(result);

			if (!result.Success)
			{
				return (items, items.Count);
			}

			var mods = result.Mods?.ToList(x => new PdxPackage(x)) ?? [];

			items.AddRange(mods);

			if ((page + 1) * 100 >= result.TotalCount)
			{
				return (items, items.Count);
			}
		}
	}

	public async Task<IEnumerable<IWorkshopTag>> GetAvailableTags()
	{
		if (cachedTags is not null)
		{
			return cachedTags;
		}

		if (Context is null || GameData is null)
		{
			return [];
		}

		var gameData = await ProcessResult(GameData);

		var tags = gameData.Filters?.Tags?.Where(x => x?.Hidden == false).OrderBy(x => x.Order).ToList(x => GetNestedTag(x, 0)) ?? [];

		tags.AddRange(GetSystemTagGroups(gameData.Filters?.SystemTags));

		return cachedTags = tags;
	}

	/// <summary>
	/// System tags (e.g. AI disclosure) are listed after the regular tags, under one non-selectable group per system tag type, like the in-game mods UI.
	/// </summary>
	private IEnumerable<IWorkshopTag> GetSystemTagGroups(List<ModTagNode>? systemTags)
	{
		if (systemTags is null)
		{
			yield break;
		}

		var flattened = Flatten(systemTags).Where(x => x is not null && !x.Hidden && x.SystemType is not null and not ModSystemTagType.Unknown).ToList();

		foreach (var group in flattened.GroupBy(x => x.SystemType!.Value))
		{
			var children = group
				.Where(x => x.FilterType is not ModTagFilterType.None)
				.OrderBy(x => x.Order)
				.ToArray(x => (IWorkshopTag)new TagItem(Skyve.Domain.CS2.Enums.TagSource.Workshop, x.TagName, x.DisplayName)
				{
					UsageCount = x.UsageCount,
					IsSelectable = x.Selectable,
					Order = x.Order,
					Depth = 1,
					FilterMode = GetFilterMode(x.FilterType),
				});

			if (children.Length == 0)
			{
				continue;
			}

			yield return new TagItem(Skyve.Domain.CS2.Enums.TagSource.Workshop, $"systemType:{group.Key}", LocaleHelper.GetGlobalText($"SystemTagType_{group.Key}").One)
			{
				IsSelectable = false,
				FilterMode = TagFilterMode.None,
				Order = int.MaxValue,
				Children = children
			};
		}

		static IEnumerable<ModTagNode> Flatten(IEnumerable<ModTagNode> nodes)
		{
			foreach (var node in nodes)
			{
				yield return node;

				if (node?.Children is not null)
				{
					foreach (var child in Flatten(node.Children))
					{
						yield return child;
					}
				}
			}
		}
	}

	private static TagFilterMode GetFilterMode(ModTagFilterType filterType)
	{
		return filterType switch
		{
			ModTagFilterType.Include => TagFilterMode.IncludeOnly,
			ModTagFilterType.Exclude => TagFilterMode.ExcludeOnly,
			ModTagFilterType.None => TagFilterMode.None,
			_ => TagFilterMode.All,
		};
	}

	private IWorkshopTag GetNestedTag(ModTagNode tag, int depth)
	{
		return new TagItem(Skyve.Domain.CS2.Enums.TagSource.Workshop, tag.TagName, tag.DisplayName)
		{
			UsageCount = tag.UsageCount,
			IsSelectable = tag.Selectable && tag.FilterType is not ModTagFilterType.None,
			Order = tag.Order,
			Depth = depth,
			FilterMode = GetFilterMode(tag.FilterType),
			Children = tag.Children?.Where(x => x?.Hidden == false).OrderBy(x => x.Order).ToArray(x => GetNestedTag(x, depth + 1)) ?? []
		};
	}

	internal async Task<IList<IMod>> GetLocalPackages()
	{
		if (Context is null)
		{
			return [];
		}

		var mods = await ProcessResult(await Context.Mods.List());

		return !mods.Success || mods.Mods is null ? [] : mods.Mods;
	}

	public async Task<List<IPlayset>> GetPlaysets(bool localOnly)
	{
		if (Context is null)
		{
			return [];
		}

		var playsets = await ProcessResult(await Context.Mods.ListAllPlaysets(!localOnly));

		return !playsets.Success ? [] : playsets.AllPlaysets.ToList(playset => (IPlayset)new Skyve.Domain.CS2.Content.Playset(playset));
	}

	public async Task<IPlayset?> GetCurrentPlayset()
	{
		if (Context is null)
		{
			return null;
		}

		var playsetId = await GetActivePlaysetId();
		var playsets = await GetPlaysets(false);

		return playsets.FirstOrDefault(x => x.Id == playsetId);
	}

	public async Task<bool> ToggleVote(IPackageIdentity packageIdentity)
	{
		if (Context is null || !ValidateMod(packageIdentity))
		{
			return false;
		}

		bool? hasVoted = null;

		if (packageIdentity.GetWorkshopInfo() is IWorkshopInfo workshopInfo)
		{
			hasVoted = workshopInfo.HasVoted;

			workshopInfo.HasVoted = !workshopInfo.HasVoted;
			workshopInfo.VoteCount += workshopInfo.HasVoted ? 1 : -1;
		}

		hasVoted ??= (await ProcessResult(await Context.Mods.GetUserRating(packageIdentity.Id.ToString()))).Rating != 0;

		var result = await Context.Mods.Rate(packageIdentity.Id.ToString(), hasVoted.Value ? 0 : 5);

		await ProcessResult(result);

		if (!result.Success && packageIdentity.GetWorkshopInfo() is IWorkshopInfo workshopInfo_)
		{
			workshopInfo_.HasVoted = !workshopInfo_.HasVoted;
			workshopInfo_.VoteCount -= workshopInfo_.HasVoted ? 1 : -1;
		}
		else
		{
			await _modProcessor.Get($"{packageIdentity.Id}_{packageIdentity.Version}", true);
		}

		_modProcessor.CacheItems();

		return result.Success;
	}

	public async Task<string?> GetActivePlaysetId()
	{
		return Context is null ? null : Context.Mods.GetActivePlaysetId();
	}

	public async Task<IEnumerable<IPlaysetPackage>> GetModsInPlayset(string playsetId, bool includeOnline = false)
	{
		if (Context is null)
		{
			return [];
		}

		var result = await ProcessResult(await Context.Mods.ListModsInPlayset(playsetId.ToString(), 10_000, 1, includeOnline: includeOnline));

		if (result.Mods is not null)
		{
			return result.Mods.Select(x => new PdxPlaysetPackage(x, playsetId)).ToList();
		}

		return [];
	}

	public ILink? GetCommentsPageUrl(IPackageIdentity packageIdentity)
	{
		if (Context is null || !ValidateMod(packageIdentity))
		{
			return null;
		}

		var info = GetInfo(packageIdentity);

		return info is not PdxModDetails modDetails || string.IsNullOrEmpty(modDetails.ForumLink)
			? null
			: (ILink)new ParadoxLink
			{
				Title = LocaleCS2.ForumPage,
				Type = LinkType.Paradox,
				Url = modDetails.ForumLink + "latest"
			};
	}

	public async Task<IModCommentsInfo?> GetComments(IPackageIdentity packageIdentity, int page = 1, int limit = 20)
	{
		if (Context is null || !ValidateMod(packageIdentity))
		{
			return null;
		}

		var info = GetInfo(packageIdentity);

		if (info is not PdxModDetails modDetails || string.IsNullOrEmpty(modDetails.ForumLink))
		{
			return null;
		}

		var regex = Regex.Match(modDetails.ForumLink, @"forum/threads/[^\.]+\.(\d+)", RegexOptions.IgnoreCase);

		if (!regex.Success)
		{
			return null;
		}

		var result = await ProcessResult(await Context.Mods.GetForumThread(info.Id.ToString(), modDetails.Version, int.Parse(regex.Groups[1].Value), page, limit));

		return !result.Success
			? null
			: (IModCommentsInfo)new PdxForumThreadInfo
			{
				HasMore = result.Posts.Length == limit,
				CanPost = result.CanPost,
				Page = page,
				Posts = result.Posts.ToList(x => (IModComment)new PdxForumPost(x))
			};
	}

	public async Task<IModComment?> PostNewComment(IPackageIdentity packageIdentity, string comment)
	{
		if (Context is null)
		{
			return null;
		}

		var info = GetInfo(packageIdentity);

		if (info is not PdxModDetails modDetails || string.IsNullOrEmpty(modDetails.ForumLink))
		{
			return null;
		}

		var regex = Regex.Match(modDetails.ForumLink, @"forum/threads/[^\.]+\.(\d+)", RegexOptions.IgnoreCase);

		if (!regex.Success)
		{
			return null;
		}

		var result = await ProcessResult(await Context.Mods.CreateForumPost(info.Id.ToString(), modDetails.Version, int.Parse(regex.Groups[1].Value), comment.Replace("\r", "").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\"", "'")));

		return !result.Success ? null : (IModComment)new PdxForumPost(result.Post);
	}

	internal async Task<bool> UnsubscribeBulk(IEnumerable<IPackageIdentity> mods, string playset)
	{
		if (Context is null || playset is null || !mods.Any())
		{
			return false;
		}

		try
		{
			var result = await Context.Mods.UnsubscribeBulk(mods.Where(ValidateMod).Select(x => new ModBase(x.Source, x.Id, x.Version)).Distinct(), playset);

			await ProcessResult(result);

			return result.Success != ResultStatus.Failure;
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: "Catastrophic error during UnsubscribeBulk");

			return false;
		}
	}

	public async Task<bool> SubscribeBulk(IEnumerable<IPackageIdentity> mods, string playset)
	{
		if (Context is null || playset is null || !mods.Any())
		{
			return false;
		}

		try
		{
			var result = await Context.Mods.SubscribeBulk(mods.Where(ValidateMod).Select(x => new ModBase(x.Source, x.Id, x.Version)).Distinct(), playset);

			await ProcessResult(result);

			return result.Success != ResultStatus.Failure;
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: "Catastrophic error during SubscribeBulk");

			return false;
		}
	}

	internal async Task<bool> UnsubscribeBulkCompletely(IEnumerable<IPackageIdentity> mods)
	{
		if (Context is null)
		{
			return false;
		}

		try
		{
			var results = new List<IResult>();

			foreach (var mod in mods.Where(ValidateMod))
			{
				var result = await Context.Mods.UnsubscribeFromAllPlaysets(new ModBase(mod.Source, mod.Id));

				results.Add(await ProcessResult(result));
			}

			return results.All(x => x.Success);
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: "Catastrophic error during UnsubscribeBulk");

			return false;
		}
	}

	public async Task<bool> DeletePlayset(string playset)
	{
		if (Context is null)
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.DeletePlayset(playset))).Success;
	}

	public async Task<bool> ActivatePlayset(string playset)
	{
		if (Context is null)
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.ActivatePlayset(playset))).Success;
	}

	public async Task<bool> RenamePlayset(string playset, string name)
	{
		if (Context is null)
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.RenamePlayset(playset, name))).Success;
	}

	public async Task<bool> SetKeepModsDownloaded(string playset, bool keepModsDownloaded)
	{
		if (Context is null)
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.SetKeepModsDownloaded(playset, keepModsDownloaded))).Success;
	}

	internal async Task<IPlayset?> CreatePlayset(string playsetName)
	{
		if (Context is null)
		{
			return null;
		}

		var createPlaysetResult = await ProcessResult(await Context.Mods.CreatePlayset(playsetName));

		if (createPlaysetResult.Success == ResultStatus.Failure)
		{
			return null;
		}

		var playset = await ProcessResult(await Context.Mods.GetPlaysetDetails(createPlaysetResult.Id));

		return playset.Success ? new Skyve.Domain.CS2.Content.Playset(playset.Playset) : null;
	}

	internal async Task SetLoadOrder(List<ModLoadOrder> orderedMods, string playset)
	{
		if (Context is null)
		{
			return;
		}

		await ProcessResult(await Context.Mods.SetLoadOrder(orderedMods, playset));
	}

	internal async Task<bool> SetEnableBulk(IEnumerable<IPackageIdentity> packages, string playset, bool enable)
	{
		if (Context is null)
		{
			return false;
		}

		try
		{
			var mods = packages.Where(ValidateMod).Select(x => new ModBase(x.Source, x.Id, x.Version)).Distinct();
			var result = enable
				? await Context.Mods.EnableBulk(mods, playset)
				: await Context.Mods.DisableBulk(mods, playset);

			await ProcessResult(result);

			return result.Success != ResultStatus.Failure;
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: $"Catastrophic error during SetEnableBulk({enable})");

			return false;
		}
	}

	/// <summary>
	/// Clones a playset, or one of its published versions, into a new playset owned by the user.
	/// </summary>
	internal async Task<IPlayset?> ClonePlayset(string id, string? name = null, string? description = null, string? version = null)
	{
		if (Context is null)
		{
			return null;
		}

		// Like the in-game mods UI, the copy gets its own name and description, without one the backend names it
		var createPlaysetResult = name is null && description is null
			? await ProcessResult(await Context.Mods.ClonePlayset(id, playsetVersion: version ?? string.Empty))
			: await ProcessResult(await Context.Mods.ClonePlayset(id, version ?? string.Empty, new PlaysetPresentation { Name = name, Description = description }));

		if (createPlaysetResult.Success == ResultStatus.Failure)
		{
			return null;
		}

		var playset = await ProcessResult(await Context.Mods.GetPlaysetDetails(createPlaysetResult.Id));

		return playset.Success ? new Skyve.Domain.CS2.Content.Playset(playset.Playset) : null;
	}

	public Task RunUpSync()
	{
		return RunSync(SyncDirection.Upstream);
	}

	public Task RunDownSync()
	{
		return RunSync(SyncDirection.Downstream);
	}

	public Task RunSync()
	{
		return RunSync(SyncDirection.Default);
	}

	private async Task RunSync(SyncDirection direction)
	{
		if (Context is null || Context.Mods.IsSyncOngoing)
		{
			return;
		}

		try
		{
			try
			{
				_notifier.IsWorkshopSyncInProgress = true;
				_notifier.OnWorkshopSyncStarted();

				await ProcessResult(await Context.Mods.Sync(direction));
			}
			finally
			{
				_notifier.IsWorkshopSyncInProgress = false;
				_notifier.OnWorkshopSyncEnded();
			}
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: "Failed to sync mods");
		}
	}

	public async Task VerifyIntegrity()
	{
		if (Context is null)
		{
			return;
		}

		await ProcessResult(await Context.Mods.VerifyPdxModsIntegrity());
	}

	public async Task<IModStagingDataBuilder?> GetModStagingDataFromExistingMod(string modId)
	{
		if (Context is null || string.IsNullOrEmpty(modId))
		{
			return null;
		}

		return await Context.Mods.Publishing.GetModStagingDataFromExistingMod(modId, null, ModPlatform.Windows);
	}

	public async Task<IPlayset?> GetPlayset(string playsetId, string? playsetVersion = null)
	{
		if (Context is null || string.IsNullOrEmpty(playsetId))
		{
			return null;
		}

		var result = await ProcessResult(await Context.Mods.GetPlaysetDetails(playsetId, playsetVersion));

		return result.Success && result.Playset is not null ? new Skyve.Domain.CS2.Content.Playset(result.Playset) : null;
	}

	public async Task<bool> SharePlayset(string playsetId, string displayName, string description)
	{
		if (Context is null)
		{
			return false;
		}

		var stagingData = await Context.Mods.Publishing.GetPlaysetStagingData(playsetId);

		if (stagingData == null)
		{
			return false;
		}

		stagingData
			.WithDisplayName(displayName)
			.WithDescription(description);

		var result = await ProcessResult(await Context.Mods.Publishing.PublishPlayset(stagingData));

		return result.Success;
	}

	/// <summary>
	/// Removes a published version of one of the user's playsets.
	/// </summary>
	public async Task<bool> UnpublishPlaysetVersion(string playsetId, string version)
	{
		if (Context is null || string.IsNullOrEmpty(playsetId) || string.IsNullOrEmpty(version))
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.Publishing.UnpublishPlaysetVersion(playsetId, version))).Success;
	}

	/// <summary>
	/// Replaces the mods of the user's private playset with the mods of one of its published versions, like the in-game mods UI.
	/// </summary>
	public async Task<bool> RevertPlaysetToVersion(string playsetId, string version)
	{
		if (Context is null || string.IsNullOrEmpty(playsetId) || string.IsNullOrEmpty(version))
		{
			return false;
		}

		var mods = await ProcessResult(await Context.Mods.ListModsInPlayset(playsetId, version, 10_000));

		if (!mods.Success || mods.Mods is null)
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.SetModsInPlayset(playsetId, mods.Mods))).Success != ResultStatus.Failure;
	}

	/// <summary>
	/// Whether the user liked the playset, null if it could not be retrieved.
	/// </summary>
	public async Task<bool?> GetPlaysetLiked(string playsetId)
	{
		if (Context is null || string.IsNullOrEmpty(playsetId) || !IsLoggedIn)
		{
			return null;
		}

		var result = await Context.Mods.GetUserPlaysetRating(playsetId);

		return result.Success ? result.Rating > 0 : null;
	}

	public async Task<bool> SetPlaysetLiked(string playsetId, bool liked)
	{
		if (Context is null || string.IsNullOrEmpty(playsetId))
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.RatePlayset(playsetId, liked ? 1 : 0))).Success;
	}

	public async Task<bool> SubscribeToPlayset(string? id, string? version)
	{
		if (Context is null || string.IsNullOrEmpty(id))
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.SubscribePlayset(id, version))).Success;
	}

	public async Task<bool> UnsubscribePlayset(string id)
	{
		if (Context is null || string.IsNullOrEmpty(id))
		{
			return false;
		}

		return (await ProcessResult(await Context.Mods.UnsubscribePlayset(id))).Success;
	}

	/// <summary>
	/// Uploads the image as the playset's cover through the SDK, returns whether it succeeded.
	/// </summary>
	internal async Task<bool> SetPlaysetThumbnail(IPlayset playset, string imagePath)
	{
		if (Context is null || string.IsNullOrEmpty(playset.Id) || !CrossIO.FileExists(imagePath))
		{
			return false;
		}

		// Only the name and the cover are sent, the backend keeps everything that is left empty
		var result = await ProcessResult(await Context.Mods.UpdatePlayset(playset.Id, new PlaysetPresentation { Name = playset.Name, DisplayImagePath = imagePath }));

		// A partial success means the cover upload itself failed
		return result.Success == ResultStatus.Success;
	}

	private bool ValidateMod(IPackageIdentity package)
	{
		if (package.Source == SourceType.PdxMods)
			return uint.TryParse(package.Id, out _);

		return !string.IsNullOrEmpty(package.Id);
	}

	public async Task<IModPublishingResult?> PublishMod(IModStagingData modStagingData)
	{
		if (Context is null || modStagingData is null)
		{
			return null;
		}

		var result = await ProcessResult(await Context.Mods.Publishing.PublishMod(modStagingData));

		if (result.Success)
		{
			await _modProcessor.Refresh($"{modStagingData.Id}_{modStagingData.Version}");
		}

		return result;
	}

	public async Task DeactivateActivePlayset()
	{
		if (Context is null)
		{
			return;
		}

		await ProcessResult(await Context.Mods.DeactivateActivePlayset());
	}

	private async void CitiesManager_GameOpened()
	{
		await ReleaseLock();
	}

	public async Task ReleaseLock()
	{
		if (Context is not null)
		{
			await Context.Mods.ReleaseConfigLock();
		}
	}

	public async Task Shutdown()
	{
		if (Context is not null)
		{
			await Context.Shutdown();

			Context = null;
			IsLoggedIn = false;
			IsLoginPending = false;
		}
	}

	public async void CancelActions()
	{
		if (Context is null)
		{
			return;
		}

		await Context.Mods.Downloads.PauseDownloads();
	}

	public PDX.SDK.Contracts.Service.Mods.Events.IModDownloadStatus[] GetOngoingDownloads()
	{
		if (Context is null)
		{
			return [];
		}

		return Context.Mods.Downloads.GetOngoingDownloads();
	}

	public bool TryGetDownloadStatus(ulong modId, out PDX.SDK.Contracts.Service.Mods.Events.IModDownloadStatus status)
	{
		if (Context is null)
		{
			status = default!;
			return false;
		}

		return Context.Mods.Downloads.TryGetDownloadStatus(new PdxModBase(modId.ToString(), null), out status);
	}

	public async void RepairContext()
	{
		try
		{
			_notificationsService.RemoveNotificationsOfType<ParadoxContextFailedNotification>();

			var playsetFolder = CrossIO.Combine(_settings.FolderSettings.AppDataPath, ".cache", "Mods", "playsets_metadata");
			var playsetSettingsFile = CrossIO.Combine(_settings.FolderSettings.AppDataPath, ".cache", "Mods", "PlaysetSettings");
			var databaseFile = CrossIO.Combine(_settings.FolderSettings.AppDataPath, ".pdxsdk", _settings.FolderSettings.UserIdentifier, "database.json");
			var cacheJournalFolder = CrossIO.Combine(_settings.FolderSettings.AppDataPath, ".pdxsdk", _settings.FolderSettings.UserIdentifier, "cache_journal");
			var tempFolder = CrossIO.Combine(_settings.FolderSettings.AppDataPath, ".pdxsdk", _settings.FolderSettings.UserIdentifier, "temp");

			Process.Start(new ProcessStartInfo()
			{
				Arguments = "/C taskkill /F /IM Skyve.Service.exe & exit",
				WindowStyle = ProcessWindowStyle.Hidden,
				CreateNoWindow = true,
				WorkingDirectory = Path.GetTempPath(),
				FileName = "cmd.exe",
				Verb = WinExtensionClass.IsAdministrator ? "" : "runas"
			}).WaitForExit();

			if (Directory.Exists(tempFolder))
			{
				new DirectoryInfo(tempFolder).Delete(true);
			}

			if (CrossIO.FileExists(playsetSettingsFile))
			{
				CrossIO.DeleteFile(playsetSettingsFile, true);
			}

			if (Directory.Exists(playsetFolder))
			{
				new DirectoryInfo(playsetFolder).Delete(true);
			}

			if (CrossIO.FileExists(databaseFile))
			{
				CrossIO.DeleteFile(databaseFile, true);
			}

			if (Directory.Exists(cacheJournalFolder))
			{
				new DirectoryInfo(cacheJournalFolder).Delete(true);
			}
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: "Failed to repair context");
		}

		await _serviceProvider.GetService<ICentralManager>()!.Initialize();
	}

	public bool IsLocal(IPackageIdentity identity)
	{
		return identity.Source != Defaults.WORKSHOP_SOURCE;
	}

	private SearchOrder GetPdxOrder(WorkshopQuerySorting sorting)
	{
		return sorting switch
		{
			WorkshopQuerySorting.Name => SearchOrder.Ascending,
			_ => SearchOrder.Descending,
		};
	}

	private SortMethod GetPdxSorting(WorkshopQuerySorting sorting)
	{
		return sorting switch
		{
			WorkshopQuerySorting.Name => SortMethod.DisplayName,
			WorkshopQuerySorting.DateCreated => SortMethod.Created,
			WorkshopQuerySorting.DateUpdated => SortMethod.Updated,
			WorkshopQuerySorting.Rating => SortMethod.Rating,
			WorkshopQuerySorting.Popularity => SortMethod.Popularity,
			WorkshopQuerySorting.Best => SortMethod.Best,
			_ => SortMethod.Best,
		};
	}

	/// <summary>
	/// The game registers with the PDX SDK as "Cities: Skylines II", which is the name its configuration lock is held under.
	/// </summary>
	private static bool IsGameLockHolder(string? lockHolder)
	{
		return lockHolder is not null && lockHolder.IndexOf("Cities: Skylines", StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private async Task<T> ProcessResult<T>(T result, [CallerLineNumber] int? lineNumber = default, [CallerMemberName] string? memberName = default) where T : IResult
	{
		if (result.Error is null)
		{
			return result;
		}

		_logger.Error($"[PDX] {result.Error}"
#if DEBUG
			+ $"\r\n{new StackTrace()}"
#endif
			, lineNumber, memberName);

		if (errorPromptOpen)
		{
			return result;
		}

		if (result.Error.Code == ModErrorCode.PlaysetConfigLocked)
		{
			errorPromptOpen = true;

			var conflicts = await Context!.Mods.GetSyncConflicts();

			// When the game crashes it can't release its lock, which then stays in effect until it times out.
			// If the game isn't running anymore, its lock is stale and is taken over instead of asking the user.
			if (IsGameLockHolder(conflicts.ConfigurationLockHolder) && !_citiesManager.IsRunning())
			{
				_logger.Warning($"[PDX] The configuration is locked by '{conflicts.ConfigurationLockHolder}' which isn't running anymore, taking over its lock");

				var lockResult = await Context.Mods.AcquireConfigLock();

				if (lockResult.Error is not null)
				{
					_logger.Error($"[PDX] Failed to take over the configuration lock: {lockResult.Error}");

					_interfaceService.OpenConfgLockPrompt(conflicts.ConfigurationLockHolder);
				}
			}
			else
			{
				_interfaceService.OpenConfgLockPrompt(conflicts.ConfigurationLockHolder);
			}

			errorPromptOpen = false;
		}
		else if (result.Error.Code == ModSyncErrorCode.SyncConflict)
		{
			errorPromptOpen = true;

			var conflicts = await Context!.Mods.GetSyncConflicts();
			_interfaceService.OpenSyncConflictPrompt(conflicts.Conflicts.ToArray(x => new SyncConflictInfo(x)));

			errorPromptOpen = false;
		}

		return result;
	}
}
