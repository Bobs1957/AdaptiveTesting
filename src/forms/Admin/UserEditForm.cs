using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace AdaptiveTesting
{
	public class UserEditForm : Form
	{
		private readonly int? _userId;

		private TextBox txtFullName, txtEmail, txtPassword;
		private ComboBox cmbRole, cmbGroup;
		private CheckBox chkActive;
		private Label lblPasswordHint;

		public UserEditForm(int? userId)
		{
			_userId = userId;

			Text = userId.HasValue ? "Редактирование пользователя" : "Новый пользователь";
			StartPosition = FormStartPosition.CenterParent;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ClientSize = new Size(450, 340);
			Font = new Font("Segoe UI", 9F);

			Controls.Add(new Label { Text = "ФИО:", AutoSize = true, Location = new Point(20, 20) });
			txtFullName = new TextBox { Location = new Point(150, 17), Width = 280, MaxLength = 200 };

			Controls.Add(new Label { Text = "Email:", AutoSize = true, Location = new Point(20, 55) });
			txtEmail = new TextBox { Location = new Point(150, 52), Width = 280, MaxLength = 150 };

			Controls.Add(new Label { Text = "Роль:", AutoSize = true, Location = new Point(20, 90) });
			cmbRole = new ComboBox { Location = new Point(150, 87), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };

			Controls.Add(new Label { Text = "Группа:", AutoSize = true, Location = new Point(20, 125) });
			cmbGroup = new ComboBox { Location = new Point(150, 122), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };

			Controls.Add(new Label { Text = "Пароль:", AutoSize = true, Location = new Point(20, 160) });
			txtPassword = new TextBox
			{
				Location = new Point(150, 157),
				Width = 280,
				MaxLength = 100,
				UseSystemPasswordChar = true
			};

			lblPasswordHint = new Label
			{
				Location = new Point(150, 183),
				Size = new Size(280, 18),
				ForeColor = SystemColors.GrayText,
				Font = new Font("Segoe UI", 8F)
			};

			chkActive = new CheckBox
			{
				Text = "Активен",
				Location = new Point(150, 210),
				AutoSize = true,
				Checked = true
			};

			var btnOk = new Button { Text = "Сохранить", Location = new Point(240, 280), Width = 90, Height = 30 };
			var btnCancel = new Button { Text = "Отмена", Location = new Point(340, 280), Width = 90, Height = 30, DialogResult = DialogResult.Cancel };

			btnOk.Click += BtnOk_Click;
			AcceptButton = btnOk;
			CancelButton = btnCancel;

			Controls.AddRange(new Control[]
			{
				txtFullName, txtEmail, cmbRole, cmbGroup, txtPassword, lblPasswordHint,
				chkActive, btnOk, btnCancel
			});

			LoadCombos();
			if (_userId.HasValue)
				LoadUser(_userId.Value);
			else
				lblPasswordHint.Text = "Обязательно для нового пользователя.";
		}

		private void LoadCombos()
		{
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();

				var dtRoles = new DataTable();
				using (var da = new SqlDataAdapter("SELECT id, name FROM dbo.roles ORDER BY name;", conn))
					da.Fill(dtRoles);
				cmbRole.DisplayMember = "name";
				cmbRole.ValueMember = "id";
				cmbRole.DataSource = dtRoles;

				var dtGroups = new DataTable();
				using (var da = new SqlDataAdapter("SELECT id, name FROM dbo.study_groups ORDER BY name;", conn))
					da.Fill(dtGroups);
				var none = dtGroups.NewRow();
				none["id"] = 0;
				none["name"] = "— нет —";
				dtGroups.Rows.InsertAt(none, 0);

				cmbGroup.DisplayMember = "name";
				cmbGroup.ValueMember = "id";
				cmbGroup.DataSource = dtGroups;
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки справочников:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}

		private void LoadUser(int id)
		{
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();
				using var cmd = new SqlCommand(
					"SELECT full_name, email, role_id, group_id, is_active " +
					"FROM dbo.users WHERE id = @id;", conn);
				cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;

				using var reader = cmd.ExecuteReader();
				if (!reader.Read())
				{
					MessageBox.Show("Пользователь не найден.", "Ошибка",
						MessageBoxButtons.OK, MessageBoxIcon.Warning);
					DialogResult = DialogResult.Cancel;
					Close();
					return;
				}

				txtFullName.Text = reader.GetString(0);
				txtEmail.Text = reader.GetString(1);

				var roleId = reader.GetInt32(2);
				if (cmbRole.DataSource is DataTable && ((DataTable)cmbRole.DataSource).Rows.Count > 0)
					cmbRole.SelectedValue = roleId;

				if (reader.IsDBNull(3))
				{
					if (cmbGroup.DataSource is DataTable && ((DataTable)cmbGroup.DataSource).Rows.Count > 0)
						cmbGroup.SelectedValue = 0;
				}
				else
				{
					if (cmbGroup.DataSource is DataTable && ((DataTable)cmbGroup.DataSource).Rows.Count > 0)
						cmbGroup.SelectedValue = reader.GetInt32(3);
				}

				chkActive.Checked = reader.GetBoolean(4);
				lblPasswordHint.Text = "Оставьте пустым, чтобы не менять пароль.";
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки пользователя:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}

		private void BtnOk_Click(object sender, EventArgs e)
		{
			var fullName = txtFullName.Text.Trim();
			var email = txtEmail.Text.Trim();
			var password = txtPassword.Text;

			if (fullName.Length == 0 || email.Length == 0)
			{
				MessageBox.Show("Заполните ФИО и Email.", "Проверка",
					MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			if (!_userId.HasValue && password.Length == 0)
			{
				MessageBox.Show("Для нового пользователя нужно задать пароль.",
					"Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			int roleId = Convert.ToInt32(cmbRole.SelectedValue);
			int groupValue = Convert.ToInt32(cmbGroup.SelectedValue);
			int? groupId = groupValue == 0 ? (int?)null : groupValue;

			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();

				if (!_userId.HasValue)
				{
					using var cmd = new SqlCommand(@"
INSERT INTO dbo.users(role_id, group_id, full_name, email, password_hash, is_active)
VALUES(@role, @group, @name, @email, @hash, @active);", conn);
					cmd.Parameters.Add("@role", SqlDbType.Int).Value = roleId;
					cmd.Parameters.Add("@group", SqlDbType.Int).Value = (object)groupId ?? DBNull.Value;
					cmd.Parameters.Add("@name", SqlDbType.NVarChar, 200).Value = fullName;
					cmd.Parameters.Add("@email", SqlDbType.NVarChar, 150).Value = email;
					cmd.Parameters.Add("@hash", SqlDbType.NVarChar, 255).Value = LoginForm.HashPassword(password);
					cmd.Parameters.Add("@active", SqlDbType.Bit).Value = chkActive.Checked;
					cmd.ExecuteNonQuery();
				}
				else
				{
					bool changePassword = password.Length > 0;
					var sql = changePassword
						? @"UPDATE dbo.users
                            SET role_id=@role, group_id=@group, full_name=@name, email=@email,
                                password_hash=@hash, is_active=@active
                            WHERE id=@id;"
						: @"UPDATE dbo.users
                            SET role_id=@role, group_id=@group, full_name=@name, email=@email,
                                is_active=@active
                            WHERE id=@id;";

					using var cmd = new SqlCommand(sql, conn);
					cmd.Parameters.Add("@role", SqlDbType.Int).Value = roleId;
					cmd.Parameters.Add("@group", SqlDbType.Int).Value = (object)groupId ?? DBNull.Value;
					cmd.Parameters.Add("@name", SqlDbType.NVarChar, 200).Value = fullName;
					cmd.Parameters.Add("@email", SqlDbType.NVarChar, 150).Value = email;
					cmd.Parameters.Add("@active", SqlDbType.Bit).Value = chkActive.Checked;
					cmd.Parameters.Add("@id", SqlDbType.Int).Value = _userId.Value;
					if (changePassword)
						cmd.Parameters.Add("@hash", SqlDbType.NVarChar, 255).Value = LoginForm.HashPassword(password);
					cmd.ExecuteNonQuery();
				}

				DialogResult = DialogResult.OK;
				Close();
			}
			catch (SqlException ex) when (ex.Number == 2627)
			{
				MessageBox.Show("Пользователь с таким Email уже существует.",
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка сохранения:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}
	}
}