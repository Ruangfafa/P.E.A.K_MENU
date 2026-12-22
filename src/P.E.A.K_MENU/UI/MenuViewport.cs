using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace P.E.A.K_MENU.UI;

// Window dimensions, pointer events and scroll offsets are in logical IMGUI units.
internal static class MenuViewport
{
    private static bool _canQueryDpi = Application.platform == RuntimePlatform.WindowsPlayer;
    private static float _nextQuery;
    private static float _dpi = 96f;

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);

    internal static float Scale { get; private set; } = 1f;
    internal static float Width => Screen.width / Scale;
    internal static float Height => Screen.height / Scale;

    internal static float CalculateScale(float width, float height, float dpi, float configured)
    {
        // Do not multiply OS scaling by resolution scaling (e.g. 4K at 200%).
        float resolution = Mathf.Min(width / 1920f, height / 1080f);
        float automatic = Mathf.Max(1f, Mathf.Max(dpi / 96f, resolution));
        float desired = configured > 0f ? configured : automatic;
        float limit = Mathf.Max(1f, Mathf.Min(width / 960f, height / 720f));
        return Mathf.Clamp(desired, 0.75f, Mathf.Min(limit, 3f));
    }

    internal static void Refresh(float configured)
    {
        // Monitor DPI can change while the render resolution stays the same.
        if (_canQueryDpi && Application.isFocused && Time.unscaledTime >= _nextQuery)
        {
            _nextQuery = Time.unscaledTime + 0.5f;
            try
            {
                IntPtr window = GetActiveWindow();
                uint dpi = window == IntPtr.Zero ? 0 : GetDpiForWindow(window);
                if (dpi > 0) _dpi = dpi;
            }
            catch (DllNotFoundException) { _canQueryDpi = false; }
            catch (EntryPointNotFoundException) { _canQueryDpi = false; }
        }

        Scale = CalculateScale(Screen.width, Screen.height, _dpi, configured);
    }

    internal static Vector2 ToLogicalScreenPoint(Vector2 point) =>
        GUIUtility.GUIToScreenPoint(point) / Scale;
}
