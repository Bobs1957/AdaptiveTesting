using System;
using System.Drawing;
using System.Windows.Forms;

namespace AdaptiveTesting
{
	public class InputBoxForm : Form
	{
		public string Value { get; private set; }

		public InputBoxForm(string title, string prompt, string initial = "")
		{
			Text = title;
			StartPosition = FormStartPosition.CenterParent;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ClientSize = new Size(400, 150);
			Font = new Font("Segoe UI", 9F);

			var lbl = new Label
			{
				Text = prompt,
				Location = new Point(15, 15),
				Size = new Size(370, 40),
				AutoSize = false
			};
			var tb = new TextBox
			{
				Location = new Point(15, 60),
				Width = 370,
				MaxLength = 200,
				Text = initial
			};
			var btnOk = new Button
			{
				Text = "OK",
				Location = new Point(210, 105),
				Width = 80,
				DialogResult = DialogResult.OK
			};
			var btnCancel = new Button
			{
				Text = "Отмена",
				Location = new Point(305, 105),
				Width = 80,
				DialogResult = DialogResult.Cancel
			};

			btnOk.Click += (s, e) => { Value = tb.Text.Trim(); };

			AcceptButton = btnOk;
			CancelButton = btnCancel;

			Controls.AddRange(new Control[] { lbl, tb, btnOk, btnCancel });
		}
	}
}