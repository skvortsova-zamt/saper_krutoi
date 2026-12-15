using pomogite.pomogite;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace pomogite
{
    /// <summary>
    /// Главная форма игры.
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
        private Button _smileyButton;
        private bool _exploding;
        private int _explodeIndex;

        private Cell _pressedCell;
        private float _pressProgress;

        [DllImport("winmm.dll")]
        private static extern int waveOutSetVolume(IntPtr hwo, uint dwVolume);

        public MainForm(GameSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            InitializeComponent();
            InitializeGame();
        }

        private void InitializeComponent()
        {
            Text = "Сапёр";
            Width = 900; Height = 650;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            BackColor = Color.FromArgb(45, 45, 48);
            Font = new Font("Segoe UI", 10F);

            // Верхняя панель
            var topPanel = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.FromArgb(35, 35, 38) };
            _mineLabel = new Label
            {
                Text = "💣 0",
                AutoSize = true,
                Location = new Point(15, 12),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White
            };
            _timeLabel = new Label
            {
                Text = "⏱ 00:00",
                AutoSize = true,
                Location = new Point(160, 12),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White
            };
            _smileyButton = new Button
            {
                Text = "🙂",
                Width = 44,
                Height = 38,
                Location = new Point(320, 6),
                Font = new Font("Segoe UI", 16),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White
            };
            _smileyButton.FlatAppearance.BorderSize = 0;
            _smileyButton.Click += (s, e) => InitializeGame();
            topPanel.Controls.AddRange(new Control[] { _mineLabel, _timeLabel, _smileyButton });

            // Игровая панель с двойной буферизацией (через рефлексию)
            _boardPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(30, 30, 30) };
            typeof(Panel).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(_boardPanel, true, null);

            _boardPanel.Paint += BoardPanel_Paint;
            _boardPanel.MouseClick += BoardPanel_MouseClick;
            _boardPanel.MouseDown += BoardPanel_MouseDown;
            _boardPanel.MouseMove += BoardPanel_MouseMove;
            _boardPanel.MouseUp += BoardPanel_MouseUp;

            Controls.Add(_boardPanel);
            Controls.Add(topPanel);

            _gameTimer = new Timer { Interval = 1000 };
            _gameTimer.Tick += (s, e) => { _seconds++; UpdateTime(); };
            _animTimer = new Timer { Interval = 40 };
            _animTimer.Tick += AnimTimer_Tick;
        }

        private void InitializeGame()
        {
            try
            {
                _settings.Validate();
                _board = new Board(_settings);
                _seconds = 0;
                _exploding = false;
                _explodeIndex = 0;
                _pressedCell = null;
                _pressProgress = 0f;
                _gameTimer.Stop();
                _animTimer.Stop();
                _smileyButton.Text = "🙂";
                _boardPanel.Invalidate();
                UpdateMineCounter();
                UpdateTime();
                ApplyVolume();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка настроек", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyVolume()
        {
            try
            {
                uint v = (uint)((_settings.Volume / 100.0) * 0xFFFF);
                waveOutSetVolume(IntPtr.Zero, v | (v << 16));
            }
            catch { /* игнорируем */ }
        }

        private int CellSize()
        {
            if (_board == null) return 20;
            int w = Math.Max(10, (_boardPanel.Width - 20) / _board.Width);
            int h = Math.Max(10, (_boardPanel.Height - 20) / _board.Height);
            return Math.Min(Math.Min(w, h), 36);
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

                    // Заливка клетки
                    if (!cell.IsRevealed)
                    {
                        using (var brush = new LinearGradientBrush(
                            inner, Color.FromArgb(110, 110, 115), Color.FromArgb(70, 70, 75), 90f))
                            g.FillRectangle(brush, inner);
                    }
                    else
                    {
                        using (var brush = new SolidBrush(Color.FromArgb(200, 200, 200)))
                            g.FillRectangle(brush, inner);
                    }

                    g.DrawRectangle(Pens.Black, rect);

                    // Пульс при открытии
                    if (cell.IsRevealed && cell.RevealPulse > 0f)
                    {
                        int alpha = (int)(120 * cell.RevealPulse);
                        if (alpha > 0)
                            using (var b = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
                                g.FillRectangle(b, inner);
                    }

                    // Нажатая клетка
                    if (cell == _pressedCell)
                    {
                        var r2 = Rectangle.Inflate(rect, -2, -2);
                        using (var b = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                            g.FillRectangle(b, r2);
                    }

                    // Содержимое
                    if (cell.IsRevealed && cell.IsMine)
                    {
                        // Вспышка взрыва
                        int radius = (int)(rect.Width * (0.5f + 0.5f * cell.ExplosionFlash));
                        using (var b = new SolidBrush(Color.FromArgb(
                            (int)(180 * (1 - cell.ExplosionFlash)), 255, 120, 0)))
                            g.FillEllipse(b, rect.X + rect.Width / 2 - radius / 2,
                                rect.Y + rect.Height / 2 - radius / 2, radius, radius);
                        DrawCenteredText(g, "💥", rect, Color.Black);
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
                        DrawCenteredText(g, "🚩", rect, Color.Black);
                    }
                    else if (cell.IsQuestion)
                    {
                        DrawCenteredText(g, "?", rect, Color.Black, true);
                    }
                }

            // Подсветка 3×3 области вокруг зажатой клетки
            if (_pressedCell != null)
            {
                for (int dr = -1; dr <= 1; dr++)
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        int nr = _pressedCell.Row + dr, nc = _pressedCell.Col + dc;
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
            int s = CellSize();
            int offX = (_boardPanel.Width - _board.Width * s) / 2;
            int offY = (_boardPanel.Height - _board.Height * s) / 2;
            int c = (p.X - offX) / s;
            int r = (p.Y - offY) / s;
            return (r, c);
        }

        private void BoardPanel_MouseClick(object sender, MouseEventArgs e)
        {
            if (_board == null || _board.IsGameOver || _exploding) return;
            var (r, c) = PointToCell(e.Location);
            if (r < 0 || r >= _board.Height || c < 0 || c >= _board.Width) return;
            var cell = _board.Cells[r, c];
            if (!cell.IsActive) return;

            if (e.Button == MouseButtons.Left)
            {
                if (cell.IsFlagged || cell.IsQuestion) return;
                try
                {
                    bool wasMine = cell.IsMine;
                    _board.RevealCell(r, c);
                    if (!_gameTimer.Enabled && !wasMine) _gameTimer.Start();
                    if (wasMine || _board.IsGameOver)
                    {
                        _gameTimer.Stop();
                        _smileyButton.Text = "😵";
                        StartExplosion();
                    }
                    else if (_board.IsWin)
                    {
                        _gameTimer.Stop();
                        _smileyButton.Text = "😎";
                        MessageBox.Show("Победа!", "Сапёр");
                    }
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
            else if (e.Button == MouseButtons.Right)
            {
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

            // Обновляем вспышки и пульсы
            for (int r = 0; r < _board.Height; r++)
                for (int c = 0; c < _board.Width; c++)
                {
                    var cell = _board.Cells[r, c];
                    if (cell.IsActive && cell.IsMine && cell.IsRevealed && cell.ExplosionFlash < 1f)
                        cell.ExplosionFlash = Math.Min(1f, cell.ExplosionFlash + 0.15f);
                    if (cell.RevealPulse > 0f)
                        cell.RevealPulse = Math.Max(0f, cell.RevealPulse - 0.1f);
                }

            // Постепенно открываем мины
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
                if (!anyHidden) { _exploding = false; }
            }

            _boardPanel.Invalidate();

            // Останавливаем таймер, если ничего не анимируется 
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
            _mineLabel.Text = $"💣 {Math.Max(0, _board.MineCount - _board.CountFlags())}";
        }

        private void UpdateTime()
        {
            _timeLabel.Text = $"⏱ {_seconds / 60:D2}:{_seconds % 60:D2}";
        }
    }
}