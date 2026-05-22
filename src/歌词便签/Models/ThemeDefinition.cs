using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace 歌词便签.Models
{
    public class ThemeDefinition
    {
        public string Name { get; init; } = "";
        public string Primary { get; init; } = "";
        public string PrimaryLight { get; init; } = "";
        public string Bg { get; init; } = "";
        public string Secondary { get; init; } = "";
        public string Border { get; init; } = "";
        public string InputBg { get; init; } = "";

        public string ColorPrimaryHex => Primary;
        public string ColorPrimaryLightHex => PrimaryLight;
        public string ColorBgHex => Bg;
        public string ColorSecondaryHex => Secondary;
        public string ColorBorderHex => Border;

        public static List<ThemeDefinition> Presets { get; } = new()
        {
            new() { Name = "🌸 樱花粉", Primary = "#FFB5A7", PrimaryLight = "#FFE0D6", Bg = "#FFF8E7", Secondary = "#A8D8EA", Border = "#FFEEE8", InputBg = "#FFF5F0" },
            new() { Name = "🌿 薄荷绿", Primary = "#A8E6CF", PrimaryLight = "#D4F5E6", Bg = "#F0FFF4", Secondary = "#FFD3B6", Border = "#E0F0E8", InputBg = "#EAF8F0" },
            new() { Name = "🫐 蓝莓紫", Primary = "#B8A9E8", PrimaryLight = "#DDD6F3", Bg = "#F8F6FF", Secondary = "#FFD6A5", Border = "#E8E4F4", InputBg = "#F0EDFA" },
            new() { Name = "🍋 柠檬黄", Primary = "#FFEAA7", PrimaryLight = "#FFF5D6", Bg = "#FFFEF5", Secondary = "#A8D8EA", Border = "#F0ECD8", InputBg = "#FAF8EA" },
            new() { Name = "🍑 蜜桃橙", Primary = "#FFB7B2", PrimaryLight = "#FFE0DC", Bg = "#FFF8F5", Secondary = "#B5EAD7", Border = "#F0E4E0", InputBg = "#FFF0EC" },
        };

        public static ThemeDefinition? Get(string name) =>
            Presets.FirstOrDefault(t => t.Name == name) ?? Presets[0];
    }
}
