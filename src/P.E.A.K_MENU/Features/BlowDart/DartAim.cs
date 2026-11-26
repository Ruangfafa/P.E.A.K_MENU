using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using P.E.A.K_MENU.UI;
using UnityEngine;
namespace P.E.A.K_MENU.Features.BlowDart;
internal static class DartAim
{
    internal static ConfigEntry<bool> Enabled = null!;
    private static Item? _item;
    private static Camera? _camera;
    private static float _fov;
    private static bool _fired;
    private static float _blend;
    private static Item? _visualItem;
    private const float TransitionSeconds = 0.22f;
    internal static bool Driving;
    private sealed class FadeState
    {
        internal Renderer Renderer = null!;
        internal bool Hidden;
        internal MaterialPropertyBlock[] Original = null!;
        internal MaterialPropertyBlock[] Working = null!;
        internal float[] Opacity = null!;
    }
    private static readonly List<FadeState> Hidden = new();
    internal static void Initialize(ConfigFile config) => Enabled = config.Bind("BlowDart", "AimMode", true, "右键蓄力瞄准，左键射击，松开右键取消。");
    internal static bool WantsAim(Item item) => Enabled != null && Enabled.Value && !MenuState.IsOpen && !TeleportSelector.IsOpen && !MenuState.IsRebinding && Character.localCharacter != null && Character.localCharacter.CanDoInput() && !Character.localCharacter.data.passedOut && !Character.localCharacter.data.fullyPassedOut && Character.localCharacter.data.currentItem == item && item.GetComponentInChildren<Action_RaycastDart>(true) != null && UnityEngine.Input.GetMouseButton(1);
    internal static bool Blocks(Item item) => !Driving && (item == _item || WantsAim(item));
    internal static void Update()
    {
        var local = Character.localCharacter;
        var current = local == null ? null : local.data.currentItem;
        if (local == null || current == null || !WantsAim(current)) { StopCharge(); Animate(false); return; }
        if (_item != current)
        {
            StopCharge();
            if (_visualItem != current)
            {
                Cancel();
                _visualItem = current;
                _camera = Camera.main;
                if (_camera != null) _fov = _camera.fieldOfView;
                foreach (var renderer in current.GetComponentsInChildren<Renderer>(true)) Hide(renderer);
                if (local.refs.mainRenderer != null) Hide(local.refs.mainRenderer);
            }
            _item = current;
            Driving = true;
            try { current.CancelUseSecondary(); current.StartUsePrimary(); }
            finally { Driving = false; }
        }
        Animate(true);
        if (_fired) return;
        if (!current.CanUsePrimary()) { Cancel(); return; }
        current.castProgress = Mathf.Min(1f, current.castProgress + Time.deltaTime / Mathf.Max(0.01f, current.usingTimePrimary));
        if (current.castProgress >= 1f && UnityEngine.Input.GetMouseButtonDown(0))
        {
            _fired = true;
            Driving = true;
            try { current.FinishCastPrimary(); }
            finally { Driving = false; }
        }
    }
    private static void Hide(Renderer renderer)
    {
        var materials = renderer.sharedMaterials;
        var state = new FadeState { Renderer = renderer, Hidden = renderer.forceRenderingOff,
            Original = new MaterialPropertyBlock[materials.Length], Working = new MaterialPropertyBlock[materials.Length], Opacity = new float[materials.Length] };
        for (int i = 0; i < materials.Length; i++)
        {
            state.Original[i] = new MaterialPropertyBlock();
            state.Working[i] = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(state.Original[i], i);
            renderer.GetPropertyBlock(state.Working[i], i);
            state.Opacity[i] = materials[i] != null && materials[i].HasProperty("_Opacity") ? materials[i].GetFloat("_Opacity") : 1f;
        }
        Hidden.Add(state);
    }
    private static void Animate(bool aiming)
    {
        if (_camera == null && Hidden.Count == 0) return;
        _blend = Mathf.MoveTowards(_blend, aiming ? 1f : 0f, Time.unscaledDeltaTime / TransitionSeconds);
        float eased = Mathf.SmoothStep(0f, 1f, _blend);
        if (_camera != null)
        {
            float zoom = 2f * Mathf.Atan(Mathf.Tan(_fov * Mathf.Deg2Rad * 0.5f) / 2f) * Mathf.Rad2Deg;
            _camera.fieldOfView = Mathf.Lerp(_fov, zoom, eased);
        }
        foreach (var state in Hidden)
        {
            if (state.Renderer == null) continue;
            state.Renderer.forceRenderingOff = state.Hidden || _blend >= 1f;
            for (int i = 0; i < state.Working.Length; i++)
            {
                state.Working[i].SetFloat("_Opacity", state.Opacity[i] * (1f - eased));
                state.Renderer.SetPropertyBlock(state.Working[i], i);
            }
        }
        if (!aiming && _blend <= 0f) Cancel();
    }
    private static void StopCharge()
    {
        Driving = true;
        try { if (_item != null) _item.CancelUsePrimary(); }
        finally { Driving = false; }
        _item = null; _fired = false;
    }
    internal static void Cancel()
    {
        StopCharge();
        foreach (var state in Hidden)
        {
            if (state.Renderer == null) continue;
            state.Renderer.forceRenderingOff = state.Hidden;
            for (int i = 0; i < state.Original.Length; i++) state.Renderer.SetPropertyBlock(state.Original[i], i);
        }
        Hidden.Clear();
        if (_camera != null) _camera.fieldOfView = _fov;
        _camera = null; _visualItem = null; _blend = 0f;
    }
}
[HarmonyPatch]
internal static class DartAimInputPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var name in new[] { "StartUsePrimary", "ContinueUsePrimary", "CancelUsePrimary", "FinishCastPrimary", "StartUseSecondary", "ContinueUseSecondary" })
            yield return AccessTools.Method(typeof(Item), name);
    }
    private static bool Prefix(Item __instance) => !DartAim.Blocks(__instance);
}

