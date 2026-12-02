using Extensions;

using Skyve.Domain.Systems;

namespace Skyve.Domain.CS2.Utilities;
public class LocaleCS2 : LocaleHelper, ILocale
{
	private static readonly LocaleCS2 _instance = new();

	public static void Load() { _ = _instance; }

	public Translation Get(string key)
	{
		return GetGlobalText(key);
	}

	public LocaleCS2() : base($"Skyve.Domain.CS2.Properties.LocaleCS2.json") { }

	/// <summary>
	/// Confirm visibility change
	/// </summary>
	public static Translation AclConfirmChange => _instance.GetText("AclConfirmChange");

	/// <summary>
	/// You won't be able to make this mod hidden again while it has subscribers or other mods depend on it. Do you want to continue?
	/// </summary>
	public static Translation AclWarningLeavingHidden => _instance.GetText("AclWarningLeavingHidden");

	/// <summary>
	/// You won't be able to make this mod private again while it has subscribers or other mods depend on it. Do you want to continue?
	/// </summary>
	public static Translation AclWarningLeavingPrivate => _instance.GetText("AclWarningLeavingPrivate");

	/// <summary>
	/// <para>'{1}' is required for the mod(s) you're adding.  Would you like to also add '{1}' to your playset?</para>
	/// <para>Plural: The mod(s) you're adding have {0} dependencies: {1}  Would you like to also add them to your playset?</para>
	/// </summary>
	public static Translation AddingDependencies => _instance.GetText("AddingDependencies");

	/// <summary>
	/// AI disclosure policy
	/// </summary>
	public static Translation AiDisclosurePolicy => _instance.GetText("AiDisclosurePolicy");

	/// <summary>
	/// <para>Playset</para>
	/// <para>Plural: {0} playsets</para>
	/// </summary>
	public static Translation BackupActivePlayset => _instance.GetText("Backup_ActivePlayset");

	/// <summary>
	/// <para>Local mod</para>
	/// <para>Plural: {0} local mods</para>
	/// </summary>
	public static Translation BackupLocalMods => _instance.GetText("Backup_LocalMods");

	/// <summary>
	/// <para>Map</para>
	/// <para>Plural: {0} maps</para>
	/// </summary>
	public static Translation BackupMaps => _instance.GetText("Backup_Maps");

	/// <summary>
	/// <para>Mod settings folders</para>
	/// <para>Plural: {0} mod settings folders</para>
	/// </summary>
	public static Translation BackupModsSettingsFiles => _instance.GetText("Backup_ModsSettingsFiles");

	/// <summary>
	/// <para>Savegame</para>
	/// <para>Plural: {0} savegames</para>
	/// </summary>
	public static Translation BackupSaveGames => _instance.GetText("Backup_SaveGames");

	/// <summary>
	/// <para>Settings files</para>
	/// <para>Plural: {0} settings files</para>
	/// </summary>
	public static Translation BackupSettingsFiles => _instance.GetText("Backup_SettingsFiles");

	/// <summary>
	/// Skyve service online
	/// </summary>
	public static Translation BackupServiceAvailable => _instance.GetText("BackupServiceAvailable");

	/// <summary>
	/// The Skyve service is not installed. Automatic backups will only work while the Skyve app is open.
	/// </summary>
	public static Translation BackupServiceUnavailable => _instance.GetText("BackupServiceUnavailable");

	/// <summary>
	/// Automatic backup starting now...
	/// </summary>
	public static Translation BackupStartingNow => _instance.GetText("BackupStartingNow");

	/// <summary>
	/// Run the benchmark
	/// </summary>
	public static Translation Benchmark => _instance.GetText("Benchmark");

	/// <summary>
	/// Launches directly into the game's benchmark once it has started up.
	/// </summary>
	public static Translation BenchmarkTip => _instance.GetText("Benchmark_Tip");

	/// <summary>
	/// You can't run Skyve from this folder.  Either run the app from your Programs list, or run the Skyve Setup from the mod's folder.
	/// </summary>
	public static Translation CantRunAppFromHere => _instance.GetText("CantRunAppFromHere");

	/// <summary>
	/// Change Content Location
	/// </summary>
	public static Translation ChangeLocation => _instance.GetText("ChangeLocation");

	/// <summary>
	/// Checking integrity...
	/// </summary>
	public static Translation CheckingIntegrity => _instance.GetText("CheckingIntegrity");

	/// <summary>
	/// Cleaning up...
	/// </summary>
	public static Translation CleaningUp => _instance.GetText("CleaningUp");

	/// <summary>
	/// Cleaning up..
	/// </summary>
	public static Translation CleaningUpUnusedVersions => _instance.GetText("CleaningUpUnusedVersions");

	/// <summary>
	/// <para>Clean up old versions</para>
	/// <para>Plural: Clean up old versions of {0} mods</para>
	/// </summary>
	public static Translation CleanUpOldVersions => _instance.GetText("CleanUpOldVersions");

	/// <summary>
	/// Some of your playsets couldn't be switched to the latest version, or some old versions couldn't be deleted. The versions still in use were kept.
	/// </summary>
	public static Translation CleanUpOldVersionsFailed => _instance.GetText("CleanUpOldVersionsFailed");

	/// <summary>
	/// <para>Your playsets that use an older version of '{1}' will be switched to always use its latest version.  Its older versions that none of your playsets use anymore are then deleted from your computer. Playsets you are subscribed to keep the version their creator picked.  Do you want to continue?</para>
	/// <para>Plural: Your playsets that use an older version of these {0} mods will be switched to always use their latest version.  Their older versions that none of your playsets use anymore are then deleted from your computer. Playsets you are subscribed to keep the version their creator picked.  Do you want to continue?</para>
	/// </summary>
	public static Translation CleanUpOldVersionsInfo => _instance.GetText("CleanUpOldVersionsInfo");

	/// <summary>
	/// Clean up unused versions
	/// </summary>
	public static Translation CleanUpUnusedVersions => _instance.GetText("CleanUpUnusedVersions");

	/// <summary>
	/// <para>{0} mod version ({1}) isn't used by any of your playsets and will be deleted from your computer.  This runs the PDX Mods integrity check, which also downloads again any mod with missing or damaged files.  Do you want to continue?</para>
	/// <para>Plural: {0} mod versions ({1}) aren't used by any of your playsets and will be deleted from your computer.  This runs the PDX Mods integrity check, which also downloads again any mod with missing or damaged files.  Do you want to continue?</para>
	/// </summary>
	public static Translation CleanUpUnusedVersionsInfo => _instance.GetText("CleanUpUnusedVersionsInfo");

	/// <summary>
	/// <para>Collaborator</para>
	/// <para>Plural: Collaborators</para>
	/// </summary>
	public static Translation Collaborators => _instance.GetText("Collaborators");

	/// <summary>
	/// Co-owner
	/// </summary>
	public static Translation CollaboratorTitleCOOWNER => _instance.GetText("CollaboratorTitle_CO_OWNER");

	/// <summary>
	/// Collaborator
	/// </summary>
	public static Translation CollaboratorTitleCOLLABORATOR => _instance.GetText("CollaboratorTitle_COLLABORATOR");

	/// <summary>
	/// Editor
	/// </summary>
	public static Translation CollaboratorTitleEDITOR => _instance.GetText("CollaboratorTitle_EDITOR");

	/// <summary>
	/// Maintainer
	/// </summary>
	public static Translation CollaboratorTitleMAINTAINER => _instance.GetText("CollaboratorTitle_MAINTAINER");

	/// <summary>
	/// QA
	/// </summary>
	public static Translation CollaboratorTitleQA => _instance.GetText("CollaboratorTitle_QA");

	/// <summary>
	/// Translator
	/// </summary>
	public static Translation CollaboratorTitleTRANSLATOR => _instance.GetText("CollaboratorTitle_TRANSLATOR");

	/// <summary>
	/// Configuration in use by another client, you are currently managing mods another client: "{0}".
	/// </summary>
	public static Translation ConfigLockedInfo => _instance.GetText("ConfigLockedInfo");

	/// <summary>
	/// If you are still making changes, save and close the {0} client, then click Retry.
	/// </summary>
	public static Translation ConfigLockedRetry => _instance.GetText("ConfigLockedRetry");

	/// <summary>
	/// Otherwise, you can ignore this and continue managing mods here. This will overwrite any changes made in {0}.
	/// </summary>
	public static Translation ConfigLockedTakeLock => _instance.GetText("ConfigLockedTakeLock");

	/// <summary>
	/// Ignore &amp; continue
	/// </summary>
	public static Translation ConfigLockedTakeLockButton => _instance.GetText("ConfigLockedTakeLockButton");

	/// <summary>
	/// Configuration Locked
	/// </summary>
	public static Translation ConfigLockedTitle => _instance.GetText("ConfigLockedTitle");

	/// <summary>
	/// <para>Copy PDX Mods ID</para>
	/// <para>Plural: Copy the selected packages' PDX Mods IDs</para>
	/// </summary>
	public static Translation CopyWorkshopId => _instance.GetText("CopyWorkshopId");

	/// <summary>
	/// <para>Copy PDX Mods link</para>
	/// <para>Plural: Copy the selected packages' PDX Mods links</para>
	/// </summary>
	public static Translation CopyWorkshopLink => _instance.GetText("CopyWorkshopLink");

	/// <summary>
	/// <para>Copy PDX Mods link as Markdown</para>
	/// <para>Plural: Copy the selected packages' PDX Mods links as Markdown</para>
	/// </summary>
	public static Translation CopyWorkshopMarkdownLink => _instance.GetText("CopyWorkshopMarkdownLink");

	/// <summary>
	/// <para>Corrupted Settings File Detected</para>
	/// <para>Plural: {0} Corrupted Settings Files Detected</para>
	/// </summary>
	public static Translation CorruptedSettingsFiles => _instance.GetText("CorruptedSettingsFiles");

	/// <summary>
	/// Skyve has found available backups to restore your settings to their previous state.  Click here to restore them now.
	/// </summary>
	public static Translation CorruptedSettingsFilesBackupAvailable => _instance.GetText("CorruptedSettingsFilesBackupAvailable");

	/// <summary>
	/// No backups are available to restore your settings. Set up your backup settings to safeguard your settings in the future.  Click here to delete the corrupted files.
	/// </summary>
	public static Translation CorruptedSettingsFilesNoBackup => _instance.GetText("CorruptedSettingsFilesNoBackup");

	/// <summary>
	/// Could not retrieve the mods' data
	/// </summary>
	public static Translation CouldNotRetrieveMods => _instance.GetText("CouldNotRetrieveMods");

	/// <summary>
	/// Current Status:
	/// </summary>
	public static Translation CurrentStatus => _instance.GetText("CurrentStatus");

	/// <summary>
	/// Default User Data Location
	/// </summary>
	public static Translation DefaultLocation => _instance.GetText("DefaultLocation");

	/// <summary>
	/// Ask every time
	/// </summary>
	public static Translation DependencyAsk => _instance.GetText("Dependency_Ask");

	/// <summary>
	/// Automatically add dependencies
	/// </summary>
	public static Translation DependencyAutomatic => _instance.GetText("Dependency_Automatic");

	/// <summary>
	/// Do nothing
	/// </summary>
	public static Translation DependencyNone => _instance.GetText("Dependency_None");

	/// <summary>
	/// Dependency Resolution
	/// </summary>
	public static Translation DependencyResolution => _instance.GetText("DependencyResolution");

	/// <summary>
	/// Choose what will happen when you add a mod with dependencies that you do not have.
	/// </summary>
	public static Translation DependencyResolutionTip => _instance.GetText("DependencyResolution_Tip");

	/// <summary>
	/// Enable Developer Mode
	/// </summary>
	public static Translation DeveloperMode => _instance.GetText("DeveloperMode");

	/// <summary>
	/// Disable Burst-Compilation
	/// </summary>
	public static Translation DisableBurstCompile => _instance.GetText("DisableBurstCompile");

	/// <summary>
	/// Disable logs cleanup when launching the game
	/// </summary>
	public static Translation DisableLogCleanup => _instance.GetText("DisableLogCleanup");

	/// <summary>
	/// Skips the deletion of the Logs folder when launching the game through Skyve.
	/// </summary>
	public static Translation DisableLogCleanupTip => _instance.GetText("DisableLogCleanup_Tip");

	/// <summary>
	/// Disk Status
	/// </summary>
	public static Translation DiskStatus => _instance.GetText("DiskStatus");

	/// <summary>
	/// Download cancelled
	/// </summary>
	public static Translation DownloadCancelled => _instance.GetText("DownloadCancelled");

	/// <summary>
	/// Download completed
	/// </summary>
	public static Translation DownloadComplete => _instance.GetText("DownloadComplete");

	/// <summary>
	/// Download failed
	/// </summary>
	public static Translation DownloadFailed => _instance.GetText("DownloadFailed");

	/// <summary>
	/// Downloading...
	/// </summary>
	public static Translation Downloading => _instance.GetText("Downloading");

	/// <summary>
	/// Download pending...
	/// </summary>
	public static Translation DownloadPending => _instance.GetText("DownloadPending");

	/// <summary>
	/// Download starting...
	/// </summary>
	public static Translation DownloadStarted => _instance.GetText("DownloadStarted");

	/// <summary>
	/// Drop or select a playset's file here to import it
	/// </summary>
	public static Translation DropNewPlayset => _instance.GetText("DropNewPlayset");

	/// <summary>
	/// Edit this mod's information
	/// </summary>
	public static Translation EditModInfo => _instance.GetText("EditModInfo");

	/// <summary>
	/// Remove all items from your active playset
	/// </summary>
	public static Translation ExcludeAll => _instance.GetText("ExcludeAll");

	/// <summary>
	/// Remove all disabled items from your active playset
	/// </summary>
	public static Translation ExcludeAllDisabled => _instance.GetText("ExcludeAllDisabled");

	/// <summary>
	/// Remove filtered &amp; disabled items from your active playset
	/// </summary>
	public static Translation ExcludeAllDisabledFiltered => _instance.GetText("ExcludeAllDisabledFiltered");

	/// <summary>
	/// Remove selected &amp; disabled items from your active playset
	/// </summary>
	public static Translation ExcludeAllDisabledSelected => _instance.GetText("ExcludeAllDisabledSelected");

	/// <summary>
	/// Remove filtered items from your active playset
	/// </summary>
	public static Translation ExcludeAllFiltered => _instance.GetText("ExcludeAllFiltered");

	/// <summary>
	/// Remove selected items from your active playset
	/// </summary>
	public static Translation ExcludeAllSelected => _instance.GetText("ExcludeAllSelected");

	/// <summary>
	/// Remove from your active playset
	/// </summary>
	public static Translation ExcludeItem => _instance.GetText("ExcludeItem");

	/// <summary>
	/// <para>Remove from all your playsets</para>
	/// <para>Plural: Remove the selected items from all your playsets</para>
	/// </summary>
	public static Translation ExcludeThisItemInAllPlaysets => _instance.GetText("ExcludeThisItemInAllPlaysets");

	/// <summary>
	/// Enable 'Included' filter for local content by default
	/// </summary>
	public static Translation FilterIncludedByDefault => _instance.GetText("FilterIncludedByDefault");

	/// <summary>
	/// Only shows local content that are included in your active playset by default.
	/// </summary>
	public static Translation FilterIncludedByDefaultTip => _instance.GetText("FilterIncludedByDefault_Tip");

	/// <summary>
	/// Follow latest playset version
	/// </summary>
	public static Translation FollowLatestVersion => _instance.GetText("FollowLatestVersion");

	/// <summary>
	/// When enabled, this playset moves to each new version as soon as it is published. When disabled, it stays on the current version.
	/// </summary>
	public static Translation FollowLatestVersionTip => _instance.GetText("FollowLatestVersion_Tip");

	/// <summary>
	/// Forum Page
	/// </summary>
	public static Translation ForumPage => _instance.GetText("ForumPage");

	/// <summary>
	/// {0} free
	/// </summary>
	public static Translation FreeSpace => _instance.GetText("FreeSpace");

	/// <summary>
	/// Hidden
	/// </summary>
	public static Translation Hidden => _instance.GetText("Hidden");

	/// <summary>
	/// Only you can view this mod. It won't appear in search or browsing. Make your mod public when you're ready for players to see it.
	/// </summary>
	public static Translation HiddenModInfo => _instance.GetText("HiddenModInfo");

	/// <summary>
	/// This mod is hidden
	/// </summary>
	public static Translation HiddenModTitle => _instance.GetText("HiddenModTitle");

	/// <summary>
	/// Hide your profile in the main menu
	/// </summary>
	public static Translation HideUserSection => _instance.GetText("HideUserSection");

	/// <summary>
	/// Add all items to your active playset
	/// </summary>
	public static Translation IncludeAll => _instance.GetText("IncludeAll");

	/// <summary>
	/// Add filtered items to your active playset
	/// </summary>
	public static Translation IncludeAllFiltered => _instance.GetText("IncludeAllFiltered");

	/// <summary>
	/// Add selected items to your active playset
	/// </summary>
	public static Translation IncludeAllSelected => _instance.GetText("IncludeAllSelected");

	/// <summary>
	/// Add to your active playset
	/// </summary>
	public static Translation IncludeItem => _instance.GetText("IncludeItem");

	/// <summary>
	/// <para>Add to all your playsets</para>
	/// <para>Plural: Add the selected items to all your playsets</para>
	/// </summary>
	public static Translation IncludeThisItemInAllPlaysets => _instance.GetText("IncludeThisItemInAllPlaysets");

	/// <summary>
	/// Initial Release
	/// </summary>
	public static Translation InitialRelease => _instance.GetText("InitialRelease");

	/// <summary>
	/// Invalid setup detected
	/// </summary>
	public static Translation InvalidFolderSettings => _instance.GetText("InvalidFolderSettings");

	/// <summary>
	/// The selected path is not correct. Please select the 'Cities Skylines II' folder in your app data.
	/// </summary>
	public static Translation InvalidFolderSettingsFail => _instance.GetText("InvalidFolderSettingsFail");

	/// <summary>
	/// Skyve was not able to properly detect Cities: Skylines II's data folder.  Click here to manually select the data folder.
	/// </summary>
	public static Translation InvalidFolderSettingsInfo => _instance.GetText("InvalidFolderSettingsInfo");

	/// <summary>
	/// Change the location where the game stores its content. This includes any mods, assets, and settings.  Skyve will create a link between your desired location and the default app data folder in this process.
	/// </summary>
	public static Translation JunctionDescription => _instance.GetText("JunctionDescription");

	/// <summary>
	/// The selected folder is not a valid destination. Please try another one.
	/// </summary>
	public static Translation JunctionInvalidFolder => _instance.GetText("JunctionInvalidFolder");

	/// <summary>
	/// Skyve and Cities: Skylines II will close during this process.  Skyve will restart automatically once finished.
	/// </summary>
	public static Translation JunctionRestart => _instance.GetText("JunctionRestart");

	/// <summary>
	/// Custom Content Location
	/// </summary>
	public static Translation JunctionTitle => _instance.GetText("JunctionTitle");

	/// <summary>
	/// Keep this playset's mods downloaded
	/// </summary>
	public static Translation KeepModsDownloaded => _instance.GetText("KeepModsDownloaded");

	/// <summary>
	/// Keeps this playset's mods downloaded on your disk even when the playset is not active. Disabling this frees up disk space by removing mods that are not needed, they will automatically be downloaded again when required.
	/// </summary>
	public static Translation KeepModsDownloadedTip => _instance.GetText("KeepModsDownloaded_Tip");

	/// <summary>
	/// Can not be disabled while this playset is active.
	/// </summary>
	public static Translation KeepModsDownloadedActiveTip => _instance.GetText("KeepModsDownloadedActive_Tip");

	/// <summary>
	/// This will delete the files of mods in this playset that aren't used by other playsets with 'keep mods downloaded' enabled. Any removed mods will later need to be downloaded again in order to play with this playset.
	/// </summary>
	public static Translation KeepModsDownloadedDisableText => _instance.GetText("KeepModsDownloadedDisableText");

	/// <summary>
	/// Turn off 'keep mods downloaded'?
	/// </summary>
	public static Translation KeepModsDownloadedDisableTitle => _instance.GetText("KeepModsDownloadedDisableTitle");

	/// <summary>
	/// <para>This will download {0} mod that is currently not on your device.</para>
	/// <para>Plural: This will download {0} mods that are currently not on your device.</para>
	/// </summary>
	public static Translation KeepModsDownloadedEnableText => _instance.GetText("KeepModsDownloadedEnableText");

	/// <summary>
	/// Turn on 'keep mods downloaded'?
	/// </summary>
	public static Translation KeepModsDownloadedEnableTitle => _instance.GetText("KeepModsDownloadedEnableTitle");

	/// <summary>
	/// Last settings backup was {0}
	/// </summary>
	public static Translation LastSettingsBackup => _instance.GetText("LastSettingsBackup");

	/// <summary>
	/// Launch in Safe Mode
	/// </summary>
	public static Translation LaunchInSafeMode => _instance.GetText("LaunchInSafeMode");

	/// <summary>
	/// Launch through Cities2.exe
	/// </summary>
	public static Translation LaunchThroughCities => _instance.GetText("LaunchThroughCities");

	/// <summary>
	/// Logging in...
	/// </summary>
	public static Translation LoggingIn => _instance.GetText("LoggingIn");

	/// <summary>
	/// The login process is securely handled through Paradox services and no data is shared with Skyve.
	/// </summary>
	public static Translation LoginDisclaimer => _instance.GetText("LoginDisclaimer");

	/// <summary>
	/// Login failed, make sure your e-mail and password are correct. Or try again later.
	/// </summary>
	public static Translation LoginFailed => _instance.GetText("LoginFailed");

	/// <summary>
	/// Log in to Paradox
	/// </summary>
	public static Translation LoginToParadox => _instance.GetText("LoginToParadox");

	/// <summary>
	/// Log Level
	/// </summary>
	public static Translation LogLevel => _instance.GetText("LogLevel");

	/// <summary>
	/// Log out
	/// </summary>
	public static Translation Logout => _instance.GetText("Logout");

	/// <summary>
	/// Copy logs to Player.log
	/// </summary>
	public static Translation LogsToPlayerLog => _instance.GetText("LogsToPlayerLog");

	/// <summary>
	/// <para>You're running out of disk space, go to the options to change the location where the game's content is saved.</para>
	/// <para>Zero: You're running out of disk space, you need to clear up some storage or get an additional hard disk.</para>
	/// </summary>
	public static Translation LowSpaceCreateJunction => _instance.GetText("LowSpaceCreateJunction");

	/// <summary>
	/// <para>A mod failed to download</para>
	/// <para>Plural: Some mods failed to download</para>
	/// </summary>
	public static Translation ModsDownloadFailed => _instance.GetText("ModsDownloadFailed");

	/// <summary>
	/// <para>'{1}' has dependencies</para>
	/// <para>Plural: The packages you're adding have dependencies</para>
	/// </summary>
	public static Translation ModsYouAreAddingRequireDependencies => _instance.GetText("ModsYouAreAddingRequireDependencies");

	/// <summary>
	/// Visibility
	/// </summary>
	public static Translation ModVisibility => _instance.GetText("ModVisibility");

	/// <summary>
	/// New Cities: Skylines II Update
	/// </summary>
	public static Translation NewGameUpdate => _instance.GetText("NewGameUpdate");

	/// <summary>
	/// Patch {0} is now available. Be sure to check your compatibility report before starting your game.
	/// </summary>
	public static Translation NewGameUpdateInfo => _instance.GetText("NewGameUpdateInfo");

	/// <summary>
	/// Next scheduled backup is {0}
	/// </summary>
	public static Translation NextScheduledBackup => _instance.GetText("NextScheduledBackup");

	/// <summary>
	/// No available settings backup available
	/// </summary>
	public static Translation NoSettingsBackup => _instance.GetText("NoSettingsBackup");

	/// <summary>
	/// Skip splash screens
	/// </summary>
	public static Translation NoSplash => _instance.GetText("NoSplash");

	/// <summary>
	/// Skips the splash screens shown when the game starts up.
	/// </summary>
	public static Translation NoSplashTip => _instance.GetText("NoSplash_Tip");

	/// <summary>
	/// You're not logged in to Paradox, check your notifications for more information.
	/// </summary>
	public static Translation NotLoggedInCheckNotification => _instance.GetText("NotLoggedInCheckNotification");

	/// <summary>
	/// Disable workshop packages
	/// </summary>
	public static Translation NoWorkshop => _instance.GetText("NoWorkshop");

	/// <summary>
	/// Open C:S II's AppData folder
	/// </summary>
	public static Translation OpenCitiesAppData => _instance.GetText("OpenCitiesAppData");

	/// <summary>
	/// The local size of '{0}' ({1}) is different than PDX Mods' {2}
	/// </summary>
	public static Translation PackageIsIncomplete => _instance.GetText("PackageIsIncomplete");

	/// <summary>
	/// '{0}' was removed from PDX Mods
	/// </summary>
	public static Translation PackageIsRemoved => _instance.GetText("PackageIsRemoved");

	/// <summary>
	/// The information from PDX Mods hasn't loaded for '{0}' yet
	/// </summary>
	public static Translation PackageIsUnknown => _instance.GetText("PackageIsUnknown");

	/// <summary>
	/// Paradox Account
	/// </summary>
	public static Translation ParadoxAccount => _instance.GetText("ParadoxAccount");

	/// <summary>
	/// Paradox backend failed to load
	/// </summary>
	public static Translation ParadoxContextFailed => _instance.GetText("ParadoxContextFailed");

	/// <summary>
	/// Something is causing the paradox backend to fail. Click this message to try and repair it.  If the repair is not successful, ask for help on tech support forums.
	/// </summary>
	public static Translation ParadoxContextFailedInfo => _instance.GetText("ParadoxContextFailedInfo");

	/// <summary>
	/// Your saved username/password failed to log in. Click here to update your information.
	/// </summary>
	public static Translation ParadoxLoginFailedBadCredentials => _instance.GetText("ParadoxLoginFailedBadCredentials");

	/// <summary>
	/// Your session has likely expired. Try launching the game to log in again, or click here to log in through Skyve.
	/// </summary>
	public static Translation ParadoxLoginFailedEmpty => _instance.GetText("ParadoxLoginFailedEmpty");

	/// <summary>
	/// You're not connected to the internet, please check your connection and click here to try again.
	/// </summary>
	public static Translation ParadoxLoginFailedNoConnection => _instance.GetText("ParadoxLoginFailedNoConnection");

	/// <summary>
	/// Could not log you in to PDX Mods
	/// </summary>
	public static Translation ParadoxLoginFailedTitle => _instance.GetText("ParadoxLoginFailedTitle");

	/// <summary>
	/// New on PDX Mods
	/// </summary>
	public static Translation PDXModsNew => _instance.GetText("PDXModsNew");

	/// <summary>
	/// Popular mods from last week
	/// </summary>
	public static Translation PDXModsPopularWeek => _instance.GetText("PDXModsPopularWeek");

	/// <summary>
	/// Recently updated on PDX Mods
	/// </summary>
	public static Translation PDXModsUpdated => _instance.GetText("PDXModsUpdated");

	/// <summary>
	/// PDX Mods Sync
	/// </summary>
	public static Translation PdxSync => _instance.GetText("PdxSync");

	/// <summary>
	/// The PDX Synchronization process handles downloading and updating your mods, as well as synchronizing the settings and playsets you have between your local computer and PDX Mods services.
	/// </summary>
	public static Translation PdxSyncInfo => _instance.GetText("PdxSyncInfo");

	/// <summary>
	/// This playset is already present in your list of playsets.
	/// </summary>
	public static Translation PlaysetAlreadyImported => _instance.GetText("PlaysetAlreadyImported");

	/// <summary>
	/// You have made changes to this playset since you last updated the public version.
	/// </summary>
	public static Translation PlaysetChangedSincePublish => _instance.GetText("PlaysetChangedSincePublish");

	/// <summary>
	/// Copy playset link
	/// </summary>
	public static Translation PlaysetCopyLink => _instance.GetText("PlaysetCopyLink");

	/// <summary>
	/// Delete version
	/// </summary>
	public static Translation PlaysetDeleteVersion => _instance.GetText("PlaysetDeleteVersion");

	/// <summary>
	/// Are you sure you want to delete version {1} of the playset "{0}"?
	/// </summary>
	public static Translation PlaysetDeleteVersionConfirm => _instance.GetText("PlaysetDeleteVersionConfirm");

	/// <summary>
	/// Duplicate playset
	/// </summary>
	public static Translation PlaysetDuplicate => _instance.GetText("PlaysetDuplicate");

	/// <summary>
	/// Create a copy of this playset with its mods, owned by you.
	/// </summary>
	public static Translation PlaysetDuplicateTip => _instance.GetText("PlaysetDuplicate_Tip");

	/// <summary>
	/// Duplicate
	/// </summary>
	public static Translation PlaysetDuplicateConfirm => _instance.GetText("PlaysetDuplicateConfirm");

	/// <summary>
	/// We couldn't duplicate this playset this time.
	/// </summary>
	public static Translation PlaysetDuplicateFailed => _instance.GetText("PlaysetDuplicateFailed");

	/// <summary>
	/// {0} - (Copy)
	/// </summary>
	public static Translation PlaysetDuplicateName => _instance.GetText("PlaysetDuplicateName");

	/// <summary>
	/// Latest
	/// </summary>
	public static Translation PlaysetFollowingLatest => _instance.GetText("PlaysetFollowingLatest");

	/// <summary>
	/// Created
	/// </summary>
	public static Translation PlaysetInfoCreated => _instance.GetText("PlaysetInfoCreated");

	/// <summary>
	/// ID
	/// </summary>
	public static Translation PlaysetInfoId => _instance.GetText("PlaysetInfoId");

	/// <summary>
	/// Latest version
	/// </summary>
	public static Translation PlaysetInfoLatestVersion => _instance.GetText("PlaysetInfoLatestVersion");

	/// <summary>
	/// Likes
	/// </summary>
	public static Translation PlaysetInfoLikes => _instance.GetText("PlaysetInfoLikes");

	/// <summary>
	/// No. of mods
	/// </summary>
	public static Translation PlaysetInfoModsCount => _instance.GetText("PlaysetInfoModsCount");

	/// <summary>
	/// Size of mods
	/// </summary>
	public static Translation PlaysetInfoModsSize => _instance.GetText("PlaysetInfoModsSize");

	/// <summary>
	/// Subscribed ver.
	/// </summary>
	public static Translation PlaysetInfoSubscribedVersion => _instance.GetText("PlaysetInfoSubscribedVersion");

	/// <summary>
	/// Subscribers
	/// </summary>
	public static Translation PlaysetInfoSubscribers => _instance.GetText("PlaysetInfoSubscribers");

	/// <summary>
	/// Last updated
	/// </summary>
	public static Translation PlaysetInfoUpdated => _instance.GetText("PlaysetInfoUpdated");

	/// <summary>
	/// latest
	/// </summary>
	public static Translation PlaysetLatestVersion => _instance.GetText("PlaysetLatestVersion");

	/// <summary>
	/// Like
	/// </summary>
	public static Translation PlaysetLike => _instance.GetText("PlaysetLike");

	/// <summary>
	/// Playset link copied
	/// </summary>
	public static Translation PlaysetLinkCopied => _instance.GetText("PlaysetLinkCopied");

	/// <summary>
	/// Not available while this playset is active.
	/// </summary>
	public static Translation PlaysetNotAvailableWhileActive => _instance.GetText("PlaysetNotAvailableWhileActive");

	/// <summary>
	/// Make public
	/// </summary>
	public static Translation PlaysetPublishConfirmNew => _instance.GetText("PlaysetPublishConfirmNew");

	/// <summary>
	/// Update version
	/// </summary>
	public static Translation PlaysetPublishConfirmNewVersion => _instance.GetText("PlaysetPublishConfirmNewVersion");

	/// <summary>
	/// Playset description
	/// </summary>
	public static Translation PlaysetPublishDescription => _instance.GetText("PlaysetPublishDescription");

	/// <summary>
	/// You are about to make this playset public. This will make it available for other players to view and subscribe to.
	/// </summary>
	public static Translation PlaysetPublishDisclaimer => _instance.GetText("PlaysetPublishDisclaimer");

	/// <summary>
	/// Your playset is now public and available for other players to subscribe to. Its link has been copied to your clipboard.
	/// </summary>
	public static Translation PlaysetPublishedText => _instance.GetText("PlaysetPublishedText");

	/// <summary>
	/// Playset shared
	/// </summary>
	public static Translation PlaysetPublishedTitle => _instance.GetText("PlaysetPublishedTitle");

	/// <summary>
	/// Add mods to this playset before making it public.
	/// </summary>
	public static Translation PlaysetPublishEmpty => _instance.GetText("PlaysetPublishEmpty");

	/// <summary>
	/// You need to be logged in to make this playset public.
	/// </summary>
	public static Translation PlaysetPublishLoggedOut => _instance.GetText("PlaysetPublishLoggedOut");

	/// <summary>
	/// Playset name
	/// </summary>
	public static Translation PlaysetPublishName => _instance.GetText("PlaysetPublishName");

	/// <summary>
	/// Make playset public
	/// </summary>
	public static Translation PlaysetPublishNew => _instance.GetText("PlaysetPublishNew");

	/// <summary>
	/// Update public version
	/// </summary>
	public static Translation PlaysetPublishNewVersion => _instance.GetText("PlaysetPublishNewVersion");

	/// <summary>
	/// There are no new changes to publish.
	/// </summary>
	public static Translation PlaysetPublishNoChanges => _instance.GetText("PlaysetPublishNoChanges");

	/// <summary>
	/// Successfully updated the public version of the playset.
	/// </summary>
	public static Translation PlaysetPublishUpdated => _instance.GetText("PlaysetPublishUpdated");

	/// <summary>
	/// Revert to this version
	/// </summary>
	public static Translation PlaysetRevertVersion => _instance.GetText("PlaysetRevertVersion");

	/// <summary>
	/// Are you sure you want to revert the playset "{0}"? This will replace the mods in your private playset with the mods in version {1}. This action cannot be undone.
	/// </summary>
	public static Translation PlaysetRevertVersionConfirm => _instance.GetText("PlaysetRevertVersionConfirm");

	/// <summary>
	/// Shared playset
	/// </summary>
	public static Translation PlaysetSharedTitle => _instance.GetText("PlaysetSharedTitle");

	/// <summary>
	/// Sharing
	/// </summary>
	public static Translation PlaysetSharingTitle => _instance.GetText("PlaysetSharingTitle");

	/// <summary>
	/// Subscribe
	/// </summary>
	public static Translation PlaysetSubscribe => _instance.GetText("PlaysetSubscribe");

	/// <summary>
	/// Subscribe to v{0}
	/// </summary>
	public static Translation PlaysetSubscribeToVersion => _instance.GetText("PlaysetSubscribeToVersion");

	/// <summary>
	/// Switch to this version
	/// </summary>
	public static Translation PlaysetSwitchVersion => _instance.GetText("PlaysetSwitchVersion");

	/// <summary>
	/// Are you sure you want to switch the playset "{0}" to version {1}? It will stay on that version until you turn on following the latest playset version.
	/// </summary>
	public static Translation PlaysetSwitchVersionConfirm => _instance.GetText("PlaysetSwitchVersionConfirm");

	/// <summary>
	/// Failed to update the playset's thumbnail. Make sure you are logged in and connected, then try again.
	/// </summary>
	public static Translation PlaysetThumbnailFailed => _instance.GetText("PlaysetThumbnailFailed");

	/// <summary>
	/// This playset has been banned and will no longer get updates. You can unsubscribe from it or duplicate it to make your own copy.
	/// </summary>
	public static Translation PlaysetUnavailableBanned => _instance.GetText("PlaysetUnavailableBanned");

	/// <summary>
	/// This playset was removed by its creator and will no longer get updates. You can unsubscribe from it or duplicate it to make your own copy.
	/// </summary>
	public static Translation PlaysetUnavailableRemoved => _instance.GetText("PlaysetUnavailableRemoved");

	/// <summary>
	/// Remove like
	/// </summary>
	public static Translation PlaysetUnlike => _instance.GetText("PlaysetUnlike");

	/// <summary>
	/// Unsubscribe
	/// </summary>
	public static Translation PlaysetUnsubscribe => _instance.GetText("PlaysetUnsubscribe");

	/// <summary>
	/// Are you sure you want to unsubscribe from the playset "{0}"?
	/// </summary>
	public static Translation PlaysetUnsubscribeConfirm => _instance.GetText("PlaysetUnsubscribeConfirm");

	/// <summary>
	/// Versions
	/// </summary>
	public static Translation PlaysetVersions => _instance.GetText("PlaysetVersions");

	/// <summary>
	/// <para>v{0} - {1} - {2} mod</para>
	/// <para>Plural: v{0} - {1} - {2} mods</para>
	/// </summary>
	public static Translation PlaysetVersionText => _instance.GetText("PlaysetVersionText");

	/// <summary>
	/// Processing files...
	/// </summary>
	public static Translation Processing => _instance.GetText("Processing");

	/// <summary>
	/// Public
	/// </summary>
	public static Translation Public => _instance.GetText("Public");

	/// <summary>
	/// Recent Backups
	/// </summary>
	public static Translation RecentBackups => _instance.GetText("RecentBackups");

	/// <summary>
	/// * Your credentials will be encrypted and saved to your computer.
	/// </summary>
	public static Translation RememberMeInfo => _instance.GetText("RememberMeInfo");

	/// <summary>
	/// Reset Location
	/// </summary>
	public static Translation ResetLocation => _instance.GetText("ResetLocation");

	/// <summary>
	/// Clear PDX Mods cache
	/// </summary>
	public static Translation ResetSteamCache => _instance.GetText("ResetSteamCache");

	/// <summary>
	/// Restore latest settings backup
	/// </summary>
	public static Translation RestoreLatestSettings => _instance.GetText("RestoreLatestSettings");

	/// <summary>
	/// You can't run Skyve from this folder. If you've installed it already, run it from your Programs list.  If not, click on 'Ok' to run the setup.
	/// </summary>
	public static Translation RunSetupOrRunApp => _instance.GetText("RunSetupOrRunApp");

	/// <summary>
	/// Start Synchronization
	/// </summary>
	public static Translation RunSync => _instance.GetText("RunSync");

	/// <summary>
	/// Safe Mode
	/// </summary>
	public static Translation SafeMode => _instance.GetText("SafeMode");

	/// <summary>
	/// Launch the game in 'Safe Mode' to help identify issues with crashes.  It is hard to identify the source of a crash, and makes recovering a save impossible sometimes. Safe mode allows the game to avoid crashes in most cases which lets you recover a save, and properly logs errors to be analysed by tech support.
	/// </summary>
	public static Translation SafeModeInfo => _instance.GetText("SafeModeInfo");

	/// <summary>
	/// Time Period
	/// </summary>
	public static Translation SearchTime => _instance.GetText("SearchTime");

	/// <summary>
	/// All Time
	/// </summary>
	public static Translation SearchTimeAllTime => _instance.GetText("SearchTime_AllTime");

	/// <summary>
	/// 24 hours
	/// </summary>
	public static Translation SearchTimeDay => _instance.GetText("SearchTime_Day");

	/// <summary>
	/// 1 Month
	/// </summary>
	public static Translation SearchTimeMonth => _instance.GetText("SearchTime_Month");

	/// <summary>
	/// 3 Months
	/// </summary>
	public static Translation SearchTimeQuarter => _instance.GetText("SearchTime_Quarter");

	/// <summary>
	/// 6 Months
	/// </summary>
	public static Translation SearchTimeSixMonths => _instance.GetText("SearchTime_SixMonths");

	/// <summary>
	/// 7 Days
	/// </summary>
	public static Translation SearchTimeWeek => _instance.GetText("SearchTime_Week");

	/// <summary>
	/// 1 Year
	/// </summary>
	public static Translation SearchTimeYear => _instance.GetText("SearchTime_Year");

	/// <summary>
	/// Skyve was not set up yet. Please launch Cities: Skylines II with Skyve enabled to complete the setup.  Make sure mods load successfully, and if not, try creating a new playset with only Skyve included in it.
	/// </summary>
	public static Translation SkyvenotSetUpInfo => _instance.GetText("SkyvenotSetUpInfo");

	/// <summary>
	/// Your current Skyve version has become outdated and may not work with the latest mods update.  Follow the update instructions to learn how to upgrade and get back to creating and playing without issues.
	/// </summary>
	public static Translation SkyveVersionBlockedDescription => _instance.GetText("SkyveVersionBlockedDescription");

	/// <summary>
	/// Update Required for Skyve
	/// </summary>
	public static Translation SkyveVersionBlockedTitle => _instance.GetText("SkyveVersionBlockedTitle");

	/// <summary>
	/// Most Popular
	/// </summary>
	public static Translation SortingBest => _instance.GetText("Sorting_Best");

	/// <summary>
	/// Most Recent
	/// </summary>
	public static Translation SortingDateCreated => _instance.GetText("Sorting_DateCreated");

	/// <summary>
	/// Last Updated
	/// </summary>
	public static Translation SortingDateUpdated => _instance.GetText("Sorting_DateUpdated");

	/// <summary>
	/// Most Subscribed
	/// </summary>
	public static Translation SortingPopularity => _instance.GetText("Sorting_Popularity");

	/// <summary>
	/// Alphabetical
	/// </summary>
	public static Translation SortingWorkshopName => _instance.GetText("Sorting_WorkshopName");

	/// <summary>
	/// Launch Cities: Skylines II
	/// </summary>
	public static Translation StartCities => _instance.GetText("StartCities");

	/// <summary>
	/// Start the editor
	/// </summary>
	public static Translation StartEditor => _instance.GetText("StartEditor");

	/// <summary>
	/// Opens the editor directly once the game has started up.
	/// </summary>
	public static Translation StartEditorTip => _instance.GetText("StartEditor_Tip");

	/// <summary>
	/// You're about to launch the game with no active playset. This means that no mods will be enabled in the game.
	/// </summary>
	public static Translation StartingWithNoPlayset => _instance.GetText("StartingWithNoPlayset");

	/// <summary>
	/// Stop Cities: Skylines II
	/// </summary>
	public static Translation StopCities => _instance.GetText("StopCities");

	/// <summary>
	/// <para>Add to your active playset</para>
	/// <para>Plural: Add these to your active playset</para>
	/// </summary>
	public static Translation SubscribeToItem => _instance.GetText("SubscribeToItem");

	/// <summary>
	/// <para>Affected playset: {1}</para>
	/// <para>Plural: Affected playsets: {1}</para>
	/// </summary>
	public static Translation SyncAffectedPlaysets => _instance.GetText("SyncAffectedPlaysets");

	/// <summary>
	/// Synchronize mods before launching the game
	/// </summary>
	public static Translation SyncBeforeLaunching => _instance.GetText("SyncBeforeLaunching");

	/// <summary>
	/// Runs a mod sync before launching to make sure all mods are up to date.
	/// </summary>
	public static Translation SyncBeforeLaunchingTip => _instance.GetText("SyncBeforeLaunching_Tip");

	/// <summary>
	/// Use cloud data
	/// </summary>
	public static Translation SyncCloud => _instance.GetText("SyncCloud");

	/// <summary>
	/// Downloads any missing information from Paradox Mods, and resolves conflicts by using the cloud data instead of the local one.
	/// </summary>
	public static Translation SyncCloudInfo => _instance.GetText("SyncCloudInfo");

	/// <summary>
	/// Some conflicts were detected between your local playsets and the cloud data on Paradox Mods. You need to select a resolution below before you can get updates to your mods.
	/// </summary>
	public static Translation SyncConflictInfo => _instance.GetText("SyncConflictInfo");

	/// <summary>
	/// Sync Conflicts Detected
	/// </summary>
	public static Translation SyncConflictTitle => _instance.GetText("SyncConflictTitle");

	/// <summary>
	/// Use local data
	/// </summary>
	public static Translation SyncLocal => _instance.GetText("SyncLocal");

	/// <summary>
	/// Uploads all local information to Paradox Mods, any playset that is in the cloud but not in your local data will be downloaded.
	/// </summary>
	public static Translation SyncLocalInfo => _instance.GetText("SyncLocalInfo");

	/// <summary>
	/// Sync is currently ongoing
	/// </summary>
	public static Translation SyncOngoing => _instance.GetText("SyncOngoing");

	/// <summary>
	/// Skyve is still synchronizing your mods, would you like to launch the game once your mods are ready? Select 'No' to start the game anyway.
	/// </summary>
	public static Translation SyncOngoingLaunchGame => _instance.GetText("SyncOngoingLaunchGame");

	/// <summary>
	/// AI disclosure
	/// </summary>
	public static Translation SystemTagTypeAiDisclosure => _instance.GetText("SystemTagType_AiDisclosure");

	/// <summary>
	/// Asset Pack
	/// </summary>
	public static Translation TagAssetPack => _instance.GetText("Tag_Asset Pack");

	/// <summary>
	/// Building
	/// </summary>
	public static Translation TagBuilding => _instance.GetText("Tag_Building");

	/// <summary>
	/// Building Extension
	/// </summary>
	public static Translation TagBuildingExtension => _instance.GetText("Tag_Building Extension");

	/// <summary>
	/// Prop
	/// </summary>
	public static Translation TagStaticObject => _instance.GetText("Tag_Static Object");

	/// <summary>
	/// Zone
	/// </summary>
	public static Translation TagZone => _instance.GetText("Tag_Zone");

	/// <summary>
	/// Title &amp; Descriptions
	/// </summary>
	public static Translation TitleDesc => _instance.GetText("TitleDesc");

	/// <summary>
	/// Total Backups Size
	/// </summary>
	public static Translation TotalBackupSize => _instance.GetText("TotalBackupSize");

	/// <summary>
	/// Total C:S II User Data Stored
	/// </summary>
	public static Translation TotalCitiesSize => _instance.GetText("TotalCitiesSize");

	/// <summary>
	/// Other Files' Size
	/// </summary>
	public static Translation TotalOtherSize => _instance.GetText("TotalOtherSize");

	/// <summary>
	/// Savegames' Size
	/// </summary>
	public static Translation TotalSavesSize => _instance.GetText("TotalSavesSize");

	/// <summary>
	/// Subscriptions' Size
	/// </summary>
	public static Translation TotalSubbedSize => _instance.GetText("TotalSubbedSize");

	/// <summary>
	/// Enable UI Developer Mode
	/// </summary>
	public static Translation UIDeveloperMode => _instance.GetText("UIDeveloperMode");

	/// <summary>
	/// New comments on '{0}'
	/// </summary>
	public static Translation UnreadComment => _instance.GetText("UnreadComment");

	/// <summary>
	/// <para>{0} mod version on your computer isn't used by any playset ({1}).</para>
	/// <para>Plural: {0} mod versions on your computer aren't used by any playset ({1}).</para>
	/// </summary>
	public static Translation UnusedModVersions => _instance.GetText("UnusedModVersions");

	/// <summary>
	/// Un-Like this mod
	/// </summary>
	public static Translation UnVoteMod => _instance.GetText("UnVoteMod");

	/// <summary>
	/// Update available
	/// </summary>
	public static Translation UpdateAvailable => _instance.GetText("UpdateAvailable");

	/// <summary>
	/// Click here to update Skyve
	/// </summary>
	public static Translation UpdateAvailableInfo => _instance.GetText("UpdateAvailableInfo");

	/// <summary>
	/// out of the {0} on drive {1}
	/// </summary>
	public static Translation UsedOutOfSpace => _instance.GetText("UsedOutOfSpace");

	/// <summary>
	/// Verify integrity of mod files
	/// </summary>
	public static Translation VerifyIntegrity => _instance.GetText("VerifyIntegrity");

	/// <summary>
	/// Missing some mods or having unexpected loading issues? You can verify your mods' integrity to make sure all their files are accounted for.
	/// </summary>
	public static Translation VerifyIntegrityInfo => _instance.GetText("VerifyIntegrityInfo");

	/// <summary>
	/// View on PDX Mods
	/// </summary>
	public static Translation ViewOnWorkshop => _instance.GetText("ViewOnWorkshop");

	/// <summary>
	/// View Update Instructions
	/// </summary>
	public static Translation ViewUpdateInstructions => _instance.GetText("ViewUpdateInstructions");

	/// <summary>
	/// Like this mod
	/// </summary>
	public static Translation VoteMod => _instance.GetText("VoteMod");
}
