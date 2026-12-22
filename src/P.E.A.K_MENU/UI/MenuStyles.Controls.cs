using System.Collections.Generic;
using UnityEngine;

namespace P.E.A.K_MENU.UI;

// The spawn grid keeps ActionButton. Only form controls use these variants.
internal sealed partial class MenuStyles
{
    internal GUIStyle ShortcutLabel { get; private set; } = null!;
    internal GUIStyle RowLabel { get; private set; } = null!;
    internal GUIStyle NumberField { get; private set; } = null!;
    internal GUIStyle EndToggle { get; private set; } = null!;
    internal GUIStyle Control { get; private set; } = null!;
    internal GUIStyle Primary { get; private set; } = null!;
    internal GUIStyle Reset { get; private set; } = null!;
    internal GUIStyle Heading { get; private set; } = null!;
    internal GUIStyle ItemPanel { get; private set; } = null!;

    private readonly List<Texture2D> _controlTextures = new();
    private GUISkin? _controlSkin;

    private static Color Rgb(int hex) =>
        new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

    private Texture2D Tile(int fill, int edge, int radius = 7)
    {
        var texture = CreateRoundedTexture(Rgb(fill), Rgb(edge), radius, 1, 40);
        _controlTextures.Add(texture);
        return texture;
    }

    private void InitializeControls()
    {
        ItemPanel = new GUIStyle(Content);
        var hover = Tile(0x2C4967, 0x81CEFF);
        var pressed = Tile(0x194474, 0xACE4FF);
        GUIStyle Button(int fill, int edge, int text)
        {
            var style = new GUIStyle(ActionButton)
            {
                border = new RectOffset(8, 8, 8, 8),
                margin = new RectOffset(0, 10, 8, 8),
                padding = new RectOffset(8, 8, 3, 3),
                fontSize = 15
            };
            ApplyBackgroundToAllStates(style, Tile(fill, edge), Rgb(text));
            SetState(style.hover, hover, Color.white);
            SetState(style.active, pressed, Color.white);
            return style;
        }

        Control = Button(0x223A57, 0x507194, 0xEEF7FF);
        Primary = Button(0x22598E, 0x69B7F8, 0xFFFFFF);
        Reset = Button(0x19293E, 0x425974, 0xC7D9EE);
        Reset.fontStyle = FontStyle.Normal;
        Reset.margin.right = 0;

        foreach (var style in new[] { CategoryButton, CategoryButtonSelected })
        {
            style.alignment = TextAnchor.MiddleLeft;
            // Icon starts at 10 and is 24 wide. Leave a 12-unit gap.
            style.padding = new RectOffset(46, 5, 2, 2);
            style.margin = new RectOffset(0, 0, 8, 8);
            style.wordWrap = false;
            style.fontSize = 15;
        }
        SetState(CategoryButton.normal, Tile(0x1B2B42, 0x39516D), Rgb(0xE2EFFF));
        SetState(CategoryButton.hover, hover, Color.white);
        SetState(CategoryButton.active, pressed, Color.white);
        Toggle.fixedHeight = 38f;
        Toggle.margin = new RectOffset(0, 10, 8, 8);
        SetState(Toggle.normal, Tile(0x1B304B, 0x51789C), Rgb(0xE0EEFF));
        SetState(TextField.normal, Tile(0x0B1627, 0x597895), Rgb(0xF1F8FF));
        MutedLabel.fontSize = 14;
        MutedLabel.normal.textColor = Rgb(0xC0D1E6);
        ShortcutLabel = new GUIStyle(MutedLabel)
        {
            alignment = TextAnchor.MiddleRight, wordWrap = false,
            margin = new RectOffset(0, 4, 8, 8), padding = new RectOffset()
        };
        RowLabel = new GUIStyle(Label)
        {
            alignment = TextAnchor.MiddleLeft, wordWrap = false,
            margin = new RectOffset(0, 8, 8, 8), padding = new RectOffset()
        };
        NumberField = new GUIStyle(TextField)
        {
            alignment = TextAnchor.MiddleCenter,
            margin = new RectOffset(12, 12, 8, 8), padding = new RectOffset(6, 6, 2, 2)
        };
        EndToggle = new GUIStyle(Toggle) { margin = new RectOffset(0, 0, 8, 8) };
        SidebarTitle.normal.textColor = Rgb(0xA7CCF7);
        SectionTitle.normal.textColor = Rgb(0xA6DFFF);
        Heading = new GUIStyle(SectionTitle)
        {
            fontSize = 16, stretchHeight = false, fixedHeight = 24f,
            margin = new RectOffset(2, 0, 6, 6)
        };
    }

    // Only access GUI.skin while inside OnGUI. Cache once per theme.
    internal GUISkin GetControlSkin()
    {
        if (_controlSkin != null) return _controlSkin;

        var skin = Object.Instantiate(GUI.skin);
        skin.hideFlags = HideFlags.HideAndDontSave;
        var track = Tile(0x0A1220, 0x415572, 6);
        var thumb = Tile(0x81C6F8, 0xA4DDFF, 6);
        var hover = Tile(0xBBE8FF, 0xDBF5FF, 6);
        var pressed = Tile(0xBCADFF, 0xD5CAFF, 6);
        foreach (bool vertical in new[] { true, false })
        {
            var rail = vertical ? skin.verticalScrollbar : skin.horizontalScrollbar;
            var grip = vertical ? skin.verticalScrollbarThumb : skin.horizontalScrollbarThumb;
            foreach (var style in new[] { rail, grip })
            {
                style.border = new RectOffset(7, 7, 7, 7);
                style.padding = new RectOffset();
                style.overflow = new RectOffset();
                style.margin = new RectOffset();
                style.fixedWidth = vertical ? 14 : 0;
                style.fixedHeight = vertical ? 0 : 14;
            }
            if (vertical) rail.margin.left = 6;
            else rail.margin.top = 6;
            ApplyBackgroundToAllStates(rail, track, Color.white);
            ApplyBackgroundToAllStates(grip, thumb, Color.white);
            grip.hover.background = hover;
            grip.active.background = pressed;
        }

        // Keep a 20-unit hit area around the thinner visible rail.
        skin.horizontalSlider = new GUIStyle(skin.horizontalSlider)
        {
            fixedHeight = 20, fixedWidth = 0, stretchWidth = true, stretchHeight = false,
            border = new RectOffset(5, 5, 5, 5), margin = new RectOffset(4, 4, 7, 7),
            padding = new RectOffset(), overflow = new RectOffset(0, 0, -5, -5)
        };
        skin.horizontalSliderThumb = new GUIStyle(skin.horizontalSliderThumb)
        {
            fixedHeight = 20, fixedWidth = 22, border = new RectOffset(9, 9, 9, 9),
            margin = new RectOffset(), padding = new RectOffset(), overflow = new RectOffset()
        };
        ApplyBackgroundToAllStates(skin.horizontalSlider, Tile(0x4B7598, 0x86C3EB, 4), Color.white);
        ApplyBackgroundToAllStates(skin.horizontalSliderThumb, Tile(0x8EEAFF, 0xE6FAFF, 8), Color.white);
        skin.horizontalSliderThumb.hover.background = Tile(0xFFFFFF, 0x79DFFF, 8);
        skin.horizontalSliderThumb.active.background = Tile(0xFFD680, 0xFFFAE0, 8);
        _controlSkin = skin;
        return skin;
    }

    private void DisposeControls()
    {
        if (_controlSkin != null) Object.Destroy(_controlSkin);
        _controlSkin = null;
        foreach (var texture in _controlTextures) DestroyTexture(texture);
        _controlTextures.Clear();
    }
}
