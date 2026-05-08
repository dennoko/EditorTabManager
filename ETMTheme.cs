using UnityEngine;
using UnityEditor;

namespace EditorTabManager
{
    internal static class ETMTheme
    {
        // ─── Colors (dennoko.dev color schema) ───────────────────────────────
        public static readonly Color Surface0        = Hex(0x121212);
        public static readonly Color Surface1        = Hex(0x1e1e1e);
        public static readonly Color Surface2        = Hex(0x2c2c2c);
        public static readonly Color Outline         = Hex(0x3a3a3a);
        public static readonly Color TextPrimary     = Hex(0xffffff);
        public static readonly Color TextSecondary   = Hex(0xcccccc);
        public static readonly Color TextTertiary    = Hex(0xaaaaaa);
        public static readonly Color TextDisabled    = Hex(0x555555);
        public static readonly Color SemanticError   = Hex(0x9b1b30);
        public static readonly Color SemanticSuccess = Hex(0x4caf50);
        public static readonly Color SemanticInfo    = Hex(0x64b5f6);

        // ─── Cached Textures ─────────────────────────────────────────────────
        private static Texture2D _texSurface1;
        private static Texture2D _texSurface2;

        // ─── Styles ──────────────────────────────────────────────────────────
        private static bool _initialized;

        public static GUIStyle TitleStyle             { get; private set; }
        public static GUIStyle MiniButtonStyle        { get; private set; }
        public static GUIStyle StatusInfoStyle        { get; private set; }
        public static GUIStyle StatusSuccessStyle     { get; private set; }
        public static GUIStyle StatusErrorStyle       { get; private set; }
        public static GUIStyle DragHandleStyle        { get; private set; }
        public static GUIStyle ListItemTextStyle      { get; private set; }
        public static GUIStyle ListItemHoverTextStyle { get; private set; }
        public static GUIStyle ListItemDragStyle      { get; private set; }
        public static GUIStyle EmptyStateStyle        { get; private set; }
        public static GUIStyle ColumnCountLabelStyle  { get; private set; }
        public static GUIStyle SectionHeaderStyle     { get; private set; }

        /// <summary>OnGUI の先頭で呼び出す。ドメインリロード後も自動再構築される。</summary>
        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            EnsureTextures();
            BuildStyles();
        }

        private static void EnsureTextures()
        {
            if (!_texSurface1) _texSurface1 = MakeTex(Surface1);
            if (!_texSurface2) _texSurface2 = MakeTex(Surface2);
        }

        private static void BuildStyles()
        {
            TitleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            TitleStyle.normal.textColor = TextPrimary;

            MiniButtonStyle = new GUIStyle(EditorStyles.miniButton);
            MiniButtonStyle.normal.textColor = TextTertiary;
            MiniButtonStyle.hover.textColor  = TextSecondary;

            // ── Status bar ───────────────────────────────────────────────────
            var statusBase = new GUIStyle(EditorStyles.helpBox)
            {
                border  = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(8, 8, 5, 5),
                margin  = new RectOffset(0, 0, 0, 0),
                fontSize = 11
            };

            StatusInfoStyle = new GUIStyle(statusBase);
            StatusInfoStyle.normal.background = _texSurface1;
            StatusInfoStyle.normal.textColor  = TextSecondary;

            StatusSuccessStyle = new GUIStyle(statusBase);
            StatusSuccessStyle.normal.background = MakeTex(Color.Lerp(Surface1, SemanticSuccess, 0.3f));
            StatusSuccessStyle.normal.textColor  = SemanticSuccess;

            StatusErrorStyle = new GUIStyle(statusBase);
            StatusErrorStyle.normal.background = MakeTex(Color.Lerp(Surface1, SemanticError, 0.5f));
            StatusErrorStyle.normal.textColor  = new Color(1f, 0.65f, 0.65f);

            // ── List items ───────────────────────────────────────────────────
            DragHandleStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize  = 11
            };
            DragHandleStyle.normal.textColor = TextDisabled;

            ListItemTextStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize  = 12
            };
            ListItemTextStyle.normal.textColor = TextSecondary;

            ListItemHoverTextStyle = new GUIStyle(ListItemTextStyle);
            ListItemHoverTextStyle.normal.textColor = TextPrimary;

            ListItemDragStyle = new GUIStyle(ListItemTextStyle);
            ListItemDragStyle.normal.textColor = TextDisabled;

            EmptyStateStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize  = 11
            };
            EmptyStateStyle.normal.textColor = TextDisabled;

            ColumnCountLabelStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize  = 10
            };
            ColumnCountLabelStyle.normal.textColor = TextSecondary;

            SectionHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 10,
                margin   = new RectOffset(0, 0, 0, 2)
            };
            SectionHeaderStyle.normal.textColor = TextTertiary;
        }

        // ─── Texture Utilities ───────────────────────────────────────────────
        private static Texture2D MakeTex(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static Color Hex(int rgb) => new Color(
            ((rgb >> 16) & 0xFF) / 255f,
            ((rgb >>  8) & 0xFF) / 255f,
            ( rgb        & 0xFF) / 255f);
    }
}
