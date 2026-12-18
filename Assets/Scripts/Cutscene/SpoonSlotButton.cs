using UnityEngine;

/// <summary>Forwards a slot click to the spoon puzzle with its slot index.</summary>
public class SpoonSlotButton : MonoBehaviour
{
    public SpoonPuzzle puzzle;
    public int slot;

    public void Click()
    {
        if (puzzle == null) return;
        if (slot == 0) puzzle.PlaceSun();
        else if (slot == 1) puzzle.PlaceStar();
        else puzzle.PlaceMoon();
    }
}
