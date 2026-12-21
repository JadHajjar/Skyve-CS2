using Extensions;

using Microsoft.Extensions.DependencyInjection;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Skyve.Domain;
using Skyve.Domain.CS2.Content;
using Skyve.Domain.CS2.Game;
using Skyve.Domain.CS2.Notifications;
using Skyve.Domain.CS2.Utilities;
using Skyve.Domain.Systems;

using SlickControls;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;

namespace Skyve.Systems.CS2.Managers;

internal class CitiesManager : ICitiesManager
{
	private readonly ISettings _settings;
	private readonly ILogger _logger;
	private readonly INotifier _notifier;
	private readonly IIOUtil _iOUtil;
	private readonly ILocationService _locationManager;
	private readonly IServiceProvider _serviceProvider;

	private bool lastRunningState;
	private int launchRequest;

	public event MonitorTickDelegate? MonitorTick;
	public event Action? GameOpened;
	public event Action? GameClosed;
	public event Action<bool>? LaunchingStatusChanged;

	public string GameVersion { get; set; }

	public CitiesManager(ILogger logger, INotifier notifier, ILocationService locationManager, ISettings settings, IIOUtil iOUtil, IServiceProvider serviceProvider, INotificationsService notificationsService)
	{
		_logger = logger;
		_notifier = notifier;
		_locationManager = locationManager;
		_iOUtil = iOUtil;
		_serviceProvider = serviceProvider;
		_settings = settings;

		var citiesMonitorTimer = new System.Timers.Timer(1000);

		citiesMonitorTimer.Elapsed += CitiesMonitorTimer_Elapsed;
		citiesMonitorTimer.Start();

		var launcherSettings = CrossIO.Combine(settings.FolderSettings.GamePath, "Launcher", "launcher-settings.json");

		if (CrossIO.FileExists(launcherSettings))
		{
			try
			{
				GameVersion = (JsonConvert.DeserializeObject(File.ReadAllText(launcherSettings)) as JObject)?.Value<string>("version") ?? string.Empty;

				if (File.GetLastWriteTime(launcherSettings) > DateTime.Now.AddDays(-7))
				{
					notificationsService.SendNotification(new GamePatchNotification(File.GetLastWriteTime(launcherSettings), GameVersion));
				}
			}
			catch
			{
				GameVersion = string.Empty;
			}
		}
		else
		{
			{
				GameVersion = string.Empty;
			}
		}
	}

	private void CitiesMonitorTimer_Elapsed(object sender, ElapsedEventArgs e)
	{
		var isAvailable = IsAvailable();
		var isRunning = IsRunning();

		if (lastRunningState != isRunning)
		{
			(isRunning ? GameOpened : GameClosed)?.Invoke();
		}

		MonitorTick?.Invoke(isAvailable, lastRunningState = isRunning);
	}

	public bool IsAvailable()
	{
		if (_notifier.IsBackingUp)
		{
			return false;
		}

		var playsetManager = _serviceProvider.GetService<IPlaysetManager>();
		var file = IsExeLaunch((playsetManager?.CurrentCustomPlayset as ExtendedPlayset)?.LaunchSettings)
			? _locationManager.CitiesPathWithExe
			: _locationManager.SteamPathWithExe;

		return CrossIO.FileExists(file);
	}

	public async void Launch()
	{
		// The start button can reset before sync finishes. A retry (even Cancel)
		// supersedes the previous wait without cancelling the sync itself.
		var request = Interlocked.Increment(ref launchRequest);
		var subscriptionsManager = _serviceProvider.GetService<ISubscriptionsManager>();

		if (subscriptionsManager!.IsRunning)
		{
			switch (MessagePrompt.Show(LocaleCS2.SyncOngoingLaunchGame, LocaleCS2.SyncOngoing, PromptButtons.YesNoCancel, PromptIcons.Hand, form: SystemsProgram.MainForm as SlickForm))
			{
				case DialogResult.Cancel:
					return;
				case DialogResult.Yes:
					_logger.Info("Waiting for Synchronize to finish before launching the game");

					while (request == Volatile.Read(ref launchRequest) && subscriptionsManager.IsRunning)
					{
						await Task.Delay(250);
					}

					break;
			}
		}
		else if (_settings.UserSettings.SyncBeforeLaunching)
		{
			_logger.Info("Running Synchronize before launching the game");

			await _serviceProvider.GetService<IWorkshopService>()!.RunSync();
		}

		if (request != Volatile.Read(ref launchRequest))
		{
			return;
		}

		var playsetManager = _serviceProvider.GetService<IPlaysetManager>();

		if (playsetManager!.CurrentPlayset is null)
		{
			switch (MessagePrompt.Show(LocaleCS2.StartingWithNoPlayset, Locale.NoActivePlayset, PromptButtons.OKCancel, PromptIcons.Hand, form: SystemsProgram.MainForm as SlickForm))
			{
				case DialogResult.Cancel:
					return;
			}
		}

		try
		{
			if (!_settings.UserSettings.DisableLogCleanup)
			{
				CleanupData();
			}
		}
		catch { }

		GameOpened?.Invoke();

		var args = GetCommandArgs(playsetManager);
		var file = IsExeLaunch((playsetManager?.CurrentCustomPlayset as ExtendedPlayset)?.LaunchSettings)
			? _locationManager.CitiesPathWithExe
			: _locationManager.SteamPathWithExe;

		_iOUtil.Execute(file, string.Join(" ", args));
	}

	private void CleanupData()
	{
		var logDir = new DirectoryInfo(CrossIO.Combine(_settings.FolderSettings.AppDataPath, "Logs"));

		if (!logDir.Exists)
		{
			return;
		}

		foreach (var dir in logDir.GetDirectories())
		{
			dir.Delete(true);
		}

		foreach (var file in logDir.GetFiles())
		{
			CrossIO.DeleteFile(file.FullName);
		}
	}

	private IEnumerable<string> GetCommandArgs(IPlaysetManager? playsetManager)
	{
		var launchOptions = (playsetManager?.CurrentCustomPlayset as ExtendedPlayset)?.LaunchSettings;

		if (!IsExeLaunch(launchOptions))
		{
			yield return "-applaunch 949230";
		}

		if (launchOptions is null)
		{
			yield break;
		}

		var launchSettings = launchOptions.Value;

		if (launchSettings.HideUserSection)
		{
			yield return "--disableUserSection";
		}

		if (launchSettings.NoAssets)
		{
			yield return "--disableAssets";
		}

		if (launchSettings.NoMods)
		{
			yield return "--disableCodeModding";
		}

		if (launchSettings.NoSplash)
		{
			yield return "--noSplash";
		}

		// The editor and the benchmark both take over the startup, only one of them can be used
		if (launchSettings.StartEditor)
		{
			yield return "--startEditor";
		}
		else if (launchSettings.Benchmark)
		{
			yield return "--benchmark";
		}

		if (launchSettings.DisableBurstCompile)
		{
			yield return "--burst-disable-compilation";
		}

		if (launchSettings.DeveloperMode)
		{
			yield return "--developerMode";
		}

		if (launchSettings.UIDeveloperMode)
		{
			yield return "--uiDeveloperMode";
		}

		if (!string.IsNullOrEmpty(launchSettings.LogLevel) && !launchSettings.LogLevel.Equals("default", StringComparison.InvariantCultureIgnoreCase))
		{
			yield return "--logsEffectiveness=" + launchSettings.LogLevel;
		}

		if (launchSettings.LogsToPlayerLog)
		{
			yield return "--duplicateLogToDefault";
		}

		if (!string.IsNullOrWhiteSpace(launchSettings.CustomArgs))
		{
			yield return launchSettings.CustomArgs!;
		}
	}

	private bool IsExeLaunch(GameLaunchOptions? launchOptions)
	{
		return launchOptions?.UseCitiesExe == true || _settings.FolderSettings.GamingPlatform != Skyve.Domain.Enums.GamingPlatform.Steam;
	}

	public void RunStub()
	{
		string[] args = [.. GetCommandArgs(null), "--stub"];
		var file = IsExeLaunch(null)
			? _locationManager.CitiesPathWithExe
			: _locationManager.SteamPathWithExe;

		_iOUtil.Execute(file, string.Join(" ", args));
	}

	public void RunSafeMode()
	{
		var playsetManager = _serviceProvider.GetService<IPlaysetManager>();
		string[] args = [.. GetCommandArgs(playsetManager), "--burst-disable-compilation", "--logsEffectiveness=DEBUG"];
		var file = IsExeLaunch(null)
			? _locationManager.CitiesPathWithExe
			: _locationManager.SteamPathWithExe;

		_iOUtil.Execute(file, string.Join(" ", args));
	}

	public bool IsRunning()
	{
		try
		{
			return CrossIO.CurrentPlatform is Platform.Windows && Process.GetProcessesByName("Cities2").Length > 0;
		}
		catch
		{
			return false;
		}
	}

	public void Kill()
	{
		try
		{
			foreach (var proc in Process.GetProcessesByName("Cities2"))
			{
				KillProcess(proc);
			}

			_logger.Info("Kill C:S II successful");
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: "Failed to kill C:S II");
		}
	}

	private void KillProcess(Process proc)
	{
		if ((DateTime.Now - proc.StartTime).TotalSeconds < 30)
		{
			proc.Kill();
			return;
		}

		proc.CloseMainWindow();

		System.Threading.Thread.Sleep(10_000);

		if (!proc.HasExited)
		{
			proc.Kill();
		}
	}

	public void SetLaunchingStatus(bool launching)
	{
		LaunchingStatusChanged?.Invoke(launching);
	}
}