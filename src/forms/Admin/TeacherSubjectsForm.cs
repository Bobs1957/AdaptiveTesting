using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace AdaptiveTesting
{
	public class TeacherSubjectsForm : Form
	{
		private readonly int _teacherId;
		private DataGridView dgv;
		private Button btnSave;

		public TeacherSubjectsForm(int teacherId)
		{
			_teacherId = teacherId;

			Text = "Закреплённые дисциплины преподавателя";
			StartPosition = FormStartPosition.CenterParent;
			ClientSize = new Size(560, 460);
			MinimumSize = new Size(480, 380);
			Font = new Font("Segoe UI", 9F);

			var lbl = new Label
			{
				Dock = DockStyle.Top,
				Height = 36,
				Padding = new Padding(10, 10, 10, 0),
				Font = new Font("Segoe UI", 10F, FontStyle.Bold)
			};

			dgv = new DataGridView
			{
				Dock = DockStyle.Fill,
				AllowUserToAddRows = false,
				AllowUserToDeleteRows = false,
				RowHeadersVisible = false,
				BackgroundColor = SystemColors.Window,
				AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
				AutoGenerateColumns = false,
				SelectionMode = DataGridViewSelectionMode.FullRowSelect,
				MultiSelect = false
			};
			dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "id", DataPropertyName = "id", Visible = false });
			dgv.Columns.Add(new DataGridViewCheckBoxColumn { Name = "assigned", DataPropertyName = "assigned", HeaderText = "Закреплена", FillWeight = 20 });
			dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "name", DataPropertyName = "name", HeaderText = "Дисциплина", ReadOnly = true, FillWeight = 60 });

			btnSave = new Button { Text = "Сохранить", Dock = DockStyle.Bottom, Height = 34 };
			btnSave.Click += BtnSave_Click;

			Controls.Add(dgv);
			Controls.Add(btnSave);
			Controls.Add(lbl);

			LoadInfo();
			LoadSubjects();
		}

		private void LoadInfo()
		{
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();
				using var cmd = new SqlCommand("SELECT full_name FROM dbo.users WHERE id = @id;", conn);
				cmd.Parameters.Add("@id", SqlDbType.Int).Value = _teacherId;
				var name = cmd.ExecuteScalar()?.ToString() ?? "";
				Controls.OfType<Label>().GetEnumerator().MoveNext();
				foreach (Control c in Controls)
					if (c is Label l) { l.Text = $"Преподаватель: {name}"; break; }
			}
			catch { }
		}

		private void LoadSubjects()
		{
			const string sql = @"
SELECT s.id, s.name,
       CAST(CASE WHEN EXISTS(
           SELECT 1 FROM dbo.teacher_subjects ts
           WHERE ts.user_id = @uid AND ts.subject_id = s.id
       ) THEN 1 ELSE 0 END AS BIT) AS assigned
FROM dbo.subjects s
ORDER BY s.name;";

			var dt = new DataTable();
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				using var da = new SqlDataAdapter(sql, conn);
				da.SelectCommand.Parameters.Add("@uid", SqlDbType.Int).Value = _teacherId;
				da.Fill(dt);
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки дисциплин:\n" + ex.Message);
				return;
			}
			dgv.DataSource = dt;
		}

		private void BtnSave_Click(object sender, EventArgs e)
		{
			if (dgv.DataSource is not DataTable dt) return;

			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();
				using var tx = conn.BeginTransaction();

				using (var del = new SqlCommand("DELETE FROM dbo.teacher_subjects WHERE user_id = @uid;", conn, tx))
				{
					del.Parameters.Add("@uid", SqlDbType.Int).Value = _teacherId;
					del.ExecuteNonQuery();
				}

				foreach (DataRow row in dt.Rows)
				{
					if (row["assigned"] is bool b && b)
					{
						using var ins = new SqlCommand(
							"INSERT INTO dbo.teacher_subjects(user_id, subject_id) VALUES(@uid, @sid);", conn, tx);
						ins.Parameters.Add("@uid", SqlDbType.Int).Value = _teacherId;
						ins.Parameters.Add("@sid", SqlDbType.Int).Value = Convert.ToInt32(row["id"]);
						ins.ExecuteNonQuery();
					}
				}

				tx.Commit();
				MessageBox.Show("Закрепление сохранено.", "Готово",
					MessageBoxButtons.OK, MessageBoxIcon.Information);
				DialogResult = DialogResult.OK;
				Close();
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка сохранения:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}
	}
}