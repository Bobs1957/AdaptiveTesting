using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace AdaptiveTesting
{
	public class AdminForm : Form
	{
		private TabControl tabs;
		private DataGridView dgvUsers, dgvGroups, dgvSubjects, dgvRoles;
		private TextBox txtUserSearch;
		private Label lblBackupResult;

		public AdminForm()
		{
			Text = "Администрирование — Система адаптивного тестирования";
			StartPosition = FormStartPosition.CenterScreen;
			ClientSize = new Size(1020, 640);
			MinimumSize = new Size(900, 560);
			Font = new Font("Segoe UI", 9F);

			// Меню
			var menu = new MenuStrip();
			var fileMenu = new ToolStripMenuItem("Файл");
			fileMenu.DropDownItems.Add("Выход", null, (s, e) => Close());
			menu.Items.Add(fileMenu);

			var helpMenu = new ToolStripMenuItem("Справка");
			helpMenu.DropDownItems.Add("О системе", null, (s, e) =>
				MessageBox.Show(
					"Система адаптивного тестирования знаний учащихся.\n" +
					"Раздел администратора.\n\n" +
					$"Пользователь: {AppSession.FullName}\nРоль: {AppSession.RoleCode}",
					"О системе", MessageBoxButtons.OK, MessageBoxIcon.Information));
			menu.Items.Add(helpMenu);
			MainMenuStrip = menu;
			Controls.Add(menu);

			// Вкладки
			tabs = new TabControl { Dock = DockStyle.Fill };
			tabs.TabPages.Add(BuildUsersTab());
			tabs.TabPages.Add(BuildGroupsTab());
			tabs.TabPages.Add(BuildSubjectsTab());
			tabs.TabPages.Add(BuildRolesTab());
			tabs.TabPages.Add(BuildBackupTab());
			tabs.TabPages.Add(BuildAlgorithmTab());
			Controls.Add(tabs);

			// Статус-бар
			var status = new StatusStrip();
			status.Items.Add(new ToolStripStatusLabel($"Пользователь: {AppSession.FullName}"));
			status.Items.Add(new ToolStripStatusLabel($"Роль: {AppSession.RoleCode}"));
			status.Items.Add(new ToolStripStatusLabel($"Email: {AppSession.Email}"));
			Controls.Add(status);

			LoadAll();
		}

		// ============================================================
		// Вкладка «Пользователи»
		// ============================================================
		private TabPage BuildUsersTab()
		{
			var page = new TabPage("Пользователи");

			var top = new FlowLayoutPanel
			{
				Dock = DockStyle.Top,
				Height = 42,
				Padding = new Padding(6),
				WrapContents = false
			};

			top.Controls.Add(new Label { Text = "Поиск:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });

			txtUserSearch = new TextBox { Width = 220 };
			txtUserSearch.TextChanged += (s, e) => LoadUsers();
			top.Controls.Add(txtUserSearch);

			var btnRefresh = new Button { Text = "Обновить", Width = 90 };
			btnRefresh.Click += (s, e) => LoadUsers();
			top.Controls.Add(btnRefresh);

			var btnAdd = new Button { Text = "Добавить", Width = 90 };
			btnAdd.Click += (s, e) => AddUser();
			top.Controls.Add(btnAdd);

			var btnEdit = new Button { Text = "Изменить", Width = 90 };
			btnEdit.Click += (s, e) => EditUser();
			top.Controls.Add(btnEdit);

			var btnDelete = new Button { Text = "Удалить", Width = 90 };
			btnDelete.Click += (s, e) => DeleteUser();
			top.Controls.Add(btnDelete);

			var btnTeacherSubjects = new Button { Text = "Дисциплины", Width = 100 };
			btnTeacherSubjects.Click += (s, e) => OpenTeacherSubjects();
			top.Controls.Add(btnTeacherSubjects);

			dgvUsers = BuildUsersGrid();
			dgvUsers.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditUser(); };

			page.Controls.Add(dgvUsers);
			page.Controls.Add(top);
			return page;
		}
		private void OpenTeacherSubjects()
		{
			if (dgvUsers.CurrentRow == null) return;

			var roleName = dgvUsers.CurrentRow.Cells["role_name"].Value?.ToString() ?? "";
			if (!string.Equals(roleName, "Преподаватель", StringComparison.OrdinalIgnoreCase))
			{
				MessageBox.Show("Дисциплины закрепляются только за пользователями с ролью «Преподаватель».",
					"Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}

			var id = Convert.ToInt32(dgvUsers.CurrentRow.Cells["id"].Value);
			using var f = new TeacherSubjectsForm(id);
			f.ShowDialog(this);
		}
		private TabPage BuildAlgorithmTab()
		{
			var page = new TabPage("Параметры алгоритма");

			var btnOpen = new Button
			{
				Text = "Настроить параметры адаптивного алгоритма",
				Location = new Point(20, 20),
				Width = 360,
				Height = 34
			};
			btnOpen.Click += (s, e) =>
			{
				using var f = new AlgorithmSettingsForm();
				f.ShowDialog(this);
			};

			var hint = new Label
			{
				Location = new Point(20, 65),
				Size = new Size(700, 60),
				ForeColor = SystemColors.GrayText,
				Text = "Здесь задаются начальный уровень подготовленности, шаг пересчёта ability, " +
					   "крутизна логистической модели Раша и границы шкалы [0.0; 1.0], " +
					   "используемые при проведении адаптивных тестовых сессий."
			};

			page.Controls.Add(btnOpen);
			page.Controls.Add(hint);
			return page;
		}
		private DataGridView BuildUsersGrid()
		{
			var g = new DataGridView
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				AllowUserToAddRows = false,
				AllowUserToDeleteRows = false,
				SelectionMode = DataGridViewSelectionMode.FullRowSelect,
				MultiSelect = false,
				AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
				RowHeadersVisible = false,
				BackgroundColor = SystemColors.Window,
				AutoGenerateColumns = false
			};

			g.Columns.Add(new DataGridViewTextBoxColumn { Name = "id", DataPropertyName = "id", Visible = false });
			g.Columns.Add(new DataGridViewTextBoxColumn { Name = "full_name", DataPropertyName = "full_name", HeaderText = "ФИО", FillWeight = 30 });
			g.Columns.Add(new DataGridViewTextBoxColumn { Name = "email", DataPropertyName = "email", HeaderText = "Email", FillWeight = 25 });
			g.Columns.Add(new DataGridViewTextBoxColumn { Name = "role_name", DataPropertyName = "role_name", HeaderText = "Роль", FillWeight = 15 });
			g.Columns.Add(new DataGridViewTextBoxColumn { Name = "group_name", DataPropertyName = "group_name", HeaderText = "Группа", FillWeight = 15 });
			g.Columns.Add(new DataGridViewCheckBoxColumn { Name = "is_active", DataPropertyName = "is_active", HeaderText = "Активен", FillWeight = 15 });
			return g;
		}

		private void LoadUsers()
		{
			const string sql = @"
SELECT u.id,
       u.full_name,
       u.email,
       r.name AS role_name,
       ISNULL(g.name, N'') AS group_name,
       u.is_active
FROM dbo.users u
JOIN dbo.roles r ON r.id = u.role_id
LEFT JOIN dbo.study_groups g ON g.id = u.group_id
WHERE (@q = N''
       OR u.full_name LIKE N'%' + @q + N'%'
       OR u.email     LIKE N'%' + @q + N'%')
ORDER BY u.id;";

			var dt = new DataTable();
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				using var da = new SqlDataAdapter(sql, conn);
				da.SelectCommand.Parameters.Add("@q", SqlDbType.NVarChar, 150)
					.Value = (txtUserSearch?.Text ?? string.Empty).Trim();
				da.Fill(dt);
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки пользователей:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			dgvUsers.DataSource = dt;
		}

		private void AddUser()
		{
			using var dlg = new UserEditForm(null);
			if (dlg.ShowDialog(this) == DialogResult.OK)
			{
				LoadUsers();
				LoadRoles();
			}
		}

		private void EditUser()
		{
			if (dgvUsers.CurrentRow == null) return;
			var id = Convert.ToInt32(dgvUsers.CurrentRow.Cells["id"].Value);
			using var dlg = new UserEditForm(id);
			if (dlg.ShowDialog(this) == DialogResult.OK)
			{
				LoadUsers();
				LoadRoles();
			}
		}

		private void DeleteUser()
		{
			if (dgvUsers.CurrentRow == null) return;
			var id = Convert.ToInt32(dgvUsers.CurrentRow.Cells["id"].Value);
			var name = dgvUsers.CurrentRow.Cells["full_name"].Value?.ToString() ?? "";

			if (MessageBox.Show(
					$"Удалить пользователя «{name}»?\n\n" +
					"Если у него есть история тестовых сессий, он будет деактивирован.",
					"Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
				!= DialogResult.Yes)
				return;

			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();
				using (var cmd = new SqlCommand("DELETE FROM dbo.users WHERE id = @id", conn))
				{
					cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
					cmd.ExecuteNonQuery();
				}
			}
			catch (SqlException ex) when (ex.Number == 547)
			{
				try
				{
					using var conn = new SqlConnection(Db.ConnectionString);
					conn.Open();
					using (var cmd = new SqlCommand("UPDATE dbo.users SET is_active = 0 WHERE id = @id", conn))
					{
						cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
						cmd.ExecuteNonQuery();
					}
					MessageBox.Show("Пользователь деактивирован (у него есть история сессий).",
						"Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
				}
				catch (Exception ex2)
				{
					MessageBox.Show("Ошибка деактивации:\n" + ex2.Message,
						"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка удаления:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}

			LoadUsers();
		}

		// ============================================================
		// Вкладка «Группы»
		// ============================================================
		private TabPage BuildGroupsTab()
		{
			var page = new TabPage("Учебные группы");

			var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6), WrapContents = false };
			var btnAdd = new Button { Text = "Добавить", Width = 90 };
			btnAdd.Click += (s, e) => AddGroup();
			var btnEdit = new Button { Text = "Переименовать", Width = 110 };
			btnEdit.Click += (s, e) => EditGroup();
			var btnDel = new Button { Text = "Удалить", Width = 90 };
			btnDel.Click += (s, e) => DeleteGroup();
			var btnRefresh = new Button { Text = "Обновить", Width = 90 };
			btnRefresh.Click += (s, e) => LoadGroups();
			top.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDel, btnRefresh });

			dgvGroups = new DataGridView
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				AllowUserToAddRows = false,
				AllowUserToDeleteRows = false,
				SelectionMode = DataGridViewSelectionMode.FullRowSelect,
				MultiSelect = false,
				AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
				RowHeadersVisible = false,
				BackgroundColor = SystemColors.Window,
				AutoGenerateColumns = false
			};
			dgvGroups.Columns.Add(new DataGridViewTextBoxColumn { Name = "id", DataPropertyName = "id", Visible = false });
			dgvGroups.Columns.Add(new DataGridViewTextBoxColumn { Name = "name", DataPropertyName = "name", HeaderText = "Название" });
			dgvGroups.Columns.Add(new DataGridViewTextBoxColumn { Name = "user_count", DataPropertyName = "user_count", HeaderText = "Пользователей", FillWeight = 25 });
			dgvGroups.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditGroup(); };

			page.Controls.Add(dgvGroups);
			page.Controls.Add(top);
			return page;
		}

		private void LoadGroups()
		{
			const string sql = @"
SELECT g.id, g.name,
       (SELECT COUNT(*) FROM dbo.users u WHERE u.group_id = g.id) AS user_count
FROM dbo.study_groups g
ORDER BY g.name;";

			var dt = new DataTable();
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				using var da = new SqlDataAdapter(sql, conn);
				da.Fill(dt);
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки групп:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			dgvGroups.DataSource = dt;
		}

		private void AddGroup()
		{
			using var dlg = new InputBoxForm("Новая группа", "Введите название учебной группы:");
			if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
			Execute("INSERT INTO dbo.study_groups(name) VALUES(@name);", ("@name", dlg.Value));
			LoadGroups();
		}

		private void EditGroup()
		{
			if (dgvGroups.CurrentRow == null) return;
			var id = Convert.ToInt32(dgvGroups.CurrentRow.Cells["id"].Value);
			var name = dgvGroups.CurrentRow.Cells["name"].Value?.ToString() ?? "";
			using var dlg = new InputBoxForm("Переименование группы", "Новое название:", name);
			if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
			Execute("UPDATE dbo.study_groups SET name = @name WHERE id = @id;",
				("@name", dlg.Value), ("@id", id));
			LoadGroups();
		}

		private void DeleteGroup()
		{
			if (dgvGroups.CurrentRow == null) return;
			var id = Convert.ToInt32(dgvGroups.CurrentRow.Cells["id"].Value);
			var name = dgvGroups.CurrentRow.Cells["name"].Value?.ToString() ?? "";
			if (MessageBox.Show($"Удалить группу «{name}»?", "Подтверждение",
					MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

			try
			{
				Execute("DELETE FROM dbo.study_groups WHERE id = @id;", ("@id", id));
			}
			catch (SqlException ex) when (ex.Number == 547)
			{
				MessageBox.Show("Нельзя удалить группу: к ней привязаны пользователи.",
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			LoadGroups();
		}

		// ============================================================
		// Вкладка «Дисциплины»
		// ============================================================
		private TabPage BuildSubjectsTab()
		{
			var page = new TabPage("Дисциплины");

			var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6), WrapContents = false };
			var btnAdd = new Button { Text = "Добавить", Width = 90 };
			btnAdd.Click += (s, e) => AddSubject();
			var btnEdit = new Button { Text = "Переименовать", Width = 110 };
			btnEdit.Click += (s, e) => EditSubject();
			var btnDel = new Button { Text = "Удалить", Width = 90 };
			btnDel.Click += (s, e) => DeleteSubject();
			var btnRefresh = new Button { Text = "Обновить", Width = 90 };
			btnRefresh.Click += (s, e) => LoadSubjects();
			top.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDel, btnRefresh });

			dgvSubjects = new DataGridView
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				AllowUserToAddRows = false,
				AllowUserToDeleteRows = false,
				SelectionMode = DataGridViewSelectionMode.FullRowSelect,
				MultiSelect = false,
				AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
				RowHeadersVisible = false,
				BackgroundColor = SystemColors.Window,
				AutoGenerateColumns = false
			};
			dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn { Name = "id", DataPropertyName = "id", Visible = false });
			dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn { Name = "name", DataPropertyName = "name", HeaderText = "Название" });
			dgvSubjects.Columns.Add(new DataGridViewTextBoxColumn { Name = "test_count", DataPropertyName = "test_count", HeaderText = "Тестов", FillWeight = 25 });
			dgvSubjects.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditSubject(); };

			page.Controls.Add(dgvSubjects);
			page.Controls.Add(top);
			return page;
		}

		private void LoadSubjects()
		{
			const string sql = @"SELECT s.id, s.name
FROM dbo.subjects s
WHERE EXISTS (
    SELECT 1 FROM dbo.teacher_subjects ts
    WHERE ts.user_id = @uid AND ts.subject_id = s.id
)
ORDER BY s.name;";

			var dt = new DataTable();
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				using var da = new SqlDataAdapter(sql, conn);
				da.Fill(dt);
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки дисциплин:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			dgvSubjects.DataSource = dt;
		}

		private void AddSubject()
		{
			using var dlg = new InputBoxForm("Новая дисциплина", "Введите название дисциплины:");
			if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
			Execute("INSERT INTO dbo.subjects(name) VALUES(@name);", ("@name", dlg.Value));
			LoadSubjects();
		}

		private void EditSubject()
		{
			if (dgvSubjects.CurrentRow == null) return;
			var id = Convert.ToInt32(dgvSubjects.CurrentRow.Cells["id"].Value);
			var name = dgvSubjects.CurrentRow.Cells["name"].Value?.ToString() ?? "";
			using var dlg = new InputBoxForm("Переименование дисциплины", "Новое название:", name);
			if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
			Execute("UPDATE dbo.subjects SET name = @name WHERE id = @id;",
				("@name", dlg.Value), ("@id", id));
			LoadSubjects();
		}

		private void DeleteSubject()
		{
			if (dgvSubjects.CurrentRow == null) return;
			var id = Convert.ToInt32(dgvSubjects.CurrentRow.Cells["id"].Value);
			var name = dgvSubjects.CurrentRow.Cells["name"].Value?.ToString() ?? "";
			if (MessageBox.Show($"Удалить дисциплину «{name}»?", "Подтверждение",
					MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

			try
			{
				Execute("DELETE FROM dbo.subjects WHERE id = @id;", ("@id", id));
			}
			catch (SqlException ex) when (ex.Number == 547)
			{
				MessageBox.Show("Нельзя удалить дисциплину: к ней привязаны тесты.",
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			LoadSubjects();
		}

		// ============================================================
		// Вкладка «Роли» (просмотр)
		// ============================================================
		private TabPage BuildRolesTab()
		{
			var page = new TabPage("Роли");

			dgvRoles = new DataGridView
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				AllowUserToAddRows = false,
				AllowUserToDeleteRows = false,
				SelectionMode = DataGridViewSelectionMode.FullRowSelect,
				MultiSelect = false,
				AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
				RowHeadersVisible = false,
				BackgroundColor = SystemColors.Window,
				AutoGenerateColumns = false
			};
			dgvRoles.Columns.Add(new DataGridViewTextBoxColumn { Name = "id", DataPropertyName = "id", Visible = false });
			dgvRoles.Columns.Add(new DataGridViewTextBoxColumn { Name = "code", DataPropertyName = "code", HeaderText = "Код", FillWeight = 20 });
			dgvRoles.Columns.Add(new DataGridViewTextBoxColumn { Name = "name", DataPropertyName = "name", HeaderText = "Название", FillWeight = 40 });
			dgvRoles.Columns.Add(new DataGridViewTextBoxColumn { Name = "user_count", DataPropertyName = "user_count", HeaderText = "Пользователей", FillWeight = 25 });

			var hint = new Label
			{
				Text = "Справочник ролей заполняется миграцией БД и не редактируется из интерфейса.",
				Dock = DockStyle.Bottom,
				Height = 24,
				Padding = new Padding(8, 4, 8, 4),
				ForeColor = SystemColors.GrayText
			};

			page.Controls.Add(dgvRoles);
			page.Controls.Add(hint);
			return page;
		}

		private void LoadRoles()
		{
			const string sql = @"
SELECT r.id, r.code, r.name,
       (SELECT COUNT(*) FROM dbo.users u WHERE u.role_id = r.id) AS user_count
FROM dbo.roles r
ORDER BY r.name;";

			var dt = new DataTable();
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				using var da = new SqlDataAdapter(sql, conn);
				da.Fill(dt);
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки ролей:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			dgvRoles.DataSource = dt;
		}

		// ============================================================
		// Вкладка «Резервная копия»
		// ============================================================
		private TabPage BuildBackupTab()
		{
			var page = new TabPage("Резервная копия");

			var btnBackup = new Button
			{
				Text = "Создать резервную копию БД",
				Location = new Point(20, 20),
				Width = 240,
				Height = 32
			};
			btnBackup.Click += (s, e) => DoBackup();

			lblBackupResult = new Label
			{
				Location = new Point(20, 70),
				Size = new Size(940, 120),
				AutoSize = false,
				BorderStyle = BorderStyle.FixedSingle,
				Padding = new Padding(8),
				Text = "Резервная копия ещё не создавалась."
			};

			page.Controls.Add(btnBackup);
			page.Controls.Add(lblBackupResult);
			return page;
		}

		private void DoBackup()
		{
			lblBackupResult.ForeColor = SystemColors.ControlText;
			lblBackupResult.Text = "Выполняется резервное копирование...";
			Application.DoEvents();

			try
			{
				string dir = null;
				using (var conn = new SqlConnection(Db.ConnectionString))
				{
					conn.Open();
					using var cmd = new SqlCommand(
						"SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500));", conn);
					var val = cmd.ExecuteScalar();
					if (val != null && val != DBNull.Value)
						dir = val.ToString();
				}

				if (string.IsNullOrWhiteSpace(dir))
				{
					dir = System.IO.Path.Combine(
						Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
						"AdaptiveTestingBackups");
					System.IO.Directory.CreateDirectory(dir);
				}

				var file = System.IO.Path.Combine(dir,
					$"AdaptiveTestingDB_{DateTime.Now:yyyyMMdd_HHmmss}.bak");

				using var conn2 = new SqlConnection(Db.ConnectionString);
				conn2.Open();
				using var cmd2 = new SqlCommand(
					"BACKUP DATABASE AdaptiveTestingDB TO DISK = @path " +
					"WITH FORMAT, INIT, NAME = @name;", conn2);
				cmd2.Parameters.Add("@path", SqlDbType.NVarChar, 500).Value = file;
				cmd2.Parameters.Add("@name", SqlDbType.NVarChar, 200).Value = "AdaptiveTestingDB";
				cmd2.ExecuteNonQuery();

				lblBackupResult.ForeColor = Color.DarkGreen;
				lblBackupResult.Text = "Резервная копия создана:\n" + file;
			}
			catch (Exception ex)
			{
				lblBackupResult.ForeColor = Color.DarkRed;
				lblBackupResult.Text =
					"Не удалось создать резервную копию:\n" + ex.Message +
					"\n\nПроверьте права службы SQL Server на папку назначения.";
			}
		}

		// ============================================================
		// Вспомогательное
		// ============================================================
		private void LoadAll()
		{
			LoadUsers();
			LoadGroups();
			LoadSubjects();
			LoadRoles();
		}

		private void Execute(string sql, params (string name, object value)[] parameters)
		{
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();
				using var cmd = new SqlCommand(sql, conn);
				foreach (var p in parameters)
					cmd.Parameters.AddWithValue(p.name, p.value ?? DBNull.Value);
				cmd.ExecuteNonQuery();
			}
			catch (SqlException ex) when (ex.Number == 2627)
			{
				MessageBox.Show("Такое значение уже существует (нарушена уникальность).",
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка выполнения операции:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}
	}
}