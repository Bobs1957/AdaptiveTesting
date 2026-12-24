using System;
using System.Data;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace AdaptiveTesting
{
	public class LoginForm : Form
	{
		private TextBox txtEmail;
		private TextBox txtPassword;
		private Button btnLogin;
		private Button btnExit;
		private Label lblStatus;

		public LoginForm()
		{
			BuildUi();
		}

		private void BuildUi()
		{
			Text = "Авторизация — Система адаптивного тестирования";
			StartPosition = FormStartPosition.CenterScreen;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ClientSize = new Size(430, 270);
			Font = new Font("Segoe UI", 9F);

			var lblTitle = new Label
			{
				Text = "Вход в систему",
				Font = new Font("Segoe UI", 14F, FontStyle.Bold),
				AutoSize = true,
				Location = new Point(140, 20)
			};

			var lblEmail = new Label { Text = "Email:", AutoSize = true, Location = new Point(30, 80) };
			var lblPass = new Label { Text = "Пароль:", AutoSize = true, Location = new Point(30, 120) };

			txtEmail = new TextBox { Location = new Point(120, 77), Width = 270, MaxLength = 150 };
			txtPassword = new TextBox { Location = new Point(120, 117), Width = 270, UseSystemPasswordChar = true, MaxLength = 100 };

			btnLogin = new Button { Text = "Войти", Location = new Point(120, 160), Width = 125, Height = 30 };
			btnExit = new Button { Text = "Выход", Location = new Point(265, 160), Width = 125, Height = 30 };

			lblStatus = new Label
			{
				AutoSize = false,
				Location = new Point(30, 205),
				Size = new Size(370, 40),
				ForeColor = Color.DarkRed
			};

			btnLogin.Click += BtnLogin_Click;
			btnExit.Click += (s, e) => Close();

			AcceptButton = btnLogin;
			CancelButton = btnExit;

			Controls.AddRange(new Control[]
			{
				lblTitle, lblEmail, lblPass, txtEmail, txtPassword, btnLogin, btnExit, lblStatus
			});
		}

		private void BtnLogin_Click(object sender, EventArgs e)
		{
			lblStatus.Text = string.Empty;

			var email = txtEmail.Text.Trim();
			var password = txtPassword.Text;

			if (email.Length == 0 || password.Length == 0)
			{
				lblStatus.Text = "Введите email и пароль.";
				return;
			}

			try
			{
				var user = Authenticate(email, password);
				if (user == null)
				{
					lblStatus.Text = "Неверный email или пароль, либо учётная запись заблокирована.";
					txtPassword.Clear();
					txtPassword.Focus();
					return;
				}

				AppSession.UserId = user.Value.Id;
				AppSession.RoleCode = user.Value.RoleCode;
				AppSession.FullName = user.Value.FullName;
				AppSession.Email = email;

				Hide();

				Form main;
				switch (AppSession.RoleCode)
				{
					case "admin": main = new AdminForm(); break;
					case "teacher": main = new TeacherForm(); break; // когда сделаете
					case "student": main = new StudentForm(); break; // когда сделаете
					default: main = new MainForm(); break;
				}
				main.FormClosed += (s, args) => Close();
				main.Show();
			}
			catch (Exception ex)
			{
				MessageBox.Show(
					"Не удалось подключиться к базе данных:\n" + ex.Message,
					"Ошибка",
					MessageBoxButtons.OK,
					MessageBoxIcon.Error);
			}
		}

		private (int Id, string RoleCode, string FullName)? Authenticate(string email, string password)
		{
			const string sql = @"
SELECT TOP 1 u.id, u.full_name, r.code AS role_code, u.password_hash
FROM dbo.users u
JOIN dbo.roles r ON r.id = u.role_id
WHERE u.email = @email AND u.is_active = 1;";

			using var conn = new SqlConnection(Db.ConnectionString);
			conn.Open();

			using var cmd = new SqlCommand(sql, conn);
			cmd.Parameters.Add("@email", SqlDbType.NVarChar, 150).Value = email;

			using var reader = cmd.ExecuteReader();
			if (!reader.Read()) return null;

			var storedHash = reader.GetString(3);
			var computed = HashPassword(password);

			if (!string.Equals(storedHash, computed, StringComparison.OrdinalIgnoreCase))
				return null;

			return (reader.GetInt32(0), reader.GetString(2), reader.GetString(1));
		}

		public static string HashPassword(string password)
		{
			using var sha = SHA256.Create();
			var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
			var sb = new StringBuilder(bytes.Length * 2);
			foreach (var b in bytes) sb.Append(b.ToString("x2"));
			return sb.ToString();
		}
	}
}