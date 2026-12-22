
using P.E.A.K_MENU.Features.Status;
using P.E.A.K_MENU.Input;
using UnityEngine;

namespace P.E.A.K_MENU.UI.Pages;

internal sealed class StatusPage :
    IMenuPage
{
    private Vector2 _pageScroll;

    private readonly ShortcutRebindControl
        _shortcutRebind = new();

    public string Title =>
        "状态";

    public void Draw(
        MenuStyles styles)
    {
        if (!StatusRuntime.IsInitialized)
        {
            GUILayout.Label(
                "状态功能尚未初始化。",
                styles.MutedLabel
            );

            return;
        }

        StatusService service =
            StatusRuntime.Service;

        _pageScroll =
            GUILayout.BeginScrollView(
                _pageScroll,
                false,
                false,
                GUILayout.ExpandWidth(true),
                GUILayout.ExpandHeight(true)
            );

        DrawInvincibility(
            service,
            styles
        );

        GUILayout.Space(16f);

        DrawInfiniteStamina(
            service,
            styles
        );

        GUILayout.Space(16f);

        DrawRevive(
            service,
            styles
        );

        GUILayout.Space(16f);

        DrawWeight(
            service,
            styles
        );

        GUILayout.Space(16f);

        GUILayout.Label(
            service.LastStatus,
            service.LastSucceeded
                ? styles.Label
                : styles.MutedLabel
        );

        GUILayout.EndScrollView();

        _shortcutRebind.CaptureEvent();
    }

    private void DrawInvincibility(
        StatusService service,
        MenuStyles styles)
    {
        GUILayout.Label(
            "角色保护",
            styles.Heading
        );

        GUILayout.Space(8f);

        /*
         * 实际飞行期间，
         * 无敌状态由飞行功能管理。
         */
        GUILayout.BeginHorizontal();

        GUI.enabled =
            !service.FlightProtectionLock;

        bool invincible =
            GUILayout.Toggle(
                service.Invincible,
                "启用无敌",
                styles.Toggle,
                GUILayout.Height(38f),
                GUILayout.Width(128f)
            );

        GUI.enabled =
            true;

        GUILayout.FlexibleSpace();
        _shortcutRebind.DrawButtons(
            FeatureShortcutAction.ToggleInvincibility,
            styles
        );

        GUILayout.EndHorizontal();

        if (!service.FlightProtectionLock &&
            invincible !=
            service.Invincible)
        {
            service.SetInvincible(
                invincible
            );
        }

        /*
         * 防击退只有在无敌开启，
         * 且没有被飞行功能锁定时才能修改。
         */
        GUILayout.BeginHorizontal();

        GUI.enabled =
            service.Invincible &&
            !service.FlightProtectionLock;

        bool antiKnockback =
            GUILayout.Toggle(
                service.AntiKnockback,
                "阻止击退、摔倒与外力",
                styles.Toggle,
                GUILayout.Height(38f),
                GUILayout.Width(184f)
            );

        GUI.enabled =
            true;

        GUILayout.FlexibleSpace();
        _shortcutRebind.DrawButtons(
            FeatureShortcutAction.ToggleAntiKnockback,
            styles
        );

        GUILayout.EndHorizontal();

        if (!service.FlightProtectionLock &&
            antiKnockback !=
            service.AntiKnockback)
        {
            service.SetAntiKnockback(
                antiKnockback
            );
        }

        if (service.FlightProtectionLock)
        {
            GUILayout.Label(
                "实际飞行期间，角色保护状态由飞行功能管理。",
                styles.MutedLabel
            );

            return;
        }

        GUILayout.Label(
            "防击退需要先开启无敌。",
            styles.MutedLabel
        );
    }

    private void DrawInfiniteStamina(
        StatusService service,
        MenuStyles styles)
    {
        GUILayout.Label(
            "体力",
            styles.Heading
        );

        GUILayout.Space(8f);

        GUILayout.BeginHorizontal();

        bool enabled =
            GUILayout.Toggle(
                service.InfiniteStamina,
                "无限体力",
                styles.Toggle,
                GUILayout.Height(38f),
                GUILayout.Width(128f)
            );

        GUILayout.FlexibleSpace();
        _shortcutRebind.DrawButtons(
            FeatureShortcutAction.ToggleInfiniteStamina,
            styles
        );

        GUILayout.EndHorizontal();

        if (enabled !=
            service.InfiniteStamina)
        {
            service.SetInfiniteStamina(
                enabled
            );
        }
    }

    private void DrawRevive(
        StatusService service,
        MenuStyles styles)
    {
        GUILayout.Label(
            "死亡恢复",
            styles.Heading
        );

        GUILayout.Space(8f);

        GUILayout.BeginHorizontal();

        if (GUILayout.Button(
                "复活自己",
                styles.Primary,
                GUILayout.Height(38f),
                GUILayout.Width(128f)))
        {
            service.ReviveSelf();
        }

        GUILayout.FlexibleSpace();
        _shortcutRebind.DrawButtons(
            FeatureShortcutAction.ReviveSelf,
            styles
        );

        GUILayout.EndHorizontal();

        GUILayout.Space(8f);

        GUILayout.Label(
            "仅在本地角色已经死亡后生效，复活位置优先使用幽灵当前位置。",
            styles.MutedLabel
        );
    }

    private void DrawWeight(
        StatusService service,
        MenuStyles styles)
    {
        GUILayout.Label(
            "负重重量",
            styles.Heading
        );

        GUILayout.Space(8f);

        GUILayout.BeginHorizontal();

        bool enabled =
            GUILayout.Toggle(
                service.WeightOverrideEnabled,
                "启用负重覆盖",
                styles.Toggle,
                GUILayout.Height(38f),
                GUILayout.Width(128f)
            );

        GUILayout.FlexibleSpace();
        _shortcutRebind.DrawButtons(
            FeatureShortcutAction.ToggleWeightOverride,
            styles
        );

        GUILayout.EndHorizontal();

        if (enabled !=
            service.WeightOverrideEnabled)
        {
            service.SetWeightOverride(
                enabled
            );
        }

        GUILayout.Space(8f);

        GUI.enabled =
            service.WeightOverrideEnabled;

        GUILayout.Label($"{service.CustomWeight:0.#}% / 200%", styles.Label);
        float nextWeight = Mathf.Round(GUILayout.HorizontalSlider(service.CustomWeight, 0f, 200f) / 2.5f) * 2.5f;
        if (service.WeightOverrideEnabled && nextWeight != service.CustomWeight) service.SetWeight(nextWeight);

        GUI.enabled =
            true;

        GUILayout.Label(
            "滑动即时生效，每 2.5 一档；0 为无负重。",
            styles.MutedLabel
        );
    }

}
