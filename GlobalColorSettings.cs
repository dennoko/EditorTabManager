using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace EditorTabManager
{
    internal static class GlobalColorSettings
    {
        private const string PaletteKey   = "ETM_Palette_v2";
        private const string TabColorsKey = "ETM_TabColors_v1";

        // Default: high-saturation vibrant colors
        private static readonly Color[] DefaultPalette = new Color[10]
        {
            Hex(0xFFFFFF), // White
            Hex(0xFF3B30), // Red
            Hex(0xFF9500), // Orange
            Hex(0xFFCC00), // Yellow
            Hex(0x4CD964), // Green
            Hex(0x5AC8FA), // Cyan
            Hex(0x007AFF), // Blue
            Hex(0x5856D6), // Purple
            Hex(0xFF2D55), // Pink
            Hex(0x8E8E93), // Gray
        };

        private static Color[] _palette;
        private static Dictionary<string, int> _tabColors;

        public static Color[] Palette
        {
            get { if (_palette == null) Load(); return _palette; }
        }

        public static int GetTabColorIndex(string tabKey)
        {
            if (_tabColors == null) Load();
            return _tabColors.TryGetValue(tabKey, out int idx) ? Mathf.Clamp(idx, 0, 9) : 0;
        }

        public static void SetTabColorIndex(string tabKey, int colorIndex)
        {
            if (_tabColors == null) Load();
            _tabColors[tabKey] = Mathf.Clamp(colorIndex, 0, 9);
            SaveTabColors();
        }

        public static void SavePalette()
        {
            if (_palette == null) return;
            var data = new PaletteData
            {
                r = _palette.Select(c => c.r).ToArray(),
                g = _palette.Select(c => c.g).ToArray(),
                b = _palette.Select(c => c.b).ToArray(),
            };
            EditorPrefs.SetString(PaletteKey, JsonUtility.ToJson(data));
        }

        public static void ResetPaletteToDefault()
        {
            if (_palette == null) _palette = new Color[10];
            Array.Copy(DefaultPalette, _palette, 10);
            SavePalette();
        }

        private static void Load()
        {
            _palette   = new Color[10];
            _tabColors = new Dictionary<string, int>();

            // Load palette
            string paletteJson = EditorPrefs.GetString(PaletteKey, "");
            if (!string.IsNullOrEmpty(paletteJson))
            {
                try
                {
                    var d = JsonUtility.FromJson<PaletteData>(paletteJson);
                    if (d?.r != null && d.r.Length == 10)
                    {
                        for (int i = 0; i < 10; i++)
                            _palette[i] = new Color(d.r[i], d.g[i], d.b[i], 1f);
                    }
                    else Array.Copy(DefaultPalette, _palette, 10);
                }
                catch { Array.Copy(DefaultPalette, _palette, 10); }
            }
            else Array.Copy(DefaultPalette, _palette, 10);

            // Load tab→color assignments
            string tabJson = EditorPrefs.GetString(TabColorsKey, "");
            if (!string.IsNullOrEmpty(tabJson))
            {
                try
                {
                    var d = JsonUtility.FromJson<TabColorData>(tabJson);
                    if (d?.pairs != null)
                        foreach (var p in d.pairs)
                            if (!string.IsNullOrEmpty(p.key))
                                _tabColors[p.key] = Mathf.Clamp(p.colorIndex, 0, 9);
                }
                catch { }
            }
        }

        private static void SaveTabColors()
        {
            if (_tabColors == null) return;
            var data = new TabColorData
            {
                pairs = _tabColors
                    .Select(kv => new TabColorPair { key = kv.Key, colorIndex = kv.Value })
                    .ToList()
            };
            EditorPrefs.SetString(TabColorsKey, JsonUtility.ToJson(data));
        }

        private static Color Hex(int rgb) => new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >>  8) & 0xFF) / 255f,
            ( rgb        & 0xFF) / 255f);

        [Serializable] private class PaletteData   { public float[] r; public float[] g; public float[] b; }
        [Serializable] private class TabColorData  { public List<TabColorPair> pairs; }
        [Serializable] private class TabColorPair  { public string key; public int colorIndex; }
    }
}
