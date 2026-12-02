using Skyve.App.CS2.UserInterface.Content;
using Skyve.App.CS2.UserInterface.Generic;
using Skyve.App.Interfaces;
using Skyve.App.UserInterface.Generic;
using Skyve.App.UserInterface.Panels;
using Skyve.App.Utilities;
using Skyve.Domain.CS2.Content;
using Skyve.Domain.CS2.Utilities;

using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Skyve.App.CS2.UserInterface.Panels;
public partial class PC_PlaysetPage : PlaysetSettingsPanel
{
	private readonly bool _editName;
	private bool _sharedControlLoaded;
	private readonly IOSelectionDialog imagePrompt;

	private readonly IPlaysetManager _playsetManager;
	private readonly ISettings _settings;
	private readonly IPackageUtil _packageUtil;
	private readonly SlickCheckbox CB_FollowLatestVersion;
	private readonly INotifier _notifier;

	public IPlayset Playset { get; set; }
	public ContentList LC_Items { get; }
	public PlaysetSideControl SideControl { get; }
	public SharedPlaysetControl SharedControl { get; }
	private readonly DBTableLayoutPanel TLP_SideContent;
	private readonly SlickScroll SS_Side;
	private readonly SlickButton B_Duplicate;

	public PC_PlaysetPage(IPlayset playset, bool settingsTab, bool editName) : base(true)
	{
		Playset = playset;

		ServiceCenter.Get(out _packageUtil, out _playsetManager, out _notifier, out _settings);

		InitializeComponent();

		_editName = editName;
		imagePrompt = new IOSelectionDialog
		{
			ValidExtensions = IO.ImageExtensions
		};

		T_Content.LinkedControl = LC_Items = new ContentList(SkyvePage.PlaysetPackages, false, GetContents, () => Locale.Package);

		LC_Items.SelectedPlayset = playset.Id;

		// The side panel's header, shared playset panel and actions are stacked in one scrollable content panel
		TLP_SideContent = new DBTableLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			ColumnCount = 1,
			Location = Point.Empty,
			Padding = UI.Scale(new Padding(15, 0, 15, 15)),
		};

		TLP_SideContent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

		SideControl = new PlaysetSideControl(playset) { Dock = DockStyle.Top, Margin = Padding.Empty };
		SharedControl = new SharedPlaysetControl { Margin = Padding.Empty };

		P_Side.Controls.Remove(tableLayoutPanel3);
		tableLayoutPanel3.AutoSize = true;
		tableLayoutPanel3.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		tableLayoutPanel3.Dock = DockStyle.Top;
		tableLayoutPanel3.Margin = Padding.Empty;

		// Sharing moved to the shared playset panel, its row now holds the duplicate button
		B_Duplicate = new SlickButton
		{
			AutoSize = true,
			ButtonType = ButtonType.Dimmed,
			Cursor = Cursors.Hand,
			Dock = DockStyle.Top,
			ImageName = "Copy",
			SpaceTriggersClick = true,
			TabIndex = B_Export.TabIndex,
			Text = "PlaysetDuplicate",
			Margin = B_Export.Margin,
			Padding = B_Export.Padding,
			Font = B_Export.Font,
		};

		B_Duplicate.Click += (_, _) => Services.RightClickService.DuplicatePlayset(Playset);

		tableLayoutPanel3.Controls.Remove(B_Share);
		tableLayoutPanel3.Controls.Add(B_Duplicate, 0, 0);

		foreach (var control in new Control[] { SideControl, SharedControl, tableLayoutPanel3 })
		{
			TLP_SideContent.RowStyles.Add(new RowStyle());
			TLP_SideContent.Controls.Add(control, 0, TLP_SideContent.RowStyles.Count - 1);
		}

		// The scroll bar overlays the side panel's right padding, so the content keeps its width
		SS_Side = new SlickScroll
		{
			Dock = DockStyle.Right,
			LinkedControl = TLP_SideContent,
			Style = StyleType.Vertical,
			TabStop = false,
			TakeUpSpaceFromPanel = false,
		};

		P_Side.Controls.Add(SS_Side);
		P_Side.Controls.Add(TLP_SideContent);

		SharedControl.PlaysetRemoved += () => this.TryInvoke(PushBack);
		SharedControl.PlaysetContentsChanged += async () => await LC_Items.RefreshItems();

		CB_FollowLatestVersion = new SlickCheckbox
		{
			AutoSize = true,
			Cursor = Cursors.Hand,
			Text = "FollowLatestVersion",
			TabIndex = CB_KeepModsDownloaded.TabIndex + 1,
			Margin = CB_KeepModsDownloaded.Margin,
		};

		CB_FollowLatestVersion.CheckChanged += CB_FollowLatestVersion_CheckChanged;
		TLP_Side.RowStyles.Add(new RowStyle());
		TLP_Side.RowCount++;
		TLP_Side.Controls.Add(CB_FollowLatestVersion, 0, TLP_Side.RowCount - 1);
		TLP_Side.SetColumnSpan(CB_FollowLatestVersion, 3);

		foreach (var item in this.GetControls<SlickCheckbox>())
		{
			if (item.Parent != TLP_AdvancedDev)
			{
				SlickTip.SetTo(item, item.Text + "_Tip");
			}
		}

		// Sharing is done from the shared playset panel
		B_Share.Visible = false;
		B_Deactivate.Visible = _playsetManager.CurrentPlayset == playset;

		var customPlayset = playset.GetCustomPlayset();

		FLP_Usage.Controls.Add(new PlaysetUsageSelection((PackageUsage)(-1)) { Selected = customPlayset.Usage <= 0 });
		foreach (PackageUsage item in Enum.GetValues(typeof(PackageUsage)))
		{
			FLP_Usage.Controls.Add(new PlaysetUsageSelection(item) { Selected = customPlayset.Usage == item });
		}

		foreach (PlaysetUsageSelection item in FLP_Usage.Controls)
		{
			item.SelectedChanged += PlaysetUsage_SelectedValueChanged;
		}

		T_LaunchSettings.PreSelected = settingsTab;

		TLP_AdvancedDev.Visible = _settings.UserSettings.AdvancedLaunchOptions;

		TLP_Options.Enabled = true;
		CB_NoBanner.Checked = customPlayset.NoBanner;
		RefreshPlaysetOptions();

		I_Color.Visible = B_ClearColor.Visible = customPlayset.Color.HasValue;
		L_ColorInfo.Text = customPlayset.Color.HasValue ? Locale.PlaysetColorSet : Locale.PlaysetColorNotSet;
		RefreshThumbnailInfo();

		if (customPlayset is ExtendedPlayset extendedPlayset)
		{
			CB_HideUserSection.Checked = extendedPlayset.LaunchSettings.HideUserSection;
			CB_NoAssets.Checked = extendedPlayset.LaunchSettings.NoAssets;
			CB_NoMods.Checked = extendedPlayset.LaunchSettings.NoMods;
			CB_NoSplash.Checked = extendedPlayset.LaunchSettings.NoSplash;
			CB_StartEditor.Checked = extendedPlayset.LaunchSettings.StartEditor;
			CB_Benchmark.Checked = extendedPlayset.LaunchSettings.Benchmark && !extendedPlayset.LaunchSettings.StartEditor;
			CB_LoadSave.Checked = extendedPlayset.LaunchSettings.LoadSaveGame;
			CB_StartNewGame.Checked = extendedPlayset.LaunchSettings.StartNewGame;
			DD_NewMap.SelectedFile = extendedPlayset.LaunchSettings.MapToLoad;
			DD_SaveFile.SelectedFile = extendedPlayset.LaunchSettings.SaveToLoad;

			CB_LogsToPlayerLog.Checked = extendedPlayset.LaunchSettings.LogsToPlayerLog;
			CB_DeveloperMode.Checked = extendedPlayset.LaunchSettings.DeveloperMode;
			CB_UIDeveloperMode.Checked = extendedPlayset.LaunchSettings.UIDeveloperMode;
			CB_UseCitiesExe.Checked = extendedPlayset.LaunchSettings.UseCitiesExe;
			CB_DisableBurstCompile.Checked = extendedPlayset.LaunchSettings.DisableBurstCompile;
			DD_LogLevel.SelectedItem = extendedPlayset.LaunchSettings.LogLevel.IfEmpty("DEFAULT");
			TB_CustomArgs.Text = extendedPlayset.LaunchSettings.CustomArgs;
		}

		_notifier.PlaysetChanged += Notifier_PlaysetChanged;
		_notifier.PlaysetUpdated += Notifier_PlaysetUpdated;
	}

	private void Notifier_PlaysetUpdated()
	{
		Playset = _playsetManager.GetPlayset(Playset.Id!) ?? Playset;

		SideControl.Playset = Playset;
		SideControl.Invalidate();

		this.TryInvoke(() =>
		{
			RefreshPlaysetOptions();
			RefreshThumbnailInfo();
			SharedControl.SetPlayset(Playset);
		});
	}

	private void Notifier_PlaysetChanged()
	{
		SideControl.Invalidate();
		B_Deactivate.Visible = _playsetManager.CurrentPlayset == Playset;

		this.TryInvoke(RefreshPlaysetOptions);
	}

	private void RefreshPlaysetOptions()
	{
		var isActive = _playsetManager.CurrentPlayset?.Id == Playset.Id;

		// Like the in-game mods UI, the active playset can not stop keeping its mods downloaded
		CB_KeepModsDownloaded.Checked = Playset.KeepModsDownloaded;
		CB_KeepModsDownloaded.Enabled = !(isActive && Playset.KeepModsDownloaded);
		SlickTip.SetTo(CB_KeepModsDownloaded, CB_KeepModsDownloaded.Enabled ? "KeepModsDownloaded_Tip" : "KeepModsDownloadedActive_Tip");

		// Only playsets subscribed to can follow the latest published version, a pinned version is the preferred version
		CB_FollowLatestVersion.Visible = Playset.Ownership is PlaysetOwnership.SubscribedByCurrentUser or PlaysetOwnership.SubscribedWhileLoggedOut;
		CB_FollowLatestVersion.Checked = Playset.PreferredVersion is null;
	}

	protected override void OnParentChanged(EventArgs e)
	{
		base.OnParentChanged(e);

		if (FindForm() is null)
		{
			return;
		}

		// The shared playset panel is only filled once the page is inside its form, changing its texts
		// any earlier makes WinForms create the page's handle outside of the form, which skips the data load
		if (!_sharedControlLoaded)
		{
			_sharedControlLoaded = true;

			SharedControl.SetPlayset(Playset);
		}

		// The data is loaded when the handle is created inside the form, if the handle was already
		// created before the page was added to the form, the load is started here instead
		if (IsHandleCreated && !DataLoaded && !DataLoading)
		{
			StartDataLoad();
		}
	}

	protected override void OnCreateControl()
	{
		base.OnCreateControl();

		if (_editName)
		{
			Form?.OnNextIdle(EditName);
		}
	}

	protected override async Task<bool> LoadDataAsync()
	{
		await LC_Items.RefreshItems();

		return true;
	}

	private async Task<IEnumerable<IPackageIdentity>> GetContents(CancellationToken cancellationToken)
	{
		var items = await _playsetManager.GetPlaysetContents(Playset);

		return items.Cast<IPackageIdentity>();
	}

	protected override void LocaleChanged()
	{
		L_Usage.Text = Locale.PlaysetUsage;
		L_UsageInfo.Text = Locale.PlaysetUsageInfo;
		L_Color.Text = Locale.CustomColor;
		L_Thumbnail.Text = Locale.CustomThumbnail;
	}

	protected override void UIChanged()
	{
		base.UIChanged();

		TLP_Options.Padding = TLP_Side.Padding = UI.Scale(new Padding(10, 0, 10, 10), UI.UIScale);
		TLP_AdvancedDev.Margin = UI.Scale(new Padding(0, 15, 0, 0), UI.UIScale);

		P_Side.Width = UI.Scale(250);
		if (TLP_SideContent is not null)
		{
			TLP_SideContent.Padding = UI.Scale(new Padding(15, 0, 15, 15));
		}
		slickSpacer1.Margin = B_EditThumbnail.Margin = B_EditColor.Margin = B_ClearThumbnail.Margin = B_ClearColor.Margin = UI.Scale(new Padding(5));
		B_Deactivate.Margin = B_Share.Margin = B_Export.Margin = B_Delete.Margin = UI.Scale(new Padding(17, 12, 17, 0));
		B_Deactivate.Padding = B_Share.Padding = B_Export.Padding = B_Delete.Padding = UI.Scale(new Padding(5));
		B_Deactivate.Font = B_Share.Font = B_Export.Font = B_Delete.Font = UI.Font(9F);

		if (B_Duplicate is not null)
		{
			B_Duplicate.Margin = B_Export.Margin;
			B_Duplicate.Padding = B_Export.Padding;
			B_Duplicate.Font = B_Export.Font;
		}

		slickSpacer1.Height = (int)UI.FontScale;

		I_Color.Size = I_Thumbnail.Size = UI.Scale(new Size(24, 24));
		I_Color.Padding = I_Thumbnail.Padding = UI.Scale(new Padding(4));
		I_Color.Margin = I_Thumbnail.Margin = UI.Scale(new Padding(3));

		L_Usage.Font = L_Thumbnail.Font = L_Color.Font = UI.Font(9F, FontStyle.Bold);
		L_Usage.Margin = L_Thumbnail.Margin = L_Color.Margin = UI.Scale(new Padding(3, 20, 3, 3));
		L_UsageInfo.Font = L_ThumbnailInfo.Font = L_ColorInfo.Font = UI.Font(8F);
		L_UsageInfo.Margin = L_ThumbnailInfo.Margin = L_ColorInfo.Margin = UI.Scale(new Padding(3, 3, 3, 3));
	}

	protected override void DesignChanged(FormDesign design)
	{
		base.DesignChanged(design);

		TLP_AdvancedDev.BackColor = design.BackColor.MergeColor(design.RedColor, 95);
		I_Thumbnail.ForeColor = I_Color.ForeColor = L_UsageInfo.ForeColor = L_ThumbnailInfo.ForeColor = L_ColorInfo.ForeColor = design.InfoColor;
	}

	internal void Ctrl_LoadPlayset(IPlayset obj)
	{
		TLP_Options.Enabled = false;
		_playsetManager.ActivatePlayset(obj);
	}

	private void ValueChanged(object sender, EventArgs e)
	{
		if (!Live)
		{
			return;
		}

		var customPlayset = Playset.GetCustomPlayset();

		customPlayset.Usage = FLP_Usage.Controls.OfType<PlaysetUsageSelection>().FirstOrAny(x => x.Selected).Usage;
		customPlayset.NoBanner = CB_NoBanner.Checked;

		if (customPlayset is ExtendedPlayset extendedPlayset)
		{
			extendedPlayset.LaunchSettings = new Domain.CS2.Game.GameLaunchOptions
			{
				HideUserSection = CB_HideUserSection.Checked,
				NoAssets = CB_NoAssets.Checked,
				NoMods = CB_NoMods.Checked,
				NoSplash = CB_NoSplash.Checked,
				StartEditor = CB_StartEditor.Checked,
				Benchmark = CB_Benchmark.Checked,
				LoadSaveGame = CB_LoadSave.Checked,
				StartNewGame = CB_StartNewGame.Checked,
				MapToLoad = DD_NewMap.SelectedFile,
				SaveToLoad = DD_SaveFile.SelectedFile,

				LogsToPlayerLog = CB_LogsToPlayerLog.Checked,
				DeveloperMode = CB_DeveloperMode.Checked,
				UIDeveloperMode = CB_UIDeveloperMode.Checked,
				UseCitiesExe = CB_UseCitiesExe.Checked,
				DisableBurstCompile = CB_DisableBurstCompile.Checked,
				LogLevel = DD_LogLevel.SelectedItem,
				CustomArgs = TB_CustomArgs.Text,
			};
		}

		_playsetManager.Save(customPlayset);

		SideControl.Invalidate();
	}

	private void CB_StartupMode_CheckChanged(object sender, EventArgs e)
	{
		// Starting the editor and running the benchmark are mutually exclusive
		if (sender == CB_StartEditor && CB_StartEditor.Checked)
		{
			CB_Benchmark.Checked = false;
		}
		else if (sender == CB_Benchmark && CB_Benchmark.Checked)
		{
			CB_StartEditor.Checked = false;
		}

		ValueChanged(sender, e);
	}

	public override void EditName()
	{
		SideControl.EditName();
	}

	private async void CB_KeepModsDownloaded_CheckChanged(object sender, EventArgs e)
	{
		if (!Live || CB_KeepModsDownloaded.Checked == Playset.KeepModsDownloaded)
		{
			return;
		}

		var keepModsDownloaded = CB_KeepModsDownloaded.Checked;

		CB_KeepModsDownloaded.Loading = true;

		// Confirm like the in-game mods UI: turning it off removes the mods' files,
		// and turning it on downloads the playset's mods that are not on this device
		bool confirmed;

		if (!keepModsDownloaded)
		{
			confirmed = ShowPrompt(LocaleCS2.KeepModsDownloadedDisableText, LocaleCS2.KeepModsDownloadedDisableTitle, PromptButtons.YesNo, PromptIcons.Question) == DialogResult.Yes;
		}
		else
		{
			var missingMods = (await _playsetManager.GetPlaysetContents(Playset, false)).Count(x => x.LocalData is null);

			confirmed = missingMods == 0 || ShowPrompt(LocaleCS2.KeepModsDownloadedEnableText.FormatPlural(missingMods, missingMods), LocaleCS2.KeepModsDownloadedEnableTitle, PromptButtons.YesNo, PromptIcons.Question) == DialogResult.Yes;
		}

		if (!confirmed)
		{
			CB_KeepModsDownloaded.Loading = false;
			CB_KeepModsDownloaded.Checked = !keepModsDownloaded;

			return;
		}

		if (!await _playsetManager.SetKeepModsDownloaded(Playset, keepModsDownloaded))
		{
			CB_KeepModsDownloaded.Checked = !keepModsDownloaded;

			ShowPrompt(Locale.FailedToUpdatePlayset, PromptButtons.OK, PromptIcons.Error);
		}

		CB_KeepModsDownloaded.Loading = false;
	}

	private async void CB_FollowLatestVersion_CheckChanged(object sender, EventArgs e)
	{
		var followLatestVersion = CB_FollowLatestVersion.Checked;

		if (!Live || followLatestVersion == (Playset.PreferredVersion is null))
		{
			return;
		}

		CB_FollowLatestVersion.Loading = true;

		if (!await _playsetManager.SetFollowLatestVersion(Playset, followLatestVersion))
		{
			CB_FollowLatestVersion.Checked = !followLatestVersion;

			ShowPrompt(Locale.FailedToUpdatePlayset, PromptButtons.OK, PromptIcons.Error);
		}

		CB_FollowLatestVersion.Loading = false;
	}

	private async void PlaysetUsage_SelectedValueChanged(object sender, EventArgs e)
	{
		var usage = FLP_Usage.Controls.OfType<PlaysetUsageSelection>().FirstOrAny(x => x.Selected).Usage;
		var invalidPackages = _playsetManager.GetInvalidPackages(Playset, usage);

		if (invalidPackages.Any())
		{
			if (ShowPrompt($"{Locale.SomePackagesWillBeDisabled}\r\n\r\n{Locale.AffectedPackagesAre}\r\n• {invalidPackages.Take(8).ListStrings("\r\n• ")}", PromptButtons.OKCancel, PromptIcons.Warning) == DialogResult.Cancel)
			{
				FLP_Usage.Controls.OfType<PlaysetUsageSelection>().Foreach(x =>
				{
					x.Selected = x.Usage == (PackageUsage)(-1);
					x.Invalidate();
				});
			}
			else
			{
				await _packageUtil.SetIncluded(invalidPackages, false);
			}
		}

		ValueChanged(sender, e);
	}

	public override void LoadPlayset(IPlayset customPlayset)
	{
		Ctrl_LoadPlayset(customPlayset);
	}

	private void DD_SaveFile_FileSelected(string obj)
	{

	}

	private void DD_NewMap_FileSelected(string obj)
	{

	}

	private void B_EditColor_Click(object sender, EventArgs e)
	{
		var customPlayset = Playset.GetCustomPlayset();
		var colorDialog = new SlickColorPicker(customPlayset.Color ?? FormDesign.Design.ActiveColor);

		if (colorDialog.ShowDialog(App.Program.MainForm) != DialogResult.OK)
		{
			return;
		}

		customPlayset.Color = colorDialog.Color;

		_playsetManager.Save(customPlayset);

		I_Color.Visible = B_ClearColor.Visible = customPlayset.Color.HasValue;
		L_ColorInfo.Text = customPlayset.Color.HasValue ? Locale.PlaysetColorSet : Locale.PlaysetColorNotSet;

		SideControl.Invalidate();
	}

	private void RefreshThumbnailInfo()
	{
		var isSet = Playset.GetCustomPlayset().IsCustomThumbnailSet;

		// The cover is set through the SDK, which can only replace it, not remove it,
		// and only the owner of the playset can change it
		I_Thumbnail.Visible = isSet;
		B_ClearThumbnail.Visible = false;
		B_EditThumbnail.Visible = Playset.Ownership is PlaysetOwnership.OwnedByCurrentUser or PlaysetOwnership.LocalOnly or PlaysetOwnership.OwnedWhileLoggedOut;
		L_ThumbnailInfo.Text = isSet ? Locale.PlaysetThumbnailSet : Locale.PlaysetThumbnailNotSet;
	}

	private async void B_EditThumbnail_Click(object sender, EventArgs e)
	{
		if (imagePrompt.PromptFile(Form) != DialogResult.OK)
		{
			return;
		}

		B_EditThumbnail.Loading = true;

		bool result;

		try
		{
			result = await _playsetManager.SetPlaysetThumbnail(Playset, imagePrompt.SelectedPath);
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, "Failed to set the playset thumbnail");
			result = false;
		}

		B_EditThumbnail.Loading = false;

		if (!result)
		{
			ShowPrompt(LocaleCS2.PlaysetThumbnailFailed, PromptButtons.OK, PromptIcons.Error);
		}

		RefreshThumbnailInfo();
		SideControl.Invalidate();
	}

	private void B_ClearThumbnail_Click(object sender, EventArgs e)
	{
	}

	private void B_ClearColor_Click(object sender, EventArgs e)
	{
		var customPlayset = Playset.GetCustomPlayset();
		customPlayset.Color = null;

		_playsetManager.Save(customPlayset);

		I_Color.Visible = B_ClearColor.Visible = customPlayset.Color.HasValue;
		L_ColorInfo.Text = customPlayset.Color.HasValue ? Locale.PlaysetColorSet : Locale.PlaysetColorNotSet;

		SideControl.Invalidate();
	}

	private async void B_Share_Click(object sender, EventArgs e)
	{
		var input = ShowInputPrompt(Locale.EditPlaysetName, Locale.SharePlayset, Playset.Name);

		if (input.DialogResult != DialogResult.OK || string.IsNullOrWhiteSpace(input.Input))
		{
			return;
		}

		B_Share.Loading = true;

		try
		{
			var result = await _playsetManager.SharePlayset(Playset, input.Input, string.Empty);

			if (result)
			{
				ShowPrompt(Locale.PlaysetSharedSuccessfully, PromptButtons.OK, PromptIcons.Info);
			}
			else
			{
				ShowPrompt(Locale.FailedToSharePlayset, PromptButtons.OK, PromptIcons.Error);
			}
		}
		catch (Exception ex)
		{
			MessagePrompt.Show(ex, form: Form);
		}

		B_Share.Loading = false;
	}

	private async void B_Deactivate_ClickAsync(object sender, EventArgs e)
	{
		B_Deactivate.Loading = true;
		await _playsetManager.DeactivateActivePlayset();
		B_Deactivate.Loading = false;
	}

	private async void B_Delete_Click(object sender, EventArgs e)
	{
		B_Delete.Loading = true;

		if (MessagePrompt.Show(Locale.AreYouSure + "\r\n\r\n" + Locale.ActionUnreversible, PromptButtons.YesNo, PromptIcons.Hand, form: App.Program.MainForm) == DialogResult.Yes)
		{
			if (await ServiceCenter.Get<IPlaysetManager>().DeletePlayset(Playset))
			{
				PushBack();
			}
			else
			{
				ShowPrompt(Locale.FailedToDeletePlayset, PromptButtons.OK, PromptIcons.Error);
			}
		}

		B_Delete.Loading = false;
	}

	private async void B_Export_Click(object sender, EventArgs e)
	{
		B_Export.Loading = true;

		try
		{
			var playset = await _playsetManager.GenerateImportPlayset(Playset, true);
			var path = CrossIO.Combine(ServiceCenter.Get<ILocationService>().SkyveDataPath, "Playsets", "Shared", $"{Playset.Name} {DateTime.Now:yy-MM-dd}.json".EscapeFileName());

			Directory.CreateDirectory(Path.GetDirectoryName(path));

			File.WriteAllText(path, Newtonsoft.Json.JsonConvert.SerializeObject(playset));

			PlatformUtil.OpenFolder(path);
		}
		catch (Exception ex)
		{
			MessagePrompt.Show(ex, form: Form);
		}

		B_Export.Loading = false;
	}
}
