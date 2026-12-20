using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Forwards pointer drag events from a clock hand (or its transparent drag
/// handle) to the owning ClockPuzzle.
/// </summary>
public class ClockHand : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public ClockPuzzle puzzle;
    public bool isHourHand;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (puzzle != null) puzzle.BeginDrag(isHourHand, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (puzzle != null) puzzle.Drag(isHourHand, eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (puzzle != null) puzzle.EndDrag(isHourHand, eventData);
    }
}
