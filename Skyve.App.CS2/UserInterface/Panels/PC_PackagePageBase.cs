using Skyve.App.CS2.UserInterface.Content;
using Skyve.App.CS2.UserInterface.Generic;
using Skyve.App.Interfaces;
using Skyve.App.UserInterface.Content;
using Skyve.App.UserInterface.Forms;
using Skyve.App.UserInterface.Generic;
using Skyve.App.UserInterface.Panels;
using Skyve.App.Utilities;
using Skyve.Domain.CS2.Content;
using Skyve.Domain.CS2.Paradox;
using Skyve.Domain.CS2.Utilities;
using Skyve.Systems.CS2.Services;

using System.Drawing;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Skyve.App.CS2.UserInterface.Panels;

public partial class PC_PackagePageBase : PanelContent
{
	protected readonly IncludedButton B_Incl;
	protected readonly ModVersionDropDown DD_Version;
	protected readonly PackageTitleControl L_Title;
	private readonly INotifier _notifier;
	private readonly IPackageUtil _packageUtil;
	private readonly ISettings _settings;
	private readonly IUserService _userService;
	private readonly IWorkshopService _workshopService;
	private readonly ISkyveDataManager _skyveDataManager;
	private TagControl? addTagControl;
	private readonly RoundedTableLayoutPanel TLP_Visibility, TLP_AiDisclosure, TLP_Collaborators;
	private readonly Label L_Visibility, L_HiddenTitle, L_HiddenInfo, L_AiDisclosure, L_DisclosureText, L_Collaborators;
	private readonly FlowLayoutPanel FLP_SystemTags, FLP_Collaborators;
	private readonly SlickButton B_AiPolicy;
	private PdxModDetails? _onlineDetails;
	private string? _onlineDetailsKey;
	private bool refreshPending;
	private bool isReadOnly;
	private DateTime? lastWorkshopTimestamp;

	public IPackageIdentity Package { get; private set; }

	protected bool IsReadOnly { get => isReadOnly; set => SetReadOnly(value); }

#nullable disable
	[Obsolete("DESIGNER ONLY", true)]
	public PC_PackagePageBase()
	{
		InitializeComponent();
	}
#nullable enable

	public PC_PackagePageBase(IPackageIdentity package, bool load = false, bool autoRefresh = true) : base(load)
	{
		ServiceCenter.Get(out _notifier, out _packageUtil, out _settings, out _workshopService, out _userService, out _skyveDataManager, out IImageService imageService);

		InitializeComponent();

		Package = package;

		TLP_Side.Controls.Add(B_Incl = new(package) { Dock = DockStyle.Top }, 0, 2);
		TLP_Side.Controls.Add(DD_Version = new(package) { Dock = DockStyle.Top, Visible = !package.IsLocal() }, 0, 3);
		TLP_TopInfo.Controls.Add(L_Title = new(package) { Dock = DockStyle.Fill });
		L_Title.MouseClick += I_More_MouseClick;
		DD_Version.SelectedItemChanged += DD_Version_SelectedItemChanged;

		// Sections matching the in-game mods UI: the hidden notice, AI disclosure and collaborators
		TLP_Visibility = CreateSection(out L_Visibility);
		TLP_Visibility.Controls.Add(L_HiddenTitle = new Label { AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
		TLP_Visibility.Controls.Add(L_HiddenInfo = new Label { AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);

		TLP_AiDisclosure = CreateSection(out L_AiDisclosure);
		TLP_AiDisclosure.Controls.Add(FLP_SystemTags = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = default }, 0, 1);
		TLP_AiDisclosure.Controls.Add(L_DisclosureText = new Label { AutoSize = true, Anchor = AnchorStyles.Left, UseMnemonic = false }, 0, 2);
		TLP_AiDisclosure.Controls.Add(B_AiPolicy = new SlickButton { Text = "AiDisclosurePolicy", ImageName = "Link", AutoSize = true, Anchor = AnchorStyles.Left, ButtonType = ButtonType.Hidden }, 0, 3);
		B_AiPolicy.Click += B_AiPolicy_Click;

		TLP_Collaborators = CreateSection(out L_Collaborators);
		TLP_Collaborators.Controls.Add(FLP_Collaborators = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = default, FlowDirection = FlowDirection.TopDown, WrapContents = false }, 0, 1);

		// Visibility goes in the free row above the mod info, the others between the tags and the links.
		// Two auto-sized rows are inserted before the fixed-height bottom spacer row so that it stays last.
		var spacerRow = TLP_Side.RowStyles.Count - 1;
		TLP_Side.RowStyles.Insert(spacerRow, new RowStyle());
		TLP_Side.RowStyles.Insert(spacerRow, new RowStyle());
		TLP_Side.RowCount = TLP_Side.RowStyles.Count;
		TLP_Side.SetRow(TLP_Links, 10);
		TLP_Side.Controls.Add(TLP_Visibility, 0, 4);
		TLP_Side.Controls.Add(TLP_AiDisclosure, 0, 8);
		TLP_Side.Controls.Add(TLP_Collaborators, 0, 9);

		if (autoRefresh)
		{
			_notifier.WorkshopInfoUpdated += Notifier_WorkshopInfoUpdated;
			_notifier.PackageInclusionUpdated += Notifier_PackageInclusionUpdated;
			_notifier.PackageInformationUpdated += Notifier_WorkshopInfoUpdated;
		}

		// PB_DataLoading.Visible = PB_DataLoading.Loading = _workshopService.IsInfoQueued(package);
	}

	private async void DD_Version_SelectedItemChanged(object sender, EventArgs e)
	{
		var currentVersion = _packageUtil.GetSelectedVersion(Package);

		if (DD_Version.Items.Length > 1 && currentVersion != DD_Version.SelectedItem?.VersionId)
		{
			DD_Version.Loading = true;
			Package.Version = DD_Version.SelectedItem?.VersionId;
			await _packageUtil.SetIncluded(Package, true);
			await Task.Delay(1000);
			DD_Version.Loading = false;
		}
	}

	private void SetReadOnly(bool value)
	{
		isReadOnly = value;

		B_Incl.Visible = !value;
		DD_Version.Visible = !value;
	}

	private void Notifier_PackageInclusionUpdated()
	{
		B_Incl.Invalidate();
	}

	private void Notifier_WorkshopInfoUpdated()
	{
		if (Form?.CurrentPanel == this)
		{
			if (lastWorkshopTimestamp != (Package.GetWorkshopInfo() as ITimestamped)?.Timestamp)
			{
				Form.OnNextIdle(() =>
				{
					SetPackage(Package);

					PB_DataLoading.Visible = PB_DataLoading.Loading = false;
				});
			}
		}
		else
		{
			refreshPending = true;
		}
	}

	protected override void OnShown()
	{
		base.OnShown();

		if (refreshPending)
		{
			refreshPending = false;

			this.TryInvoke(() => SetPackage(Package));
		}
	}

	protected virtual void SetPackage(IPackageIdentity package)
	{
		Package = package;

		PB_Icon.Package = Package;
		B_Incl.Package = Package;
		L_Title.Package = Package;

		PB_Icon.Invalidate();
		B_Incl.Invalidate();
		L_Title.Invalidate();

		var workshopInfo = Package.GetWorkshopInfo();
		var localData = Package.GetLocalPackage();

		lastWorkshopTimestamp = (workshopInfo as ITimestamped)?.Timestamp;

		var date = workshopInfo is null || workshopInfo.ServerTime == default ? (localData?.LocalTime ?? default) : workshopInfo.ServerTime;

		if (workshopInfo?.Author?.Equals(_userService.User) ?? false)
			B_EditModInfo.Visible = true;
		else if (_skyveDataManager.ReviewRequests?.Any(x => x.PackageId == Package.Id) ?? false)
		{
			B_EditModInfo.Visible = true;
			B_EditModInfo.Text = nameof(LocaleCR.ReviewRequests);
			B_EditModInfo.ImageName = "RequestReview";
		}

		LI_Version.LabelText = localData?.IsCodeMod ?? true ? "Version" : "Content";
		LI_Version.ValueText = localData?.IsCodeMod ?? true ? localData?.VersionName ?? workshopInfo?.VersionName : $"{localData.AssetCount} {Locale.Asset.FormatPlural(localData.Assets.Length).ToLower()}";
		SlickTip.SetTo(LI_Version, localData?.IsCodeMod ?? true ? localData?.Version ?? workshopInfo?.Version : null);
		LI_UpdateTime.ValueText = date == default ? null : _settings.UserSettings.ShowDatesRelatively ? date.ToLocalTime().ToRelatedString(true, false) : date.ToLocalTime().ToString("g");
		SlickTip.SetTo(LI_UpdateTime, date == default || !_settings.UserSettings.ShowDatesRelatively ? null : date.ToLocalTime().ToString("g"));
		LI_ModId.ValueText = Package.Source == Defaults.WORKSHOP_SOURCE ? Package.Id.ToString() : null;
		LI_Size.ValueText = localData?.FileSize.SizeString(0) ?? workshopInfo?.ServerSize.SizeString(0);
		LI_Votes.ValueText = workshopInfo?.VoteCount >= 0 ? Locale.VotesCount.FormatPlural(workshopInfo.VoteCount, workshopInfo.VoteCount.ToString("N0")) : null;
		LI_Subscribers.ValueText = workshopInfo?.Subscribers >= 0 ? Locale.SubscribersCount.FormatPlural(workshopInfo.Subscribers, workshopInfo.Subscribers.ToString("N0")) : null;

		L_Author.Visible = workshopInfo is not null;
		L_Author.Author = workshopInfo?.Author;

		SetModDetailSections(workshopInfo);
		LoadOnlineDetails();

		var currentVersion = _packageUtil.GetSelectedVersion(package);
		DD_Version.Items = workshopInfo?.Changelog.OrderByDescending(x => x.ReleasedDate).ToArray() ?? [];
		DD_Version.Visible = !isReadOnly && !string.IsNullOrEmpty(currentVersion) && DD_Version.Items.Length > 0;
		DD_Version.SelectedItem = DD_Version.Items.FirstOrDefault(x => x.VersionId == currentVersion);

		// Links
		{
			var links = new List<ILink>();

			if (workshopInfo?.HasComments() ?? false)
			{
				links.AddIfNotNull(ServiceCenter.Get<IWorkshopService>().GetCommentsPageUrl(workshopInfo ?? Package)!);
			}

			links.AddRange(workshopInfo?.Links ?? []);
			links.AddRange(Package.GetPackageInfo()?.Links ?? []);

			links = links.DistinctList(x => x.Url);

			if (!links.ToList(x => x.Url).SequenceEqual(FLP_Package_Links.Controls.OfType<LinkControl>().Select(x => x.Link.Url)))
			{
				FLP_Package_Links.SuspendDrawing();
				FLP_Package_Links.Controls.Clear(true);
				FLP_Package_Links.Controls.AddRange(links.ToArray(x => new LinkControl(x, true)));
				FLP_Package_Links.ResumeDrawing();
			}

			if (TLP_Links.Visible = links.Count > 0)
			{
				FLP_Package_Links_SizeChanged(this, EventArgs.Empty);
			}
		}

		// Requirements
		{
			var requirements = workshopInfo?.Requirements.ToList() ?? [];

			if (requirements.Count > 0)
			{
				if (!requirements.ToList(x => x.Id).SequenceEqual(P_Requirements.Controls.OfType<MiniPackageControl>().Select(x => x.Id)))
				{
					P_Requirements.SuspendDrawing();
					P_Requirements.Controls.Clear(true);
					P_Requirements.Controls.AddRange(requirements.ToArray(x => new MiniPackageControl(x)
					{
						ReadOnly = true,
						Large = requirements.Count < 6,
						ShowIncluded = true,
						IsDlc = x.IsDlc,
						Dock = DockStyle.Top
					}));
					P_Requirements.ResumeDrawing();
				}
				else
				{
					TLP_ModRequirements.Invalidate(true);
				}

				TLP_ModRequirements.Visible = true;
			}
			else
			{
				TLP_ModRequirements.Visible = false;
			}
		}

		// Tags
		if (!Package.GetTags().SequenceEqual(FLP_Package_Tags.Controls.OfType<TagControl>().SelectWhereNotNull(x => x.TagInfo)))
		{
			AddTags();
		}
	}

	private void AddTagControl_MouseClick(object sender, MouseEventArgs e)
	{
		var frm = new EditTagsForm([Package]);

		App.Program.MainForm.OnNextIdle(() =>
		{
			frm.Show(App.Program.MainForm);

			frm.ShowUp();
		});

		frm.FormClosed += (_, _) =>
		{
			if (frm.DialogResult == DialogResult.OK)
			{
				AddTags();
			}
		};
	}

	private void AddTags()
	{
		FLP_Package_Tags.SuspendDrawing();
		FLP_Package_Tags.Controls.Clear(true);

		foreach (var item in Package.GetTags())
		{
			var control = new TagControl { TagInfo = item, Display = true };
			control.MouseClick += TagControl_Click;
			FLP_Package_Tags.Controls.Add(control);
		}

		if (!isReadOnly)
		{
			addTagControl = new TagControl { ImageName = "Add", ColorStyle = ColorStyle.Green };
			addTagControl.MouseClick += AddTagControl_MouseClick;
			FLP_Package_Tags.Controls.Add(addTagControl);
		}

		FLP_Package_Tags.ResumeDrawing();
	}

	private void TagControl_Click(object sender, EventArgs e)
	{
		if (!(sender as TagControl)!.TagInfo!.IsCustom)
		{
			return;
		}

		(sender as TagControl)!.Dispose();

		ServiceCenter.Get<ITagsService>().SetTags(Package, FLP_Package_Tags.Controls.OfType<TagControl>().Select(x => x.TagInfo?.IsCustom == true ? x.TagInfo.Value?.Replace(' ', '-') : null)!);

		_notifier.OnRefreshUI(true);
	}

	private static RoundedTableLayoutPanel CreateSection(out Label header)
	{
		var panel = new RoundedTableLayoutPanel
		{
			AutoSize = true,
			AutoSizeMode = AutoSizeMode.GrowAndShrink,
			ColumnCount = 1,
			Dock = DockStyle.Top,
			Visible = false,
		};

		panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		panel.Controls.Add(header = new Label { AutoSize = true, Anchor = AnchorStyles.None }, 0, 0);

		return panel;
	}

	/// <summary>
	/// The details Skyve keeps for downloaded mods come from the SDK's local cache, which lacks the collaborators
	/// and AI disclosure. Like the in-game mods UI, the mod page gets the full details online once when it opens.
	/// </summary>
	private async void LoadOnlineDetails()
	{
		var key = $"{Package.Id}_{Package.Version}";

		if (_onlineDetailsKey == key || Package.IsLocal() || Package.Source != Defaults.WORKSHOP_SOURCE || _workshopService is not WorkshopService workshopService)
		{
			return;
		}

		_onlineDetailsKey = key;

		try
		{
			var details = await workshopService.GetOnlineInfoAsync(Package.Id, Package.Version);

			if (details is null || _onlineDetailsKey != key)
			{
				return;
			}

			_onlineDetails = details;

			this.TryInvoke(() => SetModDetailSections(Package.GetWorkshopInfo()));
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, $"Failed to get the online details of {Package.Id}");
		}
	}

	private void SetModDetailSections(IWorkshopInfo? workshopInfo)
	{
		var details = _onlineDetails ?? workshopInfo as PdxModDetails;

		// Hidden notice
		TLP_Visibility.Visible = workshopInfo?.AccessLevel is AccessLevel.Hidden;

		// AI disclosure: the mod's system tags, the creator's disclosure text and the game's policy
		{
			var systemTags = details?.SystemTags ?? [];
			var disclosure = details?.Disclosure;
			var policyUrl = (_workshopService as WorkshopService)?.GameData?.AiPolicyUrl;

			FLP_SystemTags.SuspendDrawing();
			FLP_SystemTags.Controls.Clear(true);

			foreach (var tag in systemTags)
			{
				FLP_SystemTags.Controls.Add(new TagControl { TagInfo = new TagItem(Domain.CS2.Enums.TagSource.Workshop, tag.Id, tag.DisplayName ?? tag.Id), Display = true });
			}

			FLP_SystemTags.ResumeDrawing();
			FLP_SystemTags.Visible = systemTags.Length > 0;

			// The disclosure is plain text written by the creator, it is never rendered as markdown or html
			L_DisclosureText.Text = disclosure ?? string.Empty;
			L_DisclosureText.Visible = !string.IsNullOrWhiteSpace(disclosure);

			B_AiPolicy.Visible = !string.IsNullOrWhiteSpace(policyUrl);
			TLP_AiDisclosure.Visible = systemTags.Length > 0 || L_DisclosureText.Visible;
		}

		// Collaborators
		{
			var collaborators = details?.Collaborators ?? [];
			var current = FLP_Collaborators.Controls.OfType<AuthorControl>().Select(x => (x.Author?.Name, x.Tag as string));

			if (!collaborators.Select(x => ((string?)x.Username, x.Title)).SequenceEqual(current))
			{
				FLP_Collaborators.SuspendDrawing();
				FLP_Collaborators.Controls.Clear(true);

				foreach (var collaborator in collaborators)
				{
					var control = new AuthorControl
					{
						Author = collaborator.ToUser(),
						Role = GetCollaboratorTitle(collaborator.Title),
						Tag = collaborator.Title,
						Font = UI.Font(8.25F),
						Margin = UI.Scale(new Padding(3)),
					};

					control.Click += Collaborator_Click;
					FLP_Collaborators.Controls.Add(control);
				}

				FLP_Collaborators.ResumeDrawing();
			}

			TLP_Collaborators.Visible = collaborators.Length > 0;
		}
	}

	private static string? GetCollaboratorTitle(string? title)
	{
		if (string.IsNullOrWhiteSpace(title))
		{
			return null;
		}

		// Known titles are translated (e.g. "co-owner" => CollaboratorTitle_CO_OWNER), anything else is shown as given
		return LocaleHelper.GetGlobalText($"CollaboratorTitle_{title!.Replace('-', '_').Replace(' ', '_').ToUpperInvariant()}", out var translation) ? translation : title;
	}

	private void Collaborator_Click(object sender, EventArgs e)
	{
		if ((sender as AuthorControl)?.Author is IUser user)
		{
			App.Program.MainForm.PushPanel(new PC_UserPage(user));
		}
	}

	private void B_AiPolicy_Click(object sender, EventArgs e)
	{
		PlatformUtil.OpenUrl((_workshopService as WorkshopService)?.GameData?.AiPolicyUrl);
	}

	protected override void LocaleChanged()
	{
		L_Info.Text = Locale.Info.One.ToUpper();
		L_Requirements.Text = Locale.Dependency.Plural.ToUpper();
		L_Tags.Text = LocaleSlickUI.Tags.One.ToUpper();
		L_Links.Text = Locale.Links.One.ToUpper();
		L_Visibility.Text = LocaleCS2.ModVisibility.One.ToUpper();
		L_HiddenTitle.Text = LocaleCS2.HiddenModTitle;
		L_HiddenInfo.Text = LocaleCS2.HiddenModInfo;
		L_AiDisclosure.Text = LocaleCS2.SystemTagTypeAiDisclosure.One.ToUpper();
		L_Collaborators.Text = LocaleCS2.Collaborators.Plural.ToUpper();
		PB_DataLoading.Text = Locale.LoadingModData;
	}

	protected override void UIChanged()
	{
		base.UIChanged();

		P_SideContainer.Width = UI.Scale(260);
		PB_Icon.Size = UI.Scale(new Size(72, 72));
		I_More.Size = UI.Scale(new Size(20, 28));
		TLP_Side.Padding = UI.Scale(new Padding(8, 0, 0, 0));
		TLP_TopInfo.Margin = B_Incl.Margin = base_slickSpacer.Margin = UI.Scale(new Padding(5));
		base_slickSpacer.Height = (int)UI.FontScale;
		TLP_ModInfo.Padding = TLP_ModRequirements.Padding = TLP_Tags.Padding = TLP_Links.Padding = DD_Version.Margin =
		TLP_ModInfo.Margin = TLP_ModRequirements.Margin = TLP_Tags.Margin = TLP_Links.Margin = B_EditModInfo.Margin = UI.Scale(new Padding(5));
		L_Info.Font = L_Requirements.Font = L_Tags.Font = L_Links.Font = UI.Font(7F, FontStyle.Bold);
		L_Info.Margin = L_Requirements.Margin = L_Tags.Margin = L_Links.Margin = UI.Scale(new Padding(3));
		L_Author.Margin = L_Title.Margin = UI.Scale(new Padding(5, 0, 0, 0));
		L_Author.Font = UI.Font(9.5F);
		PB_DataLoading.Padding = UI.Scale(new Padding(10));

		TLP_Visibility.Padding = TLP_AiDisclosure.Padding = TLP_Collaborators.Padding =
		TLP_Visibility.Margin = TLP_AiDisclosure.Margin = TLP_Collaborators.Margin = UI.Scale(new Padding(5));
		L_Visibility.Font = L_AiDisclosure.Font = L_Collaborators.Font = UI.Font(7F, FontStyle.Bold);
		L_Visibility.Margin = L_AiDisclosure.Margin = L_Collaborators.Margin = UI.Scale(new Padding(3));
		L_HiddenTitle.Font = UI.Font(8.25F, FontStyle.Bold);
		L_HiddenInfo.Font = L_DisclosureText.Font = UI.Font(8.25F);
		B_AiPolicy.Font = UI.Font(7.5F);
		L_HiddenTitle.Margin = L_HiddenInfo.Margin = L_DisclosureText.Margin = B_AiPolicy.Margin = UI.Scale(new Padding(3));

		// Long text wraps within the side column
		var textWidth = P_SideContainer.Width - UI.Scale(40);
		L_HiddenTitle.MaximumSize = L_HiddenInfo.MaximumSize = L_DisclosureText.MaximumSize = new Size(textWidth, 0);

		TLP_TopInfo.Height = UI.Scale(72);
	}

	protected override void DesignChanged(FormDesign design)
	{
		base.DesignChanged(design);

		L_Info.ForeColor = L_Requirements.ForeColor = L_Tags.ForeColor = L_Links.ForeColor = design.LabelColor;
		TLP_ModInfo.BackColor = TLP_ModRequirements.BackColor = TLP_Tags.BackColor = TLP_Links.BackColor = design.BackColor.Tint(Lum: design.IsDarkTheme ? 6 : -5);
		L_Visibility.ForeColor = L_AiDisclosure.ForeColor = L_Collaborators.ForeColor = design.LabelColor;
		L_HiddenTitle.ForeColor = L_HiddenInfo.ForeColor = L_DisclosureText.ForeColor = design.ForeColor;
		TLP_Visibility.BackColor = TLP_AiDisclosure.BackColor = TLP_Collaborators.BackColor = design.BackColor.Tint(Lum: design.IsDarkTheme ? 6 : -5);
	}

	private void I_More_MouseClick(object sender, MouseEventArgs e)
	{
		if (sender == I_More || e.Button == MouseButtons.Right)
		{
			this.TryBeginInvoke(() =>
				SlickToolStrip.Show(
					App.Program.MainForm,
					ServiceCenter.Get<IRightClickService>().GetRightClickMenuItems([Package]))
			);
		}
	}

	private void B_BulkRequirements_Click(object sender, EventArgs e)
	{
		var items = Package.GetWorkshopInfo()?.Requirements ?? [];
		var isFiltered = false;
		var isSelected = false;
		var anyIncluded = items.Any(x => _packageUtil.IsIncluded(x));
		var anyExcluded = items.Any(x => !_packageUtil.IsIncluded(x));
		var anyEnabled = items.Any(x => _packageUtil.IsIncluded(x) && _packageUtil.IsEnabled(x));
		var anyDisabled = items.Any(x => _packageUtil.IsIncluded(x) && !_packageUtil.IsEnabled(x));
		var allLocal = items.Any(x => !x.IsLocal());
		var allWorkshop = items.Any(x => x.IsLocal());

		var stripItems = new SlickStripItem?[]
		{
			  anyDisabled ? new (isSelected ? Locale.EnableAllSelected : isFiltered ? Locale.EnableAllFiltered : Locale.EnableAll, "Ok", async () => await EnableAll(items)) : null
			, anyEnabled ? new (isSelected ? Locale.DisableAllSelected : isFiltered ? Locale.DisableAllFiltered : Locale.DisableAll, "Enabled",  async () => await DisableAll(items)) : null
			, new ()
			, anyExcluded ? new (isSelected ? Locale.IncludeAllSelected : isFiltered ? Locale.IncludeAllFiltered : Locale.IncludeAll, "Add",  async() => await IncludeAll(items)) : null
			, anyIncluded ? new (isSelected ? Locale.ExcludeAllSelected : isFiltered ? Locale.ExcludeAllFiltered : Locale.ExcludeAll, "X",  async() => await ExcludeAll(items)) : null
			, anyDisabled ? new (isSelected ? Locale.ExcludeAllDisabledSelected : isFiltered ? Locale.ExcludeAllDisabledFiltered : Locale.ExcludeAllDisabled, "Cancel",  async() => await ExcludeAllDisabled(items)) : null
			, new (isSelected ? Locale.CopyAllIdsSelected : isFiltered ? Locale.CopyAllIdsFiltered : Locale.CopyAllIds, "Copy", () => Clipboard.SetText(items.ListStrings(x => x.IsLocal() ? $"Local: {x.Name}" : $"{x.Id}: {x.Name}", CrossIO.NewLine)))
		};

		this.TryBeginInvoke(() => SlickToolStrip.Show(App.Program.MainForm, B_BulkRequirements.PointToScreen(new Point(0, B_BulkRequirements.Height + 5)), stripItems));
	}

	protected async Task SetIncluded(IEnumerable<IPackageIdentity> filteredItems, bool included)
	{
		await ServiceCenter.Get<IPackageUtil>().SetIncluded(filteredItems, included);
	}

	protected async Task SetEnabled(IEnumerable<IPackageIdentity> filteredItems, bool enabled)
	{
		await ServiceCenter.Get<IPackageUtil>().SetEnabled(filteredItems, enabled);
	}

	private async Task DisableAll(IEnumerable<IPackageRequirement> items)
	{
		B_BulkRequirements.Loading = true;
		await SetEnabled(items.ToList(), false);
		P_Requirements.Invalidate(true);
		B_BulkRequirements.Loading = false;
	}

	private async Task EnableAll(IEnumerable<IPackageRequirement> items)
	{
		B_BulkRequirements.Loading = true;
		await SetEnabled(items.ToList(), true);
		P_Requirements.Invalidate(true);
		B_BulkRequirements.Loading = false;
	}

	private async Task ExcludeAll(IEnumerable<IPackageRequirement> item)
	{
		var items = item.ToList();

		if (items.Count > 10 && MessagePrompt.Show(Locale.AreYouSure, PromptButtons.YesNo, PromptIcons.Question, App.Program.MainForm) != DialogResult.Yes)
		{
			return;
		}

		B_BulkRequirements.Loading = true;
		await SetIncluded(items, false);
		P_Requirements.Invalidate(true);
		B_BulkRequirements.Loading = false;
	}

	private async Task ExcludeAllDisabled(IEnumerable<IPackageRequirement> items)
	{
		await SetIncluded(items.AllWhere(x => !_packageUtil.IsEnabled(x)), false);
		P_Requirements.Invalidate(true);
		B_BulkRequirements.Loading = false;
	}

	private async Task IncludeAll(IEnumerable<IPackageRequirement> items)
	{
		B_BulkRequirements.Loading = true;
		await SetIncluded(items.ToList(), true);
		P_Requirements.Invalidate(true);
		B_BulkRequirements.Loading = false;
	}

	private void L_Author_Click(object sender, EventArgs e)
	{
		var workshopInfo = Package.GetWorkshopInfo();

		if (workshopInfo?.Author != null)
		{
			App.Program.MainForm.PushPanel(new PC_UserPage(workshopInfo.Author));
		}
	}

	private void SlickWebBrowser_Navigating(object sender, WebBrowserNavigatingEventArgs e)
	{
		if (e.Url.AbsoluteUri == "about:blank")
		{
			return;
		}

		e.Cancel = true;

		PlatformUtil.OpenContentLink(e.Url.AbsoluteUri);
	}

	private void FLP_Package_Links_SizeChanged(object sender, EventArgs e)
	{
		foreach (Control ctrl in FLP_Package_Links.Controls)
		{
			ctrl.Size = new((ctrl.Parent.Width / 3) - ctrl.Margin.Horizontal, (ctrl.Parent.Width / 3) - ctrl.Margin.Horizontal);
		}

		FLP_Package_Links.PerformLayout();
	}

	private async void B_EditModInfo_Click(object sender, EventArgs e)
	{
		if (Package.GetWorkshopInfo()?.Author?.Equals(_userService.User) ?? false)
		{
			B_EditModInfo.Loading = true;
			var staging = await (_workshopService as WorkshopService)!.GetModStagingDataFromExistingMod(Package.GetWorkshopInfo()?.Id ?? Package.Id);
			B_EditModInfo.Loading = false;

			if (staging?.MetaData != null)
			{
				Form.PushPanel(new PC_PackageEdit(Package, staging));
			}
			else
			{
				ShowPrompt("Could not edit this mod, try again later", icon: PromptIcons.Warning);
			}
		}
		else
		{
			Form.PushPanel(new PC_ReviewRequests(_skyveDataManager.ReviewRequests.Where(x => x.PackageId == Package.Id).ToArray()));
		}
	}
}
