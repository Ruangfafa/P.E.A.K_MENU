using System;
using P.E.A.K_MENU.Features.Teleport;
using P.E.A.K_MENU.Input;
using UnityEngine;
namespace P.E.A.K_MENU.UI;

internal static class TeleportSelector
{
    private static readonly CursorController Cursor = new();
    private static Vector2 _scroll;
    private static MenuStyles? _styles;
    private static MenuTheme _theme;
    internal static bool IsHeld => !MenuState.IsOpen && !MenuState.IsRebinding &&
        Enum.TryParse<KeyCode>(FeatureInputSettings.GetBinding(FeatureShortcutAction.TeleportSelector).Value, true, out var key) &&
        key != KeyCode.None && key != KeyCode.Mouse0 && key != KeyCode.Mouse1 && UnityEngine.Input.GetKey(key);
    internal static bool IsOpen { get; private set; }
    internal static void Update(bool allowed)
    {
        if (!allowed || !IsHeld || !TeleportRuntime.IsInitialized || Character.localCharacter == null)
        { Close(); return; }
        if (!IsOpen)
        {
            TeleportRuntime.Service.RefreshPlayers();
            _scroll = Vector2.zero;
            IsOpen = true;
            Cursor.Release();
        }
    }
    internal static void LateUpdate()
    {
        if (IsOpen && IsHeld) Cursor.MaintainReleased();
        else Close();
    }
    internal static void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Cursor.Restore();
    }
    internal static void Draw()
    {
        if (!IsOpen || !IsHeld) return;
        if (_styles == null || _theme != MenuSettings.Theme) { _styles?.Dispose(); _theme = MenuSettings.Theme; _styles = new MenuStyles(_theme); }
        float width = Mathf.Min(420f, MenuViewport.Width - 24f);
        float height = Mathf.Min(460f, MenuViewport.Height - 24f);
        var area = new Rect((MenuViewport.Width - width) / 2f, (MenuViewport.Height - height) / 2f, width, height);
        var tint = GUI.backgroundColor;
        GUI.backgroundColor = new Color(tint.r, tint.g, tint.b, 0.72f);
        using (new GUILayout.AreaScope(area, GUIContent.none, _styles.Content))
        {
            GUILayout.Label("按住传送键 · 移动鼠标选择玩家", _styles.SectionTitle, GUILayout.Height(32));
            GUILayout.Label(TeleportNetwork.CanBring ? "左键：传送过去    右键：传送过来" : "左键：传送过去    房主未开放拉人", _styles.MutedLabel, GUILayout.Height(48));
            using (var scroll = new GUILayout.ScrollViewScope(_scroll, GUILayout.ExpandHeight(true)))
            {
                _scroll = scroll.scrollPosition;
                var service = TeleportRuntime.Service;
                var players = new System.Collections.Generic.List<TeleportPlayerEntry>(service.Players);
                if (players.Count == 0) GUILayout.Label("当前没有其他玩家。", _styles.Label);
                foreach (var player in players)
                {
                    Rect row = GUILayoutUtility.GetRect(new GUIContent(player.DisplayName), _styles.ActionButton,
                        GUILayout.Height(40f), GUILayout.ExpandWidth(true));
                    bool hovered = row.Contains(Event.current.mousePosition);
                    if (Event.current.type == EventType.Repaint)
                        _styles.ActionButton.Draw(row, new GUIContent(player.DisplayName), hovered, false, hovered, false);
                    if (hovered && Event.current.type == EventType.MouseDown && Event.current.button <= 1)
                    {
                        int button = Event.current.button;
                        Event.current.Use();
                        if (button == 0) service.TeleportLocalTo(player);
                        else if (TeleportNetwork.CanBring) service.BringPlayerToLocal(player);

                    }
                }
            }
            GUILayout.Label(TeleportRuntime.Service.LastStatus, _styles.MutedLabel, GUILayout.Height(48));
        }
        GUI.backgroundColor = tint;
    }
}
