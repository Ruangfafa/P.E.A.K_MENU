using System.Collections.Generic;
using UnityEngine;

namespace P.E.A.K_MENU.Features.Flight;

/// <summary>
/// 仅覆盖本地角色和当前手持物品的地形碰撞，不修改全局层碰撞表。
/// </summary>
internal sealed class FlightCollisionOverride
{
    private readonly int _terrainMask =
        LayerMask.GetMask("Terrain", "Map");

    private readonly Dictionary<Collider,
        (int ExcludedLayers, int IncludedLayers, int Priority)> _states = new();

    private readonly List<Collider> _candidates = new();
    private readonly HashSet<Collider> _current = new();
    private readonly List<Collider> _released = new();

    internal void Maintain(Character character)
    {
        _candidates.Clear();
        _current.Clear();

        character.GetComponentsInChildren(true, _candidates);

        foreach (Collider collider in _candidates)
        {
            if (collider != null &&
                collider.GetComponentInParent<Character>() == character)
            {
                IgnoreTerrain(collider);
            }
        }

        Item? heldItem = character.data.currentItem;

        if (heldItem != null && heldItem.colliders != null)
        {
            foreach (Collider collider in heldItem.colliders)
            {
                IgnoreTerrain(collider);
            }
        }

        _released.Clear();

        foreach (Collider collider in _states.Keys)
        {
            // _current 只包含仍然有效的碰撞体；字典保留已销毁对象的托管引用。
            if (!_current.Contains(collider))
            {
                _released.Add(collider);
            }
        }

        foreach (Collider collider in _released)
        {
            Restore(collider);
            _states.Remove(collider);
        }
    }

    internal void Restore()
    {
        foreach (Collider collider in _states.Keys)
        {
            Restore(collider);
        }

        _states.Clear();
        _candidates.Clear();
        _current.Clear();
        _released.Clear();
    }

    private void IgnoreTerrain(Collider collider)
    {
        if (collider == null || !_current.Add(collider))
        {
            return;
        }

        if (!_states.TryGetValue(collider, out var state))
        {
            state = (
                collider.excludeLayers,
                collider.includeLayers,
                collider.layerOverridePriority
            );

            _states.Add(collider, state);
        }

        collider.excludeLayers = state.ExcludedLayers | _terrainMask;
        collider.includeLayers = state.IncludedLayers & ~_terrainMask;
        collider.layerOverridePriority = int.MaxValue;
    }

    private void Restore(Collider collider)
    {
        if (collider == null)
        {
            return;
        }

        var state = _states[collider];
        collider.excludeLayers = state.ExcludedLayers;
        collider.includeLayers = state.IncludedLayers;
        collider.layerOverridePriority = state.Priority;
    }
}
