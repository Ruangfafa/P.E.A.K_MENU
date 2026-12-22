using System.Collections.Generic;
using P.E.A.K_MENU.Constants;
using P.E.A.K_MENU.UI.Pages;
using P.E.A.K_MENU.Features.Teleport;
using P.E.A.K_MENU.Features.BlowDart;
using UnityEngine;

namespace P.E.A.K_MENU.UI;

internal sealed class PeakMenuWindow
{
    private const float TitleBarHeight = 38f;
    private const float ResizeHandleMargin = 4f;
    
    private const float CategoryIconSize =
        24f;

    private const float CategoryIconLeftPadding =
        10f;

    private readonly CursorController _cursorController =
        new();

    private readonly Dictionary<MenuCategory, IMenuPage>
        _pages;

    private readonly Dictionary<MenuCategory, Vector2> _pageScroll = new();
    private MenuStyles? _styles;
    private MenuTheme _loadedTheme;

    private bool _isOpen;
    private bool _positionInitialized;
    private bool _closeAfterMouseRelease;
    private bool _disposed;

    private bool _isDragging;
    private bool _isResizing;

    private Vector2 _dragStartMouse;
    private Vector2 _dragStartPosition;

    private Vector2 _resizeStartMouse;
    private Vector2 _resizeStartSize;

    private Rect _windowRect;

    private MenuCategory _selectedCategory =
        MenuCategory.ItemSpawner;

    internal bool IsOpen => _isOpen;

    // Draw initializes one theme for the entire GUI event.
    private MenuStyles Styles => _styles!;

    internal PeakMenuWindow()
    {
        _loadedTheme =
            MenuSettings.Theme;

        _pages =
            new Dictionary<MenuCategory, IMenuPage>
            {
                { MenuCategory.HeldSize, new HeldSizePage() },
                { MenuCategory.Kick, new KickPage() },
                {
                    MenuCategory.ItemSpawner,
                    new ItemSpawnerPage()
                },
                {
                    MenuCategory.Teleport,
                    new TeleportPage()
                },
                {
                    MenuCategory.Flight,
                    new FlightPage()
                },
                {
                    MenuCategory.Status,
                    new StatusPage()
                },
                {
                    MenuCategory.BlowDart,
                    new BlowDartPage()
                },
                {
                    MenuCategory.Settings,
                    new SettingsPage()
                }
            };
    }

    internal void Toggle()
    {
        if (_isOpen)
        {
            Close();
            return;
        }

        Open();
    }

    internal void Open()
    {
        if (_disposed || _isOpen)
        {
            return;
        }

        _isOpen = true;
        _closeAfterMouseRelease = false;

        _isDragging = false;
        _isResizing = false;

        MenuState.IsOpen = true;

        _cursorController.Release();

        ApplyConfiguredWindowSize();

        Plugin.Log.LogInfo(
            "P.E.A.K_MENU opened."
        );
    }

    internal void Close()
    {
        if (!_isOpen &&
            !_closeAfterMouseRelease)
        {
            return;
        }

        FinishClose();
    }

    internal void Update()
    {
        if (_closeAfterMouseRelease)
        {
            bool mouseStillPressed =
                UnityEngine.Input.GetMouseButton(0) ||
                UnityEngine.Input.GetMouseButton(1) ||
                UnityEngine.Input.GetMouseButton(2);

            if (!mouseStillPressed)
            {
                FinishClose();
                return;
            }
        }

        if (!_isOpen)
        {
            return;
        }

        RecoverLostPointerRelease();
    }

    internal void LateUpdate()
    {
        if (_disposed ||
            (!_isOpen && !_closeAfterMouseRelease))
        {
            return;
        }

        _cursorController.MaintainReleased();
    }

    internal void Draw()
    {
        if (_disposed || !_isOpen)
        {
            return;
        }

        InitializePosition();

        var previousSkin = GUI.skin;
        try
        {
            EnsureCurrentTheme();
            GUI.skin = Styles.GetControlSkin();
            HandleWindowPointerInput();

            _windowRect = GUI.Window(
                ModConstants.WindowId,
                _windowRect,
                DrawWindowContents,
                ModConstants.WindowTitle,
                Styles.Window
            );

            ClampToScreen();
            HandleClickOutside();
        }
        catch (System.Exception exception)
        {
            Plugin.Log.LogError(
                $"Failed to draw P.E.A.K_MENU: " +
                $"{exception}"
            );

            Close();
        }
        finally
        {
            GUI.skin = previousSkin;
        }
    }

    internal void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Close();

        _styles?.Dispose();
        _styles = null;

        _disposed = true;
    }

    private void EnsureCurrentTheme()
    {
        MenuTheme currentTheme =
            MenuSettings.Theme;

        if (_styles is not null &&
            _loadedTheme == currentTheme)
        {
            return;
        }

        _styles?.Dispose();

        _loadedTheme = currentTheme;
        _styles = new MenuStyles(currentTheme);

        Plugin.Log.LogInfo(
            $"Applied menu theme: {currentTheme}"
        );
    }

    private void BeginCloseAfterMouseRelease()
    {
        if (!_isOpen ||
            _isDragging ||
            _isResizing)
        {
            return;
        }

        _closeAfterMouseRelease = true;

        MenuState.IsOpen = true;

        _cursorController.MaintainReleased();
    }

    private void FinishClose()
    {
        ((ItemSpawnerPage)_pages[MenuCategory.ItemSpawner]).LeavePage();
        _isOpen = false;
        _closeAfterMouseRelease = false;

        _isDragging = false;
        _isResizing = false;

        MenuState.IsOpen = false;
        MenuState.IsRebinding = false;

        _cursorController.Restore();

        Plugin.Log.LogInfo(
            "P.E.A.K_MENU closed."
        );
    }

    private void DrawWindowContents(
        int windowId)
    {
        DrawCustomTitleBar();

        GUILayout.Space(
            TitleBarHeight - 18f
        );

        try
        {
            GUILayout.BeginHorizontal();

            DrawSidebar();
            DrawCurrentPage();

            GUILayout.EndHorizontal();
        }
        catch (System.Exception exception)
        {
            Plugin.Log.LogError(
                $"Failed to draw menu contents: {exception}"
            );

            /*
             * 出错后尽可能修复 GUILayout 状态。
             * 即使 ItemSpawn 页面异常，也不会只剩一个空窗口。
             */
            try
            {
                GUILayout.EndHorizontal();
            }
            catch
            {
                // 当前布局组可能尚未成功建立。
            }

            DrawPageError(exception);
        }

        DrawResizeHandle();
        // Draw last inside the window: ordinary GUI outside GUI.Window is behind it.
        DrawItemTooltip();
    }

    private void DrawCustomTitleBar()
    {
        Rect titleRect = new(
            12f,
            0f,
            Mathf.Max(
                0f,
                _windowRect.width - 24f
            ),
            TitleBarHeight
        );

        GUIContent mainTitleContent =
            new(ModConstants.MainWindowTitle);

        GUIContent authorContent =
            new(ModConstants.WindowAuthorText);

        Vector2 mainTitleSize =
            Styles.WindowTitleBold.CalcSize(
                mainTitleContent
            );

        Vector2 authorSize =
            Styles.WindowTitleNormal.CalcSize(
                authorContent
            );

        float spacing = 14f;

        float totalWidth =
            mainTitleSize.x +
            spacing +
            authorSize.x;

        float startX = Mathf.Max(
            0f,
            titleRect.x +
            (titleRect.width - totalWidth) * 0.5f
        );

        float mainTitleY =
            titleRect.y +
            (titleRect.height - mainTitleSize.y) * 0.5f;

        float authorY =
            titleRect.y +
            (titleRect.height - authorSize.y) * 0.5f;

        GUI.Label(
            new Rect(
                startX,
                mainTitleY,
                mainTitleSize.x + 2f,
                mainTitleSize.y
            ),
            mainTitleContent,
            Styles.WindowTitleBold
        );

        GUI.Label(
            new Rect(
                startX + mainTitleSize.x + spacing,
                authorY,
                authorSize.x + 2f,
                authorSize.y
            ),
            authorContent,
            Styles.WindowTitleNormal
        );
    }

    private void DrawSidebar()
    {
        GUILayout.BeginVertical(
            Styles.Sidebar,
            GUILayout.Width(
                ModConstants.SidebarWidth
            ),
            GUILayout.ExpandHeight(true)
        );

        GUILayout.Label(
            "分类",
            Styles.SidebarTitle
        );

        GUILayout.Space(6f);

        DrawCategoryButton(
            MenuCategory.ItemSpawner,
            "物品生成"
        );

        DrawCategoryButton(
            MenuCategory.Teleport,
            "传送"
        );

        DrawCategoryButton(
            MenuCategory.Flight,
            "飞行"
        );

        DrawCategoryButton(
            MenuCategory.Status,
            "状态"
        );

        DrawCategoryButton(
            MenuCategory.BlowDart,
            "吹箭"
        );
        
        DrawCategoryButton(MenuCategory.HeldSize, "手持大小");
        DrawCategoryButton(MenuCategory.Kick, "踹人");
        GUILayout.FlexibleSpace();

        DrawCategoryButton(
            MenuCategory.Settings,
            "设置"
        );

        GUILayout.EndVertical();
    }

    private void DrawCategoryButton(
        MenuCategory category,
        string label)
    {
        bool isSelected =
            _selectedCategory == category;

        GUIStyle style =
            isSelected
                ? Styles.CategoryButtonSelected
                : Styles.CategoryButton;

        Texture2D? icon =
            GetCategoryIcon(
                category
            );

        /*
         * 先让 GUILayout 分配一个固定高度的按钮区域。
         * 不把大尺寸 Texture2D 交给 GUIContent，
         * 避免原图尺寸撑大侧栏。
         */
        Rect buttonRect =
            GUILayoutUtility.GetRect(
                GUIContent.none,
                style,
                GUILayout.Height(
                    ModConstants.CategoryButtonHeight
                ),
                GUILayout.ExpandWidth(true)
            );

        bool clicked =
            GUI.Button(
                buttonRect,
                label,
                style
            );

        if (icon is not null)
        {
            float iconY =
                buttonRect.y +
                (
                    buttonRect.height -
                    CategoryIconSize
                ) *
                0.5f;

            Rect iconRect =
                new(
                    buttonRect.x +
                    CategoryIconLeftPadding,
                    iconY,
                    CategoryIconSize,
                    CategoryIconSize
                );

            /*
             * ScaleMode.ScaleToFit 保持原图比例，
             * 不会把图标拉伸变形。
             */
            GUI.DrawTexture(
                iconRect,
                icon,
                ScaleMode.ScaleToFit,
                alphaBlend: true
            );
        }

        if (!clicked)
        {
            return;
        }

        if (isSelected &&
            category !=
            MenuCategory.Teleport)
        {
            return;
        }

        if (category ==
                MenuCategory.Teleport &&
            !TeleportRuntime.IsInitialized)
        {
            Plugin.Log.LogWarning(
                "TeleportRuntime is not initialized."
            );

            return;
        }

        if (category ==
            MenuCategory.Teleport)
        {
            /*
             * 无论是否已有其他玩家都允许进入页面；
             * 刷新结果和等待提示由页面负责显示。
             */
            TeleportRuntime
                .Service
                .RefreshPlayers();
        }

        ((ItemSpawnerPage)_pages[MenuCategory.ItemSpawner]).LeavePage();
        _selectedCategory =
            category;

        Plugin.Log.LogInfo(
            $"Selected menu category: {category}"
        );
    }
    
    private static Texture2D?
        GetCategoryIcon(
            MenuCategory category)
    {
        return category switch
        {
            MenuCategory.ItemSpawner =>
                MenuIcons.Item,

            MenuCategory.Teleport =>
                MenuIcons.Teleport,

            MenuCategory.Flight =>
                MenuIcons.Flight,

            MenuCategory.Status =>
                MenuIcons.Status,

            MenuCategory.HeldSize => MenuIcons.ItemResize,
            MenuCategory.Kick => MenuIcons.Kick,
            MenuCategory.BlowDart =>
                MenuIcons.BlowDart,

            _ =>
                null
        };
    }
    
    private void DrawItemTooltip()
    {
        if (_selectedCategory != MenuCategory.ItemSpawner || string.IsNullOrEmpty(GUI.tooltip) ||
            Event.current.type != EventType.Repaint ||
            !new Rect(0f, 0f, _windowRect.width, _windowRect.height).Contains(Event.current.mousePosition)) return;
        var style = new GUIStyle(Styles.Label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.UpperLeft,
            wordWrap = false,
            richText = false,
            fixedWidth = 0f,
            fixedHeight = 0f,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0)
        };
        string text = "ID: " + GUI.tooltip;
        float width = Mathf.Min(Mathf.Max(120f, style.CalcSize(new GUIContent(text)).x + 24f),
            Mathf.Min(420f, _windowRect.width - 16f));
        string wrapped;
        float height;
        do
        {
            wrapped = WrapTooltipText(text, style, width - 24f);
            int lines = wrapped.Split('\n').Length;
            height = Mathf.Ceil(Mathf.Max(style.CalcHeight(new GUIContent(wrapped), width - 24f),
                lines * Mathf.Max(style.lineHeight, style.fontSize + 3f))) + 20f;
            if (height <= _windowRect.height - 16f || style.fontSize <= 1) break;
            style.fontSize--;
        } while (true);
        Vector2 mouse = Event.current.mousePosition;
        float x = Mathf.Clamp(mouse.x + 16f, 8f, Mathf.Max(8f, _windowRect.width - width - 8f));
        float y = mouse.y + 22f;
        if (y + height > _windowRect.height - 8f) y = mouse.y - height - 12f;
        y = Mathf.Clamp(y, 8f, Mathf.Max(8f, _windowRect.height - height - 8f));
        GUI.Box(new Rect(x, y, width, height), GUIContent.none, Styles.Content);
        GUI.Label(new Rect(x + 12f, y + 10f, width - 24f, height - 20f), wrapped, style);
    }

    private static string WrapTooltipText(string text, GUIStyle style, float width)
    {
        var result = new System.Text.StringBuilder();
        var line = new System.Text.StringBuilder();
        var elements = System.Globalization.StringInfo.GetTextElementEnumerator(text.Replace("\r", ""));
        while (elements.MoveNext())
        {
            string element = elements.GetTextElement();
            if (element == "\n")
            {
                result.Append(line).Append('\n');
                line.Clear();
                continue;
            }
            if (line.Length > 0 && style.CalcSize(new GUIContent(line.ToString() + element)).x > width)
            {
                result.Append(line).Append('\n');
                line.Clear();
            }
            line.Append(element);
        }
        return result.Append(line).ToString();
    }

    private void DrawCurrentPage()
    {
        const float minBodyWidth = 560f;
        float available = Mathf.Floor(_windowRect.width) - Styles.Window.padding.horizontal
            - ModConstants.SidebarWidth - Styles.Sidebar.margin.right - Styles.Content.padding.horizontal;
        var panel = Styles.Content;
        // Keep the item grid at its existing width and balance the two gutters.
        // Other pages can use the whole row for labels, sliders and shortcut columns.
        if (_selectedCategory == MenuCategory.ItemSpawner && available > minBodyWidth)
        {
            int extra = (int)(available - minBodyWidth);
            panel = Styles.ItemPanel;
            panel.padding.left = Styles.Content.padding.left + extra / 2;
            panel.padding.right = Styles.Content.padding.right + extra - extra / 2;
            available = minBodyWidth;
        }

        GUILayout.BeginVertical(
            panel,
            GUILayout.ExpandWidth(true),
            GUILayout.ExpandHeight(true)
        );

        if (!_pages.TryGetValue(
                _selectedCategory,
                out IMenuPage? page))
        {
            GUILayout.Label(
                "页面不存在。",
                Styles.Label
            );

            GUILayout.EndVertical();
            return;
        }

        GUILayout.Label(
            page.Title,
            Styles.Title
        );

        DrawSeparator();

        GUILayout.Space(12f);

        _pageScroll.TryGetValue(_selectedCategory, out Vector2 scroll);
        using (var viewport = new GUILayout.ScrollViewScope(scroll,
                   GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
        {
            _pageScroll[_selectedCategory] = viewport.scrollPosition;
            // Keep action/shortcut/reset rows readable at the minimum window size.
            using (new GUILayout.VerticalScope(GUILayout.MinWidth(Mathf.Max(minBodyWidth, available)),
                       GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
            {
                page.Draw(Styles);
            }
        }

        GUILayout.EndVertical();
    }

    private void DrawSeparator()
    {
        Rect separatorRect =
            GUILayoutUtility.GetRect(
                1f,
                1f,
                GUILayout.ExpandWidth(true)
            );

        GUI.DrawTexture(
            separatorRect,
            Styles.SeparatorTexture,
            ScaleMode.StretchToFill
        );
    }

    private void DrawResizeHandle()
    {
        float handleSize =
            ModConstants.ResizeHandleSize;

        Rect localHandleRect = new(
            _windowRect.width
            - handleSize
            - ResizeHandleMargin,
            _windowRect.height
            - handleSize
            - ResizeHandleMargin,
            handleSize,
            handleSize
        );

        GUI.Box(
            localHandleRect,
            "◢",
            Styles.ResizeHandle
        );
    }

    private void HandleWindowPointerInput()
    {
        Event currentEvent =
            Event.current;

        if (currentEvent is null)
        {
            return;
        }

        Vector2 mousePosition =
            currentEvent.mousePosition;

        Rect titleBarRect =
            GetTitleBarScreenRect();

        Rect resizeHandleRect =
            GetResizeHandleScreenRect();

        switch (currentEvent.type)
        {
            case EventType.MouseDown:
                HandlePointerDown(
                    currentEvent,
                    mousePosition,
                    titleBarRect,
                    resizeHandleRect
                );
                break;

            case EventType.MouseDrag:
                HandlePointerDrag(
                    currentEvent,
                    mousePosition
                );
                break;

            case EventType.MouseUp:
                HandlePointerUp(
                    currentEvent
                );
                break;
        }
    }

    private void HandlePointerDown(
        Event currentEvent,
        Vector2 mousePosition,
        Rect titleBarRect,
        Rect resizeHandleRect)
    {
        if (currentEvent.button != 0)
        {
            return;
        }

        if (resizeHandleRect.Contains(
                mousePosition))
        {
            _isResizing = true;
            _isDragging = false;

            _resizeStartMouse =
                mousePosition;

            _resizeStartSize =
                new Vector2(
                    _windowRect.width,
                    _windowRect.height
                );

            currentEvent.Use();
            return;
        }

        if (titleBarRect.Contains(
                mousePosition))
        {
            _isDragging = true;
            _isResizing = false;

            _dragStartMouse =
                mousePosition;

            _dragStartPosition =
                new Vector2(
                    _windowRect.x,
                    _windowRect.y
                );

            currentEvent.Use();
        }
    }

    private void HandlePointerDrag(
        Event currentEvent,
        Vector2 mousePosition)
    {
        if (currentEvent.button != 0)
        {
            return;
        }

        if (_isResizing)
        {
            ResizeWindow(mousePosition);
            currentEvent.Use();
            return;
        }

        if (_isDragging)
        {
            MoveWindow(mousePosition);
            currentEvent.Use();
        }
    }

    private void HandlePointerUp(
        Event currentEvent)
    {
        if (currentEvent.button != 0)
        {
            return;
        }

        if (_isResizing)
        {
            _isResizing = false;

            SaveCurrentWindowSize();

            currentEvent.Use();
            return;
        }

        if (_isDragging)
        {
            _isDragging = false;
            currentEvent.Use();
        }
    }

    private void MoveWindow(
        Vector2 mousePosition)
    {
        Vector2 delta =
            mousePosition - _dragStartMouse;

        float newX =
            _dragStartPosition.x + delta.x;

        float newY =
            _dragStartPosition.y + delta.y;

        _windowRect.x = Mathf.Clamp(
            newX,
            0f,
            Mathf.Max(
                0f,
                Screen.width - _windowRect.width
            )
        );

        _windowRect.y = Mathf.Clamp(
            newY,
            0f,
            Mathf.Max(
                0f,
                Screen.height - _windowRect.height
            )
        );
    }

    private void ResizeWindow(
        Vector2 mousePosition)
    {
        Vector2 delta =
            mousePosition - _resizeStartMouse;

        float maximumWidth =
            Screen.width - _windowRect.x;

        float maximumHeight =
            Screen.height - _windowRect.y;

        float minimumWidth = Mathf.Min(
            ModConstants.MinimumWindowWidth,
            maximumWidth
        );

        float minimumHeight = Mathf.Min(
            ModConstants.MinimumWindowHeight,
            maximumHeight
        );

        _windowRect.width = Mathf.Clamp(
            _resizeStartSize.x + delta.x,
            minimumWidth,
            maximumWidth
        );

        _windowRect.height = Mathf.Clamp(
            _resizeStartSize.y + delta.y,
            minimumHeight,
            maximumHeight
        );
    }

    private Rect GetTitleBarScreenRect()
    {
        return new Rect(
            _windowRect.x,
            _windowRect.y,
            _windowRect.width,
            TitleBarHeight
        );
    }

    private Rect GetResizeHandleScreenRect()
    {
        float handleSize =
            ModConstants.ResizeHandleSize;

        return new Rect(
            _windowRect.x
            + _windowRect.width
            - handleSize
            - ResizeHandleMargin,

            _windowRect.y
            + _windowRect.height
            - handleSize
            - ResizeHandleMargin,

            handleSize,
            handleSize
        );
    }

    private void RecoverLostPointerRelease()
    {
        if (!_isDragging &&
            !_isResizing)
        {
            return;
        }

        if (UnityEngine.Input.GetMouseButton(0))
        {
            return;
        }

        if (_isResizing)
        {
            SaveCurrentWindowSize();
        }

        _isDragging = false;
        _isResizing = false;
    }

    private void SaveCurrentWindowSize()
    {
        MenuSettings.SetWindowSize(
            _windowRect.width,
            _windowRect.height
        );

        Plugin.Log.LogInfo(
            $"Menu resized to " +
            $"{_windowRect.width:0} x " +
            $"{_windowRect.height:0}."
        );
    }

    private void InitializePosition()
    {
        if (_positionInitialized)
        {
            return;
        }

        float width = Mathf.Clamp(
            MenuSettings.WindowWidth,

            Mathf.Min(
                ModConstants.MinimumWindowWidth,
                Screen.width
            ),

            Screen.width
        );

        float height = Mathf.Clamp(
            MenuSettings.WindowHeight,

            Mathf.Min(
                ModConstants.MinimumWindowHeight,
                Screen.height
            ),

            Screen.height
        );

        float x =
            Screen.width
            - width
            - ModConstants.WindowMargin;

        float y =
            ModConstants.WindowTop;

        _windowRect = new Rect(
            Mathf.Max(0f, x),
            Mathf.Max(0f, y),
            width,
            height
        );

        _positionInitialized = true;
    }

    private void ApplyConfiguredWindowSize()
    {
        if (!_positionInitialized)
        {
            return;
        }

        float maximumWidth =
            Screen.width - _windowRect.x;

        float maximumHeight =
            Screen.height - _windowRect.y;

        float minimumWidth = Mathf.Min(
            ModConstants.MinimumWindowWidth,
            maximumWidth
        );

        float minimumHeight = Mathf.Min(
            ModConstants.MinimumWindowHeight,
            maximumHeight
        );

        _windowRect.width = Mathf.Clamp(
            MenuSettings.WindowWidth,
            minimumWidth,
            maximumWidth
        );

        _windowRect.height = Mathf.Clamp(
            MenuSettings.WindowHeight,
            minimumHeight,
            maximumHeight
        );

        ClampToScreen();
    }

    private void ClampToScreen()
    {
        float maximumWidth = Screen.width;

        float maximumHeight = Screen.height;

        float minimumWidth = Mathf.Min(
            ModConstants.MinimumWindowWidth,
            maximumWidth
        );

        float minimumHeight = Mathf.Min(
            ModConstants.MinimumWindowHeight,
            maximumHeight
        );

        _windowRect.width = Mathf.Clamp(
            _windowRect.width,
            minimumWidth,
            maximumWidth
        );

        _windowRect.height = Mathf.Clamp(
            _windowRect.height,
            minimumHeight,
            maximumHeight
        );

        _windowRect.x = Mathf.Clamp(
            _windowRect.x,
            0f,
            Mathf.Max(
                0f,
                Screen.width - _windowRect.width
            )
        );

        _windowRect.y = Mathf.Clamp(
            _windowRect.y,
            0f,
            Mathf.Max(
                0f,
                Screen.height - _windowRect.height
            )
        );
    }

    private void HandleClickOutside()
    {
        if (_isDragging ||
            _isResizing ||
            _closeAfterMouseRelease)
        {
            return;
        }

        Event currentEvent =
            Event.current;

        if (currentEvent is null ||
            currentEvent.type !=
            EventType.MouseDown ||
            currentEvent.button != 0)
        {
            return;
        }

        if (_windowRect.Contains(
                currentEvent.mousePosition))
        {
            return;
        }

        BeginCloseAfterMouseRelease();
        currentEvent.Use();
    }
    
    private void DrawPageError(
        System.Exception exception)
    {
        Rect errorRect = new(
            20f,
            TitleBarHeight + 12f,
            Mathf.Max(
                100f,
                _windowRect.width - 40f
            ),
            Mathf.Max(
                100f,
                _windowRect.height
                - TitleBarHeight
                - 32f
            )
        );

        GUI.Label(
            errorRect,
            "菜单页面绘制失败。\n\n" +
            exception.GetType().Name +
            "\n" +
            exception.Message +
            "\n\n请查看 BepInEx/LogOutput.log。",
            Styles.Label
        );
    }
}
