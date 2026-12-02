using PDX.SDK.Contracts.Service.Mods.Models;

using Skyve.App.CS2.UserInterface.Forms;
using Skyve.App.CS2.UserInterface.Panels;
using Skyve.App.Interfaces;
using Skyve.App.UserInterface.Forms;
using Skyve.App.Utilities;
using Skyve.Domain.CS2.Utilities;
using Skyve.Systems.CS2.Services;

using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Skyve.App.CS2.Services;
internal class RightClickService : IRightClickService
{
	public SlickStripItem[] GetRightClickMenuItems(IPackageIdentity item)
	{
		return GetRightClickMenuItems([item]);
	}

	public SlickStripItem[] GetRightClickMenuItems(IEnumerable<IPackageIdentity> items)
	{
		var list = items.ToList();

		var packageUtil = ServiceCenter.Get<IPackageUtil>();
		var userService = ServiceCenter.Get<IUserService>();
		var settings = ServiceCenter.Get<ISettings>();
		var modUtil = ServiceCenter.Get<IModUtil>();
		var modLogicManager = ServiceCenter.Get<IModLogicManager>();
		var interfaceService = ServiceCenter.Get<IInterfaceService>();

		var anyIncluded = list.Any(x => packageUtil.IsIncluded(x));
		var anyExcluded = list.Any(x => !packageUtil.IsIncluded(x));
		var anyEnabled = list.Any(x => packageUtil.IsIncluded(x) && packageUtil.IsEnabled(x));
		var anyDisabled = list.Any(x => packageUtil.IsIncluded(x) && !packageUtil.IsEnabled(x));
		var anyInstalled = list.Any(x => x.GetLocalPackageIdentity() is not null);
		var anyLocal = list.Any(x => x.IsLocal());
		var anyWorkshop = list.Any(x => !x.IsLocal());
		var anyWorkshopAndInstalled = list.Any(x => !x.IsLocal() && x.GetLocalPackageIdentity() is not null);
		var anyNotRequired = list.Any(x => !modLogicManager.IsRequired(x.GetLocalPackageIdentity(), modUtil));
		var anyVersionLocked = list.Any(x => packageUtil.GetStatus(x, out _) == DownloadStatus.VersionLocked);
		var anyOldVersion = list.Any(x => HasOldVersion(x, packageUtil));

		return
		[
			new(Locale.ViewOnWorkshop, "Link", () => PlatformUtil.OpenUrl(list[0].Url), visible: list.Count == 1 && !string.IsNullOrWhiteSpace(list[0].Url)),
			new(Locale.OpenPackagePage, "Package", () => interfaceService.OpenPackagePage(list[0]), visible: list.Count == 1),
			new(Locale.OpenPackageFolder.FormatPlural(list.Count), "Folder", () => list.Select(x => x.GetLocalPackageIdentity()?.FilePath).WhereNotEmpty().Foreach(PlatformUtil.OpenFolder), visible: anyInstalled),
			//new(Locale.MovePackageToLocalFolder.FormatPlural(list.Count), "PC", () => list.SelectWhereNotNull(x => x.GetLocalPackage()).Foreach(x => ServiceCenter.Get<IPackageManager>().MoveToLocalFolder(x!.Package)), visible: anyWorkshopAndInstalled),

			SlickStripItem.Empty,

			new(Locale.Manage, "Wrench", disabled: true)
			{
				SubItems = [
					new(list.Count == 1 ? Locale.EnableItem : Locale.EnableAllSelected, "Ok", async () => await packageUtil.SetEnabled(items, true), visible: anyDisabled),
					new(list.Count == 1 ? Locale.DisableItem : Locale.DisableAllSelected, "Enabled", async () => await packageUtil.SetEnabled(items, false), visible: anyEnabled && anyNotRequired),
					new(list.Count == 1 ? Locale.IncludeItem : Locale.IncludeAllSelected, "Add", async () => await packageUtil.SetIncluded(items, true), visible: anyExcluded),
					new(list.Count == 1 ? Locale.ExcludeItem : Locale.ExcludeAllSelected, "X", async () => await packageUtil.SetIncluded(items, false), visible: anyIncluded && anyNotRequired),
					SlickStripItem.Empty,
					new(Locale.EditTags.FormatPlural(list.Count), "Tag", () => EditTags(list)),
					new(Locale.EditCompatibility.FormatPlural(list.Count), "CompatibilityReport", () => { App.Program.MainForm.PushPanel(new PC_CompatibilityManagement(items)); }, visible: (userService.User.Manager || list.Any(item => userService.User.Equals(item.GetWorkshopInfo()?.Author))) && anyWorkshop),
					new(Locale.RemoveVersionLock.FormatPlural(list.Count), "Lock", async () => await RemoveVersionLock(list, packageUtil)),
					new(LocaleCS2.CleanUpOldVersions.FormatPlural(list.Count), "Broom", () => CleanUpOldVersions(list), visible: anyOldVersion),
					SlickStripItem.Empty,
					new((anyLocal && list[0] is IAsset ? Locale.DeleteAsset : Locale.DeletePackage).FormatPlural(list.Count), "Trash", () => AskThenDelete(list), visible: anyLocal),
				]
			},

			new(Locale.OtherPlaysets, "Playsets", disabled: true, visible: anyWorkshop)
			{
				SubItems = [
					new(Locale.EnableThisItemInAllPlaysets.FormatPlural(list.Count), "Ok", async () => await ServiceCenter.Get<IPlaysetManager>().SetEnabledForAll(list, true)),
					new(Locale.DisableThisItemInAllPlaysets.FormatPlural(list.Count), "Enabled", async () => await ServiceCenter.Get<IPlaysetManager>().SetEnabledForAll(list, false)),
					new(Locale.IncludeThisItemInAllPlaysets.FormatPlural(list.Count), "Add", async () => await ServiceCenter.Get<IPlaysetManager>().SetIncludedForAll(list, true)),
					new(Locale.ExcludeThisItemInAllPlaysets.FormatPlural(list.Count), "X", async () => await ServiceCenter.Get<IPlaysetManager>().SetIncludedForAll(list, false)),
				]
			},

			new(Locale.CopyPackageName.FormatPlural(list.Count), "Copy", () => Clipboard.SetText(list.ListStrings(CrossIO.NewLine)), visible: !anyWorkshop),
			new(LocaleSlickUI.Copy, "Copy", disabled: true, visible: anyWorkshop)
			{
				SubItems = [
					new(Locale.CopyPackageName.FormatPlural(list.Count), () => Clipboard.SetText(list.ListStrings(x => x.CleanName(true), CrossIO.NewLine))),
					new(Locale.CopyWorkshopLink.FormatPlural(list.Count), () => Clipboard.SetText(list.ListStrings(x => x.Url, CrossIO.NewLine))),
					new(Locale.CopyWorkshopMarkdownLink.FormatPlural(list.Count), () => Clipboard.SetText(list.ListStrings(x => $"[{x.CleanName(true)}]({x.Url})", CrossIO.NewLine))),
					new(Locale.CopyWorkshopId.FormatPlural(list.Count), () => Clipboard.SetText(list.ListStrings(x => x.Id.ToString(), CrossIO.NewLine)))
				]
			},
		];
	}

	private static EditTagsForm EditTags(IEnumerable<IPackageIdentity> item)
	{
		var frm = new EditTagsForm(item);

		App.Program.MainForm.OnNextIdle(() =>
		{
			frm.Show(App.Program.MainForm);

			frm.ShowUp();
		});

		return frm;
	}

	/// <summary>
	/// A PDX mod is on an older version when the version used, or the version installed, isn't its latest version.
	/// </summary>
	private static bool HasOldVersion(IPackageIdentity package, IPackageUtil packageUtil)
	{
		if (package.IsLocal())
		{
			return false;
		}

		var latestVersion = package.GetWorkshopInfo()?.LatestVersion;

		if (string.IsNullOrEmpty(latestVersion))
		{
			return false;
		}

		return new[] { packageUtil.GetSelectedVersion(package), package.Version, package.GetLocalPackageIdentity()?.Version }
			.Any(version => !string.IsNullOrEmpty(version) && version != latestVersion);
	}

	private static async void CleanUpOldVersions(List<IPackageIdentity> list)
	{
		var packages = list.Where(x => !x.IsLocal()).ToList();

		if (MessagePrompt.Show(LocaleCS2.CleanUpOldVersionsInfo.FormatPlural(packages.Count, packages.Count == 1 ? packages[0].CleanName(true) : packages.Count.ToString()), LocaleCS2.CleanUpOldVersions.FormatPlural(packages.Count), PromptButtons.YesNo, PromptIcons.Question, form: App.Program.MainForm) != DialogResult.Yes)
		{
			return;
		}

		var success = await Task.Run(() => ServiceCenter.Get<IPlaysetManager>().CleanUpOldModVersions(packages));

		if (!success)
		{
			App.Program.MainForm.TryInvoke(() => MessagePrompt.Show(LocaleCS2.CleanUpOldVersionsFailed, LocaleCS2.CleanUpOldVersions.FormatPlural(packages.Count), PromptButtons.OK, PromptIcons.Error, form: App.Program.MainForm));
		}
	}

	private static async Task RemoveVersionLock(IEnumerable<IPackageIdentity> list, IPackageUtil packageUtil)
	{
		var lockedPackages = list.AllWhere(x => packageUtil.GetStatus(x, out _) == DownloadStatus.VersionLocked);

		if (lockedPackages.Count > 0)
		{
			lockedPackages.ForEach(x => x.Version = null);

			var result = await ServiceCenter.Get<IWorkshopService, WorkshopService>().SubscribeBulk(lockedPackages, (lockedPackages[0] as IPlaysetPackage)!.PlaysetId);

			if (result)
			{
				lockedPackages.Foreach(x => (x as IPlaysetPackage)!.IsVersionLocked = false);

				ServiceCenter.Get<INotifier>().OnRefreshUI(true);
			}
		}
	}

	private static void AskThenDelete<T>(IEnumerable<T> items) where T : IPackageIdentity
	{
		if (MessagePrompt.Show(Locale.AreYouSure + "\r\n\r\n" + Locale.ActionUnreversible.FormatPlural(items.Count()), PromptButtons.YesNo, PromptIcons.Hand, form: App.Program.MainForm) == DialogResult.Yes)
		{
			foreach (var item in items.SelectWhereNotNull(x => x.GetLocalPackageIdentity()))
			{
				try
				{
					if (item!.IsLocal() && item is IAsset asset)
					{
						ServiceCenter.Get<IAssetUtil>().DeleteAsset(asset);
					}
					else if (item!.GetLocalPackage() is not null)
					{
						ServiceCenter.Get<IPackageManager>().DeleteAll(item!.Folder);
					}
				}
				catch (Exception ex)
				{
					MessagePrompt.Show(ex, Locale.FailedToDeleteItem);
				}
			}
		}
	}

	public SlickStripItem[] GetRightClickMenuItems(IPlayset playset, bool isLocal)
	{
		var isCurrent = playset == ServiceCenter.Get<IPlaysetManager>().CurrentPlayset;
		var customPlayset = playset.GetCustomPlayset();

		return [
			new(Locale.ActivatePlayset, "Check", action: () => ActivatePlayset(playset), visible: isLocal && !isCurrent),
			new(Locale.OpenPlaysetPage, "PlaysetSettings", () => OpenPlaysetPage(playset), visible: isLocal),
			SlickStripItem.Empty,
			new(Locale.BulkActions, "Actions", visible: isLocal && !isCurrent, disabled: true)
			{
				SubItems = [
					new(Locale.PlaysetMerge, "Merge", action: () => MergePlayset(playset)),
					new(Locale.PlaysetExclude, "Exclude", action: () => ExcludePlayset(playset)),
				]
			},
			new(Locale.Manage, "Wrench", visible: isLocal, disabled: true)
			{
				SubItems = [
					new(Locale.EditPlaysetName, "Edit", () => EditName(playset)),
					new(customPlayset.IsFavorite ? Locale.UnFavoriteThisPlayset : Locale.FavoriteThisPlayset, "Star", () => TogglePlaysetFavorite(playset)),
					new(Locale.ChangePlaysetColor, "Paint", () => ChangeColor(playset)),
					new(Locale.EditPlaysetThumbnail, "EditImage", () => ChangeThumbnail(playset), visible: playset.Ownership is PlaysetOwnership.OwnedByCurrentUser or PlaysetOwnership.LocalOnly or PlaysetOwnership.OwnedWhileLoggedOut),
					SlickStripItem.Empty,
					new(Locale.ResetPlaysetColor, "Select", () => ResetColor(playset), visible: customPlayset.Color.HasValue),
				]
			},
			new(LocaleCS2.PlaysetDuplicate, "Copy", () => DuplicatePlayset(playset), visible: playset.Id is not null),
			SlickStripItem.Empty,
			new(Locale.PlaysetDelete, "Trash", () => DeletePlayset(playset))
		];
	}

	/// <summary>
	/// Like the in-game mods UI, duplicates a playset into a new one owned by the user with a name and description,
	/// then opens the new playset's page. Shared playsets are duplicated at the version the user has.
	/// </summary>
	public static async void DuplicatePlayset(IPlayset playset)
	{
		using var form = new PublishPlaysetForm(
			LocaleCS2.PlaysetDuplicate,
			LocaleCS2.PlaysetDuplicateConfirm,
			LocaleCS2.PlaysetDuplicateName.Format(playset.Name),
			(playset as Domain.CS2.Content.Playset)?.Description,
			null);

		if (form.ShowDialog(App.Program.MainForm) != DialogResult.OK)
		{
			return;
		}

		var isOwned = playset.Ownership is PlaysetOwnership.OwnedByCurrentUser or PlaysetOwnership.LocalOnly or PlaysetOwnership.OwnedWhileLoggedOut;
		var clone = await ServiceCenter.Get<IPlaysetManager>().ClonePlayset(playset, form.PlaysetName, form.PlaysetDescription, isOwned ? null : playset.Version);

		if (clone is null)
		{
			MessagePrompt.Show(LocaleCS2.PlaysetDuplicateFailed, LocaleCS2.PlaysetDuplicate, PromptButtons.OK, PromptIcons.Error, form: App.Program.MainForm);
			return;
		}

		App.Program.MainForm.TryInvoke(() => ServiceCenter.Get<IAppInterfaceService>().OpenPlaysetPage(clone));
	}

	private void EditName(IPlayset playset)
	{
		try
		{
			ServiceCenter.Get<IAppInterfaceService>().OpenPlaysetPage(playset, editName: true);
		}
		catch (Exception ex)
		{
			App.Program.MainForm.TryInvoke(() => MessagePrompt.Show(ex, Locale.FailedToDownloadPlayset, form: App.Program.MainForm));
		}
	}

	private async void ActivatePlayset(IPlayset playset)
	{
		await ServiceCenter.Get<IPlaysetManager>().ActivatePlayset(playset);
	}

	private async void ExcludePlayset(IPlayset playset)
	{
		await ServiceCenter.Get<IPlaysetManager>().ExcludeFromCurrentPlayset(playset);
	}

	private async void MergePlayset(IPlayset playset)
	{
		await ServiceCenter.Get<IPlaysetManager>().MergeIntoCurrentPlayset(playset);
	}

	private async void DeletePlayset(IPlayset playset)
	{
		if (MessagePrompt.Show(Locale.AreYouSure + "\r\n\r\n" + Locale.ActionUnreversible, PromptButtons.YesNo, PromptIcons.Hand, form: App.Program.MainForm) == DialogResult.Yes)
		{
			if (!await ServiceCenter.Get<IPlaysetManager>().DeletePlayset(playset))
			{
				MessagePrompt.Show(Locale.FailedToDeletePlayset, PromptButtons.OK, PromptIcons.Error, form: App.Program.MainForm);
			}
		}
	}

	private void ChangeColor(IPlayset playset)
	{
		App.Program.MainForm.TryBeginInvoke(() =>
		{
			var customPlayset = playset.GetCustomPlayset();
			var colorDialog = new SlickColorPicker(customPlayset.Color ?? FormDesign.Design.ActiveColor);

			if (colorDialog.ShowDialog(App.Program.MainForm) != DialogResult.OK)
			{
				return;
			}

			customPlayset.Color = colorDialog.Color;

			ServiceCenter.Get<IPlaysetManager>().Save(customPlayset);

			ServiceCenter.Get<INotifier>().OnRefreshUI(true);
		});
	}

	private void ChangeThumbnail(IPlayset playset)
	{
		App.Program.MainForm.TryBeginInvoke(() =>
		{
			var imagePrompt = new IOSelectionDialog
			{
				ValidExtensions = IO.ImageExtensions
			};

			if (imagePrompt.PromptFile(App.Program.MainForm) == DialogResult.OK)
			{
				_ = SetThumbnail(playset, imagePrompt.SelectedPath);
			}
		});
	}

	private static async Task SetThumbnail(IPlayset playset, string path)
	{
		bool result;

		try
		{
			// The thumbnail is the playset's cover, set through the SDK
			result = await ServiceCenter.Get<IPlaysetManager>().SetPlaysetThumbnail(playset, path);
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, "Failed to set the playset thumbnail");
			result = false;
		}

		if (!result)
		{
			App.Program.MainForm.TryInvoke(() => MessagePrompt.Show(LocaleCS2.PlaysetThumbnailFailed, PromptButtons.OK, PromptIcons.Error, form: App.Program.MainForm));
		}

		ServiceCenter.Get<INotifier>().OnRefreshUI(true);
	}

	private void ResetColor(IPlayset playset)
	{
		var customPlayset = playset.GetCustomPlayset();

		customPlayset.Color = null;

		ServiceCenter.Get<IPlaysetManager>().Save(customPlayset);
		ServiceCenter.Get<INotifier>().OnRefreshUI(true);
	}


	private void TogglePlaysetFavorite(IPlayset playset)
	{
		var customPlayset = playset.GetCustomPlayset();

		customPlayset.IsFavorite = !customPlayset.IsFavorite;

		ServiceCenter.Get<IPlaysetManager>().Save(customPlayset);
	}

	private void OpenPlaysetPage(IPlayset playset)
	{
		try
		{
			ServiceCenter.Get<IAppInterfaceService>().OpenPlaysetPage(playset);
		}
		catch (Exception ex)
		{
			App.Program.MainForm.TryInvoke(() => MessagePrompt.Show(ex, Locale.FailedToDownloadPlayset, form: App.Program.MainForm));
		}
	}
}
