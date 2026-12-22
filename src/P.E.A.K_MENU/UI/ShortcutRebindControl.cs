using P.E.A.K_MENU.Input;
using UnityEngine;

namespace P.E.A.K_MENU.UI;

internal sealed class ShortcutRebindControl
{
    private FeatureShortcutAction?
        _waitingForAction;

    internal void DrawButtons(
        FeatureShortcutAction action,
        MenuStyles styles)
    {
        FeatureInputBinding binding = FeatureInputSettings.GetBinding(action);
        if (DrawBinding(styles, binding.DisplayName, _waitingForAction == action ? "请按按键或滚轮..." : null))
        {
            _waitingForAction = action;
            MenuState.IsRebinding = true;
        }

        if (GUILayout.Button(
                "恢复默认",
                styles.Reset,
                GUILayout.Width(100f),
                GUILayout.Height(38f)))
        {
            Cancel();
            FeatureInputSettings.ResetBinding(action);
        }
    }

    internal static bool DrawBinding(MenuStyles styles, string key, string? prompt)
    {
        const float width = 166f;
        GUILayout.Label("快捷键：", styles.ShortcutLabel, GUILayout.Width(62f), GUILayout.Height(38f));
        string text = prompt ?? $"{key}（点击修改）";
        if (prompt == null && styles.Control.CalcSize(new GUIContent(text)).x > width)
            text = key;

        return GUILayout.Button(text, styles.Control, GUILayout.Width(width), GUILayout.Height(38f));
    }

    internal void CaptureEvent()
    {
        if (_waitingForAction is null)
        {
            return;
        }

        Event currentEvent = Event.current;

        if (currentEvent is null)
        {
            return;
        }

        if (currentEvent.type == EventType.KeyDown &&
            currentEvent.keyCode == KeyCode.Escape)
        {
            Cancel();
            currentEvent.Use();
            return;
        }

        if (!FeatureInputBinding.TryCapture(
                currentEvent,
                out FeatureInputBinding binding))
        {
            return;
        }

        FeatureInputSettings.SetBinding(
            _waitingForAction.Value,
            binding
        );

        Cancel();
        currentEvent.Use();
    }

    private void Cancel()
    {
        _waitingForAction = null;
        MenuState.IsRebinding = false;
    }
}
