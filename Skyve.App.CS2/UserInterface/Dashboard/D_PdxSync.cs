using Skyve.App.UserInterface.Dashboard;
using Skyve.Domain.CS2.Utilities;

using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Skyve.App.CS2.UserInterface.Dashboard;
internal class D_PdxSync : IDashboardItem
{
	private readonly IWorkshopService _workshopService;
	private readonly INotifier _notifier;
	private readonly IPlaysetManager _playsetManager;
	private readonly DelayedAction _refreshUnusedVersions;
	private List<IPackage> _unusedVersions = [];
	private bool _cleaningUp;

	public D_PdxSync()
	{
		ServiceCenter.Get(out _workshopService, out _notifier, out _playsetManager);

		_refreshUnusedVersions = new(2000, RefreshUnusedVersions);

		_notifier.WorkshopSyncStarted += OnChangeEvent;
		_notifier.WorkshopSyncEnded += OnChangeEvent;
		_notifier.WorkshopSyncEnded += _refreshUnusedVersions.Run;
		_notifier.ContentLoaded += _refreshUnusedVersions.Run;
		_notifier.PlaysetUpdated += _refreshUnusedVersions.Run;
		_notifier.PlaysetChanged += _refreshUnusedVersions.Run;

		_refreshUnusedVersions.Run();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_notifier.WorkshopSyncStarted -= OnChangeEvent;
			_notifier.WorkshopSyncEnded -= OnChangeEvent;
			_notifier.WorkshopSyncEnded -= _refreshUnusedVersions.Run;
			_notifier.ContentLoaded -= _refreshUnusedVersions.Run;
			_notifier.PlaysetUpdated -= _refreshUnusedVersions.Run;
			_notifier.PlaysetChanged -= _refreshUnusedVersions.Run;
		}

		base.Dispose(disposing);
	}

	/// <summary>
	/// Finds the mod versions on disk that no playset uses anymore, which can be removed with the integrity check.
	/// </summary>
	private async void RefreshUnusedVersions()
	{
		if (!_workshopService.IsReady || _cleaningUp || IsDisposed)
		{
			return;
		}

		try
		{
			var unusedVersions = await _playsetManager.GetUnusedModVersions();

			if (unusedVersions.Count != _unusedVersions.Count || unusedVersions.Except(_unusedVersions).Any())
			{
				_unusedVersions = unusedVersions;

				this.TryInvoke(OnResizeRequested);
			}
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, "Failed to find the unused mod versions");
		}
	}

	private async void CleanUpUnusedVersions()
	{
		var count = _unusedVersions.Count;
		var size = _unusedVersions.Sum(x => x.LocalData?.FileSize ?? 0).SizeString(0);

		if (count == 0 || MessagePrompt.Show(LocaleCS2.CleanUpUnusedVersionsInfo.FormatPlural(count, size), LocaleCS2.CleanUpUnusedVersions, PromptButtons.YesNo, PromptIcons.Question, form: App.Program.MainForm) != DialogResult.Yes)
		{
			return;
		}

		_cleaningUp = true;
		OnResizeRequested();

		try
		{
			await Task.Run(_playsetManager.RemoveUnusedModVersions);
		}
		catch (Exception ex)
		{
			ServiceCenter.Get<ILogger>().Exception(ex, "Failed to remove the unused mod versions");
		}
		finally
		{
			_cleaningUp = false;
			_unusedVersions = [];

			this.TryInvoke(OnResizeRequested);

			_refreshUnusedVersions.Run();
		}
	}

	private void OnChangeEvent()
	{
		var ready = _workshopService.IsReady && !_notifier.IsWorkshopSyncInProgress;

		if (ready == Loading)
		{
			OnResizeRequested();
			Loading = !ready;
		}
	}

	protected override DrawingDelegate GetDrawingMethod(int width)
	{
		return Draw;
	}

	protected override void DrawHeader(PaintEventArgs e, bool applyDrawing, ref int preferredHeight)
	{
		DrawSection(e, applyDrawing, ref preferredHeight, LocaleCS2.PdxSync, "PDXMods");
	}

	private void Draw(PaintEventArgs e, bool applyDrawing, ref int preferredHeight)
	{
		if (Loading)
		{
			DrawLoadingSection(e, applyDrawing, ref preferredHeight, LocaleCS2.PdxSync);
		}
		else
		{
			DrawSection(e, applyDrawing, ref preferredHeight, LocaleCS2.PdxSync, "PDXMods");
		}

		var textRect = e.ClipRectangle.Pad(Margin);
		using var tinyFont = UI.Font(6.75f);
		using var rightFormat = new StringFormat { Alignment = StringAlignment.Far };
		using var font = UI.Font(8F, FontStyle.Bold).FitToWidth(Loading ? LocaleCS2.SyncOngoing : Locale.Ready, textRect, e.Graphics);


		if (Loading)
		{
			e.Graphics.DrawStringItem(LocaleCS2.CurrentStatus
				, tinyFont
				, FormDesign.Design.InfoColor
				, textRect
				, ref preferredHeight
				, applyDrawing);

			e.Graphics.DrawStringItem(LocaleCS2.SyncOngoing
				, font
				, FormDesign.Design.OrangeColor
				, textRect
				, ref preferredHeight
				, applyDrawing
				, stringFormat: rightFormat);

			preferredHeight += Padding.Top / 2;

			return;
		}

		var _ = preferredHeight;
		e.Graphics.DrawStringItem(LocaleCS2.CurrentStatus
			, tinyFont
			, FormDesign.Design.InfoColor
			, textRect
			, ref _
			, applyDrawing);

		e.Graphics.DrawStringItem(Locale.Ready
			, font
			, FormDesign.Design.GreenColor
			, textRect
			, ref preferredHeight
			, applyDrawing
			, stringFormat: rightFormat);

		preferredHeight += Padding.Top / 2;

		using var smallFont = UI.Font(7.5F);

		DrawButton(e, applyDrawing, ref preferredHeight, () => Task.Run(_workshopService.RunSync), new ButtonDrawArgs
		{
			Icon = "Sync",
			Font = smallFont,
			Size = new Size(0, UI.Scale(20)),
			Text = LocaleCS2.RunSync,
			Rectangle = e.ClipRectangle.Pad(BorderRadius)
		});

		preferredHeight += BorderRadius / 2;

		// Mod versions left on disk that no playset uses anymore, separated from the sync status
		if (_unusedVersions.Count > 0 || _cleaningUp)
		{
			DrawDivider(e, e.ClipRectangle.Pad(BorderRadius), applyDrawing, ref preferredHeight);

			if (!_cleaningUp)
			{
				e.Graphics.DrawStringItem(LocaleCS2.UnusedModVersions.FormatPlural(_unusedVersions.Count, _unusedVersions.Sum(x => x.LocalData?.FileSize ?? 0).SizeString(0))
					, smallFont
					, FormDesign.Design.OrangeColor
					, textRect
					, ref preferredHeight
					, applyDrawing
					, "Warning");
			}

			DrawButton(e, applyDrawing, ref preferredHeight, _cleaningUp ? null : CleanUpUnusedVersions, new ButtonDrawArgs
			{
				Icon = "Broom",
				Font = smallFont,
				Size = new Size(0, UI.Scale(20)),
				Text = _cleaningUp ? LocaleCS2.CleaningUpUnusedVersions : LocaleCS2.CleanUpUnusedVersions,
				Enabled = !_cleaningUp,
				ColorStyle = ColorStyle.Orange,
				Rectangle = e.ClipRectangle.Pad(BorderRadius)
			});

			preferredHeight += BorderRadius / 2;
		}
	}
}
