using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Tracks the four symbol-to-digit mappings found around Edmund's Office and
/// validates the number the player types from the ledger decoder image.
/// </summary>
public class SymbolCipherPuzzle : MonoBehaviour
{
    [Tooltip("One RawImage per symbol (4).")]
    public RawImage[] symbolImages = new RawImage[CaseState.SymbolCount];
    [Tooltip("One Text per symbol showing its digit once found (4).")]
    public Text[] symbolDigitTexts = new Text[CaseState.SymbolCount];
    [Tooltip("The image used for each symbol (4).")]
    public Texture2D[] symbolTextures = new Texture2D[CaseState.SymbolCount];

    public InputField codeInput;
    public Text feedback;
    public UnityEvent onSolved = new UnityEvent();

    public bool IsSolved { get { return ProgressionState.act4_cipher_solved; } }

    /// <summary>Records that symbol <paramref name="index"/> was found.</summary>
    public bool Collect(int index)
    {
        if (index < 0 || index >= CaseState.SymbolCount)
            return false;
        if (CaseState.symbolFound[index])
            return false;
        CaseState.symbolFound[index] = true;
        Refresh();
        return true;
    }

    public void Refresh()
    {
        for (int i = 0; i < CaseState.SymbolCount; i++)
        {
            bool found = CaseState.symbolFound[i];
            if (symbolImages[i] != null && i < symbolTextures.Length)
            {
                symbolImages[i].texture = symbolTextures[i];
                symbolImages[i].enabled = found;
            }
            if (symbolDigitTexts[i] != null)
                symbolDigitTexts[i].text = found ? CaseState.symbolDigits[i].ToString() : "?";
        }
    }

    /// <summary>Called by the decoder panel's submit button.</summary>
    public void SubmitCode()
    {
        if (IsSolved)
            return;
        if (codeInput == null)
            return;

        string entered = codeInput.text.Trim();
        if (entered == CaseState.DecodedCode())
        {
            ProgressionState.act4_cipher_solved = true;
            if (feedback != null) feedback.text = "The figures match the ledger. The desk safe's dial gives way.";
            if (onSolved != null) onSolved.Invoke();
        }
        else if (feedback != null)
        {
            feedback.text = "That number doesn't match the ledger.";
        }
    }
}
