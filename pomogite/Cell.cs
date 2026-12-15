using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pomogite
{
    using System;

    namespace pomogite
    {
        /// <summary>
        /// Модель одной клетки игрового поля.
        /// </summary>
        public class Cell
        {
            /// <summary>Строка клетки.</summary>
            public int Row { get; set; }
            /// <summary>Столбец клетки.</summary>
            public int Col { get; set; }
            /// <summary>Является ли клетка миной.</summary>
            public bool IsMine { get; set; }
            /// <summary>Открыта ли клетка.</summary>
            public bool IsRevealed { get; set; }
            /// <summary>Установлен ли флаг.</summary>
            public bool IsFlagged { get; set; }
            /// <summary>Установлен ли знак вопроса.</summary>
            public bool IsQuestion { get; set; }
            /// <summary>Количество мин вокруг.</summary>
            public int AdjacentMines { get; set; }
            /// <summary>Активна ли клетка (для ромба/кольца).</summary>
            public bool IsActive { get; set; } = true;

            /// <summary>Прогресс анимации нажатия (0..1).</summary>
            public float PressAnimation { get; set; }
            /// <summary>Прогресс анимации взрыва (0..1).</summary>
            public float ExplodeAnimation { get; set; }
            /// <summary>Вспышка при взрыве (0..1).</summary>
            public float ExplosionFlash { get; set; }
            /// <summary>Пульс при открытии клетки (0..1).</summary>
            public float RevealPulse { get; set; }

            /// <summary>
            /// Сбрасывает состояние клетки.
            /// </summary>
            public void Reset()
            {
                IsMine = false;
                IsRevealed = false;
                IsFlagged = false;
                IsQuestion = false;
                AdjacentMines = 0;
                PressAnimation = 0f;
                ExplodeAnimation = 0f;
                ExplosionFlash = 0f;
                RevealPulse = 0f;
            }

            /// <summary>
            /// Переключает флаг/вопрос.
            /// </summary>
            /// <param name="allowQuestion">Разрешён ли знак вопроса.</param>
            public void ToggleFlag(bool allowQuestion)
            {
                if (IsRevealed) return;
                if (!IsFlagged && !IsQuestion) { IsFlagged = true; }
                else if (IsFlagged) { IsFlagged = false; if (allowQuestion) IsQuestion = true; }
                else { IsQuestion = false; }
            }
        }
    }
}
