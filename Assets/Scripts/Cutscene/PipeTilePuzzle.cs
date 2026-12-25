using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Pipe Mania: a 3x3 grid of rotatable pipe-segment images (elbow, tee and
/// cross pieces). Click a tile to rotate it 90 degrees. The shuffled layout
/// is solved when every straight/elbow/tee segment matches its target
/// rotation (crosses look the same at any rotation, so they are not counted).
/// </summary>
public class PipeTilePuzzle : MonoBehaviour
{
    public const int Elbow = 0;
    public const int Tee = 1;
    public const int Cross = 2;

    public Texture2D elbowTexture;
    public Texture2D teeTexture;
    public Texture2D crossTexture;
    public RawImage[] cellImages = new RawImage[9];
    public Button[] cellButtons = new Button[9];
    public UnityEvent onSolved = new UnityEvent();

    // Fixed solution layout (row-major). Target rotations are quarter-turns
    // clockwise from each piece's canonical orientation, forming one
    // connected network with its inlet at the middle-left tile.
    private static readonly int[] Kinds = { Elbow, Tee, Elbow, Cross, Cross, Tee, Elbow, Tee, Elbow };
    private static readonly int[] Targets = { 0, 1, 1, 0, 0, 2, 3, 3, 2 };

    private readonly int[] rotations = new int[9];
    private bool solved;
    private bool animating;

    public bool IsSolved { get { return solved; } }

    /// <summary>Deals a shuffled (unsolved) set of rotations.</summary>
    public void Build()
    {
        solved = false;
        animating = false;
        for (int i = 0; i < 9; i++)
        {
            if (Kinds[i] == Cross)
                rotations[i] = Random.Range(0, 4);
            else
                rotations[i] = (Targets[i] + Random.Range(1, 4)) % 4;
            RefreshCell(i);
        }
        if (IsSolvedLayout())
        {
            rotations[0] = (rotations[0] + 1) % 4;
            RefreshCell(0);
        }
    }

    /// <summary>Called by a tile button: rotates the tile one quarter-turn clockwise.</summary>
    public void Rotate(int cell)
    {
        if (solved || animating || cell < 0 || cell > 8 || cellImages[cell] == null)
            return;
        StartCoroutine(RotateRoutine(cell));
    }

    private IEnumerator RotateRoutine(int cell)
    {
        animating = true;
        RectTransform rt = cellImages[cell].rectTransform;
        float from = -rotations[cell] * 90f;
        float to = -(rotations[cell] + 1) * 90f;
        const float duration = 0.25f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float angle = Mathf.Lerp(from, to, t * t * (3f - 2f * t));
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        rotations[cell] = (rotations[cell] + 1) % 4;
        rt.localRotation = Quaternion.Euler(0f, 0f, -rotations[cell] * 90f);
        animating = false;

        if (IsSolvedLayout())
        {
            solved = true;
            ProgressionState.act7_pipe_puzzle_solved = true;
            if (onSolved != null)
                onSolved.Invoke();
        }
    }

    private bool IsSolvedLayout()
    {
        for (int i = 0; i < 9; i++)
        {
            if (Kinds[i] == Cross)
                continue;
            if (rotations[i] != Targets[i])
                return false;
        }
        return true;
    }

    private void RefreshCell(int i)
    {
        if (cellImages[i] == null)
            return;
        Texture2D tex = Kinds[i] == Elbow ? elbowTexture : (Kinds[i] == Tee ? teeTexture : crossTexture);
        cellImages[i].texture = tex;
        cellImages[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -rotations[i] * 90f);
    }
}
