using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
        public Cell[,] Cells { get; private set; } // двумерный массив
        public bool IsGameOver { get; private set; }
        public bool IsWin { get; private set; }

        private readonly Random _rng = new Random();

        public Board(GameSettings settings) { /* валидация, создание сетки, генерация мин */ }

        /// <summary>Генерация мин с учётом формы поля (ромб/кольцо/прямоугольник).</summary>
        private void GenerateMines() { /* список активных клеток -> выборка */ }

        /// <summary>Каскадное открытие пустых клеток (BFS через Queue).</summary>
        public void RevealCell(int row, int col) { /* ... */ }

        /// <summary>Цепной взрыв всех мин при поражении.</summary>
        public void ExplodeAll() { /* ... */ }

        /// <summary>Проверка победы: все не-мины открыты.</summary>
        public bool CheckWin() { /* ... */ }
    }
}
