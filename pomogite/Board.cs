using pomogite.pomogite;
using System;
using System.Collections.Generic;

namespace pomogite
{
    /// <summary>
    /// Игровое поле: генерация, открытие, проверка условий.
    /// </summary>
    public class Board
    {
        public int Width { get; }
        public int Height { get; }
        public int MineCount { get; }
        public Cell[,] Cells { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool IsWin { get; private set; }
        public FieldShape Shape { get; }
        private bool _minesPlaced = false;

        private readonly Random _rng = new Random();

        /// <summary>
        /// Создаёт поле по настройкам.
        /// </summary>
        public Board(GameSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            settings.Validate();
            Width = settings.Width;
            Height = settings.Height;
            MineCount = settings.MineCount;
            Shape = settings.Shape;
            Cells = new Cell[Height, Width];
            for (int r = 0; r < Height; r++)
                for (int c = 0; c < Width; c++)
                    Cells[r, c] = new Cell { Row = r, Col = c, IsActive = IsCellActive(r, c) };
            // Мины будут расставлены при первом клике (PlaceMines)
        }

        /// <summary>
        /// Определяет активность клетки для выбранной формы.
        /// </summary>
        private bool IsCellActive(int r, int c)
        {
            if (Shape == FieldShape.Rectangle) return true;
            double cy = (Height - 1) / 2.0, cx = (Width - 1) / 2.0;
            double dr = Math.Abs(r - cy), dc = Math.Abs(c - cx);
            if (Shape == FieldShape.Diamond)
                return dr + dc <= Math.Min(Width, Height) / 2.0;
            if (Shape == FieldShape.Ring)
            {
                double dist = Math.Sqrt(dr * dr + dc * dc);
                double outer = Math.Min(Width, Height) / 2.0;
                return dist <= outer && dist >= outer * 0.55;
            }
            return true;
        }

        /// <summary>
        /// Расставляет мины, гарантируя безопасность клетки (safeRow, safeCol) и её соседей.
        /// </summary>
        public void PlaceMines(int safeRow, int safeCol)
        {
            if (_minesPlaced) return;
            _minesPlaced = true;

            var active = new List<Cell>();
            foreach (var cell in Cells) if (cell.IsActive) active.Add(cell);

            var forbidden = new HashSet<Cell>();
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    int nr = safeRow + dr, nc = safeCol + dc;
                    if (nr >= 0 && nr < Height && nc >= 0 && nc < Width)
                        forbidden.Add(Cells[nr, nc]);
                }

            var candidates = new List<Cell>();
            foreach (var c in active) if (!forbidden.Contains(c)) candidates.Add(c);
            if (MineCount > candidates.Count - 1)
                throw new ArgumentException("Слишком много мин для данной формы поля.");

            var used = new HashSet<int>();
            int placed = 0;
            while (placed < MineCount)
            {
                int idx = _rng.Next(candidates.Count);
                if (used.Add(idx)) { candidates[idx].IsMine = true; placed++; }
            }

            ComputeAdjacent();
        }

        /// <summary>
        /// Считает количество мин вокруг каждой активной клетки.
        /// </summary>
        private void ComputeAdjacent()
        {
            for (int r = 0; r < Height; r++)
                for (int c = 0; c < Width; c++)
                {
                    if (!Cells[r, c].IsActive) continue;
                    int count = 0;
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (dr == 0 && dc == 0) continue;
                            int nr = r + dr, nc = c + dc;
                            if (nr >= 0 && nr < Height && nc >= 0 && nc < Width &&
                                Cells[nr, nc].IsActive && Cells[nr, nc].IsMine) count++;
                        }
                    Cells[r, c].AdjacentMines = count;
                }
        }

        /// <summary>Открывает клетку и каскадно пустые соседние (BFS).</summary>
        public void RevealCell(int row, int col)
        {
            if (IsGameOver) return;
            if (row < 0 || row >= Height || col < 0 || col >= Width)
                throw new ArgumentOutOfRangeException("Индексы вне поля.");
            var start = Cells[row, col];
            if (!start.IsActive || start.IsRevealed || start.IsFlagged) return;

            // Генерируем мины только при первом открытии, исключая стартовую клетку
            if (!_minesPlaced) PlaceMines(row, col);

            if (start.IsMine) { start.IsRevealed = true; IsGameOver = true; return; }

            var queue = new Queue<Cell>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                if (cur.IsRevealed || cur.IsFlagged || !cur.IsActive) continue;
                cur.IsRevealed = true;
                if (cur.AdjacentMines == 0)
                {
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (dr == 0 && dc == 0) continue;
                            int nr = cur.Row + dr, nc = cur.Col + dc;
                            if (nr >= 0 && nr < Height && nc >= 0 && nc < Width)
                            {
                                var nb = Cells[nr, nc];
                                if (nb.IsActive && !nb.IsRevealed && !nb.IsFlagged)
                                    queue.Enqueue(nb);
                            }
                        }
                }
            }
            IsWin = CheckWin();
        }

        /// <summary>Открывает все мины (взрыв).</summary>
        public void ExplodeAll()
        {
            foreach (var cell in Cells)
                if (cell.IsActive && cell.IsMine) cell.IsRevealed = true;
        }
        /// <summary>
        /// Открывает соседей клетки, если вокруг неё стоит ровно AdjacentMines флагов.
        /// Возвращает true, если среди открытых соседей оказалась мина (взрыв).
        /// </summary>
        public bool OpenNeighborsIfFlagsMatch(int row, int col)
        {
            if (IsGameOver) return false;
            if (row < 0 || row >= Height || col < 0 || col >= Width)
                throw new ArgumentOutOfRangeException("Индексы вне поля.");

            var cell = Cells[row, col];
            if (!cell.IsActive || !cell.IsRevealed || cell.AdjacentMines == 0) return false;

            int flags = 0;
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = row + dr, nc = col + dc;
                    if (nr >= 0 && nr < Height && nc >= 0 && nc < Width)
                    {
                        var nb = Cells[nr, nc];
                        if (nb.IsActive && nb.IsFlagged) flags++;
                    }
                }

            if (flags != cell.AdjacentMines) return false;

            bool exploded = false;
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = row + dr, nc = col + dc;
                    if (nr >= 0 && nr < Height && nc >= 0 && nc < Width)
                    {
                        var nb = Cells[nr, nc];
                        if (!nb.IsActive || nb.IsRevealed || nb.IsFlagged) continue;

                        if (nb.IsMine)
                        {
                            nb.IsRevealed = true;
                            IsGameOver = true;
                            exploded = true;
                        }
                        else
                        {
                            RevealCell(nr, nc);
                        }
                    }
                }
            IsWin = CheckWin();
            return exploded;
        }
        /// <summary>Проверяет победу.</summary>
        public bool CheckWin()
        {
            foreach (var cell in Cells)
                if (cell.IsActive && !cell.IsMine && !cell.IsRevealed) return false;
            return true;
        }

        /// <summary>Считает установленные флаги.</summary>
        public int CountFlags()
        {
            int count = 0;
            foreach (var cell in Cells) if (cell.IsActive && cell.IsFlagged) count++;
            return count;
        }
    }
}