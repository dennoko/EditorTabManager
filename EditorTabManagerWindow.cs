using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace EditorTabManager
{
    public class EditorTabManagerWindow : EditorWindow
    {
        // ─── Status ──────────────────────────────────────────────────────────
        private enum StatusType { Info, Success, Error }
        private string     _statusMessage   = "Ready";
        private StatusType _statusType      = StatusType.Info;
        private double     _statusResetTime = -1.0;

        // ─── Tab List ─────────────────────────────────────────────────────────
        private List<EditorWindow> _tabs = new List<EditorWindow>();

        // ─── Drag & Drop ─────────────────────────────────────────────────────
        private int     _dragSourceIndex  = -1;
        private int     _dropTargetIndex  = -1;
        private int     _dropTargetCol    = 0;
        private bool    _isDragging       = false;
        private Vector2 _mouseDownPos;

        // ─── Scroll & Layout ─────────────────────────────────────────────────
        private Vector2 _scrollPosition;
        private Rect    _listAreaRect;
        private float   _contentWidth;

        // ─── Column layout ───────────────────────────────────────────────────
        private int _columnCount = 1;
        private const int MaxColumns = 4;

        // ─── Settings Panel ──────────────────────────────────────────────────
        private bool    _settingsOpen   = false;
        private Vector2 _settingsScroll;

        // ─── Color Picker Overlay ────────────────────────────────────────────
        private int   _colorPickerIndex      = -1;
        private float _colorPickerAnchorX;
        private float _colorPickerAnchorTop;
        private float _colorPickerAnchorBottom;
        private Rect  _colorPickerPanelRect;

        // ─── Persistence ─────────────────────────────────────────────────────
        private TabManagerSettings _settings;

        // ─── Auto-sync ───────────────────────────────────────────────────────
        private double _lastRefreshTime;
        private const double RefreshInterval = 1.0;

        // ─── Layout constants ────────────────────────────────────────────────
        private const float ItemHeight   = 28f;
        private const float HeaderHeight = 50f;
        private const float StatusHeight = 28f;

        // ─── Window Registration ─────────────────────────────────────────────
        [MenuItem("dennokoworks/Editor Tab Manager")]
        public static void ShowWindow()
        {
            var win = GetWindow<EditorTabManagerWindow>("Tab Manager");
            win.minSize = new Vector2(200, 200);
        }

        // ─── Lifecycle ───────────────────────────────────────────────────────
        private void OnEnable()
        {
            _settings    = TabManagerSettings.Load();
            _columnCount = Mathf.Clamp(_settings.columnCount, 1, MaxColumns);
            RefreshTabs(applyOrder: true);
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
        }

        private void OnEditorUpdate()
        {
            if (EditorApplication.timeSinceStartup - _lastRefreshTime < RefreshInterval) return;
            _lastRefreshTime = EditorApplication.timeSinceStartup;
            if (RefreshTabs(applyOrder: false))
                Repaint();
        }

        // ─── OnGUI Entry Point ───────────────────────────────────────────────
        private void OnGUI()
        {
            if (_statusResetTime > 0 && EditorApplication.timeSinceStartup > _statusResetTime)
            {
                _statusMessage   = "Ready";
                _statusType      = StatusType.Info;
                _statusResetTime = -1.0;
            }

            ETMTheme.Initialize();
            EditorGUI.DrawRect(new Rect(0, 0, position.width, position.height), ETMTheme.Surface0);

            // Must run before drawing the list: handles drag events and closes
            // the color picker when clicking outside the picker panel.
            HandleGlobalDragEvents();

            DrawHeader();

            if (_settingsOpen)
                DrawSettingsPanel();
            else
                DrawListArea();

            DrawStatusBar();

            // Draw color picker on top of everything (window space, outside scroll view)
            if (!_settingsOpen && _colorPickerIndex >= 0)
                DrawColorPickerOverlay();
        }

        // ─── Header ──────────────────────────────────────────────────────────
        private void DrawHeader()
        {
            EditorGUILayout.Space(6);

            GUILayout.BeginHorizontal();
            GUILayout.Space(8);
            GUILayout.Label("Tab Manager", ETMTheme.TitleStyle);
            GUILayout.FlexibleSpace();

            // Column count controls: [−] N [+]
            using (new EditorGUI.DisabledGroupScope(_columnCount <= 1))
            {
                if (GUILayout.Button("−", ETMTheme.MiniButtonStyle, GUILayout.Width(20)))
                    SetColumnCount(_columnCount - 1);
            }
            GUILayout.Label(_columnCount.ToString(), ETMTheme.ColumnCountLabelStyle, GUILayout.Width(18));
            using (new EditorGUI.DisabledGroupScope(_columnCount >= MaxColumns))
            {
                if (GUILayout.Button("+", ETMTheme.MiniButtonStyle, GUILayout.Width(20)))
                    SetColumnCount(_columnCount + 1);
            }

            GUILayout.Space(6);

            if (GUILayout.Button("Refresh", ETMTheme.MiniButtonStyle))
            {
                RefreshTabs(applyOrder: false);
                SetStatus("Refreshed.", StatusType.Success);
            }

            GUILayout.Space(4);

            if (GUILayout.Button(_settingsOpen ? "Close" : "Settings", ETMTheme.MiniButtonStyle))
            {
                _settingsOpen     = !_settingsOpen;
                _colorPickerIndex = -1;
            }

            GUILayout.Space(8);
            GUILayout.EndHorizontal();

            EditorGUILayout.Space(4);
            DrawSeparator();
        }

        // ─── List Area ───────────────────────────────────────────────────────
        private void DrawListArea()
        {
            int   cols        = Mathf.Max(_columnCount, 1);
            int   count       = _tabs.Count;
            int   itemsPerCol = (cols <= 1 || count == 0) ? count : Mathf.CeilToInt(count / (float)cols);
            float totalContentH = Mathf.Max(itemsPerCol * ItemHeight, 1f);

            float availableH = position.height - HeaderHeight - StatusHeight;
            float listAreaH  = Mathf.Clamp(totalContentH, ItemHeight, Mathf.Max(availableH, ItemHeight));

            _listAreaRect = GUILayoutUtility.GetRect(0, listAreaH, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(_listAreaRect, ETMTheme.Surface1);

            bool  needsScrollbar = totalContentH > listAreaH;
            float contentW       = _listAreaRect.width - (needsScrollbar ? 14f : 0f);
            _contentWidth        = contentW;
            var   viewRect       = new Rect(0, 0, contentW, totalContentH);

            var sv = new Vector2(0, _scrollPosition.y);
            sv = GUI.BeginScrollView(_listAreaRect, sv, viewRect);
            _scrollPosition.y = sv.y;

            if (count == 0)
            {
                GUI.Label(new Rect(0, 0, contentW, ItemHeight), "No windows open.", ETMTheme.EmptyStateStyle);
            }
            else
            {
                float colWidth = contentW / cols;

                for (int c = 1; c < cols; c++)
                    EditorGUI.DrawRect(new Rect(c * colWidth, 0, 1, totalContentH), ETMTheme.Outline);

                for (int i = 0; i < count; i++)
                {
                    if (_tabs[i] == null) continue;
                    int col = (itemsPerCol > 0) ? i / itemsPerCol : 0;
                    int row = (itemsPerCol > 0) ? i % itemsPerCol : i;
                    if (col >= cols) col = cols - 1;
                    DrawListItem(i, new Rect(col * colWidth, row * ItemHeight, colWidth, ItemHeight), col);
                }

                if (_isDragging && _dropTargetIndex >= 0 && _dropTargetIndex <= count)
                {
                    float colWidth2 = contentW / cols;
                    int   dc        = Mathf.Clamp(_dropTargetCol, 0, cols - 1);
                    int   dr        = (itemsPerCol > 0) ? _dropTargetIndex - dc * itemsPerCol : _dropTargetIndex;
                    EditorGUI.DrawRect(
                        new Rect(dc * colWidth2, dr * ItemHeight - 1f, colWidth2, 2f),
                        ETMTheme.SemanticInfo);
                }
            }

            GUI.EndScrollView();

            EditorGUI.DrawRect(new Rect(_listAreaRect.x, _listAreaRect.y, _listAreaRect.width, 1f), ETMTheme.Outline);
            EditorGUI.DrawRect(new Rect(_listAreaRect.x, _listAreaRect.yMax - 1f, _listAreaRect.width, 1f), ETMTheme.Outline);
        }

        // Runs inside GUI.BeginScrollView — mousePosition is in content (scroll) space.
        private void DrawListItem(int index, Rect itemRect, int colIndex)
        {
            var    window   = _tabs[index];
            var    e        = Event.current;
            string tabKey   = $"{window.GetType().Name}::{window.titleContent.text}";
            int    colorIdx = GlobalColorSettings.GetTabColorIndex(tabKey);
            bool   isHover  = !_isDragging && itemRect.Contains(e.mousePosition);
            bool   isDragSrc = _isDragging && _dragSourceIndex == index;

            // Background
            if (isDragSrc)    EditorGUI.DrawRect(itemRect, ETMTheme.Surface2);
            else if (isHover) EditorGUI.DrawRect(itemRect, Color.Lerp(ETMTheme.Surface1, ETMTheme.Surface2, 0.7f));

            // Drag handle
            var handleRect = new Rect(itemRect.x + 2, itemRect.y, 18, itemRect.height);
            GUI.Label(handleRect, "≡", ETMTheme.DragHandleStyle);

            float cx = handleRect.xMax + 4;

            // Color dot (10×10, clickable)
            float dotY    = itemRect.y + (itemRect.height - 10) * 0.5f;
            var   dotRect = new Rect(cx, dotY, 10, 10);
            EditorGUI.DrawRect(dotRect, GlobalColorSettings.Palette[colorIdx]);
            DrawBorder(dotRect, ETMTheme.Outline);
            cx = dotRect.xMax + 4;

            // Window icon
            var icon = window.titleContent.image;
            if (icon != null)
            {
                float iconY = itemRect.y + (itemRect.height - 16) * 0.5f;
                GUI.DrawTexture(new Rect(cx, iconY, 16, 16), icon, ScaleMode.ScaleToFit);
                cx += 20;
            }

            // Title
            var textRect  = new Rect(cx, itemRect.y, itemRect.xMax - cx - 4, itemRect.height);
            var textStyle = isDragSrc ? ETMTheme.ListItemDragStyle
                          : isHover   ? ETMTheme.ListItemHoverTextStyle
                                      : ETMTheme.ListItemTextStyle;
            GUI.Label(textRect, window.titleContent.text, textStyle);

            // Row separator
            EditorGUI.DrawRect(new Rect(itemRect.x, itemRect.yMax - 1, itemRect.width, 1f), ETMTheme.Outline);

            // ─ Events ────────────────────────────────────────────────────────
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                // Check if the click lands on the picker panel (window space).
                // Convert content-space mouse pos to window space for the check.
                if (_colorPickerIndex >= 0)
                {
                    var wm = new Vector2(
                        e.mousePosition.x + _listAreaRect.x,
                        e.mousePosition.y + _listAreaRect.y - _scrollPosition.y);
                    if (_colorPickerPanelRect.Contains(wm)) return;
                }

                if (dotRect.Contains(e.mousePosition))
                {
                    // Toggle the color picker for this item
                    if (_colorPickerIndex == index)
                    {
                        _colorPickerIndex = -1;
                    }
                    else
                    {
                        _colorPickerIndex      = index;
                        _colorPickerAnchorX    = dotRect.x    + _listAreaRect.x;
                        _colorPickerAnchorTop  = dotRect.y    + _listAreaRect.y - _scrollPosition.y;
                        _colorPickerAnchorBottom = dotRect.yMax + _listAreaRect.y - _scrollPosition.y + 2;
                    }
                    e.Use();
                }
                else if (itemRect.Contains(e.mousePosition))
                {
                    _colorPickerIndex = -1;
                    _dragSourceIndex  = index;
                    _mouseDownPos     = e.mousePosition;
                    _isDragging       = false;
                    _dropTargetIndex  = index;
                    _dropTargetCol    = colIndex;
                    e.Use();
                }
            }
        }

        // ─── Color Picker Overlay ─────────────────────────────────────────────
        // Drawn in window space, after EndScrollView, so it renders on top.
        private void DrawColorPickerOverlay()
        {
            if (_colorPickerIndex < 0 || _colorPickerIndex >= _tabs.Count
                || _tabs[_colorPickerIndex] == null) return;

            var    palette = GlobalColorSettings.Palette;
            var    window  = _tabs[_colorPickerIndex];
            string tabKey  = $"{window.GetType().Name}::{window.titleContent.text}";
            int    curIdx  = GlobalColorSettings.GetTabColorIndex(tabKey);

            const float sz     = 22f;
            const float gap    = 3f;
            const int   perRow = 5;
            const float pad    = 6f;

            float panelW = perRow * sz + (perRow - 1) * gap + pad * 2;
            float panelH = 2   * sz + gap               + pad * 2;

            float px = Mathf.Clamp(_colorPickerAnchorX, 0, position.width - panelW);
            float py = _colorPickerAnchorBottom;
            if (py + panelH > position.height - StatusHeight)
                py = _colorPickerAnchorTop - panelH - 2;
            py = Mathf.Clamp(py, HeaderHeight, position.height - panelH);

            _colorPickerPanelRect = new Rect(px, py, panelW, panelH);

            EditorGUI.DrawRect(_colorPickerPanelRect, ETMTheme.Surface2);
            DrawBorder(_colorPickerPanelRect, ETMTheme.Outline);

            var e = Event.current;

            for (int i = 0; i < 10; i++)
            {
                int   row = i / perRow;
                int   col = i % perRow;
                var   sr  = new Rect(px + pad + col * (sz + gap), py + pad + row * (sz + gap), sz, sz);

                EditorGUI.DrawRect(sr, palette[i]);
                DrawBorder(sr, i == curIdx ? Color.white : ETMTheme.Outline);

                if (e.type == EventType.MouseDown && e.button == 0 && sr.Contains(e.mousePosition))
                {
                    GlobalColorSettings.SetTabColorIndex(tabKey, i);
                    _colorPickerIndex = -1;
                    Repaint();
                    e.Use();
                    return;
                }
            }
        }

        // ─── Settings Panel ───────────────────────────────────────────────────
        private void DrawSettingsPanel()
        {
            EditorGUILayout.Space(8);

            GUILayout.BeginHorizontal();
            GUILayout.Space(8);
            GUILayout.Label("PALETTE", ETMTheme.SectionHeaderStyle);
            GUILayout.EndHorizontal();

            DrawSeparator();

            _settingsScroll = EditorGUILayout.BeginScrollView(_settingsScroll, GUILayout.ExpandHeight(true));

            var palette = GlobalColorSettings.Palette;
            for (int i = 0; i < 10; i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(8);

                // Color swatch preview
                var   prev      = palette[i];
                var   swatchR   = GUILayoutUtility.GetRect(16, 16, GUILayout.Width(16), GUILayout.Height(16));
                swatchR.y += 4;
                EditorGUI.DrawRect(swatchR, prev);
                DrawBorder(swatchR, ETMTheme.Outline);

                GUILayout.Space(6);
                GUILayout.Label($"Color {i + 1}", ETMTheme.ListItemTextStyle, GUILayout.Width(52));

                EditorGUI.BeginChangeCheck();
                var newColor = EditorGUILayout.ColorField(GUIContent.none, prev, true, false, false, GUILayout.Width(80));
                if (EditorGUI.EndChangeCheck())
                {
                    palette[i] = new Color(newColor.r, newColor.g, newColor.b, 1f);
                    GlobalColorSettings.SavePalette();
                    Repaint();
                }

                GUILayout.FlexibleSpace();
                GUILayout.Space(8);
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }

            EditorGUILayout.EndScrollView();

            DrawSeparator();

            GUILayout.BeginHorizontal();
            GUILayout.Space(8);
            if (GUILayout.Button("Reset to Default", ETMTheme.MiniButtonStyle))
            {
                GlobalColorSettings.ResetPaletteToDefault();
                SetStatus("Palette reset.", StatusType.Success);
                Repaint();
            }
            GUILayout.Space(8);
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
        }

        // ─── Global drag / click handler ─────────────────────────────────────
        private void HandleGlobalDragEvents()
        {
            // Close color picker when clicking outside the picker panel
            if (_colorPickerIndex >= 0 && Event.current.type == EventType.MouseDown)
            {
                if (!_colorPickerPanelRect.Contains(Event.current.mousePosition))
                    _colorPickerIndex = -1; // don't Use() — let click propagate
            }

            if (_dragSourceIndex < 0) return;

            var e = Event.current;

            if (e.type == EventType.MouseDrag)
            {
                if (!_isDragging && (e.mousePosition - _mouseDownPos).magnitude > 4f)
                    _isDragging = true;

                if (_isDragging)
                {
                    UpdateDropTarget(e.mousePosition);
                    Repaint();
                    e.Use();
                }
            }
            else if (e.type == EventType.MouseUp && e.button == 0)
            {
                if (_isDragging)
                {
                    UpdateDropTarget(e.mousePosition);
                    ApplyReorder(_dragSourceIndex, _dropTargetIndex);
                }
                else
                {
                    int idx = _dragSourceIndex;
                    if (idx >= 0 && idx < _tabs.Count && _tabs[idx] != null)
                        _tabs[idx].Focus();
                }

                _isDragging      = false;
                _dragSourceIndex = -1;
                _dropTargetIndex = -1;
                Repaint();
                e.Use();
            }
            else if (e.type == EventType.MouseLeaveWindow && _isDragging)
            {
                _isDragging      = false;
                _dragSourceIndex = -1;
                _dropTargetIndex = -1;
                Repaint();
            }
        }

        private void UpdateDropTarget(Vector2 mousePos)
        {
            int   count = _tabs.Count;
            if (count == 0) { _dropTargetIndex = 0; _dropTargetCol = 0; return; }

            float contentY    = mousePos.y - _listAreaRect.y + _scrollPosition.y;
            int   cols        = Mathf.Max(_columnCount, 1);
            int   itemsPerCol = (cols <= 1) ? count : Mathf.CeilToInt(count / (float)cols);
            float colWidth    = (_contentWidth > 0 ? _contentWidth : _listAreaRect.width) / cols;
            float contentX    = mousePos.x - _listAreaRect.x;

            int col = Mathf.Clamp(Mathf.FloorToInt(contentX / colWidth), 0, cols - 1);
            int row = Mathf.Clamp(Mathf.RoundToInt(contentY / ItemHeight), 0, itemsPerCol);

            _dropTargetCol   = col;
            int globalIdx    = (itemsPerCol > 0) ? col * itemsPerCol + row : row;
            _dropTargetIndex = Mathf.Clamp(globalIdx, 0, count);
        }

        // ─── Status Bar ───────────────────────────────────────────────────────
        private void DrawStatusBar()
        {
            GUIStyle style = _statusType switch
            {
                StatusType.Success => ETMTheme.StatusSuccessStyle,
                StatusType.Error   => ETMTheme.StatusErrorStyle,
                _                  => ETMTheme.StatusInfoStyle,
            };
            GUILayout.Box(_statusMessage, style, GUILayout.ExpandWidth(true));
        }

        // ─── Helpers ─────────────────────────────────────────────────────────
        private void DrawSeparator()
        {
            var rect = GUILayoutUtility.GetRect(0, 1, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, ETMTheme.Outline);
            EditorGUILayout.Space(4);
        }

        private static void DrawBorder(Rect r, Color color)
        {
            EditorGUI.DrawRect(new Rect(r.x,        r.y,        r.width, 1),       color);
            EditorGUI.DrawRect(new Rect(r.x,        r.yMax - 1, r.width, 1),       color);
            EditorGUI.DrawRect(new Rect(r.x,        r.y,        1,       r.height), color);
            EditorGUI.DrawRect(new Rect(r.xMax - 1, r.y,        1,       r.height), color);
        }

        private void SetStatus(string message, StatusType type, double autoResetSec = 3.0)
        {
            _statusMessage   = message;
            _statusType      = type;
            _statusResetTime = type == StatusType.Info
                ? -1.0
                : EditorApplication.timeSinceStartup + autoResetSec;
            Repaint();
        }

        private void SetColumnCount(int count)
        {
            _columnCount          = Mathf.Clamp(count, 1, MaxColumns);
            _settings.columnCount = _columnCount;
            _settings.Save();
            Repaint();
        }

        // ─── Tab Management ───────────────────────────────────────────────────
        private bool RefreshTabs(bool applyOrder)
        {
            var allWindows = Resources.FindObjectsOfTypeAll<EditorWindow>();
            var openSet    = new HashSet<EditorWindow>(
                allWindows.Where(w => w != null && !(w is EditorTabManagerWindow)));

            bool changed = false;

            int before = _tabs.Count;
            _tabs.RemoveAll(w => w == null || !openSet.Contains(w));
            if (_tabs.Count != before) changed = true;

            foreach (var w in openSet)
            {
                if (!_tabs.Contains(w)) { _tabs.Add(w); changed = true; }
            }

            if (applyOrder) RestoreSavedOrder();
            return changed;
        }

        private void RestoreSavedOrder()
        {
            var ordered = new List<EditorWindow>();
            foreach (var entry in _settings.tabOrder)
            {
                var match = _tabs.FirstOrDefault(w =>
                    w != null &&
                    w.GetType().Name == entry.typeName &&
                    w.titleContent.text == entry.title);
                if (match != null && !ordered.Contains(match))
                    ordered.Add(match);
            }
            foreach (var tab in _tabs)
                if (!ordered.Contains(tab)) ordered.Add(tab);
            _tabs = ordered;
        }

        private void ApplyReorder(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= _tabs.Count || fromIndex == toIndex) return;

            var item     = _tabs[fromIndex];
            _tabs.RemoveAt(fromIndex);
            int insertAt = Mathf.Clamp(toIndex > fromIndex ? toIndex - 1 : toIndex, 0, _tabs.Count);
            _tabs.Insert(insertAt, item);

            _settings.tabOrder = _tabs
                .Where(w => w != null)
                .Select(w => new TabEntry { typeName = w.GetType().Name, title = w.titleContent.text })
                .ToList();
            _settings.Save();

            SetStatus("Order saved.", StatusType.Success);
        }
    }
}
