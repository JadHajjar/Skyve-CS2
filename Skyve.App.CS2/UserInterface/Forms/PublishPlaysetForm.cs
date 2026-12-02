using Skyve.Domain.CS2.Utilities;

using System.Drawing;
using System.Windows.Forms;

namespace Skyve.App.CS2.UserInterface.Forms;

/// <summary>
/// Asks for the name and description a playset is made public with, like the in-game mods UI.
/// </summary>
public class PublishPlaysetForm : BaseForm
{
	private readonly TableLayoutPanel TLP;
	private readonly Label L_Disclaimer;
	private readonly SlickTextBox TB_Name;
	private readonly SlickTextBox TB_Description;
	private readonly SlickButton B_Confirm;
	private readonly SlickButton B_Cancel;

	public string PlaysetName => TB_Name.Text.Trim();
	public string PlaysetDescription => TB_Description.Text.Trim();

	public PublishPlaysetForm(string title, string confirmText, string? name, string? description, string? disclaimer)
	{
		Text = title;
		ShowIcon = false;
		ShowInTaskbar = false;
		StartPosition = FormStartPosition.CenterParent;
		ClientSize = new Size(460, 420);

		TLP = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 2,
		};

		TLP.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
		TLP.ColumnStyles.Add(new ColumnStyle());
		TLP.RowStyles.Add(new RowStyle());
		TLP.RowStyles.Add(new RowStyle());
		TLP.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
		TLP.RowStyles.Add(new RowStyle());

		L_Disclaimer = new Label
		{
			AutoSize = true,
			Text = disclaimer ?? string.Empty,
			Visible = !string.IsNullOrWhiteSpace(disclaimer),
			UseMnemonic = false,
		};

		TB_Name = new SlickTextBox
		{
			Dock = DockStyle.Top,
			LabelText = LocaleCS2.PlaysetPublishName,
			Text = name ?? string.Empty,
			Required = true,
			MaxLength = 100,
			TabIndex = 0,
		};

		TB_Description = new SlickTextBox
		{
			Dock = DockStyle.Fill,
			LabelText = LocaleCS2.PlaysetPublishDescription,
			Text = description ?? string.Empty,
			MultiLine = true,
			ScrollBars = ScrollBars.Vertical,
			MaxLength = 5000,
			TabIndex = 1,
		};

		B_Cancel = new SlickButton
		{
			Text = LocaleSlickUI.Cancel,
			ImageName = "Cancel",
			AutoSize = true,
			Anchor = AnchorStyles.Right,
			ButtonType = ButtonType.Hidden,
			TabIndex = 3,
		};

		B_Confirm = new SlickButton
		{
			Text = confirmText,
			ImageName = "Ok",
			AutoSize = true,
			Anchor = AnchorStyles.Right,
			ButtonType = ButtonType.Active,
			TabIndex = 2,
		};

		B_Cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
		B_Confirm.Click += B_Confirm_Click;

		TLP.Controls.Add(L_Disclaimer, 0, 0);
		TLP.SetColumnSpan(L_Disclaimer, 2);
		TLP.Controls.Add(TB_Name, 0, 1);
		TLP.SetColumnSpan(TB_Name, 2);
		TLP.Controls.Add(TB_Description, 0, 2);
		TLP.SetColumnSpan(TB_Description, 2);
		TLP.Controls.Add(B_Cancel, 0, 3);
		TLP.Controls.Add(B_Confirm, 1, 3);

		base_P_Content.Controls.Add(TLP);
	}

	protected override void UIChanged()
	{
		base.UIChanged();

		if (TLP is null)
		{
			return;
		}

		TLP.Padding = UI.Scale(new Padding(10));
		L_Disclaimer.Font = UI.Font(8.25F);
		L_Disclaimer.Margin = UI.Scale(new Padding(5, 5, 5, 10));
		L_Disclaimer.MaximumSize = new Size(UI.Scale(420), 0);
		TB_Name.Margin = TB_Description.Margin = B_Confirm.Margin = B_Cancel.Margin = UI.Scale(new Padding(5));
	}

	protected override void DesignChanged(FormDesign design)
	{
		base.DesignChanged(design);

		if (L_Disclaimer is not null)
		{
			L_Disclaimer.ForeColor = design.InfoColor.MergeColor(design.ForeColor);
		}
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);

		TB_Name.Focus();
	}

	private void B_Confirm_Click(object sender, EventArgs e)
	{
		if (string.IsNullOrWhiteSpace(TB_Name.Text))
		{
			TB_Name.Focus();
			return;
		}

		DialogResult = DialogResult.OK;
		Close();
	}
}
