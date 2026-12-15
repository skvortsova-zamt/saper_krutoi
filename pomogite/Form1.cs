using pomogite.pomogite;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace pomogite
{
    public partial class Form1 : Form
        {
            public Form1()
            {
                Text = "Сапёр — меню";
                Width = 400; Height = 350;
                StartPosition = FormStartPosition.CenterScreen;

                var novice = new Button { Text = "Новичок 9×9 (10)", Location = new Point(100, 20), Width = 200 };
                var amateur = new Button { Text = "Любитель 16×16 (40)", Location = new Point(100, 60), Width = 200 };
                var pro = new Button { Text = "Профессионал 30×16 (99)", Location = new Point(100, 100), Width = 200 };
                var campaign = new Button { Text = "Кампания (ромб/кольцо)", Location = new Point(100, 140), Width = 200 };
                var settings = new Button { Text = "Настройки", Location = new Point(100, 180), Width = 200 };
                var exit = new Button { Text = "Выход", Location = new Point(100, 220), Width = 200 };

                novice.Click += (s, e) => StartGame(GameSettings.CreatePreset("Новичок"));
                amateur.Click += (s, e) => StartGame(GameSettings.CreatePreset("Любитель"));
                pro.Click += (s, e) => StartGame(GameSettings.CreatePreset("Профессионал"));
                campaign.Click += (s, e) =>
                {
                    var st = new GameSettings { Width = 15, Height = 15, MineCount = 30, Shape = FieldShape.Diamond, IsCampaign = true, CampaignLevel = 1 };
                    StartGame(st);
                };
                settings.Click += (s, e) =>
                {
                    using (var sf = new SettingsForm(new GameSettings()))
                        if (sf.ShowDialog() == DialogResult.OK) StartGame(sf.Settings);
                };
                exit.Click += (s, e) => Close();

                Controls.AddRange(new Control[] { novice, amateur, pro, campaign, settings, exit });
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