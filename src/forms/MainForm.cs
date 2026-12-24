using System;
using System.Windows.Forms;

namespace AdaptiveTesting
{
	public class MainForm : Form
	{
		public MainForm()
		{
			Text = $"Главное окно — {AppSession.FullName} ({AppSession.RoleCode})";
			StartPosition = FormStartPosition.CenterScreen;
			ClientSize = new System.Drawing.Size(800, 500);

			var lbl = new Label
			{
				AutoSize = true,
				Location = new System.Drawing.Point(20, 20),
				Text = $"Вы вошли как: {AppSession.FullName}\n" +
					   $"Email: {AppSession.Email}\n" +
					   $"Роль: {AppSession.RoleCode}"
			};
			Controls.Add(lbl);

			var btnLogout = new Button
			{
				Text = "Выйти",
				Location = new System.Drawing.Point(20, 100),
				Width = 120
			};
			btnLogout.Click += (s, e) =>
			{
				AppSession.Clear();
				Close();
			};
			Controls.Add(btnLogout);
		}
	}
}