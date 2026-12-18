using System;
using System.Collections.Generic;

/// <summary>Simple global inventory shared by the puzzle scenes.</summary>
public static class GameInventory
{
    public const int Capacity = 10;

    private static readonly List<string> ids = new List<string>();
    private static readonly List<string> names = new List<string>();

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

    public static bool Has(string id)
    {
        return ids.Contains(id);
    }

    public static void Add(string id, string displayName)
    {
        if (string.IsNullOrEmpty(id) || ids.Contains(id) || ids.Count >= Capacity)
            return;
        ids.Add(id);
        names.Add(displayName);
        if (ItemAdded != null) ItemAdded(displayName);
        if (Changed != null) Changed();
    }

    public static void Clear()
    {
        ids.Clear();
        names.Clear();
        if (Changed != null) Changed();
    }
}
