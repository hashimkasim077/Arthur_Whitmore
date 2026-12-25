using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Front-door lock picking. Four pin images sit over the lock mechanism;
/// with the wire/lock-pick in inventory, clicking each pin lifts it into
/// place. The wall hint next to the door is only a visual guide - it is not
/// a prerequisite flag for using the lock-pick here.
/// </summary>
public class LockPickPuzzle : MonoBehaviour
{
    public RawImage[] pinImages = new RawImage[4];
    public Text feedback;
    public UnityEvent onUnlocked = new UnityEvent();

    private readonly Vector2[] closedPos = new Vector2[4];
    private readonly bool[] lifted = new bool[4];
    private bool animating;
    private bool solved;

    public bool IsSolved { get { return solved; } }

    /// <summary>Records the pins' resting positions (call after building them).</summary>
    public void CapturePins()
    {
        for (int i = 0; i < pinImages.Length && i < closedPos.Length; i++)
            if (pinImages[i] != null)
                closedPos[i] = pinImages[i].rectTransform.anchoredPosition;
    }

    /// <summary>Resets all pins to their resting positions.</summary>
    public void ResetPins()
    {
        for (int i = 0; i < lifted.Length; i++)
        {
            lifted[i] = false;
            if (pinImages[i] != null)
                pinImages[i].rectTransform.anchoredPosition = closedPos[i];
        }
        animating = false;
    }

    /// <summary>Called by a pin button.</summary>
    public void LiftPin(int index)
    {
        if (solved || animating || index < 0 || index >= pinImages.Length)
            return;
        if (!GameInventory.Has("LockPick"))
        {
            if (feedback != null) feedback.text = "The pins need something thin to lift them - a wire, a pick.";
            return;
        }
        if (lifted[index])
            return;
        lifted[index] = true;
        StartCoroutine(LiftRoutine(index));
    }

    private IEnumerator LiftRoutine(int index)
    {
        animating = true;
        RectTransform rt = pinImages[index].rectTransform;
        Vector2 from = rt.anchoredPosition;
        Vector2 to = closedPos[index] + new Vector2(0f, 34f);
        const float duration = 0.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            rt.anchoredPosition = Vector2.Lerp(from, to, eased);
            yield return null;
        }
        rt.anchoredPosition = to;
        animating = false;

        if (feedback != null) feedback.text = "The pin clicks up...";
        if (IsSolvedLayout())
        {
            solved = true;
            ProgressionState.act7_front_door_unlocked = true;
            if (feedback != null) feedback.text = "All four pins rise - the lock gives way.";
            if (onUnlocked != null)
                onUnlocked.Invoke();
        }
    }

    private bool IsSolvedLayout()
    {
        for (int i = 0; i < lifted.Length; i++)
            if (!lifted[i])
                return false;
        return true;
    }
}
