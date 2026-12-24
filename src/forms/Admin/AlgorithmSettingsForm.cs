using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace AdaptiveTesting
{
	public class AlgorithmSettingsForm : Form
	{
		private NumericUpDown numInitial, numStep, numSlope, numMin, numMax;
		private Button btnOk, btnCancel;

		public AlgorithmSettingsForm()
		{
			Text = "Параметры адаптивного алгоритма";
			StartPosition = FormStartPosition.CenterParent;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ClientSize = new Size(420, 260);
			Font = new Font("Segoe UI", 9F);

			Controls.Add(new Label { Text = "Начальный уровень (ability):", AutoSize = true, Location = new Point(20, 20) });
			numInitial = Num(250, 17, 0, 1, 4, 0.05m);

			Controls.Add(new Label { Text = "Шаг изменения ability:", AutoSize = true, Location = new Point(20, 52) });
			numStep = Num(250, 49, 0.01m, 1, 4, 0.01m);

			Controls.Add(new Label { Text = "Крутизна логистической кривой:", AutoSize = true, Location = new Point(20, 84) });
			numSlope = Num(250, 81, 0.1m, 10, 2, 0.1m);

			Controls.Add(new Label { Text = "Минимальный ability:", AutoSize = true, Location = new Point(20, 116) });
			numMin = Num(250, 113, 0, 1, 4, 0.05m);

			Controls.Add(new Label { Text = "Максимальный ability:", AutoSize = true, Location = new Point(20, 148) });
			numMax = Num(250, 145, 0, 1, 4, 0.05m);

			btnOk = new Button { Text = "Сохранить", Location = new Point(200, 205), Width = 90, Height = 30 };
			btnOk.Click += BtnOk_Click;

			btnCancel = new Button
			{
				Text = "Отмена",
				Location = new Point(300, 205),
				Width = 90,
				Height = 30,
				DialogResult = DialogResult.Cancel
			};

			Controls.AddRange(new Control[]
			{
				numInitial, numStep, numSlope, numMin, numMax, btnOk, btnCancel
			});

			AcceptButton = btnOk;
			CancelButton = btnCancel;

			LoadSettings();
		}

		private static NumericUpDown Num(int x, int y, decimal min, decimal max, int decimals, decimal inc)
		{
			return new NumericUpDown
			{
				Location = new Point(x, y),
				Width = 140,
				Minimum = min,
				Maximum = max,
				DecimalPlaces = decimals,
				Increment = inc
			};
		}

		private void LoadSettings()
		{
			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();
				using var cmd = new SqlCommand(@"
SELECT initial_ability, ability_step, logistic_slope, min_ability, max_ability
FROM dbo.algorithm_settings WHERE id = 1;", conn);
				using var r = cmd.ExecuteReader();
				if (r.Read())
				{
					numInitial.Value = r.GetDecimal(0);
					numStep.Value = r.GetDecimal(1);
					numSlope.Value = r.GetDecimal(2);
					numMin.Value = r.GetDecimal(3);
					numMax.Value = r.GetDecimal(4);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("Ошибка загрузки параметров:\n" + ex.Message,
					"Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}

		private void BtnOk_Click(object sender, EventArgs e)
		{
			if (numMin.Value > numMax.Value)
			{
				MessageBox.Show("Минимальный ability не может быть больше максимального.",
					"Проверка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			try
			{
				using var conn = new SqlConnection(Db.ConnectionString);
				conn.Open();
				using var cmd = new SqlCommand(@"
UPDATE dbo.algorithm_settings
SET initial_ability = @init,
    ability_step    = @step,
    logistic_slope  = @slope,
    min_ability     = @min,
    max_ability     = @max
WHERE id = 1;", conn);
				cmd.Parameters.Add("@init", SqlDbType.Decimal).Value = numInitial.Value;
				cmd.Parameters.Add("@step", SqlDbType.Decimal).Value = numStep.Value;
				cmd.Parameters.Add("@slope", SqlDbType.Decimal).Value = numSlope.Value;
				cmd.Parameters.Add("@min", SqlDbType.Decimal).Value = numMin.Value;
				cmd.Parameters.Add("@max", SqlDbType.Decimal).Value = numMax.Value;
				cmd.ExecuteNonQuery();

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