using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pomogite
{
    public class Cell
    {
        public int Row { get; set; }
        public int Col { get; set; }
        public bool IsMine { get; set; }
        public bool IsRevealed { get; set; }
        public bool IsFlagged { get; set; }
        public bool IsQuestion { get; set; }
        public int AdjacentMines { get; set; }

        /// <summary>Прогресс анимации нажатия (0..1).</summary>
        public float PressAnimation { get; set; }

        /// <summary>Активна ли клетка (для ромба/кольца).</summary>
        public bool IsActive { get; set; } = true;

        public void Reset() { /* сброс полей */ }
        public void ToggleFlag(bool allowQuestion) { /* флаг -> вопрос -> пусто */ }
    }
}
