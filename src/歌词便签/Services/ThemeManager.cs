using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using 歌词便签.Models;

namespace 歌词便签.Services
{
    public static class ThemeManager
    {
        private static readonly Dictionary<string, string> ColorKeys = new()
        {
            ["ColorPrimary"] = "Primary",
            ["ColorPrimaryLight"] = "PrimaryLight",
            ["ColorBg"] = "Bg",
            ["ColorSecondary"] = "Secondary",
            ["ColorBorder"] = "Border",
        };

        private static readonly Dictionary<string, string> BrushKeys = new()
        {
            ["BrushPrimary"] = "Primary",
            ["BrushPrimaryLight"] = "PrimaryLight",
            ["BrushBg"] = "Bg",
            ["BrushSecondary"] = "Secondary",
            ["BrushBorder"] = "Border",
            ["BrushInputBg"] = "InputBg",
        };

        // 缓存 PropertyInfo，避免每次反射
        private static readonly Dictionary<string, PropertyInfo?> CachedProperties = new();

        private static PropertyInfo? GetProperty(string name)
        {
            if (!CachedProperties.TryGetValue(name, out var prop))
            {
                prop = typeof(ThemeDefinition).GetProperty(name);
                CachedProperties[name] = prop;
            }
            return prop;
        }

        public static void Apply(ThemeDefinition theme)
        {
            var resources = Application.Current.Resources;

            foreach (var (key, prop) in ColorKeys)
            {
                var pi = GetProperty(prop);
                var hex = pi?.GetValue(theme) as string;
                if (hex != null)
                    resources[key] = (Color)ColorConverter.ConvertFromString(hex);
            }

            foreach (var (key, prop) in BrushKeys)
            {
                var colorKey = "Color" + prop;
                if (resources[colorKey] is Color color)
                    resources[key] = new SolidColorBrush(color);
            }
        }
    }
}
