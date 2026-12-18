using UnityEngine;

/// <summary>Forwards a book-slot click to the bookshelf puzzle with its slot index.</summary>
public class BookSlotButton : MonoBehaviour
{
    public BookshelfPuzzle puzzle;
    public int slot;

    public void Click()
    {
        if (puzzle != null)
            puzzle.SelectBook(slot);
    }
}
