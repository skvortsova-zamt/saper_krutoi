using pomogite.pomogite;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace pomogite
{
    /// <summary>
    /// Стартовая форма выбора режима.
    /// </summary>
    public partial class Form1 : Form
    {
        public Form1()
        {
            Text = "Сапёр — меню";
            Width = 440;
            Height = 560;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(25, 25, 28);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 11F);

            // Картинка (рисуется программно)
            var logoBox = new PictureBox
            {
                Width = 120,
                Height = 120,
                Location = new Point((ClientSize.Width - 120) / 2, 25),
                BackColor = Color.Transparent,
                Image = CreateLogo()
            };
            Controls.Add(logoBox);

            // Заголовок
            var title = new Label
            {
                Text = "САПЁР",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 150),
                Width = ClientSize.Width,
                Height = 45,
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 200, 60)
            };
            Controls.Add(title);

            // Кнопки (все по центру)
            int btnW = 280;
            int btnH = 44;
            int startX = (ClientSize.Width - btnW) / 2;
            int y = 215;
            int step = 56;

            AddButton("Новичок 9×9 (10)", startX, y, Color.FromArgb(0, 122, 204),
                () => StartGame(GameSettings.CreatePreset("Новичок")));
            y += step;

            AddButton("Любитель 16×16 (40)", startX, y, Color.FromArgb(0, 122, 204),
                () => StartGame(GameSettings.CreatePreset("Любитель")));
            y += step;

            AddButton("Профессионал 30×16 (99)", startX, y, Color.FromArgb(0, 122, 204),
                () => StartGame(GameSettings.CreatePreset("Профессионал")));
            y += step;

            AddButton("Кампания (ромб/кольцо)", startX, y, Color.FromArgb(140, 80, 200), () =>
            {
                var st = new GameSettings
                {
                    Width = 15,
                    Height = 15,
                    MineCount = 30,
                    Shape = FieldShape.Diamond,
                    IsCampaign = true,
                    CampaignLevel = 1
                };
                StartGame(st);
            });
            y += step;

            AddButton("Настройки", startX, y, Color.FromArgb(70, 70, 80), () =>
            {
                using (var sf = new SettingsForm(new GameSettings()))
                    if (sf.ShowDialog() == DialogResult.OK)
                        StartGame(sf.Settings);
            });
            y += step;

            AddButton("Выход", startX, y, Color.FromArgb(180, 50, 50), () => Close());
        }

        /// <summary>
        /// Рисует картинку-логотип (бомбу) программно, без внешних файлов.
        /// </summary>
        private Bitmap CreateLogo()
        {
            var bmp = new Bitmap(120, 120);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Тень
                using (var shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
                    g.FillEllipse(shadow, 20, 35, 85, 85);

                // Сама бомба (тёмный шар с бликом)
                using (var body = new LinearGradientBrush(
                    new Rectangle(15, 25, 80, 80),
                    Color.FromArgb(80, 80, 90),
                    Color.FromArgb(20, 20, 25),
                    45f))
                    g.FillEllipse(body, 15, 25, 80, 80);

                // Блик
                using (var highlight = new SolidBrush(Color.FromArgb(140, 255, 255, 255)))
                    g.FillEllipse(highlight, 30, 40, 22, 16);

                // Фитиль
                using (var pen = new Pen(Color.FromArgb(200, 200, 200), 4))
                {
                    g.DrawCurve(pen, new[]
                    {
                        new Point(70, 30),
                        new Point(82, 18),
                        new Point(95, 22)
                    });
                }

                // Искра
                g.FillEllipse(Brushes.Orange, 93, 14, 12, 12);
                g.FillEllipse(Brushes.Yellow, 97, 18, 6, 6);

                // Крестик на бомбе (символ мины)
                using (var pen = new Pen(Color.FromArgb(220, 255, 255, 255), 3))
                {
                    g.DrawLine(pen, 45, 55, 65, 75);
                    g.DrawLine(pen, 65, 55, 45, 75);
                }
            }
            return bmp;
        }

        /// <summary>
        /// Создаёт кнопку меню.
        /// </summary>
        private void AddButton(string text, int x, int y, Color backColor, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Width = 280,
                Height = 44,
                Location = new Point(x, y),
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => onClick();
            Controls.Add(btn);
        }

        private void StartGame(GameSettings settings)
        {
            try
            {
                settings.Validate();
                using (var mf = new MainForm(settings)) mf.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}