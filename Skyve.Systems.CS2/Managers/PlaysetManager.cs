using Extensions;

using Newtonsoft.Json;

using Skyve.Compatibility.Domain.Interfaces;
using Skyve.Domain;
using Skyve.Domain.CS2.Content;
using Skyve.Domain.CS2.Paradox;
using Skyve.Domain.CS2.Utilities;
using Skyve.Domain.Enums;
using Skyve.Domain.Systems;
using Skyve.Systems.CS2.Services;

using SlickControls;

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

using SourceType = PDX.SDK.Contracts.Service.Mods.Models.SourceType;

namespace Skyve.Systems.CS2.Managers;

internal class PlaysetManager : IPlaysetManager
{
	private readonly Dictionary<string, ICustomPlayset> _customPlaysets = [];
	private readonly Dictionary<string, IPlayset> _playsets = [];

	public IPlayset? CurrentPlayset { get; internal set; }
	public ICustomPlayset? CurrentCustomPlayset { get; internal set; }
	public IEnumerable<IPlayset> Playsets
	{
		get
		{
			List<IPlayset> playsets;

			lock (_playsets)
			{
				playsets = new(_playsets.Values);
			}

			foreach (var playset in playsets)
			{
				yield return playset;
			}
		}
	}


	private readonly WorkshopService _workshopService;
	private readonly ILogger _logger;
	private readonly ILocationService _locationManager;
	private readonly ISettings _settings;
	private readonly IPackageManager _packageManager;
	private readonly IPackageUtil _packageUtil;
	private readonly ICompatibilityManager _compatibilityManager;
	private readonly SaveHandler _saveHandler;
	private readonly INotifier _notifier;
	private readonly IServiceProvider _serviceProvider;

	public PlaysetManager(ILogger logger, ILocationService locationManager, ISettings settings, IPackageManager packageManager, INotifier notifier, IPackageUtil packageUtil, IWorkshopService workshopService, ICompatibilityManager compatibilityManager, SaveHandler saveHandler, IServiceProvider serviceProvider)
	{
		_logger = logger;
		_locationManager = locationManager;
		_settings = settings;
		_packageManager = packageManager;
		_notifier = notifier;
		_packageUtil = packageUtil;
		_compatibilityManager = compatibilityManager;
		_saveHandler = saveHandler;
		_serviceProvider = serviceProvider;
		_workshopService = (workshopService as WorkshopService)!;

		_notifier.AutoSaveRequested += OnAutoSave;
		_notifier.WorkshopSyncEnded += async () => await Initialize();
	}

	public async Task<bool> MergeIntoCurrentPlayset(IPlayset playset)
	{
		var modsInPlayset = await _workshopService.GetModsInPlayset(playset.Id!, true);

		if (modsInPlayset.Any())
		{
			await _packageUtil.SetIncluded(modsInPlayset, true);

			return true;
		}

		return false;
	}

	public async Task<bool> ExcludeFromCurrentPlayset(IPlayset playset)
	{
		var modsInPlayset = await _workshopService.GetModsInPlayset(playset.Id!);

		if (modsInPlayset.Any())
		{
			await _packageUtil.SetIncluded(modsInPlayset, false);

			return true;
		}

		return false;
	}

	public async Task<bool> DeletePlayset(IPlayset? playset)
	{
		if (playset is null)
		{
			return false;
		}

		var result = playset.Ownership == PlaysetOwnership.SubscribedByCurrentUser
			? await _workshopService.UnsubscribePlayset(playset.Id!)
			: await _workshopService.DeletePlayset(playset.Id!);

		if (result)
		{
			lock (_playsets)
			{
				_playsets.Remove(playset.Id!);
			}

			await RefreshCurrentPlayset();

			_notifier.OnPlaysetUpdated();

			await _workshopService.RunSync();

			return true;
		}

		return false;
	}

	private async Task RefreshCurrentPlayset()
	{
		var activePlayset = await _workshopService.GetActivePlaysetId();

		lock (_playsets)
		{
			if (activePlayset != null)
			{
				CurrentPlayset = _playsets.TryGet(activePlayset);
				CurrentCustomPlayset = CurrentPlayset is null ? null : GetCustomPlayset(CurrentPlayset);
			}
			else
			{
				CurrentPlayset = null;
				CurrentCustomPlayset = null;
			}
		}
	}

	public async Task ActivatePlayset(IPlayset playset)
	{
		if (playset.Ownership == PlaysetOwnership.Other && playset.OnlineInfo is not null)
		{
			// Viewing the latest version follows each new version, an older version stays pinned
			var version = playset.OnlineInfo.Version == playset.OnlineInfo.LatestPublicVersion ? null : playset.OnlineInfo.Version;
			var result = await _workshopService.SubscribeToPlayset(playset.Id, version);

			if (!result)
				return;
		}

		await _workshopService.ActivatePlayset(playset.Id!);

		CurrentPlayset = playset;

		var customPlayset = GetCustomPlayset(playset);
		customPlayset.DateUsed = DateTime.Now;

		Save(customPlayset);

		_notifier.OnPlaysetChanged();
	}

	public void OnAutoSave()
	{
		//if (!disableAutoSave && !_notifier.ApplyingPlayset && _notifier.IsContentLoaded && !_notifier.BulkUpdating)
		//{
		//	var playset = (CurrentPlayset as Playset)!;

		//	if (playset.AutoSave)
		//	{
		//		playset.Save();
		//	}
		//	else if (!CurrentPlayset.Temporary)
		//	{
		//		playset.UnsavedChanges = true;

		//		Save(CurrentPlayset);
		//	}
		//}
	}

	public async Task Initialize()
	{
		try
		{
			var customPlaysets = new List<ICustomPlayset>();
			var playsets = await _workshopService.GetPlaysets(!ConnectionHandler.IsConnected || !_notifier.IsPlaysetsLoaded);
			var activePlayset = await _workshopService.GetActivePlaysetId();

			foreach (var item in playsets)
			{
				_saveHandler.Load(out ExtendedPlayset playset, CrossIO.Combine("Playsets", $"{item.Id}.json"));

				if (playset is not null)
				{
					playset.Playset = item;

					ApplyUploadedCover(playset, item);

					customPlaysets.Add(playset);
				}
			}

			lock (_playsets)
			{
				_playsets.Clear();
				_customPlaysets.Clear();

				foreach (var item in playsets)
				{
					_playsets[item.Id!] = item;
				}

				foreach (var item in customPlaysets)
				{
					_customPlaysets[item.Id!] = item;
				}

				CurrentPlayset = _playsets.TryGet(activePlayset!);
				CurrentCustomPlayset = CurrentPlayset is null ? null : GetCustomPlayset(CurrentPlayset);
			}

			if (CurrentPlayset != null && !_notifier.IsPlaysetsLoaded)
			{
				_notifier.OnPlaysetChanged();
			}
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: $"Could not load local playsets.");
		}

		_notifier.IsPlaysetsLoaded = true;

		_notifier.OnPlaysetUpdated();
	}

	public async Task<bool> RenamePlayset(IPlayset playset, string text)
	{
		if (playset == null || string.IsNullOrWhiteSpace(text))
		{
			return false;
		}

		text = text.Trim();

		if (playset is Playset playset_)
		{
			playset_.Name = text;
		}

		return await _workshopService.RenamePlayset(playset.Id!, text);
	}

	public async Task<IPlayset?> CreateNewPlayset(string playsetName)
	{
		var playset = await _workshopService.CreatePlayset(playsetName);

		if (playset is not null)
		{
			_playsets[playset.Id!] = playset;

			var customPlayset = GetCustomPlayset(playset);
			customPlayset.DateCreated = DateTime.Now;
			customPlayset.DateUsed = DateTime.Now;

			Save(customPlayset);
		}

		return playset;
	}

	public List<IPackage> GetInvalidPackages(IPlayset playset, PackageUsage usage)
	{
		if ((int)usage == -1)
		{
			return [];
		}

		return _packageManager.Packages.AllWhere(x =>
		{
			var cr = x.GetPackageInfo();

			if (cr is null)
			{
				return false;
			}

			if (cr.Usage.HasFlag(usage))
			{
				return false;
			}

			return _packageUtil.IsIncluded(x, playset.Id);
		});
	}

	public async Task<IPlayset?> AddPlayset(IPlayset playset)
	{
		var newPlayset = await _workshopService.CreatePlayset(playset.Name!);

		if (newPlayset == null)
		{
			return null;
		}

		lock (_playsets)
		{
			_playsets[newPlayset.Id!] = newPlayset;
		}

		_notifier.OnPlaysetUpdated();

		return newPlayset;
	}

	public async Task<IPlayset?> ImportPlayset(string fileName, bool createNew = true)
	{
		var playset = JsonConvert.DeserializeObject<PdxPlaysetImport>(File.ReadAllText(fileName.EndsWith(".zip", StringComparison.InvariantCultureIgnoreCase) ? ExtractZipPlayset(fileName) : fileName));

		if (!createNew && _playsets.ContainsKey(playset.GeneralData?.Id ?? string.Empty))
		{
			throw new Exception(LocaleCS2.PlaysetAlreadyImported);
		}

		var newPlayset = (createNew ? await CreateNewPlayset(playset.GeneralData?.Name ?? "New Playset") : CurrentPlayset) ?? throw new Exception(Locale.CouldNotCreatePlayset);

		if (playset.SubscribedMods is not null)
		{
			playset.SubscribedMods.Foreach(x => x.Value.Source = SourceType.PdxMods);

			await _packageUtil.SetIncluded(playset.SubscribedMods.Values, true, newPlayset.Id);

			await _packageUtil.SetEnabled(playset.SubscribedMods.Values.Where(x => !x.IsEnabled), false, newPlayset.Id);
		}

		if (playset.LocalMods is not null)
		{
			playset.LocalMods.Foreach(x => x.Value.Source = SourceType.PdxMods);

			await _packageUtil.SetIncluded(playset.LocalMods.Values, true, newPlayset.Id);

			await _packageUtil.SetEnabled(playset.LocalMods.Values.Where(x => !x.IsEnabled), false, newPlayset.Id);
		}

		var customPlayset = GetCustomPlayset(newPlayset) as ExtendedPlayset;

		if (playset.GeneralData?.BannerBytes is { Length: > 0 } bannerBytes)
		{
			// The imported banner becomes the playset's cover
			var bannerPath = CrossIO.GetTempFileName() + ".png";

			try
			{
				File.WriteAllBytes(bannerPath, bannerBytes);

				await SetPlaysetThumbnail(newPlayset, bannerPath);
			}
			catch (Exception ex)
			{
				_logger.Exception(ex, "Failed to set the imported playset's thumbnail");
			}
			finally
			{
				CrossIO.DeleteFile(bannerPath);
			}
		}

		customPlayset!.Color = playset.GeneralData?.Color ?? customPlayset!.Color;
		customPlayset!.Usage = playset.GeneralData?.Usage ?? customPlayset!.Usage;

		return newPlayset;
	}

	private string ExtractZipPlayset(string fileName)
	{
		using var stream = File.OpenRead(fileName);
		using var zipArchive = new ZipArchive(stream, ZipArchiveMode.Read, false);

		var entry = zipArchive.GetEntry("Skyve\\CurrentPlayset.json");

		if (entry is null)
		{
			return string.Empty;
		}

		var file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");

		entry.ExtractToFile(file);

		return file;
	}

	public Task<IPlayset?> CreateLogPlayset(string file)
	{
		return Task.FromResult((IPlayset?)JsonConvert.DeserializeObject<PdxPlaysetImport>(CrossIO.FileExists(file) ? File.ReadAllText(file) : file));
	}

	public async Task SetIncludedForAll(IPackageIdentity package, bool value, bool withVersion = true, bool promptForDependencies = true)
	{
		await SetIncludedForAll([package], value, withVersion, promptForDependencies);
	}

	public async Task SetIncludedForAll(IEnumerable<IPackageIdentity> packages, bool value, bool withVersion = true, bool promptForDependencies = true)
	{
		try
		{
			var selection = packages.ToArray();

			foreach (var playset in Playsets)
			{
				if (value)
				{
					await _packageUtil.SetIncluded(selection, true, playset.Id, withVersion, promptForDependencies);
					continue;
				}

				// Paradox rejects a bulk removal if any mod is absent from the target playset.
				var removals = new List<IPackageIdentity>();

				foreach (var package in selection)
				{
					if (string.IsNullOrEmpty(package.Source) || _packageUtil.IsIncluded(package, playset.Id, withVersion: false))
					{
						removals.Add(package);
					}
				}

				if (removals.Count > 0)
				{
					await _packageUtil.SetIncluded(removals, false, playset.Id, withVersion, promptForDependencies);
				}
			}
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: $"Failed to apply included status '{value}' to package: '{packages}'");
		}
	}

	public async Task SetEnabledForAll(IPackageIdentity package, bool value)
	{
		await SetEnabledForAll([package], value);
	}

	public async Task SetEnabledForAll(IEnumerable<IPackageIdentity> packages, bool value)
	{
		try
		{
			foreach (var playset in Playsets)
			{
				if (value)
				{
					await _packageUtil.SetEnabled(packages, true, playset.Id);
				}
				else
				{
					await _packageUtil.SetEnabled(packages, false, playset.Id);
				}
			}
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: $"Failed to apply included status '{value}' to package: '{packages}'");
		}
	}

	public string GetFileName(IPlayset playset)
	{
		return CrossIO.Combine(_locationManager.DataPath, ".cache", "Mods", "playsets_metadata", playset.Id);
	}

	public void CreateShortcut(IPlayset item)
	{
		try
		{
			var launch = MessagePrompt.Show(Locale.AskToLaunchGameForShortcut, PromptButtons.YesNo, PromptIcons.Question) == DialogResult.Yes;

			ExtensionClass.CreateShortcut(CrossIO.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), item.Name + ".lnk")
				, Application.ExecutablePath
				, (launch ? "-launch " : "") + $"-playset {item.Name}");
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: "Failed to create shortcut");
		}
	}

	public async Task<IPlayset?> ClonePlayset(IPlayset playset, string? name = null, string? description = null, string? version = null)
	{
		var clone = await _workshopService.ClonePlayset(playset.Id!, name, description, version);

		if (clone is null)
		{
			return null;
		}

		_playsets[clone.Id!] = clone;

		// The copy keeps the playset's Skyve settings, like its color, usage and launch settings
		var source = GetCustomPlayset(playset);
		var customPlayset = GetCustomPlayset(clone);

		customPlayset.DateCreated = DateTime.Now;
		customPlayset.DateUsed = DateTime.Now;

		if (source is Skyve.Domain.CS2.Content.ExtendedPlayset sourceSettings && customPlayset is Skyve.Domain.CS2.Content.ExtendedPlayset cloneSettings)
		{
			cloneSettings.Usage = sourceSettings.Usage;
			cloneSettings.Color = sourceSettings.Color;
			cloneSettings.NoBanner = sourceSettings.NoBanner;
			cloneSettings.LaunchSettings = sourceSettings.LaunchSettings;
		}

		Save(customPlayset);

		_notifier.OnPlaysetUpdated();

		return clone;
	}

	public IPlayset? GetPlayset(string id)
	{
		lock (_playsets)
		{
			return _playsets.TryGet(id);
		}
	}

	public ICustomPlayset GetCustomPlayset(IPlayset playset)
	{
		lock (_playsets)
		{
			return _customPlaysets!.TryGet(playset.Id) ?? new ExtendedPlayset(playset);
		}
	}

	public async Task DeactivateActivePlayset()
	{
		await _workshopService.DeactivateActivePlayset();

		CurrentPlayset = null;
		CurrentCustomPlayset = null;

		_notifier.OnPlaysetChanged();
	}

	public void Save(ICustomPlayset customPlayset)
	{
		try
		{
			_saveHandler.Save(customPlayset, CrossIO.Combine("Playsets", $"{customPlayset.Id}.json"));
		}
		catch (Exception ex)
		{
			_logger.Exception(ex);
		}

		lock (_playsets)
		{
			_customPlaysets[customPlayset.Id!] = customPlayset;
		}

		CurrentCustomPlayset = CurrentPlayset is null ? null : GetCustomPlayset(CurrentPlayset);
	}

	public async Task<IEnumerable<IPlaysetPackage>> GetPlaysetContents(IPlayset playset, bool includeOnline)
	{
		return await _workshopService.GetModsInPlayset(playset.Id!, includeOnline);
	}

	public async Task<object> GenerateImportPlayset(IPlayset? playset, bool sharing = false, bool includeOnline = true)
	{
		if (playset is null)
		{
			throw new NullReferenceException(nameof(playset));
		}

		var contents = await GetPlaysetContents(playset!, includeOnline);
		var customPlayset = sharing ? GetCustomPlayset(playset) as ExtendedPlayset : null;

		return new PdxPlaysetImport
		{
			ContractFormatVersion = -1,
			GeneralData = new()
			{
				Id = playset.Id,
				Name = playset.Name,
				BannerBytes = sharing ? GetThumbnailBytes(playset) : null,
				Color = customPlayset?.Color,
				Usage = customPlayset?.Usage
			},
			SubscribedMods = contents.Where(x => !(_workshopService.GetInfo(x)?.Tags?.Any(x => x.Key is "Map" or "Savegame") ?? false)).ConvertDictionary(x => new KeyValuePair<string, PdxPlaysetImport.ModInfo>(x.Id.ToString(), new()
			{
				Id = x.Id,
				Name = x.Name,
				IsEnabled = x.IsEnabled,
				LoadOrder = x.LoadOrder,
				IsVersionLocked = x.IsVersionLocked,
				Version = x.Version,
			})),
			LocalMods = _packageManager.Packages.Where(x => x.IsLocal && _packageUtil.IsIncluded(x) && x.Name is not "Maps" and not "Saves").ConvertDictionary(x => new KeyValuePair<string, PdxPlaysetImport.ModInfo>(x.Name, new()
			{
				Name = x.Name,
				IsEnabled = _packageUtil.IsEnabled(x),
				Version = x.Version,
			}))
		};
	}

	public Task<bool> SharePlayset(IPlayset playset, string name, string description)
	{
		return _workshopService.SharePlayset(playset.Id!, name, description);
	}

	private static byte[]? GetThumbnailBytes(IPlayset playset)
	{
		try
		{
			var thumbnail = playset.GetThumbnail();

			if (thumbnail is null)
			{
				return null;
			}

			using var stream = new MemoryStream();

			thumbnail.Save(stream, System.Drawing.Imaging.ImageFormat.Png);

			return stream.ToArray();
		}
		catch
		{
			return null;
		}
	}

	/// <summary>
	/// Sets the playset's cover through the SDK.
	/// The new cover is shown right away from a local copy, since the backend takes a while before it returns it,
	/// and is reverted if the SDK fails to set it.
	/// </summary>
	public async Task<bool> SetPlaysetThumbnail(IPlayset playset, string selectedPath)
	{
		if (playset.Id is null || !CrossIO.FileExists(selectedPath) || GetCustomPlayset(playset) is not ExtendedPlayset customPlayset)
		{
			return false;
		}

		var previousCover = (GetPdxPlaysets(playset).FirstOrDefault())?.ThumbnailUrl;
		var previousUploadedCover = customPlayset.UploadedCover;
		var previousReplacedCover = customPlayset.ReplacedCover;
		string coverPath;

		try
		{
			var folder = CrossIO.Combine(_locationManager.SkyveDataPath, "PlaysetCovers");

			Directory.CreateDirectory(folder);

			coverPath = CrossIO.Combine(folder, $"{playset.Id}_{DateTime.Now.Ticks}{Path.GetExtension(selectedPath)}");

			File.Copy(selectedPath, coverPath, true);
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, "Failed to copy the playset's new thumbnail");

			return false;
		}

		// Show the new cover right away, the online cover being replaced is kept to know when the backend returns the new one
		customPlayset.UploadedCover = coverPath;
		customPlayset.ReplacedCover = previousUploadedCover is null ? previousCover : previousReplacedCover;

		SetCover(playset, coverPath);
		Save(customPlayset);
		_notifier.OnPlaysetUpdated();

		bool success;

		try
		{
			success = await _workshopService.SetPlaysetThumbnail(playset, coverPath);
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, "Failed to set the playset's thumbnail");

			success = false;
		}

		if (!success)
		{
			// Undo the local cover
			customPlayset.UploadedCover = previousUploadedCover;
			customPlayset.ReplacedCover = previousReplacedCover;

			SetCover(playset, previousCover);
			Save(customPlayset);
			CrossIO.DeleteFile(coverPath);
			_notifier.OnPlaysetUpdated();

			return false;
		}

		if (previousUploadedCover is not null && previousUploadedCover != coverPath)
		{
			CrossIO.DeleteFile(previousUploadedCover);
		}

		return true;
	}

	private List<Skyve.Domain.CS2.Content.Playset> GetPdxPlaysets(IPlayset playset)
	{
		var list = new List<Skyve.Domain.CS2.Content.Playset>();

		if (playset is Skyve.Domain.CS2.Content.Playset pdxPlayset)
		{
			list.Add(pdxPlayset);
		}

		lock (_playsets)
		{
			if (playset.Id is not null && _playsets.TryGetValue(playset.Id, out var cachedPlayset) && cachedPlayset != playset && cachedPlayset is Skyve.Domain.CS2.Content.Playset cachedPdxPlayset)
			{
				list.Add(cachedPdxPlayset);
			}
		}

		return list;
	}

	private void SetCover(IPlayset playset, string? cover)
	{
		foreach (var pdxPlayset in GetPdxPlaysets(playset))
		{
			pdxPlayset.ThumbnailUrl = cover;
		}
	}

	/// <summary>
	/// Playsets are reloaded from the SDK, which keeps returning the old cover for a while after a new one is uploaded,
	/// so the local copy of the uploaded cover is used until the SDK returns a different cover.
	/// </summary>
	private void ApplyUploadedCover(ExtendedPlayset customPlayset, IPlayset playset)
	{
		if (string.IsNullOrEmpty(customPlayset.UploadedCover) || playset is not Skyve.Domain.CS2.Content.Playset pdxPlayset)
		{
			return;
		}

		var sdkCover = pdxPlayset.ThumbnailUrl;
		var backendUpdated = Skyve.Domain.CS2.Content.Playset.IsWebUrl(sdkCover) && sdkCover != customPlayset.ReplacedCover;

		if (backendUpdated || !CrossIO.FileExists(customPlayset.UploadedCover))
		{
			// The backend returns the new cover, the local copy is no longer needed
			CrossIO.DeleteFile(customPlayset.UploadedCover);

			customPlayset.UploadedCover = null;
			customPlayset.ReplacedCover = null;

			Save(customPlayset);
		}
		else
		{
			pdxPlayset.ThumbnailUrl = customPlayset.UploadedCover;
		}
	}

	public async Task<bool> SetKeepModsDownloaded(IPlayset playset, bool keepModsDownloaded)
	{
		if (playset?.Id is null)
		{
			return false;
		}

		if (!await _workshopService.SetKeepModsDownloaded(playset.Id, keepModsDownloaded))
		{
			return false;
		}

		if (playset is Playset playset_)
		{
			playset_.KeepModsDownloaded = keepModsDownloaded;
		}

		lock (_playsets)
		{
			if (_playsets.TryGet(playset.Id) is Playset cachedPlayset)
			{
				cachedPlayset.KeepModsDownloaded = keepModsDownloaded;
			}
		}

		_notifier.OnPlaysetUpdated();

		return true;
	}

	/// <summary>
	/// Makes every playset the user owns that pins one of the mods to an older version follow the mod's latest version instead,
	/// then deletes the installed versions of the mods that no playset uses anymore.
	/// Playsets the user is subscribed to are managed by their creator, so the versions they use are kept.
	/// </summary>
	public async Task<bool> CleanUpOldModVersions(IEnumerable<IPackageIdentity> packages)
	{
		var latestVersions = packages
			.Where(x => !x.IsLocal())
			.GroupBy(x => x.Id)
			.ToDictionary(x => x.Key, x => x.Select(GetLatestVersion).FirstOrDefault(v => !string.IsNullOrEmpty(v)));

		if (latestVersions.Count == 0)
		{
			return false;
		}

		var success = true;
		var usedVersions = latestVersions.ToDictionary(x => x.Key, x => new HashSet<string>());

		foreach (var playset in Playsets.ToList())
		{
			if (playset.Id is null)
			{
				continue;
			}

			var mods = (await GetPlaysetContents(playset, false)).Where(x => latestVersions.ContainsKey(x.Id)).ToList();
			var isOwned = playset.Ownership is PlaysetOwnership.OwnedByCurrentUser or PlaysetOwnership.LocalOnly or PlaysetOwnership.OwnedWhileLoggedOut;
			var lockedMods = isOwned ? mods.Where(x => x.IsVersionLocked && x.Version != latestVersions[x.Id]).ToList() : [];

			if (lockedMods.Count > 0)
			{
				_logger.Info($"[Cleanup] Following the latest version of {lockedMods.Count} mod(s) in the playset '{playset.Name}'");

				var pinnedVersions = lockedMods.ToDictionary(x => x, x => x.Version);

				// Subscribing without a version follows the mod's latest version
				lockedMods.ForEach(x => x.Version = null);

				if (await _workshopService.SubscribeBulk(lockedMods, playset.Id))
				{
					lockedMods.ForEach(x => x.IsVersionLocked = false);
				}
				else
				{
					success = false;

					// The playset still uses its pinned versions, so they are kept
					foreach (var item in pinnedVersions)
					{
						item.Key.Version = item.Value;
					}
				}
			}

			// The versions still pinned, by playsets the user is subscribed to or that failed to update, are kept
			foreach (var mod in mods.Where(x => x.IsVersionLocked && !string.IsNullOrEmpty(x.Version)))
			{
				usedVersions[mod.Id].Add(mod.Version!);
			}
		}

		// Every installed version that isn't the latest or still used by a playset is deleted, removing it from the
		// package manager raises the content events so it disappears from the lists right away
		var oldVersions = _packageManager.Packages
			.Where(x => !x.IsLocal
				&& x.LocalData is not null
				&& !string.IsNullOrEmpty(x.Version)
				&& latestVersions.TryGetValue(x.Id, out var latestVersion)
				&& !string.IsNullOrEmpty(latestVersion)
				&& x.Version != latestVersion
				&& !usedVersions[x.Id].Contains(x.Version!))
			.ToList();

		foreach (var package in oldVersions)
		{
			_logger.Info($"[Cleanup] Deleting version {package.Version} of '{package.Name}' from: {package.LocalData!.Folder}");

			_packageManager.DeleteAll(package.LocalData.Folder);

			if (Directory.Exists(package.LocalData.Folder))
			{
				success = false;
			}
		}

		_notifier.OnRefreshUI(true);

		return success;
	}

	/// <summary>
	/// The installed PDX mod versions that no playset uses, which the SDK's integrity check removes from disk.
	/// Like the SDK, a version is used when a playset that keeps its mods downloaded uses it, either pinned to it
	/// or following the mod's latest version. The active playset's mods are always considered used.
	/// </summary>
	public async Task<List<IPackage>> GetUnusedModVersions()
	{
		var installedMods = _packageManager.Packages
			.OfType<LocalPdxPackage>()
			.Where(x => x.LocalData is not null && !string.IsNullOrEmpty(x.Version))
			.ToList();

		if (installedMods.Count == 0)
		{
			return [];
		}

		var latestVersions = installedMods
			.GroupBy(x => x.Id)
			.ToDictionary(x => x.Key, x => x.Select(GetLatestVersion).FirstOrDefault(v => !string.IsNullOrEmpty(v)));
		var usedVersions = new HashSet<string>();
		var activePlaysetId = CurrentPlayset?.Id;

		foreach (var playset in Playsets.ToList())
		{
			if (playset.Id is null || (!playset.KeepModsDownloaded && playset.Id != activePlaysetId))
			{
				continue;
			}

			foreach (var mod in await GetPlaysetContents(playset, false))
			{
				var version = mod.IsVersionLocked ? mod.Version : latestVersions.TryGet(mod.Id) ?? mod.Version;

				if (!string.IsNullOrEmpty(version))
				{
					usedVersions.Add($"{mod.Id}_{version}");
				}
			}
		}

		return installedMods.Where(x => !usedVersions.Contains($"{x.Id}_{x.Version}")).ToList<IPackage>();
	}

	/// <summary>
	/// Removes the installed mod versions that no playset uses with the SDK's integrity check, then removes the ones
	/// the SDK deleted from the package manager, which raises the content events so they disappear from the lists.
	/// Returns the number of versions removed.
	/// </summary>
	public async Task<int> RemoveUnusedModVersions()
	{
		var unusedVersions = await GetUnusedModVersions();

		_logger.Info($"[Cleanup] Verifying the integrity of PDX mods, {unusedVersions.Count} unused mod version(s) found");

		await _workshopService.VerifyIntegrity();

		// The SDK removes the mods in its download queue, which keeps running after the integrity check returns
		var subscriptionsManager = _serviceProvider.GetService(typeof(ISubscriptionsManager)) as ISubscriptionsManager;
		var timeout = DateTime.Now.AddMinutes(2);

		do
		{
			await Task.Delay(500);
		}
		while (subscriptionsManager?.IsRunning == true && DateTime.Now < timeout);

		var removed = 0;

		foreach (var package in unusedVersions)
		{
			if (package.LocalData is not null && !Directory.Exists(package.LocalData.Folder))
			{
				_packageManager.RemovePackage(package);

				removed++;
			}
		}

		_logger.Info($"[Cleanup] Removed {removed} unused mod version(s)");

		_notifier.OnRefreshUI(true);

		return removed;
	}

	private static string? GetLatestVersion(IPackageIdentity package)
	{
		var latestVersion = package.GetWorkshopInfo()?.LatestVersion;

		return string.IsNullOrEmpty(latestVersion) ? (package as LocalPdxPackage)?.LatestVersion : latestVersion;
	}

	/// <summary>
	/// For subscribed playsets: follows each new published version of the playset, or pins it to its current version.
	/// </summary>
	public async Task<bool> SetFollowLatestVersion(IPlayset playset, bool followLatestVersion)
	{
		if (playset?.Id is null || playset.Ownership is not (PlaysetOwnership.SubscribedByCurrentUser or PlaysetOwnership.SubscribedWhileLoggedOut))
		{
			return false;
		}

		// Subscribing without a version follows the latest one, like the in-game mods UI
		var version = followLatestVersion ? null : playset.PreferredVersion ?? playset.Version;

		if (!followLatestVersion && string.IsNullOrEmpty(version))
		{
			return false;
		}

		if (!await _workshopService.SubscribeToPlayset(playset.Id, version))
		{
			return false;
		}

		if (playset is Playset playset_)
		{
			playset_.PreferredVersion = version;
		}

		lock (_playsets)
		{
			if (_playsets.TryGet(playset.Id) is Playset cachedPlayset)
			{
				cachedPlayset.PreferredVersion = version;
			}
		}

		_notifier.OnPlaysetUpdated();

		return true;
	}
}
