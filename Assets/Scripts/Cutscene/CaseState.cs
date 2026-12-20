using UnityEngine;

/// <summary>
/// Act 4 case-file state: the four symbol-to-digit mappings collected in
/// Edmund's Office. Static so they survive opening and closing the office
/// view, mirroring how ProgressionState survives room changes.
/// </summary>
public static class CaseState
{
    public const int SymbolCount = 4;

    public static readonly string[] symbolNames = { "Raven", "Key", "House", "Shard" };
    public static readonly int[] symbolDigits = { 7, 3, 9, 5 };
    public static readonly bool[] symbolFound = new bool[SymbolCount];

    /// <summary>Stored for the climax; the Blackwood marker stays hidden until a later act.</summary>
    public static bool blackwoodHouseUnlocked;

    public static bool AllSymbolsFound()
    {
        for (int i = 0; i < SymbolCount; i++)
            if (!symbolFound[i])
                return false;
        return true;
    }

    /// <summary>The number the ledger decoder spells out, symbol 1 first.</summary>
    public static string DecodedCode()
    {
        string code = string.Empty;
        for (int i = 0; i < SymbolCount; i++)
            code += symbolDigits[i].ToString();
        return code;
    }

    public static void Reset()
    {
        for (int i = 0; i < SymbolCount; i++)
            symbolFound[i] = false;
        blackwoodHouseUnlocked = false;
    }
}
