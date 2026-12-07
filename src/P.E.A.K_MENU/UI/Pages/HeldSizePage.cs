using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using P.E.A.K_MENU.Features.ItemSpawn;
using UnityEngine;
using Photon.Pun;
namespace P.E.A.K_MENU.UI.Pages;
internal sealed class HeldSizePage : IMenuPage
{
    private static ConfigFile _config = null!;
    private static ConfigEntry<string> _selected = null!;
    private static readonly Dictionary<string, ConfigEntry<float>> Sizes = new();
    private static readonly Dictionary<string, ConfigEntry<bool>> Enabled = new();
    private const string ScaleKey = "peakmenu.heldScale.v1";
    private static readonly Dictionary<Item, Vector3> Originals = new();
    private static float _nextPublish;

    private bool _adding;
    private string _search = "";
    public string Title => "手持物品大小";
    internal static void Initialize(ConfigFile config)
    {
        _config = config;
        _selected = config.Bind("HeldSize", "Items", "AncientIdol", "需要调整大小的物品列表。");
        Size("AncientIdol"); // Bind the default 50% even before opening the page.
        Setting("AncientIdol");
        var migrated = config.Bind("HeldSize", "IndependentSizesV1", false);
        if (!migrated.Value) { _selected.Value = _selected.Value.Replace("BingBong", "AncientIdol"); migrated.Value = true; }
    }
    private static ConfigEntry<float> Size(string name)
    {
        if (!Sizes.TryGetValue(name, out var value)) Sizes[name] = value = _config.Bind("HeldSize.Sizes", name, 50f, new ConfigDescription("手持大小百分比", new AcceptableValueRange<float>(0, 200)));
        return value;
    }
    private static ConfigEntry<bool> Setting(string name)
    {
        if (!Enabled.TryGetValue(name, out var value)) Enabled[name] = value = _config.Bind("HeldSize.Items", name, true, "启用手持缩放");
        return value;
    }
    internal static void Restore()
    {
        foreach (var pair in Originals) if (pair.Key != null) pair.Key.transform.localScale = pair.Value;
        Originals.Clear();
        if (PhotonNetwork.InRoom) PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { [ScaleKey] = null });
        _nextPublish = 0;
    }
    internal static void Update()
    {
        var wanted = new Dictionary<Item, float>();
        var local = Character.localCharacter;
        var item = local == null ? null : local.data.currentItem;
        string name = item == null ? "" : item.name.Replace("(Clone)", "").Trim();
        bool enabled = item != null && Array.Exists(_selected.Value.Split('|'), n => n == name && Setting(n).Value);
        float scale = enabled ? Size(name).Value / 100f : 1f;
        int viewId = item != null && item.photonView != null ? item.photonView.ViewID : 0;
        if (enabled && item != null) wanted[item] = scale;
        if (PhotonNetwork.InRoom && Time.unscaledTime >= _nextPublish)
        {
            var previous = PhotonNetwork.LocalPlayer.CustomProperties[ScaleKey] as object[];
            if (previous == null || previous.Length != 2 || !(previous[0] is int id) || id != viewId || !(previous[1] is float value) || value != scale)
                PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { [ScaleKey] = new object[] { viewId, scale } });
            _nextPublish = Time.unscaledTime + 0.1f;
        }
        foreach (var character in Character.AllCharacters)
        {
            if (character == null || character.IsLocal || character.photonView == null || character.photonView.Owner == null) continue;
            var held = character.data.currentItem;
            if (held == null || held.photonView == null) continue;
            if (!(character.photonView.Owner.CustomProperties[ScaleKey] is object[] data) || data.Length != 2 ||
                !(data[0] is int id) || id <= 0 || held.photonView.ViewID != id || !(data[1] is float value) ||
                float.IsNaN(value) || float.IsInfinity(value) || value < 0 || value > 2) continue;
            if (value != 1f) wanted[held] = value;
        }
        foreach (var previous in new List<Item>(Originals.Keys))
        {
            if (previous != null && wanted.ContainsKey(previous)) continue;
            if (previous != null) previous.transform.localScale = Originals[previous];
            Originals.Remove(previous!);
        }
        foreach (var pair in wanted)
        {
            if (!Originals.ContainsKey(pair.Key)) Originals[pair.Key] = pair.Key.transform.localScale;
            pair.Key.transform.localScale = Originals[pair.Key] * pair.Value;
        }
    }
    public void Draw(MenuStyles styles)
    {
        GUILayout.Label("调整手中物品的大小；放下或切换物品后恢复原尺寸。", styles.MutedLabel);
        GUILayout.Space(8);
        using (new GUILayout.HorizontalScope())
        {
            GUILayout.Label(_adding ? "添加物品" : "已添加物品", styles.SectionTitle, GUILayout.Height(38));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(_adding ? "返回" : "添加物品", styles.ActionButton, GUILayout.Width(120), GUILayout.Height(38))) _adding = !_adding;
        }
        GUILayout.Space(8);
        Rect search = GUILayoutUtility.GetRect(1, 36, GUILayout.ExpandWidth(true));
        _search = ItemSpawnerPage.DrawItemSearchBar(search, _search, styles);
        GUILayout.Space(10);
        if (!ItemSpawnRuntime.IsInitialized) return;
        ItemSpawnRuntime.Catalog.RefreshIfNeeded();
        var names = new List<string>(_selected.Value.Split('|'));
        int index = 0;
        foreach (var entry in ItemSpawnRuntime.Catalog.AllItems)
        {
            if (_adding == names.Contains(entry.PrefabName)) continue;
            if (!entry.DisplayName.Contains(_search.Trim(), StringComparison.OrdinalIgnoreCase) && !entry.PrefabName.Contains(_search.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            Rect row = GUILayoutUtility.GetRect(1, 56, GUILayout.ExpandWidth(true));
            if (row.Contains(Event.current.mousePosition)) GUI.DrawTexture(row, styles.ManagementRowHoverTexture);
            else if (index % 2 == 1) GUI.DrawTexture(row, styles.ManagementRowAlternateTexture);
            index++;
            ItemSpawnerPage.DrawItemIcon(entry, new Rect(row.x + 8, row.y + 10, 36, 36), styles);
            var label = new GUIStyle(styles.Label) { alignment = TextAnchor.MiddleLeft };
            if (_adding)
            {
                GUI.Label(new Rect(row.x + 54, row.y, row.width - 140, 56), new GUIContent(entry.DisplayName, entry.PrefabName), label);
                if (GUI.Button(new Rect(row.xMax - 76, row.y + 11, 68, 34), "添加", styles.ActionButton)) { names.Add(entry.PrefabName); _selected.Value = string.Join("|", names); }
            }
            else
            {
                var enabled = Setting(entry.PrefabName);
                enabled.Value = GUI.Toggle(new Rect(row.x + 54, row.y + 11, 170, 34), enabled.Value, new GUIContent(entry.DisplayName, entry.PrefabName), styles.Toggle);
                var size = Size(entry.PrefabName);
                float sliderHeight = GUI.skin.horizontalSlider.fixedHeight;
                if (sliderHeight <= 0) sliderHeight = 16;
                size.Value = Mathf.Round(GUI.HorizontalSlider(new Rect(row.x + 234, row.center.y - sliderHeight / 2, Mathf.Max(40, row.width - 378), sliderHeight), size.Value, 0, 200));
                GUI.Label(new Rect(row.xMax - 136, row.y, 60, 56), $"{size.Value:0}%", label);
                if (GUI.Button(new Rect(row.xMax - 76, row.y + 11, 68, 34), "删除", styles.ActionButton)) { names.Remove(entry.PrefabName); _selected.Value = string.Join("|", names); }
            }
            GUILayout.Space(4);
        }
        if (index == 0) GUILayout.Label("没有匹配的物品。", styles.MutedLabel);
    }
}
