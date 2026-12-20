using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Simple global inventory shared by the puzzle scenes.</summary>
public static class GameInventory
{
    public const int Capacity = 10;

    private static readonly List<string> ids = new List<string>();
    private static readonly List<string> names = new List<string>();
    private static readonly List<Texture2D> icons = new List<Texture2D>();

    public static event Action<string> ItemAdded;
    public static event Action Changed;

    public static int Count { get { return ids.Count; } }

    public static string GetId(int index)
    {
        return index >= 0 && index < ids.Count ? ids[index] : null;
    }

    public static string GetName(int index)
    {
        return index >= 0 && index < names.Count ? names[index] : null;
    }

    /// <summary>Optional image shown for an item, or null for text-only items.</summary>
    public static Texture2D GetIcon(int index)
    {
        return index >= 0 && index < icons.Count ? icons[index] : null;
    }

    public static bool Has(string id)
    {
        return ids.Contains(id);
    }

    public static void Add(string id, string displayName)
    {
        Add(id, displayName, null);
    }

    /// <summary>Adds an item that carries its own static image.</summary>
    public static void Add(string id, string displayName, Texture2D icon)
    {
        if (string.IsNullOrEmpty(id) || ids.Contains(id) || ids.Count >= Capacity)
            return;
        ids.Add(id);
        names.Add(displayName);
        icons.Add(icon);
        if (ItemAdded != null) ItemAdded(displayName);
        if (Changed != null) Changed();
    }

    public static void Clear()
    {
        ids.Clear();
        names.Clear();
        icons.Clear();
        if (Changed != null) Changed();
    }
}
