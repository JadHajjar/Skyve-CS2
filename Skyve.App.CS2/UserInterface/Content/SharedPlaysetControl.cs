using Skyve.App.CS2.UserInterface.Forms;
using Skyve.App.UserInterface.Generic;
using Skyve.App.UserInterface.Panels;
using Skyve.Domain.CS2.Content;
using Skyve.Domain.CS2.Paradox;
using Skyve.Domain.CS2.Utilities;
using Skyve.Systems.CS2.Services;

using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Skyve.App.CS2.UserInterface.Content;

/// <summary>
/// The shared side of a playset, like the in-game mods UI: its public info, publishing it as its owner,
/// subscribing to it and switching between its published versions.
/// </summary>
public class SharedPlaysetControl : DBTableLayoutPanel
{
	private const string SHARE_LINK = "https://mods.paradoxplaza.com/playsets/cities_skylines_2/";

	private readonly IPlaysetManager _playsetManager;
	private readonly ISettings _settings;
	private readonly WorkshopService? _workshopService;

	private readonly Label L_Header, L_Notice, L_Changes, L_Versions;
	private readonly TableLayoutPanel TLP_Info;
	private readonly RoundedTableLayoutPanel TLP_InfoSection;
	private readonly AuthorControl L_Author;
	private readonly SlickButton[] _buttons;
	private readonly SlickButton B_Publish, B_CopyLink, B_Like, B_Subscribe, B_Unsubscribe, B_SwitchVersion, B_RevertVersion, B_DeleteVersion;
	private readonly PlaysetVersionDropDown DD_Version;
	private readonly Dictionary<string, Label> _infoValues = [];

	private Playset? _playset;
	private Playset? _onlinePlayset;
	private bool? _liked;
	private bool _hasChanges = true;
	private bool _pendingRefresh;
	private int _loadId;

	/// <summary>
	/// Raised when the user is no longer subscribed to the playset, so the page showing it can close.
	/// </summary>
	public event Action? PlaysetRemoved;

	/// <summary>
	/// Raised when the mods of the playset were changed, e.g. after reverting to a published version.
	/// </summary>
	public event Action? PlaysetContentsChanged;

	public SharedPlaysetControl()
	{
		ServiceCenter.Get(out _playsetManager, out _settings, out IWorkshopService workshopService);

		_workshopService = workshopService as WorkshopService;

		AutoSize = true;
		AutoSizeMode = AutoSizeMode.GrowAndShrink;
		ColumnCount = 1;
		Dock = DockStyle.Top;
		Visible = false;
		ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

		L_Header = new Label { AutoSize = true, Anchor = AnchorStyles.None };
		L_Notice = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Visible = false, UseMnemonic = false };
		L_Changes = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Visible = false, UseMnemonic = false };
		L_Versions = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Visible = false };
		L_Author = new AuthorControl { Visible = false };
		L_Author.Click += L_Author_Click;

		TLP_Info = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Dock = DockStyle.Top, Visible = false };
		TLP_Info.ColumnStyles.Add(new ColumnStyle());
		TLP_Info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

		foreach (var key in new[] { "PlaysetInfoId", "PlaysetInfoSubscribers", "PlaysetInfoLikes", "PlaysetInfoLatestVersion", "PlaysetInfoSubscribedVersion", "PlaysetInfoModsCount", "PlaysetInfoModsSize", "PlaysetInfoCreated", "PlaysetInfoUpdated" })
		{
			var label = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Text = LocaleHelper.GetGlobalText(key), Tag = key };
			var value = new Label { AutoSize = true, Anchor = AnchorStyles.Left, UseMnemonic = false };

			TLP_Info.RowStyles.Add(new RowStyle());
			TLP_Info.Controls.Add(label, 0, TLP_Info.RowStyles.Count - 1);
			TLP_Info.Controls.Add(value, 1, TLP_Info.RowStyles.Count - 1);

			_infoValues[key] = value;
		}

		// The playset's info is shown in a side section, like the mod page's info sections
		TLP_InfoSection = new RoundedTableLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			ColumnCount = 1,
			Dock = DockStyle.Top,
			Visible = false,
		};

		TLP_InfoSection.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

		foreach (var control in new Control[] { L_Header, TLP_Info, L_Author })
		{
			TLP_InfoSection.RowStyles.Add(new RowStyle());
			TLP_InfoSection.Controls.Add(control, 0, TLP_InfoSection.RowStyles.Count - 1);
		}

		B_Publish = CreateButton("Cloud", B_Publish_Click);
		B_CopyLink = CreateButton("LinkChain", B_CopyLink_Click, LocaleCS2.PlaysetCopyLink);
		B_Like = CreateButton("Vote", B_Like_Click);
		B_Subscribe = CreateButton("Add", B_Subscribe_Click, LocaleCS2.PlaysetSubscribe);
		B_Unsubscribe = CreateButton("X", B_Unsubscribe_Click, LocaleCS2.PlaysetUnsubscribe);
		B_SwitchVersion = CreateButton("Versions", B_SwitchVersion_Click, LocaleCS2.PlaysetSwitchVersion);
		B_RevertVersion = CreateButton("Undo", B_RevertVersion_Click, LocaleCS2.PlaysetRevertVersion);
		B_DeleteVersion = CreateButton("Trash", B_DeleteVersion_Click, LocaleCS2.PlaysetDeleteVersion);

		// Destructive actions match the page's delete button
		B_Unsubscribe.ColorStyle = B_DeleteVersion.ColorStyle = ColorStyle.Red;
		B_Unsubscribe.ButtonType = B_DeleteVersion.ButtonType = ButtonType.Hidden;

		_buttons = [B_Publish, B_Subscribe, B_Unsubscribe, B_Like, B_CopyLink, B_SwitchVersion, B_RevertVersion, B_DeleteVersion];

		DD_Version = new PlaysetVersionDropDown { Dock = DockStyle.Top, Visible = false, Text = "PlaysetVersions" };
		DD_Version.SelectedItemChanged += (_, _) => RefreshVersionActions();

		var row = 0;

		// Laid out like the page's other side buttons: each action is a full width button in its own row
		foreach (Control control in new Control[] { L_Notice, L_Changes, B_Publish, B_Subscribe, B_Unsubscribe, B_Like, B_CopyLink, L_Versions, DD_Version, B_SwitchVersion, B_RevertVersion, B_DeleteVersion, TLP_InfoSection })
		{
			RowStyles.Add(new RowStyle());
			Controls.Add(control, 0, row++);
		}

		UI.UIChanged += UIChanged;
		FormDesign.DesignChanged += DesignChanged;
	}

	private SlickButton CreateButton(string icon, EventHandler onClick, string? text = null)
	{
		var button = new SlickButton
		{
			AutoSize = true,
			Dock = DockStyle.Top,
			ImageName = icon,
			Text = text ?? string.Empty,
			Cursor = Cursors.Hand,
			SpaceTriggersClick = true,
			Visible = false,
		};

		button.Click += onClick;

		return button;
	}

	private bool IsOwned => _playset?.Ownership is PlaysetOwnership.OwnedByCurrentUser;
	private bool IsSubscribed => _playset?.Ownership is PlaysetOwnership.SubscribedByCurrentUser or PlaysetOwnership.SubscribedWhileLoggedOut;
	private bool IsViewed => _playset?.Ownership is PlaysetOwnership.Other;
	private bool IsShown => _playset is not null && (IsOwned || IsSubscribed || IsViewed);
	private bool IsActive => _playset is not null && _playsetManager.CurrentPlayset?.Id == _playset.Id;
	private SharedPlayset? OnlineInfo => (_onlinePlayset?.OnlineInfo ?? _playset?.OnlineInfo) as SharedPlayset;

	/// <summary>
	/// Shows the playset and loads its online details.
	/// </summary>
	public void SetPlayset(IPlayset playset)
	{
		_playset = playset as Playset;

		Visible = IsShown;

		// Nothing is refreshed or loaded before the control has a handle, the page hosting it
		// only passes the playset once it is inside its form
		if (!IsHandleCreated)
		{
			_pendingRefresh = true;
			return;
		}

		RefreshControls();

		_ = LoadOnlineDetails();
	}

	private async Task LoadOnlineDetails()
	{
		var loadId = ++_loadId;

		if (_playset?.Id is null || _workshopService is null || !IsShown)
		{
			return;
		}

		try
		{
			// Owners and subscribers see the online version of the playset (its published versions, subscribers...), the local one does not have it
			var online = await _workshopService.GetPlayset(_playset.Id, IsViewed ? _playset.Version : null) as Playset;
			var liked = await _workshopService.GetPlaysetLiked(_playset.Id);
			var hasChanges = IsOwned && await HasUnpublishedChanges(online);

			if (loadId != _loadId)
			{
				return;
			}

			_onlinePlayset = online;
			_liked = liked;
			_hasChanges = hasChanges;

			this.TryInvoke(RefreshControls);
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, "Failed to load the shared playset details");
		}
	}

	/// <summary>
	/// The mods of the private playset differ from the latest published version, like the in-game mods UI checks before allowing to publish.
	/// </summary>
	private async Task<bool> HasUnpublishedChanges(Playset? online)
	{
		var published = ((online?.OnlineInfo as SharedPlayset)?.LatestPublicVersionData as SharedPlaysetVersion)?.Mods;

		if (_playset is null || published is null || published.Length == 0)
		{
			return true;
		}

		var current = (await _playsetManager.GetPlaysetContents(_playset, false)).ToList();

		if (current.Count != published.Length)
		{
			return true;
		}

		var publishedById = published.GroupBy(x => x.Id).ToDictionary(x => x.Key, x => x.First());

		foreach (var mod in current)
		{
			if (!publishedById.TryGetValue(mod.Id, out var publishedMod))
			{
				return true;
			}

			if (mod.IsVersionLocked && !string.IsNullOrEmpty(publishedMod.Version) && mod.Version != publishedMod.Version)
			{
				return true;
			}
		}

		return false;
	}

	private void RefreshControls()
	{
		if (_playset is null)
		{
			return;
		}

		var info = OnlineInfo;
		var online = _onlinePlayset ?? _playset;
		var isPublic = info is not null && !string.IsNullOrEmpty(info.LatestPublicVersion);
		var loggedIn = _workshopService?.IsLoggedIn ?? false;

		L_Header.Text = LocaleCS2.PlaysetSharedTitle.One.ToUpper();

		// Banned or removed playsets no longer get updates
		L_Notice.Visible = online.IsUnavailable;
		L_Notice.Text = online.State is PDX.SDK.Contracts.Service.Mods.Enums.PlaysetState.DisabledByManager ? LocaleCS2.PlaysetUnavailableBanned : LocaleCS2.PlaysetUnavailableRemoved;

		// Info
		TLP_Info.Visible = isPublic;

		if (isPublic)
		{
			SetInfo("PlaysetInfoId", _playset.Id);
			SetInfo("PlaysetInfoSubscribers", info!.SubscriptionsTotal.ToString("N0"));
			SetInfo("PlaysetInfoLikes", info.RatingsTotal.ToString("N0"));
			SetInfo("PlaysetInfoLatestVersion", info.LatestPublicVersion);
			SetInfo("PlaysetInfoSubscribedVersion", IsSubscribed ? _playset.PreferredVersion ?? LocaleCS2.PlaysetFollowingLatest : null);
			SetInfo("PlaysetInfoModsCount", online.ModCount.ToString("N0"));
			SetInfo("PlaysetInfoModsSize", ((long)online.ModSize).SizeString(0));
			SetInfo("PlaysetInfoCreated", FormatDate(online.DateCreated));
			SetInfo("PlaysetInfoUpdated", FormatDate(online.DateUpdated));
		}

		var showAuthor = !IsOwned && !string.IsNullOrEmpty(info?.Author);

		L_Author.Visible = showAuthor;
		L_Author.Author = showAuthor ? new PdxUser(info!.Author) : null;

		// Visible reads false while a parent is hidden, so the section uses the values it was given
		TLP_InfoSection.Visible = isPublic || showAuthor;

		// Owner: make the playset public, or publish a new public version when its mods changed
		var isEmpty = _playset.ModCount == 0;

		B_Publish.Visible = IsOwned;
		B_Publish.Text = isPublic ? LocaleCS2.PlaysetPublishNewVersion : LocaleCS2.PlaysetPublishNew;
		B_Publish.Enabled = loggedIn && !isEmpty && (!isPublic || _hasChanges);
		SlickTip.SetTo(B_Publish, !loggedIn ? LocaleCS2.PlaysetPublishLoggedOut : isEmpty ? LocaleCS2.PlaysetPublishEmpty : isPublic && !_hasChanges ? LocaleCS2.PlaysetPublishNoChanges : null);
		L_Changes.Visible = IsOwned && isPublic && _hasChanges && !isEmpty;
		L_Changes.Text = LocaleCS2.PlaysetChangedSincePublish;

		// Subscriber and viewer actions
		B_Subscribe.Visible = IsViewed && loggedIn && !online.IsUnavailable;
		B_Unsubscribe.Visible = IsSubscribed;
		B_Like.Visible = isPublic && !IsOwned && loggedIn && _liked is not null;
		B_Like.Text = _liked == true ? LocaleCS2.PlaysetUnlike : LocaleCS2.PlaysetLike;
		B_Like.ImageName = _liked == true ? "VoteFilled" : "Vote";
		B_CopyLink.Visible = isPublic;

		// Published versions
		var versions = info?.PublicVersions?.OrderByDescending(x => x.Created ?? DateTime.MinValue).ToArray() ?? [];
		var selected = DD_Version.SelectedItem?.Version;

		L_Versions.Visible = DD_Version.Visible = versions.Length > 0 && (IsOwned || IsSubscribed || IsViewed);
		L_Versions.Text = LocaleCS2.PlaysetVersions;
		DD_Version.Items = versions;
		DD_Version.LatestVersion = info?.LatestPublicVersion;
		DD_Version.SelectedItem = versions.FirstOrDefault(x => x.Version == selected)
			?? versions.FirstOrDefault(x => x.Version == (IsSubscribed ? _playset.PreferredVersion ?? info?.LatestPublicVersion : info?.LatestPublicVersion))
			?? versions.FirstOrDefault();

		RefreshVersionActions();
	}

	private void RefreshVersionActions()
	{
		if (_playset is null)
		{
			return;
		}

		var version = DD_Version.SelectedItem?.Version;
		var currentVersion = IsSubscribed ? _playset.PreferredVersion ?? OnlineInfo?.LatestPublicVersion : null;

		// Subscribers switch to another published version, it is not possible while the playset is active
		B_SwitchVersion.Visible = IsSubscribed && version is not null && version != currentVersion;
		B_SwitchVersion.Enabled = !IsActive;
		SlickTip.SetTo(B_SwitchVersion, IsActive ? LocaleCS2.PlaysetNotAvailableWhileActive : null);

		// Viewers subscribe to the selected version
		B_Subscribe.Text = IsViewed && version is not null && version != OnlineInfo?.LatestPublicVersion ? LocaleCS2.PlaysetSubscribeToVersion.Format(version) : LocaleCS2.PlaysetSubscribe;

		// Owners revert their private playset to a published version, or delete a published version
		B_RevertVersion.Visible = B_DeleteVersion.Visible = IsOwned && version is not null;
	}

	private void SetInfo(string key, string? value)
	{
		var label = _infoValues[key];
		var title = TLP_Info.GetControlFromPosition(0, TLP_Info.GetRow(label));

		label.Text = value ?? string.Empty;
		label.Visible = title.Visible = !string.IsNullOrEmpty(value);
	}

	private string? FormatDate(DateTime date)
	{
		if (date == default || date == DateTime.MinValue)
		{
			return null;
		}

		return _settings.UserSettings.ShowDatesRelatively ? date.ToLocalTime().ToRelatedString(true, false) : date.ToLocalTime().ToString("g");
	}

	private DialogResult Prompt(string message, string title, PromptButtons buttons, PromptIcons icon)
	{
		return MessagePrompt.Show(message, title, buttons, icon, form: App.Program.MainForm);
	}

	private async Task Run(SlickButton button, Func<Task<bool>> action, bool reloadPlaysets = false)
	{
		button.Loading = true;

		bool success;

		try
		{
			success = await action();
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, "Shared playset action failed");
			success = false;
		}

		button.Loading = false;

		if (!success)
		{
			Prompt(Locale.FailedToUpdatePlayset, LocaleCS2.PlaysetSharedTitle.One, PromptButtons.OK, PromptIcons.Error);
		}

		if (success && reloadPlaysets)
		{
			// The playset's subscription or mods changed, reload the playsets so the page shows its new state
			await _playsetManager.Initialize();

			ServiceCenter.Get<INotifier>().OnPlaysetUpdated();
		}
		else
		{
			await LoadOnlineDetails();
		}
	}

	private async void B_Publish_Click(object sender, EventArgs e)
	{
		if (_playset is null || _workshopService is null)
		{
			return;
		}

		var isPublic = !string.IsNullOrEmpty(OnlineInfo?.LatestPublicVersion);

		using var form = new PublishPlaysetForm(
			isPublic ? LocaleCS2.PlaysetPublishNewVersion : LocaleCS2.PlaysetPublishNew,
			isPublic ? LocaleCS2.PlaysetPublishConfirmNewVersion : LocaleCS2.PlaysetPublishConfirmNew,
			(_onlinePlayset ?? _playset).Name,
			(_onlinePlayset ?? _playset).Description,
			isPublic ? null : LocaleCS2.PlaysetPublishDisclaimer);

		if (form.ShowDialog(App.Program.MainForm) != DialogResult.OK)
		{
			return;
		}

		B_Publish.Loading = true;

		var success = await _playsetManager.SharePlayset(_playset, form.PlaysetName, form.PlaysetDescription);

		B_Publish.Loading = false;

		if (!success)
		{
			Prompt(Locale.FailedToSharePlayset, LocaleCS2.PlaysetSharingTitle.One, PromptButtons.OK, PromptIcons.Error);
			return;
		}

		if (isPublic)
		{
			Prompt(LocaleCS2.PlaysetPublishUpdated, LocaleCS2.PlaysetSharingTitle.One, PromptButtons.OK, PromptIcons.Ok);
		}
		else
		{
			// The link is copied right away, so it can be shared straight after making the playset public
			CopyLink();
			Prompt(LocaleCS2.PlaysetPublishedText, LocaleCS2.PlaysetPublishedTitle, PromptButtons.OK, PromptIcons.Ok);
		}

		await LoadOnlineDetails();
	}

	private void B_CopyLink_Click(object sender, EventArgs e)
	{
		CopyLink();
		Notification.Create(LocaleCS2.PlaysetLinkCopied, SHARE_LINK + _playset?.Id, PromptIcons.Ok).Show(App.Program.MainForm, 5);
	}

	private void CopyLink()
	{
		if (_playset?.Id is not null)
		{
			Clipboard.SetText(SHARE_LINK + _playset.Id);
		}
	}

	private async void B_Like_Click(object sender, EventArgs e)
	{
		if (_playset?.Id is null || _workshopService is null || _liked is null)
		{
			return;
		}

		var liked = !_liked.Value;

		await Run(B_Like, () => _workshopService.SetPlaysetLiked(_playset.Id, liked));
	}

	private async void B_Subscribe_Click(object sender, EventArgs e)
	{
		if (_playset?.Id is null || _workshopService is null)
		{
			return;
		}

		// Subscribing to the latest version follows each new version, an older version is pinned
		var version = DD_Version.SelectedItem?.Version;
		var pinnedVersion = version is not null && version != OnlineInfo?.LatestPublicVersion ? version : null;

		await Run(B_Subscribe, () => _workshopService.SubscribeToPlayset(_playset.Id, pinnedVersion), reloadPlaysets: true);
	}

	private async void B_Unsubscribe_Click(object sender, EventArgs e)
	{
		if (_playset is null)
		{
			return;
		}

		if (Prompt(LocaleCS2.PlaysetUnsubscribeConfirm.Format(_playset.Name), LocaleCS2.PlaysetUnsubscribe, PromptButtons.YesNo, PromptIcons.Question) != DialogResult.Yes)
		{
			return;
		}

		B_Unsubscribe.Loading = true;

		var success = await _playsetManager.DeletePlayset(_playset);

		B_Unsubscribe.Loading = false;

		if (success)
		{
			PlaysetRemoved?.Invoke();
		}
		else
		{
			Prompt(Locale.FailedToUpdatePlayset, LocaleCS2.PlaysetSharedTitle.One, PromptButtons.OK, PromptIcons.Error);
		}
	}

	private async void B_SwitchVersion_Click(object sender, EventArgs e)
	{
		var version = DD_Version.SelectedItem?.Version;

		if (_playset?.Id is null || _workshopService is null || version is null)
		{
			return;
		}

		if (Prompt(LocaleCS2.PlaysetSwitchVersionConfirm.Format(_playset.Name, version), LocaleCS2.PlaysetSwitchVersion, PromptButtons.YesNo, PromptIcons.Question) != DialogResult.Yes)
		{
			return;
		}

		// Switching to a version pins the playset to it, the latest version is followed again from the playset's settings
		await Run(B_SwitchVersion, () => _workshopService.SubscribeToPlayset(_playset.Id, version), reloadPlaysets: true);

		PlaysetContentsChanged?.Invoke();
	}

	private async void B_RevertVersion_Click(object sender, EventArgs e)
	{
		var version = DD_Version.SelectedItem?.Version;

		if (_playset?.Id is null || _workshopService is null || version is null)
		{
			return;
		}

		if (Prompt(LocaleCS2.PlaysetRevertVersionConfirm.Format(_playset.Name, version), LocaleCS2.PlaysetRevertVersion, PromptButtons.YesNo, PromptIcons.Warning) != DialogResult.Yes)
		{
			return;
		}

		await Run(B_RevertVersion, () => _workshopService.RevertPlaysetToVersion(_playset.Id, version), reloadPlaysets: true);

		PlaysetContentsChanged?.Invoke();
	}

	private async void B_DeleteVersion_Click(object sender, EventArgs e)
	{
		var version = DD_Version.SelectedItem?.Version;

		if (_playset?.Id is null || _workshopService is null || version is null)
		{
			return;
		}

		if (Prompt(LocaleCS2.PlaysetDeleteVersionConfirm.Format(_playset.Name, version), LocaleCS2.PlaysetDeleteVersion, PromptButtons.YesNo, PromptIcons.Warning) != DialogResult.Yes)
		{
			return;
		}

		await Run(B_DeleteVersion, () => _workshopService.UnpublishPlaysetVersion(_playset.Id, version));
	}

	private void L_Author_Click(object sender, EventArgs e)
	{
		if (L_Author.Author is IUser author)
		{
			App.Program.MainForm.PushPanel(new PC_UserPage(author));
		}
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);

		UIChanged();
		DesignChanged(FormDesign.Design);

		if (_pendingRefresh)
		{
			_pendingRefresh = false;

			RefreshControls();

			_ = LoadOnlineDetails();
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			UI.UIChanged -= UIChanged;
			FormDesign.DesignChanged -= DesignChanged;
		}

		base.Dispose(disposing);
	}

	private void UIChanged()
	{
		// Same spacing as the page's side buttons (Export, Deactivate...) so the panel blends in with them
		Padding = Margin = default;
		L_Header.Font = L_Versions.Font = UI.Font(7F, FontStyle.Bold);
		L_Notice.Font = L_Changes.Font = UI.Font(8.25F, FontStyle.Italic);
		L_Versions.Margin = UI.Scale(new Padding(17, 14, 17, 2));
		L_Notice.Margin = L_Changes.Margin = UI.Scale(new Padding(17, 8, 17, 0));
		TLP_InfoSection.Margin = UI.Scale(new Padding(17, 12, 17, 0));
		TLP_InfoSection.Padding = UI.Scale(new Padding(5));
		L_Header.Margin = UI.Scale(new Padding(3));
		L_Author.Margin = UI.Scale(new Padding(3, 5, 3, 3));
		TLP_Info.Margin = Padding.Empty;
		DD_Version.Margin = UI.Scale(new Padding(17, 4, 17, 0));
		L_Author.Font = UI.Font(8.25F);
		L_Notice.MaximumSize = L_Changes.MaximumSize = new Size(UI.Scale(250), 0);

		foreach (Control control in TLP_Info.Controls)
		{
			control.Font = UI.Font(8.25F, TLP_Info.GetColumn(control) == 0 ? FontStyle.Bold : FontStyle.Regular);
			control.Margin = UI.Scale(new Padding(3, 2, 3, 2));
		}

		foreach (var button in _buttons)
		{
			button.Font = UI.Font(9F);
			button.Margin = UI.Scale(new Padding(17, 12, 17, 0));
			button.Padding = UI.Scale(new Padding(5));
		}
	}

	private void DesignChanged(FormDesign design)
	{
		L_Header.ForeColor = L_Versions.ForeColor = design.LabelColor;
		L_Notice.ForeColor = design.RedColor;
		L_Changes.ForeColor = design.InfoColor.MergeColor(design.ForeColor);
		TLP_InfoSection.BackColor = design.BackColor.Tint(Lum: design.IsDarkTheme ? 6 : -5);

		foreach (Control control in TLP_Info.Controls)
		{
			control.ForeColor = TLP_Info.GetColumn(control) == 0 ? design.LabelColor : design.ForeColor;
		}
	}

	private class PlaysetVersionDropDown : SlickSelectionDropDown<IPlaysetVersion>
	{
		public string? LatestVersion { get; set; }

		protected override bool SearchMatch(string searchText, IPlaysetVersion item)
		{
			return searchText.SearchCheck(item.Version);
		}

		protected override void PaintItem(PaintEventArgs e, Rectangle rectangle, Color foreColor, HoverState hoverState, IPlaysetVersion item)
		{
			var text = LocaleCS2.PlaysetVersionText.FormatPlural(item.ModsCount, item.Version, item.Created?.ToLocalTime().ToString("d") ?? "-", item.ModsCount);

			if (item.Version == LatestVersion)
			{
				text += $" ({LocaleCS2.PlaysetLatestVersion})";
			}

			using var brush = new SolidBrush(foreColor);
			using var font = UI.Font(8.25F).FitTo(text, rectangle, e.Graphics);
			using var format = new StringFormat { LineAlignment = StringAlignment.Center };

			e.Graphics.DrawString(text, font, brush, rectangle, format);
		}
	}
}
