using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Numpuz-style sliding grid: nine cells, eight image tiles and one empty
/// slot. The shuffle is made by random legal moves from the solved layout, so
/// it is always solvable. Solving it reveals the fourth office symbol.
/// </summary>
public class SlidingNumberPuzzle : MonoBehaviour
{
    [Tooltip("One RawImage per grid cell (9).")]
    public RawImage[] cellImages = new RawImage[9];
    [Tooltip("One Button per grid cell (9).")]
    public Button[] cellButtons = new Button[9];
    [Tooltip("Image for each of the eight tiles.")]
    public Texture2D[] tileTextures = new Texture2D[8];
    public UnityEvent onSolved = new UnityEvent();

    // Tile index (0-7) per cell; -1 is the empty slot.
    private readonly int[] cells = new int[9];
    private int emptyCell = 8;
    private bool solved;

    public bool IsSolved { get { return solved; } }

    /// <summary>Resets the grid with a fresh, always-solvable shuffle.</summary>
    public void Build()
    {
        solved = false;
        for (int i = 0; i < 8; i++)
            cells[i] = i;
        cells[8] = -1;
        emptyCell = 8;

        // Random legal moves from the solved layout: solvable by construction.
        int last = -1;
        for (int i = 0; i < 240; i++)
        {
            int next = NeighbourToMove(last);
            if (next < 0)
                continue;
            Swap(next);
            last = next;
        }
        if (IsSolvedLayout())
            Swap(NeighbourToMove(-1));
        Refresh();
    }

    /// <summary>Called by a cell button.</summary>
    public void Move(int cell)
    {
        if (solved || cell < 0 || cell > 8)
            return;
        if (!IsAdjacent(cell, emptyCell))
            return;
        Swap(cell);
        Refresh();
        if (IsSolvedLayout())
        {
            solved = true;
            if (onSolved != null)
                onSolved.Invoke();
        }
    }

    private int NeighbourToMove(int avoid)
    {
        int up = emptyCell - 3;
        int down = emptyCell + 3;
        int left = (emptyCell % 3 > 0) ? emptyCell - 1 : -1;
        int right = (emptyCell % 3 < 2) ? emptyCell + 1 : -1;

        int choice = -1;
        int roll = Random.Range(0, 4);
        for (int i = 0; i < 4 && choice < 0; i++)
        {
            int candidate;
            int slot = (roll + i) % 4;
            if (slot == 0) candidate = up;
            else if (slot == 1) candidate = down;
            else if (slot == 2) candidate = left;
            else candidate = right;

            if (candidate >= 0 && candidate <= 8 && candidate != avoid)
                choice = candidate;
        }
        return choice;
    }

    private static bool IsAdjacent(int a, int b)
    {
        int ar = a / 3, ac = a % 3, br = b / 3, bc = b % 3;
        return Mathf.Abs(ar - br) + Mathf.Abs(ac - bc) == 1;
    }

    private void Swap(int cell)
    {
        int tmp = cells[cell];
        cells[cell] = cells[emptyCell];
        cells[emptyCell] = tmp;
        emptyCell = cell;
    }

    private bool IsSolvedLayout()
    {
        for (int i = 0; i < 8; i++)
            if (cells[i] != i)
                return false;
        return cells[8] == -1;
    }

    private void Refresh()
    {
        for (int i = 0; i < 9; i++)
        {
            if (cellImages[i] == null)
                continue;
            int tile = cells[i];
            bool hasTile = tile >= 0 && tile < tileTextures.Length && tileTextures[tile] != null;
            cellImages[i].texture = hasTile ? tileTextures[tile] : null;
            cellImages[i].enabled = hasTile;
        }
    }
}
