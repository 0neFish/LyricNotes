using System.Collections.Generic;

namespace 歌词便签.Models
{
    public class AppData
    {
        public bool IsPinned { get; set; }
        public double WindowLeft { get; set; } = -1;
        public double WindowTop { get; set; } = -1;
        public double WindowWidth { get; set; } = 380;
        public double WindowHeight { get; set; } = 520;
        public string ThemeName { get; set; } = "🌸 樱花粉";
        public List<TodoItem> Items { get; set; } = new();
    }
}
