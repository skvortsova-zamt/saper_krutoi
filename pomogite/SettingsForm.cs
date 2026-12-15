using pomogite.pomogite;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Net.Mime.MediaTypeNames;

namespace pomogite
{
    /// <summary>
    /// Форма пользовательских настроек.
    /// </summary>
    public partial class SettingsForm : Form
    {
        public GameSettings Settings { get; private set; }

        private NumericUpDown _widthNum, _heightNum, _minesNum;
        private CheckBox _hintsCheck, _questionCheck;
        private ComboBox _shapeCombo;
        private TrackBar _volumeTrack;

        public SettingsForm(GameSettings current)
        {
            Settings = current ?? new GameSettings();
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "Настройки";
            Width = 420;
            Height = 420;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(45, 45, 48);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            int y = 20;
            int labelX = 20, controlX = 210, controlW = 160;

            // Ширина
            Controls.Add(new Label { Text = "Ширина поля (5–50):", Location = new Point(labelX, y), AutoSize = true });
            _widthNum = new NumericUpDown { Minimum = 5, Maximum = 50, Value = Settings.Width, Location = new Point(controlX, y - 2), Width = controlW };
            Controls.Add(_widthNum);
            y += 40;

            // Высота
            Controls.Add(new Label { Text = "Высота поля (5–30):", Location = new Point(labelX, y), AutoSize = true });
            _heightNum = new NumericUpDown { Minimum = 5, Maximum = 30, Value = Settings.Height, Location = new Point(controlX, y - 2), Width = controlW };
            Controls.Add(_heightNum);
            y += 40;

            // Мины
            Controls.Add(new Label { Text = "Количество мин:", Location = new Point(labelX, y), AutoSize = true });
            _minesNum = new NumericUpDown { Minimum = 1, Maximum = 500, Value = Settings.MineCount, Location = new Point(controlX, y - 2), Width = controlW };
            Controls.Add(_minesNum);
            y += 45;

            // Подсказки
            _hintsCheck = new CheckBox { Text = "Подсказки", Checked = Settings.EnableHints, Location = new Point(labelX, y), AutoSize = true, ForeColor = Color.White };
            Controls.Add(_hintsCheck);
            y += 30;

            // Знак вопроса
            _questionCheck = new CheckBox { Text = "Знак вопроса", Checked = Settings.EnableQuestion, Location = new Point(labelX, y), AutoSize = true, ForeColor = Color.White };
            Controls.Add(_questionCheck);
            y += 40;

            // Форма поля
            Controls.Add(new Label { Text = "Форма поля:", Location = new Point(labelX, y), AutoSize = true });
            _shapeCombo = new ComboBox { Location = new Point(controlX, y - 2), Width = controlW, DropDownStyle = ComboBoxStyle.DropDownList };
            _shapeCombo.Items.AddRange(new object[] { "Прямоугольник", "Ромб", "Кольцо" });
            _shapeCombo.SelectedIndex = (int)Settings.Shape;
            Controls.Add(_shapeCombo);
            y += 45;

            // Громкость
            Controls.Add(new Label { Text = "Громкость звука:", Location = new Point(labelX, y), AutoSize = true });
            _volumeTrack = new TrackBar { Minimum = 0, Maximum = 100, Value = Settings.Volume, Location = new Point(controlX, y - 5), Width = controlW, TickStyle = TickStyle.None };
            Controls.Add(_volumeTrack);
            y += 50;

            // Кнопки
            var ok = new Button { Text = "OK", Location = new Point(labelX, y), Width = 100, Height = 32, BackColor = Color.FromArgb(0, 122, 204), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            ok.FlatAppearance.BorderSize = 0;
            var cancel = new Button { Text = "Отмена", Location = new Point(labelX + 120, y), Width = 100, Height = 32, BackColor = Color.FromArgb(70, 70, 74), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            cancel.FlatAppearance.BorderSize = 0;

            ok.Click += (s, e) =>
            {
                try
                {
                    Settings.Width = (int)_widthNum.Value;
                    Settings.Height = (int)_heightNum.Value;
                    Settings.MineCount = (int)_minesNum.Value;
                    Settings.EnableHints = _hintsCheck.Checked;
                    Settings.EnableQuestion = _questionCheck.Checked;
                    Settings.Shape = (FieldShape)_shapeCombo.SelectedIndex;
                    Settings.Volume = _volumeTrack.Value;
                    Settings.Validate();
                    DialogResult = DialogResult.OK;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                }
            };
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; };

            Controls.Add(ok);
        }
    }
}
