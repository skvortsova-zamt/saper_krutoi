using pomogite.pomogite;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace pomogite
{
    /// <summary>
    /// Главная форма игры «Сапёр».
    /// </summary>
    public partial class MainForm : Form
    {
        private Board _board;
        private GameSettings _settings;
        private Timer _gameTimer;
        private Timer _animTimer;
        private int _seconds;

        private Panel _boardPanel;
        private Label _mineLabel;
        private Label _timeLabel;
        private PictureBox _smileyBox;
        private Button _fullScreenButton;
        private Button _backButton;

        private Label _volumeLabel;
        private TrackBar _volumeTrack;

        private Panel _overlayPanel;
        private Label _overlayTitle;
        private Button _overlayButton;

        private bool _exploding;
        private int _explodeIndex;

        private Cell _pressedCell;
        private float _pressProgress;
        private SoundManager _sound;

        private FormBorderStyle _prevBorderStyle;
        private FormWindowState _prevWindowState;
        private bool _isFullScreen;

        [DllImport("winmm.dll")]
        private static extern int waveOutSetVolume(IntPtr hwo, uint dwVolume);

        public MainForm(GameSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            InitializeComponent();
            InitializeGame();
            LoadWindowIcon();
        }

        private void LoadWindowIcon()
        {
            try
            {
                string iconPath = Path.Combine(Application.StartupPath, "icons", "app.ico");
                if (File.Exists(iconPath))
                    Icon = new Icon(iconPath);
            }
            catch { }
        }

        private void InitializeComponent()
        {
            Text = "Сапёр";
            Width = 900;
            Height = 650;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            BackColor = Color.FromArgb(45, 45, 48);
            Font = new Font("Segoe UI", 10F);
            FormBorderStyle = FormBorderStyle.Sizable;
            Icon = CreateAppIcon();

            KeyDown += MainForm_KeyDown;
            Resize += MainForm_Resize;

            // Верхняя панель
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(35, 35, 38)
            };

            _mineLabel = new Label
            {
                Text = "Мин: 0",
                AutoSize = true,
                Location = new Point(15, 10),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White
            };

            _timeLabel = new Label
            {
                Text = "00:00",
                AutoSize = true,
                Location = new Point(150, 10),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White
            };

            _volumeLabel = new Label
            {
                Text = "Громк: 50",
                AutoSize = true,
                Location = new Point(260, 12),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.White
            };

            _volumeTrack = new TrackBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = _settings.Volume,
                Width = 90,
                Height = 30,
                TickStyle = TickStyle.None,
                BackColor = Color.FromArgb(35, 35, 38)
            };
            _volumeTrack.ValueChanged += VolumeTrack_ValueChanged;

            _smileyBox = new PictureBox
            {
                Width = 40,
                Height = 40,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Image = CreateSmiley(40),
                Cursor = Cursors.Hand
            };
            _smileyBox.Click += SmileyButton_Click;

            _fullScreenButton = new Button
            {
                Text = "Во весь экран",
                Width = 130,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _fullScreenButton.FlatAppearance.BorderSize = 0;
            _fullScreenButton.Click += FullScreenButton_Click;

            _backButton = new Button
            {
                Text = "В меню",
                Width = 110,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _backButton.FlatAppearance.BorderSize = 0;
            _backButton.Click += BackButton_Click;

            topPanel.Controls.AddRange(new Control[]
            {
                _mineLabel, _timeLabel, _volumeLabel, _volumeTrack,
                _smileyBox, _fullScreenButton, _backButton
            });

            topPanel.Resize += (s, e) =>
            {
                // Кнопки справа
                _backButton.Location = new Point(topPanel.Width - _backButton.Width - 10, 6);
                _fullScreenButton.Location = new Point(_backButton.Left - _fullScreenButton.Width - 10, 6);

                // Громкость всегда слева
                _volumeLabel.Location = new Point(260, 12);
                _volumeTrack.Location = new Point(370, 10);

                // Смайлик — по центру, но не левее правого края ползунка + 25px
                int centerX = (topPanel.Width - _smileyBox.Width) / 2;
                int minX = _volumeTrack.Right + 25;
                int smileyX = Math.Max(centerX, minX);

                // И не заезжает на кнопки справа
                int maxX = _fullScreenButton.Left - _smileyBox.Width - 15;
                if (smileyX > maxX) smileyX = Math.Max(minX, maxX);

                _smileyBox.Location = new Point(
                    smileyX,
                    (topPanel.Height - _smileyBox.Height) / 2);
            };

            // Игровая панель
            _boardPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(30, 30, 30)
            };

            typeof(Panel).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(_boardPanel, true, null);

            _boardPanel.Paint += BoardPanel_Paint;
            _boardPanel.MouseClick += BoardPanel_MouseClick;
            _boardPanel.MouseDown += BoardPanel_MouseDown;
            _boardPanel.MouseMove += BoardPanel_MouseMove;
            _boardPanel.MouseUp += BoardPanel_MouseUp;
            _boardPanel.Resize += (s, e) => _boardPanel.Invalidate();

            Controls.Add(_boardPanel);
            Controls.Add(topPanel);

            // Нижняя плашка результата
            _overlayPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 90,
                BackColor = Color.FromArgb(220, 20, 20, 30),
                Visible = false
            };

            _overlayTitle = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Left,
                Width = 400,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 200, 60)
            };

            _overlayButton = new Button
            {
                Text = "Играть заново",
                Width = 200,
                Height = 46,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 122, 204),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold)
            };
            _overlayButton.FlatAppearance.BorderSize = 0;
            _overlayButton.Click += (s, e) =>
            {
                _overlayPanel.Visible = false;
                InitializeGame();
            };

            _overlayPanel.Controls.Add(_overlayButton);
            _overlayPanel.Controls.Add(_overlayTitle);
            _overlayPanel.Resize += (s, e) =>
            {
                _overlayButton.Location = new Point(
                    _overlayPanel.Width - _overlayButton.Width - 30,
                    (_overlayPanel.Height - _overlayButton.Height) / 2);
            };

            Controls.Add(_overlayPanel);
            _overlayPanel.BringToFront();

            _gameTimer = new Timer { Interval = 1000 };
            _gameTimer.Tick += GameTimer_Tick;

            _animTimer = new Timer { Interval = 40 };
            _animTimer.Tick += AnimTimer_Tick;
        }

        private void ShowOverlay(string title, Color color)
        {
            _overlayTitle.Text = title;
            _overlayTitle.ForeColor = color;
            _overlayPanel.Visible = true;
            _overlayPanel.BringToFront();
        }

        private void VolumeTrack_ValueChanged(object sender, EventArgs e)
        {
            _settings.Volume = _volumeTrack.Value;
            _volumeLabel.Text = $"Громк: {_settings.Volume}";
            if (_sound != null) _sound.Volume = _settings.Volume;
            ApplyVolume();
        }

        private Icon CreateAppIcon()
        {
            var bmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.FillEllipse(Brushes.Black, 6, 8, 20, 20);
                g.FillEllipse(Brushes.Gray, 10, 12, 6, 5);
                using (var pen = new Pen(Color.Gray, 2))
                    g.DrawLine(pen, 20, 9, 25, 4);
                g.FillEllipse(Brushes.Orange, 23, 2, 6, 6);
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        private Bitmap CreateSmiley(int size, bool dead = false, bool win = false)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (var b = new SolidBrush(Color.FromArgb(255, 210, 60)))
                    g.FillEllipse(b, 2, 2, size - 4, size - 4);
                using (var pen = new Pen(Color.FromArgb(180, 140, 0), 2))
                    g.DrawEllipse(pen, 2, 2, size - 4, size - 4);

                int cx = size / 2;
                int eyeY = size * 35 / 100;
                int eyeDx = size * 18 / 100;

                if (dead)
                {
                    using (var pen = new Pen(Color.Black, 2))
                    {
                        int e = size * 10 / 100;
                        g.DrawLine(pen, cx - eyeDx - e, eyeY - e, cx - eyeDx + e, eyeY + e);
                        g.DrawLine(pen, cx - eyeDx + e, eyeY - e, cx - eyeDx - e, eyeY + e);
                        g.DrawLine(pen, cx + eyeDx - e, eyeY - e, cx + eyeDx + e, eyeY + e);
                        g.DrawLine(pen, cx + eyeDx + e, eyeY - e, cx + eyeDx - e, eyeY + e);
                    }
                    using (var pen = new Pen(Color.Black, 2))
                        g.DrawArc(pen, size * 25 / 100, size * 55 / 100,
                            size * 50 / 100, size * 25 / 100, 200, 140);
                }
                else if (win)
                {
                    using (var b = new SolidBrush(Color.Black))
                    {
                        int r = size * 7 / 100;
                        g.FillEllipse(b, cx - eyeDx - r, eyeY - r, r * 2, r * 2);
                        g.FillEllipse(b, cx + eyeDx - r, eyeY - r, r * 2, r * 2);
                    }
                    using (var pen = new Pen(Color.Black, 2))
                        g.DrawArc(pen, size * 25 / 100, size * 40 / 100,
                            size * 50 / 100, size * 30 / 100, 20, 140);
                }
                else
                {
                    using (var b = new SolidBrush(Color.Black))
                    {
                        int r = size * 7 / 100;
                        g.FillEllipse(b, cx - eyeDx - r, eyeY - r, r * 2, r * 2);
                        g.FillEllipse(b, cx + eyeDx - r, eyeY - r, r * 2, r * 2);
                    }
                    using (var pen = new Pen(Color.Black, 2))
                        g.DrawArc(pen, size * 25 / 100, size * 45 / 100,
                            size * 50 / 100, size * 30 / 100, 20, 140);
                }
            }
            return bmp;
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11) ToggleFullScreen();
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (_boardPanel != null) _boardPanel.Invalidate();
        }

        private void FullScreenButton_Click(object sender, EventArgs e) => ToggleFullScreen();

        private void ToggleFullScreen()
        {
            if (!_isFullScreen)
            {
                _prevBorderStyle = FormBorderStyle;
                _prevWindowState = WindowState;

                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                WindowState = FormWindowState.Maximized;
                _isFullScreen = true;
            }
            else
            {
                FormBorderStyle = _prevBorderStyle;
                WindowState = _prevWindowState;
                _isFullScreen = false;
            }
            _boardPanel?.Invalidate();
        }

        private void SmileyButton_Click(object sender, EventArgs e)
        {
            _overlayPanel.Visible = false;
            InitializeGame();
        }

        private void BackButton_Click(object sender, EventArgs e)
        {
            _gameTimer.Stop();
            _animTimer.Stop();
            _sound?.StopBackground();
            Close();
        }

        private void GameTimer_Tick(object sender, EventArgs e)
        {
            _seconds++;
            UpdateTime();
            _sound?.PlayTick();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _sound?.Dispose();
            base.OnFormClosed(e);
        }

        private void InitializeGame()
        {
            try
            {
                _settings.Validate();

                if (_sound == null)
                {
                    _sound = new SoundManager { Volume = _settings.Volume };
                    _sound.StartBackground();
                }
                else
                {
                    _sound.Volume = _settings.Volume;
                }

                _board = new Board(_settings);
                _seconds = 0;
                _exploding = false;
                _explodeIndex = 0;
                _pressedCell = null;
                _pressProgress = 0f;
                _gameTimer.Stop();
                _animTimer.Stop();

                if (_overlayPanel != null) _overlayPanel.Visible = false;
                if (_volumeTrack != null) _volumeTrack.Value = _settings.Volume;

                _smileyBox.Image = CreateSmiley(40);
                _boardPanel.Invalidate();
                UpdateMineCounter();
                UpdateTime();
                ApplyVolume();
            }
            catch (Exception ex)
            {
                ShowOverlay("Ошибка: " + ex.Message, Color.Red);
            }
        }

        private void ApplyVolume()
        {
            try
            {
                uint v = (uint)((_settings.Volume / 100.0) * 0xFFFF);
                waveOutSetVolume(IntPtr.Zero, v | (v << 16));
            }
            catch { }
        }

        private int CellSize()
        {
            if (_board == null) return 20;
            int availW = _boardPanel.Width - 40;
            int availH = _boardPanel.Height - 40;
            if (availW <= 0 || availH <= 0) return 20;
            int w = Math.Max(10, availW / _board.Width);
            int h = Math.Max(10, availH / _board.Height);
            return Math.Min(w, h);
        }

        private Rectangle CellRect(int r, int c)
        {
            int s = CellSize();
            int offX = (_boardPanel.Width - _board.Width * s) / 2;
            int offY = (_boardPanel.Height - _board.Height * s) / 2;
            return new Rectangle(offX + c * s, offY + r * s, s, s);
        }

        private void BoardPanel_Paint(object sender, PaintEventArgs e)
        {
            if (_board == null) return;
            var g = e.Graphics;
            g.Clear(Color.FromArgb(30, 30, 30));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            for (int r = 0; r < _board.Height; r++)
                for (int c = 0; c < _board.Width; c++)
                {
                    var cell = _board.Cells[r, c];
                    if (!cell.IsActive) continue;

                    var rect = CellRect(r, c);
                    var inner = Rectangle.Inflate(rect, -1, -1);

                    if (!cell.IsRevealed)
                    {
                        using (var brush = new LinearGradientBrush(
                            inner,
                            Color.FromArgb(110, 110, 115),
                            Color.FromArgb(70, 70, 75),
                            90f))
                            g.FillRectangle(brush, inner);
                    }
                    else
                    {
                        using (var brush = new SolidBrush(Color.FromArgb(200, 200, 200)))
                            g.FillRectangle(brush, inner);
                    }

                    g.DrawRectangle(Pens.Black, rect);

                    if (cell.IsRevealed && cell.RevealPulse > 0f)
                    {
                        int alpha = (int)(120 * cell.RevealPulse);
                        if (alpha > 0)
                            using (var b = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
                                g.FillRectangle(b, inner);
                    }

                    if (cell == _pressedCell)
                    {
                        var r2 = Rectangle.Inflate(rect, -2, -2);
                        using (var b = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                            g.FillRectangle(b, r2);
                    }

                    if (cell.IsRevealed && cell.IsMine)
                    {
                        int radius = (int)(rect.Width * (0.5f + 0.5f * cell.ExplosionFlash));
                        using (var b = new SolidBrush(Color.FromArgb(
                            (int)(180 * (1 - cell.ExplosionFlash)), 255, 120, 0)))
                            g.FillEllipse(b,
                                rect.X + rect.Width / 2 - radius / 2,
                                rect.Y + rect.Height / 2 - radius / 2,
                                radius, radius);
                        DrawMine(g, rect);
                    }
                    else if (cell.IsRevealed && cell.AdjacentMines > 0)
                    {
                        Color numColor;
                        switch (cell.AdjacentMines)
                        {
                            case 1: numColor = Color.Blue; break;
                            case 2: numColor = Color.Green; break;
                            case 3: numColor = Color.Red; break;
                            case 4: numColor = Color.DarkBlue; break;
                            case 5: numColor = Color.DarkRed; break;
                            case 6: numColor = Color.Teal; break;
                            case 7: numColor = Color.Black; break;
                            default: numColor = Color.Gray; break;
                        }
                        DrawCenteredText(g, cell.AdjacentMines.ToString(), rect, numColor, true);
                    }
                    else if (cell.IsFlagged)
                    {
                        DrawFlag(g, rect);
                    }
                    else if (cell.IsQuestion)
                    {
                        DrawCenteredText(g, "?", rect, Color.Black, true);
                    }
                }

            if (_pressedCell != null)
            {
                for (int dr = -1; dr <= 1; dr++)
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        int nr = _pressedCell.Row + dr;
                        int nc = _pressedCell.Col + dc;
                        if (nr >= 0 && nr < _board.Height && nc >= 0 && nc < _board.Width)
                        {
                            var nb = _board.Cells[nr, nc];
                            if (nb.IsActive && !nb.IsRevealed)
                            {
                                var rc = CellRect(nr, nc);
                                using (var pen = new Pen(Color.Yellow, 2))
                                    g.DrawRectangle(pen, Rectangle.Inflate(rc, -1, -1));
                            }
                        }
                    }
            }
        }

        private void DrawFlag(Graphics g, Rectangle rect)
        {
            using (var pen = new Pen(Color.Black, 2))
            {
                int x = rect.X + rect.Width / 2;
                int y = rect.Y + rect.Height / 4;
                g.DrawLine(pen, x, y, x, rect.Y + rect.Height * 3 / 4);
                g.FillPolygon(Brushes.Red, new[]
                {
                    new Point(x, y),
                    new Point(x + rect.Width / 4, y + rect.Height / 8),
                    new Point(x, y + rect.Height / 4)
                });
            }
        }

        private void DrawMine(Graphics g, Rectangle rect)
        {
            int d = rect.Width * 2 / 3;
            int x = rect.X + (rect.Width - d) / 2;
            int y = rect.Y + (rect.Height - d) / 2;
            g.FillEllipse(Brushes.Black, x, y, d, d);
            using (var pen = new Pen(Color.Black, 2))
                g.DrawLine(pen, x + d * 3 / 4, y + d / 4, x + d, y);
        }

        private void DrawCenteredText(Graphics g, string text, Rectangle rect, Color color, bool bold = false)
        {
            using (var font = new Font("Segoe UI", rect.Height * 0.45f,
                bold ? FontStyle.Bold : FontStyle.Regular))
            using (var brush = new SolidBrush(color))
            using (var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
                g.DrawString(text, font, brush, rect, sf);
        }

        private (int r, int c) PointToCell(Point p)
        {
            if (_board == null) return (-1, -1);
            int s = CellSize();
            int offX = (_boardPanel.Width - _board.Width * s) / 2;
            int offY = (_boardPanel.Height - _board.Height * s) / 2;
            int c = (p.X - offX) / s;
            int r = (p.Y - offY) / s;
            return (r, c);
        }

        private void BoardPanel_MouseClick(object sender, MouseEventArgs e)
        {
            if (_board == null || _board.IsGameOver || _exploding || _overlayPanel.Visible) return;

            var (r, c) = PointToCell(e.Location);
            if (r < 0 || r >= _board.Height || c < 0 || c >= _board.Width) return;

            var cell = _board.Cells[r, c];
            if (!cell.IsActive) return;

            if (e.Button == MouseButtons.Left)
            {
                if (cell.IsFlagged || cell.IsQuestion) return;

                if (cell.IsRevealed && cell.AdjacentMines > 0)
                {
                    try
                    {
                        _sound?.PlayClick();
                        bool exploded = _board.OpenNeighborsIfFlagsMatch(r, c);
                        if (exploded || _board.IsGameOver)
                        {
                            _gameTimer.Stop();
                            _smileyBox.Image = CreateSmiley(40, dead: true);
                            _sound?.PlayExplosion();
                            StartExplosion();
                        }
                        else if (_board.IsWin)
                        {
                            _gameTimer.Stop();
                            _smileyBox.Image = CreateSmiley(40, win: true);
                            _sound?.PlayWin();
                            ShowOverlay("ПОБЕДА!", Color.FromArgb(255, 200, 60));
                        }
                    }
                    catch (Exception ex) { ShowOverlay(ex.Message, Color.Red); }

                    _boardPanel.Invalidate();
                    return;
                }

                try
                {
                    _sound?.PlayClick();
                    bool wasMine = cell.IsMine;
                    _board.RevealCell(r, c);
                    if (!_gameTimer.Enabled && !wasMine) _gameTimer.Start();
                    _sound?.PlayCascade();

                    if (wasMine || _board.IsGameOver)
                    {
                        _gameTimer.Stop();
                        _smileyBox.Image = CreateSmiley(40, dead: true);
                        _sound?.PlayExplosion();
                        StartExplosion();
                    }
                    else if (_board.IsWin)
                    {
                        _gameTimer.Stop();
                        _smileyBox.Image = CreateSmiley(40, win: true);
                        _sound?.PlayWin();
                        ShowOverlay("ПОБЕДА!", Color.FromArgb(255, 200, 60));
                    }
                }
                catch (Exception ex) { ShowOverlay(ex.Message, Color.Red); }
            }
            else if (e.Button == MouseButtons.Right)
            {
                _sound?.PlayFlag();
                cell.ToggleFlag(_settings.EnableQuestion);
                UpdateMineCounter();
            }

            _boardPanel.Invalidate();
        }

        private void BoardPanel_MouseDown(object sender, MouseEventArgs e)
        {
            if (_board == null) return;
            var (r, c) = PointToCell(e.Location);
            if (r >= 0 && r < _board.Height && c >= 0 && c < _board.Width)
            {
                var cell = _board.Cells[r, c];
                if (cell.IsActive && !cell.IsRevealed)
                {
                    _pressedCell = cell;
                    _pressProgress = 0f;
                    _boardPanel.Invalidate();
                }
            }
        }

        private void BoardPanel_MouseMove(object sender, MouseEventArgs e) { }

        private void BoardPanel_MouseUp(object sender, MouseEventArgs e)
        {
            _pressedCell = null;
            _pressProgress = 0f;
            _boardPanel.Invalidate();
        }

        private void StartExplosion()
        {
            _exploding = true;
            _explodeIndex = 0;
            _animTimer.Start();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (_board == null) { _animTimer.Stop(); return; }

            for (int r = 0; r < _board.Height; r++)
                for (int c = 0; c < _board.Width; c++)
                {
                    var cell = _board.Cells[r, c];
                    if (cell.IsActive && cell.IsMine && cell.IsRevealed && cell.ExplosionFlash < 1f)
                        cell.ExplosionFlash = Math.Min(1f, cell.ExplosionFlash + 0.15f);
                    if (cell.RevealPulse > 0f)
                        cell.RevealPulse = Math.Max(0f, cell.RevealPulse - 0.1f);
                }

            if (_exploding)
            {
                bool anyHidden = false;
                for (int r = 0; r < _board.Height && !anyHidden; r++)
                    for (int c = 0; c < _board.Width; c++)
                    {
                        var cell = _board.Cells[r, c];
                        if (cell.IsActive && cell.IsMine && !cell.IsRevealed)
                        {
                            cell.IsRevealed = true;
                            cell.ExplosionFlash = 0.01f;
                            anyHidden = true;
                            break;
                        }
                    }
                if (!anyHidden)
                {
                    _exploding = false;
                    ShowOverlay("ВЗРЫВ!", Color.FromArgb(255, 80, 80));
                }
            }

            _boardPanel.Invalidate();

            bool anyAnimation = _exploding;
            if (!anyAnimation)
            {
                for (int r = 0; r < _board.Height && !anyAnimation; r++)
                    for (int c = 0; c < _board.Width; c++)
                    {
                        var cell = _board.Cells[r, c];
                        if (cell.ExplosionFlash > 0f && cell.ExplosionFlash < 1f) { anyAnimation = true; break; }
                        if (cell.RevealPulse > 0f) { anyAnimation = true; break; }
                    }
            }
            if (!anyAnimation) _animTimer.Stop();
        }

        private void UpdateMineCounter()
        {
            if (_board == null) return;
            _mineLabel.Text = $"Мин: {Math.Max(0, _board.MineCount - _board.CountFlags())}";
        }

        private void UpdateTime()
        {
            _timeLabel.Text = $"{_seconds / 60:D2}:{_seconds % 60:D2}";
        }
    }
}