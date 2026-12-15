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
        /// <summary>Форма игрового поля.</summary>
        public enum FieldShape { Rectangle, Diamond, Ring }

        /// <summary>
        /// Настройки игры с валидацией.
        /// </summary>
        public class GameSettings
        {
            public int Width { get; set; } = 9;
            public int Height { get; set; } = 9;
            public int MineCount { get; set; } = 10;
            public double Density { get; set; } = 0.12;
            public FieldShape Shape { get; set; } = FieldShape.Rectangle;
            public bool EnableHints { get; set; } = true;
            public bool EnableQuestion { get; set; } = true;
            public int Volume { get; set; } = 50;
            public bool IsCampaign { get; set; } = false;
            public int CampaignLevel { get; set; } = 1;

            /// <summary>
            /// Проверяет корректность параметров. Бросает ArgumentException.
            /// </summary>
            public void Validate()
            {
                if (Width < 5 || Width > 50) throw new ArgumentException("Ширина должна быть 5..50.");
                if (Height < 5 || Height > 30) throw new ArgumentException("Высота должна быть 5..30.");
                if (Density < 0.05 || Density > 0.4) throw new ArgumentException("Плотность мин 5..40%.");
                if (MineCount < 1 || MineCount >= Width * Height) throw new ArgumentException("Некорректное число мин.");
                if (Volume < 0 || Volume > 100) throw new ArgumentException("Громкость 0..100.");
            }

            /// <summary>
            /// Создаёт пресет по имени.
            /// </summary>
            public static GameSettings CreatePreset(string name)
            {
                switch (name)
                {
                    case "Новичок": return new GameSettings { Width = 9, Height = 9, MineCount = 10, Density = 10.0 / 81 };
                    case "Любитель": return new GameSettings { Width = 16, Height = 16, MineCount = 40, Density = 40.0 / 256 };
                    case "Профессионал": return new GameSettings { Width = 30, Height = 16, MineCount = 99, Density = 99.0 / 480 };
                    default: return new GameSettings();
                }
            }
        }
    }
}
