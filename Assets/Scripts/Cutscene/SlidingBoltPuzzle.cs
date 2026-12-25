using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Store-room sliding bolts. Four horizontal bolt bars slide between three
/// slots (-1, 0, +1). A bolt cannot slide into a slot held by the bolt above
/// or below it (blocker/overlap rule), so bolts must be shuffled around each
/// other. The shuffle is dealt with random legal moves from the solved
/// layout, so it is always solvable. Goal slots alternate: +1, -1, +1, -1.
/// </summary>
public class SlidingBoltPuzzle : MonoBehaviour
{
    public RectTransform[] boltRects = new RectTransform[4];
    public Text feedback;
    public UnityEvent onUnlocked = new UnityEvent();

    private static readonly int[] Goal = { 1, -1, 1, -1 };
    private readonly int[] positions = new int[4];
    private readonly Vector2[] restPos = new Vector2[4];
    private bool animating;
    private bool unlocked;

    public bool IsUnlocked { get { return unlocked; } }

    /// <summary>Records the bolts' resting positions (call after building them).</summary>
    public void CaptureBolts()
    {
        for (int i = 0; i < boltRects.Length && i < restPos.Length; i++)
            if (boltRects[i] != null)
                restPos[i] = boltRects[i].anchoredPosition;
    }

    /// <summary>Deals a shuffled layout via random legal moves from the goal.</summary>
    public void Build()
    {
        unlocked = ProgressionState.act7_storeroom_unlocked;
        for (int i = 0; i < 4; i++)
            positions[i] = Goal[i];

        int lastBolt = -1;
        for (int step = 0; step < 40; step++)
        {
            int bolt = Random.Range(0, 4);
            if (bolt == lastBolt)
                continue;
            int dir = Random.Range(0, 2) == 0 ? -1 : 1;
            if (TryMove(bolt, dir))
                lastBolt = bolt;
        }
        if (IsSolvedLayout())
            TryMove(0, -1);
        Refresh(false);
    }

    /// <summary>Called by a bolt button: slides it right if free, else left, else it jams.</summary>
    public void ClickBolt(int index)
    {
        if (unlocked || animating || index < 0 || index > 3)
            return;
        if (TryMove(index, 1) || TryMove(index, -1))
        {
            StartCoroutine(SlideRoutine(index));
            return;
        }
        if (feedback != null) feedback.text = "The bolts jam against each other. Shuffle them around.";
        StartCoroutine(ShakeRoutine(index));
    }

    private bool TryMove(int index, int dir)
    {
        int target = positions[index] + dir;
        if (target < -1 || target > 1)
            return false;
        if (index > 0 && positions[index - 1] == target)
            return false;
        if (index < 3 && positions[index + 1] == target)
            return false;
        positions[index] = target;
        return true;
    }

    private IEnumerator SlideRoutine(int moved)
    {
        animating = true;
        RectTransform rt = boltRects[moved];
        Vector2 from = rt.anchoredPosition;
        Vector2 to = restPos[moved] + new Vector2(positions[moved] * 72f, 0f);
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

        if (IsSolvedLayout())
        {
            unlocked = true;
            ProgressionState.act7_storeroom_unlocked = true;
            if (feedback != null) feedback.text = "The bolts line up - the store room clicks open.";
            if (onUnlocked != null)
                onUnlocked.Invoke();
        }
    }

    private IEnumerator ShakeRoutine(int index)
    {
        animating = true;
        RectTransform rt = boltRects[index];
        Vector2 basePos = rt.anchoredPosition;
        const float duration = 0.3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float amp = (1f - t) * 6f;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 40f) * amp, 0f);
            yield return null;
        }
        rt.anchoredPosition = basePos;
        animating = false;
    }

    private bool IsSolvedLayout()
    {
        for (int i = 0; i < 4; i++)
            if (positions[i] != Goal[i])
                return false;
        return true;
    }

    private void Refresh(bool instant)
    {
        for (int i = 0; i < 4; i++)
            if (boltRects[i] != null)
                boltRects[i].anchoredPosition = restPos[i] + new Vector2(positions[i] * 72f, 0f);
    }
}
