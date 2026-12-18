using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's bag. One shared instance that survives scene changes
/// (an item picked up in one scene can be used in the next).
/// Select an item, then click a hotspot to use it there.
/// </summary>
public sealed class Inventory
{
    public const int DefaultCapacity = 7;

    private static Inventory instance;

    private readonly List<ItemData> items = new List<ItemData>();
    private readonly HashSet<string> completedPurchases = new HashSet<string>();

    public Inventory(int capacity = DefaultCapacity)
    {
        Capacity = Mathf.Max(1, capacity);
    }

    public static Inventory Instance => instance ??= new Inventory();

    public int Capacity { get; }
    public IReadOnlyList<ItemData> Items => items;
    public int Count => items.Count;
    public bool IsFull => items.Count >= Capacity;

    /// <summary>The item the player is holding to use on something (null if none).</summary>
    public ItemData Selected { get; private set; }

    /// <summary>Items or the selection changed.</summary>
    public event Action Changed;

    public bool Add(ItemData item)
    {
        if (item == null || IsFull)
        {
            return false;
        }

        items.Add(item);
        Changed?.Invoke();
        return true;
    }

    public bool Remove(ItemData item)
    {
        if (!items.Remove(item))
        {
            return false;
        }

        if (Selected == item && !items.Contains(item))
        {
            Selected = null;
        }
        Changed?.Invoke();
        return true;
    }

    public bool Contains(ItemData item) => item != null && items.Contains(item);

    public bool HasPurchased(string shopId) => completedPurchases.Contains(shopId);

    public bool TryPurchaseOnce(string shopId, ItemData item)
    {
        if (string.IsNullOrEmpty(shopId) || item == null || IsFull || !completedPurchases.Add(shopId))
            return false;

        return Add(item);
    }

    /// <summary>Holds <paramref name="item"/> (null to put it away). Only items in the bag can be selected.</summary>
    public void Select(ItemData item)
    {
        ItemData next = Contains(item) ? item : null;
        if (next == Selected)
        {
            return;
        }

        Selected = next;
        Changed?.Invoke();
    }

    public void Clear()
    {
        items.Clear();
        completedPurchases.Clear();
        Selected = null;
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForPlayMode()
    {
        instance = null;
    }
}
