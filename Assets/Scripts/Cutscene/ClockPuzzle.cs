using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Interactive analog clock. Drag the hour and minute hands independently;
/// setting exactly 8:12 opens the hidden box below and reveals a key.
/// </summary>
public class ClockPuzzle : MonoBehaviour
{
    [Header("Entry / Exit")]
    [Tooltip("Small clickable clock shown in the living room.")]
    public CanvasGroup hotspotGroup;
    public Button hotspotButton;
    public Button closeButton;

    [Header("Clock")]
    public CanvasGroup clockGroup;
    public RectTransform clockCenter;
    public RectTransform hourHand;
    public RectTransform minuteHand;
    [Tooltip("Wide transparent drag areas over each hand.")]
    public RectTransform hourDragHandle;
    public RectTransform minuteDragHandle;
    [Tooltip("Degrees between hour-hand steps (30 = one hour).")]
    public float hourStep = 30f;
    [Tooltip("Degrees between minute-hand steps (6 = one minute).")]
    public float minuteStep = 6f;
    public float followSpeed = 18f;

    [Header("Solution")]
    public int targetHour = 8;
    public int targetMinute = 12;

    [Header("Box & Key")]
    public CanvasGroup boxGroup;
    public RectTransform boxLid;
    public float lidOpenAngle = -105f;
    public CanvasGroup keyGroup;
    public Button keyButton;
    public Text hintText;
    public Text foundText;
    public UnityEvent onKeyCollected = new UnityEvent();

    private int hour = 12;
    private int minute = 15;
    private float targetHourAngle;
    private float targetMinuteAngle;
    private float shownHourAngle;
    private float shownMinuteAngle;
    private bool solved;
    private float lidAngle;
    private bool visible;
    private bool puzzleOpen;
    private bool keyCollected;

    /// <summary>Sentinel meaning "no pointer is holding this hand".</summary>
    private const int NoPointer = int.MinValue;

    // One drag claim per hand (never a shared bool): two pointers - two
    // fingers on a touch screen or two separate mice - can hold the hour and
    // minute hands at the same time without cancelling each other's drag.
    private int hourPointerId = NoPointer;
    private int minutePointerId = NoPointer;

    /// <summary>True once the box has been opened.</summary>
    public bool IsSolved { get { return solved; } }

    private void Awake()
    {
        ResetClock();
        if (boxGroup != null) boxGroup.alpha = 0f;
        if (keyGroup != null) keyGroup.alpha = 0f;
        if (foundText != null) foundText.gameObject.SetActive(false);
        puzzleOpen = false;
        SetVisible(false);
    }

    private void Update()
    {
        float t = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
        shownHourAngle = Mathf.LerpAngle(shownHourAngle, targetHourAngle, t);
        shownMinuteAngle = Mathf.LerpAngle(shownMinuteAngle, targetMinuteAngle, t);
        if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, -shownHourAngle);
        if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, -shownMinuteAngle);

        // The invisible drag handles are separate objects, so rotate them to
        // follow their hands. Otherwise the grab area stays stuck at 12
        // o'clock while the visible hand moves away from it.
        if (hourDragHandle != null)
            hourDragHandle.localRotation = Quaternion.Euler(0f, 0f, -shownHourAngle);
        if (minuteDragHandle != null)
            minuteDragHandle.localRotation = Quaternion.Euler(0f, 0f, -shownMinuteAngle);

        float lidTarget = solved ? lidOpenAngle : 0f;
        lidAngle = Mathf.Lerp(lidAngle, lidTarget, t);
        if (boxLid != null) boxLid.localRotation = Quaternion.Euler(0f, 0f, lidAngle);

        if (keyGroup != null && solved && !keyCollected)
            keyGroup.alpha = Mathf.MoveTowards(keyGroup.alpha, 1f, Time.unscaledDeltaTime * 2f);
    }

    /// <summary>Shows the puzzle only in the living room.</summary>
    public void SetRoom(int roomIndex)
    {
        SetVisible(roomIndex == 0);
    }

    private void SetVisible(bool value)
    {
        visible = value;
        if (!value)
            puzzleOpen = false;

        bool showPuzzle = value && puzzleOpen;
        if (!showPuzzle)
        {
            // Drop any pointer claims when the puzzle is hidden or closed so a
            // stale id can never block a later drag.
            hourPointerId = NoPointer;
            minutePointerId = NoPointer;
        }
        if (clockGroup != null)
        {
            clockGroup.alpha = showPuzzle ? 1f : 0f;
            clockGroup.blocksRaycasts = showPuzzle;
            clockGroup.interactable = showPuzzle;
        }
        if (hotspotGroup != null)
        {
            hotspotGroup.alpha = value && !puzzleOpen ? 1f : 0f;
            hotspotGroup.blocksRaycasts = value && !puzzleOpen;
            hotspotGroup.interactable = value && !puzzleOpen;
        }
        if (closeButton != null)
            closeButton.gameObject.SetActive(showPuzzle);
        if (boxGroup != null)
        {
            boxGroup.blocksRaycasts = showPuzzle && solved && !keyCollected;
            boxGroup.interactable = showPuzzle && solved && !keyCollected;
        }
    }

    /// <summary>Called by the mantel-clock hotspot: opens the puzzle view.</summary>
    public void OpenPuzzle()
    {
        if (!visible)
            return;
        puzzleOpen = true;
        SetVisible(true);
    }

    /// <summary>Called by the close button: returns to the room view.</summary>
    public void ClosePuzzle()
    {
        puzzleOpen = false;
        SetVisible(visible);
    }

    /// <summary>Restores the default time 12:15 and closes the box.</summary>
    public void ResetClock()
    {
        hour = 12;
        minute = 15;
        targetHourAngle = 0f;
        targetMinuteAngle = 90f;
        shownHourAngle = 0f;
        shownMinuteAngle = 90f;
        solved = false;
        keyCollected = false;
        lidAngle = 0f;
        if (boxGroup != null) boxGroup.alpha = 0f;
        if (keyGroup != null) keyGroup.alpha = 0f;
        if (hintText != null) hintText.text = string.Empty;
        if (foundText != null) foundText.gameObject.SetActive(false);
        if (boxLid != null) boxLid.localRotation = Quaternion.identity;
    }

    public void BeginDrag(bool isHour, PointerEventData data)
    {
        if (!visible || !puzzleOpen || data == null)
            return;

        // Claim this hand for the pressing pointer. A second pointer pressing
        // the same hand is ignored so it can never steal or cancel the drag
        // that is already in progress.
        if (isHour)
        {
            if (hourPointerId != NoPointer && hourPointerId != data.pointerId)
                return;
            hourPointerId = data.pointerId;
        }
        else
        {
            if (minutePointerId != NoPointer && minutePointerId != data.pointerId)
                return;
            minutePointerId = data.pointerId;
        }

        Drag(isHour, data);
    }

    public void Drag(bool isHour, PointerEventData data)
    {
        if (!visible || !puzzleOpen || data == null)
            return;

        // Only the pointer that owns this hand may move it; events from any
        // other pointer (hover, second finger, second mouse) are ignored.
        if (isHour)
        {
            if (hourPointerId != data.pointerId)
                return;
        }
        else
        {
            if (minutePointerId != data.pointerId)
                return;
        }

        Vector2 local;
        if (clockCenter == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                clockCenter, data.position, null, out local))
            return;

        float angle = Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;

        float step = isHour ? hourStep : minuteStep;
        float snapped = Mathf.Round(angle / step) * step;
        if (snapped >= 360f) snapped -= 360f;

        if (isHour)
        {
            targetHourAngle = snapped;
            hour = Mathf.Clamp(Mathf.RoundToInt(snapped / 30f), 1, 12);
        }
        else
        {
            targetMinuteAngle = snapped;
            minute = Mathf.Clamp(Mathf.RoundToInt(snapped / 6f), 0, 59);
        }

        CheckSolution();
    }

    public void EndDrag(bool isHour, PointerEventData data)
    {
        int id = data != null ? data.pointerId : NoPointer;

        // Release only if this pointer owns the hand - releasing one hand must
        // never stop the drag that the other pointer is still holding.
        if (isHour)
        {
            if (hourPointerId != NoPointer && hourPointerId != id)
                return;
            hourPointerId = NoPointer;
        }
        else
        {
            if (minutePointerId != NoPointer && minutePointerId != id)
                return;
            minutePointerId = NoPointer;
        }

        CheckSolution();
    }

    private void CheckSolution()
    {
        if (solved || hour != targetHour || minute != targetMinute)
            return;

        solved = true;
        if (boxGroup != null)
        {
            boxGroup.alpha = 1f;
            boxGroup.blocksRaycasts = puzzleOpen && !keyCollected;
            boxGroup.interactable = puzzleOpen && !keyCollected;
        }
        if (hintText != null) hintText.text = "A hidden compartment opens...";
        if (keyButton != null) keyButton.interactable = true;
    }

    /// <summary>Called by the key button once the box is open.</summary>
    public void CollectKey()
    {
        if (!solved || keyCollected)
            return;
        keyCollected = true;
        GameInventory.Add("brass_key", "Brass Key");
        if (keyGroup != null) keyGroup.alpha = 0f;
        if (foundText != null) foundText.gameObject.SetActive(true);
        if (hintText != null) hintText.text = "Collected: Brass Key";
        if (boxGroup != null)
        {
            boxGroup.blocksRaycasts = false;
            boxGroup.interactable = false;
        }
        if (onKeyCollected != null) onKeyCollected.Invoke();
    }
}
