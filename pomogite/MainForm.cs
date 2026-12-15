using pomogite.pomogite;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Net.Mime.MediaTypeNames;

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
            Width = 800; Height = 600;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            var topPanel = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.LightGray };
            _mineLabel = new Label { Text = "Мин: 0", AutoSize = true, Location = new Point(10, 10), Font = new Font("Arial", 12, FontStyle.Bold) };
            _timeLabel = new Label { Text = "00:00", AutoSize = true, Location = new Point(120, 10), Font = new Font("Arial", 12, FontStyle.Bold) };
            _smileyButton = new Button { Text = "🙂", Width = 40, Height = 30, Location = new Point(250, 5), Font = new Font("Arial", 14) };
            _smileyButton.Click += (s, e) => InitializeGame();
            topPanel.Controls.AddRange(new Control[] { _mineLabel, _timeLabel, _smileyButton });

            _boardPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.DarkGray };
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
            catch { /* игнорируем, если не удалось */ }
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
            g.Clear(Color.DarkGray);
            for (int r = 0; r < _board.Height; r++)
                for (int c = 0; c < _board.Width; c++)
                {
                    var cell = _board.Cells[r, c];
                    if (!cell.IsActive) continue;
                    var rect = CellRect(r, c);
                    var fill = cell.IsRevealed ? Color.LightGray : Color.Gray;
                    if (cell.IsFlagged) fill = Color.Red;
                    if (cell.IsQuestion) fill = Color.Yellow;
                    using (var b = new SolidBrush(fill)) g.FillRectangle(b, rect);
                    g.DrawRectangle(Pens.Black, rect);
                    if (cell.IsRevealed && cell.IsMine)
                        g.DrawString("💥", new Font("Arial", rect.Height * 0.5f), Brushes.Black, rect);
                    else if (cell.IsRevealed && cell.AdjacentMines > 0)
                        g.DrawString(cell.AdjacentMines.ToString(),
                            new Font("Arial", rect.Height * 0.5f, FontStyle.Bold), Brushes.Black, rect);
                    else if (cell.IsFlagged)
                        g.DrawString("🚩", new Font("Arial", rect.Height * 0.5f), Brushes.Black, rect);
                    else if (cell.IsQuestion)
                        g.DrawString("?", new Font("Arial", rect.Height * 0.5f, FontStyle.Bold), Brushes.Black, rect);
                }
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

        private void StartExplosion()
        {
            _exploding = true;
            _explodeIndex = 0;
            _animTimer.Start();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (!_exploding || _board == null) { _animTimer.Stop(); return; }
            int count = 0;
            for (int r = 0; r < _board.Height; r++)
                for (int c = 0; c < _board.Width; c++)
                {
                    var cell = _board.Cells[r, c];
                    if (!cell.IsActive || !cell.IsMine || cell.IsRevealed) continue;
                    cell.ExplodeAnimation += 0.2f;
                    if (cell.ExplodeAnimation >= 1f)
                    {
                        cell.IsRevealed = true;
                        cell.ExplodeAnimation = 1f;
                    }
                    count++;
                    break;
                }
            _boardPanel.Invalidate();
            if (count == 0) { _exploding = false; _animTimer.Stop(); }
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

        private void BoardPanel_MouseDown(object sender, MouseEventArgs e) { /* подсветка при зажатии */ }
        private void BoardPanel_MouseMove(object sender, MouseEventArgs e) { }
        private void BoardPanel_MouseUp(object sender, MouseEventArgs e) { }
    }
}
