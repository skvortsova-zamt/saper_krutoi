using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pomogite
{
    /// <summary>
    /// Настройки игры с проверкой корректности.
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

        /// <summary>Проверка границ. Бросает ArgumentException.</summary>
        public void Validate()
        {
            if (Width < 5 || Width > 50) throw new ArgumentException("Ширина 5..50");
            if (Height < 5 || Height > 30) throw new ArgumentException("Высота 5..30");
            if (Density < 0.05 || Density > 0.4) throw new ArgumentException("Плотность 5..40%");
            if (MineCount < 1 || MineCount >= Width * Height) throw new ArgumentException("Некорректное число мин");
            if (Volume < 0 || Volume > 100) throw new ArgumentException("Громкость 0..100");
        }

        public static GameSettings CreatePreset(string name) { /* Новичок/Любитель/Профессионал */ }
    }
    public enum FieldShape { Rectangle, Diamond, Ring }
}
