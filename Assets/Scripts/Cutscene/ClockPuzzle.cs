using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Interactive analog clock. Drag the hour and minute hands independently;
/// setting exactly 8:15 opens the hidden box below and reveals a key.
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
    [Tooltip("Degrees between minute-hand steps (30 = five minutes).")]
    public float minuteStep = 30f;
    public float followSpeed = 18f;

    [Header("Solution")]
    public int targetHour = 8;
    public int targetMinute = 15;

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
    private int minute = 0;
    private float targetHourAngle;
    private float targetMinuteAngle;
    private float shownHourAngle;
    private float shownMinuteAngle;
    private bool solved;
    private float lidAngle;
    private bool visible;
    private bool puzzleOpen;
    private bool keyCollected;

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

    /// <summary>Restores 12:00 and closes the box.</summary>
    public void ResetClock()
    {
        hour = 12;
        minute = 0;
        targetHourAngle = 0f;
        targetMinuteAngle = 0f;
        shownHourAngle = 0f;
        shownMinuteAngle = 0f;
        solved = false;
        keyCollected = false;
        lidAngle = 0f;
        if (boxGroup != null) boxGroup.alpha = 0f;
        if (keyGroup != null) keyGroup.alpha = 0f;
        if (hintText != null) hintText.text = "Set the clock to 8:15";
        if (foundText != null) foundText.gameObject.SetActive(false);
        if (boxLid != null) boxLid.localRotation = Quaternion.identity;
    }

    public void BeginDrag(bool isHour, PointerEventData data)
    {
        if (!visible || !puzzleOpen) return;
        Drag(isHour, data);
    }

    public void Drag(bool isHour, PointerEventData data)
    {
        if (!visible || !puzzleOpen) return;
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

    public void EndDrag(bool isHour)
    {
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
