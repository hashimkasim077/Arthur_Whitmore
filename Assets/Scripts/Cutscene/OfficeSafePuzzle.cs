using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// The locked desk safe. It only accepts the combination once the ledger
/// cipher is solved; opening it yields the Affair Note image item.
/// </summary>
public class OfficeSafePuzzle : MonoBehaviour
{
    public InputField codeInput;
    public Text feedback;
    public Texture2D affairNoteTexture;
    public UnityEvent onUnlocked = new UnityEvent();

    public bool IsUnlocked { get { return ProgressionState.act4_affair_note_found; } }

    /// <summary>Called by the safe panel's submit button.</summary>
    public void SubmitCode()
    {
        if (IsUnlocked)
        {
            if (feedback != null) feedback.text = "The safe is already open.";
            return;
        }
        if (!ProgressionState.act4_cipher_solved)
        {
            if (feedback != null) feedback.text = "A four-figure dial. I need the ledger's code first.";
            return;
        }
        if (codeInput == null)
            return;

        if (codeInput.text.Trim() != CaseState.DecodedCode())
        {
            if (feedback != null) feedback.text = "The dial resists. Wrong combination.";
            return;
        }

        ProgressionState.act4_affair_note_found = true;
        GameInventory.Add("affair_note", "Affair Note", affairNoteTexture);
        if (feedback != null) feedback.text = "The safe opens: a folded note, signed E.B.";
        if (onUnlocked != null) onUnlocked.Invoke();
    }
}
