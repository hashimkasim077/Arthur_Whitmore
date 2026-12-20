using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Bedroom bookshelf puzzle: five real book images are shuffled. Click two
/// books to swap them; arrange them from the earliest year to the latest.
/// Solving opens a hidden compartment containing a collectible crack piece.
/// </summary>
public class BookshelfPuzzle : MonoBehaviour
{
    [Header("Entry / Exit")]
    [Tooltip("Bookshelf artwork shown in the bedroom.")]
    public GameObject bookshelfProp;
    public CanvasGroup hotspotGroup;
    public Button hotspotButton;
    public Button closeButton;

    [Header("Puzzle View")]
    public CanvasGroup puzzleGroup;
    public RawImage[] bookImages = new RawImage[5];
    public Text[] bookLabels = new Text[5];
    public Button[] bookButtons = new Button[5];
    public Texture2D[] bookTextures = new Texture2D[5];
    public int[] bookYears = { 1893, 1901, 1912, 1926, 1948 };
    public int[] startOrder = { 3, 1, 4, 0, 2 };
    public Text hintText;
    public float swapFadeTime = 0.12f;

    [Header("Compartment & Collectible")]
    public CanvasGroup compartmentGroup;
    public RectTransform compartmentLid;
    public float lidOpenY = -120f;
    public CanvasGroup crackGroup;
    public Button crackButton;
    public Text foundText;
    public UnityEvent onPieceCollected = new UnityEvent();

    private int[] order;
    private int selected = -1;
    private bool puzzleOpen;
    private bool visible;
    private bool solved;
    private bool collected;
    private Coroutine swapRoutine;
    private float lidY;

    /// <summary>True once the books are in the correct order.</summary>
    public bool IsSolved { get { return solved; } }

    private void Awake()
    {
        order = new int[5];
        ResetPuzzle();
        SetVisible(false);
    }

    private void Update()
    {
        if (compartmentLid != null)
        {
            float target = solved ? lidOpenY : 0f;
            lidY = Mathf.Lerp(lidY, target, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
            Vector2 p = compartmentLid.anchoredPosition;
            p.y = lidY;
            compartmentLid.anchoredPosition = p;
        }

        if (crackGroup != null && solved && !collected)
            crackGroup.alpha = Mathf.MoveTowards(crackGroup.alpha, 1f, Time.unscaledDeltaTime * 2f);
    }

    private void OnDestroy()
    {
        if (swapRoutine != null) StopCoroutine(swapRoutine);
    }

    /// <summary>Shows the bookshelf hotspot only in the bedroom.</summary>
    public void SetRoom(int roomIndex)
    {
        SetVisible(roomIndex == 5);
    }

    private void SetVisible(bool value)
    {
        visible = value;
        if (!value)
            puzzleOpen = false;

        bool showPuzzle = value && puzzleOpen;
        if (puzzleGroup != null)
        {
            puzzleGroup.alpha = showPuzzle ? 1f : 0f;
            puzzleGroup.blocksRaycasts = showPuzzle;
            puzzleGroup.interactable = showPuzzle;
        }
        if (hotspotGroup != null)
        {
            hotspotGroup.alpha = value && !puzzleOpen ? 1f : 0f;
            hotspotGroup.blocksRaycasts = value && !puzzleOpen;
            hotspotGroup.interactable = value && !puzzleOpen;
        }
        if (closeButton != null)
            closeButton.gameObject.SetActive(showPuzzle);
        if (bookshelfProp != null)
            bookshelfProp.SetActive(value);
        if (compartmentGroup != null)
        {
            compartmentGroup.blocksRaycasts = showPuzzle && solved && !collected;
            compartmentGroup.interactable = showPuzzle && solved && !collected;
        }
    }

    public void OpenPuzzle()
    {
        if (!visible) return;
        puzzleOpen = true;
        SetVisible(true);
    }

    public void ClosePuzzle()
    {
        puzzleOpen = false;
        SetVisible(visible);
    }

    /// <summary>Restores the shuffled books and closes the compartment.</summary>
    public void ResetPuzzle()
    {
        if (order == null) order = new int[5];
        for (int i = 0; i < 5; i++)
            order[i] = startOrder[i];
        selected = -1;
        solved = false;
        collected = false;
        lidY = 0f;
        if (compartmentGroup != null) compartmentGroup.alpha = 0f;
        if (crackGroup != null) crackGroup.alpha = 0f;
        if (hintText != null) hintText.text = "Arrange the volumes from earliest to latest. The picture frame on the corridor wall holds the clue.";
        if (foundText != null) foundText.gameObject.SetActive(false);
        if (compartmentLid != null) compartmentLid.anchoredPosition = new Vector2(compartmentLid.anchoredPosition.x, 0f);
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        for (int slot = 0; slot < 5 && slot < bookImages.Length; slot++)
        {
            int id = order[slot];
            if (bookImages[slot] != null && id >= 0 && id < bookTextures.Length)
                bookImages[slot].texture = bookTextures[id];
            if (bookLabels[slot] != null && id >= 0 && id < bookYears.Length)
                bookLabels[slot].text = bookYears[id].ToString();
        }
    }

    /// <summary>Called by a book button (slot index 0-4).</summary>
    public void SelectBook(int slot)
    {
        if (!puzzleOpen || solved || slot < 0 || slot >= 5)
            return;
        if (swapRoutine != null)
            return;

        if (selected < 0)
        {
            selected = slot;
            if (hintText != null) hintText.text = "Choose another volume to swap with.";
            return;
        }
        if (selected == slot)
        {
            selected = -1;
            if (hintText != null) hintText.text = "Arrange the volumes from earliest to latest. The picture frame on the corridor wall holds the clue.";
            return;
        }

        int a = selected;
        int b = slot;
        selected = -1;
        swapRoutine = StartCoroutine(SwapBooks(a, b));
    }

    private IEnumerator SwapBooks(int a, int b)
    {
        float elapsed = 0f;
        while (elapsed < swapFadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(elapsed / swapFadeTime);
            if (bookImages[a] != null) bookImages[a].color = new Color(1f, 1f, 1f, alpha);
            if (bookImages[b] != null) bookImages[b].color = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }

        int temp = order[a];
        order[a] = order[b];
        order[b] = temp;
        UpdateVisuals();

        elapsed = 0f;
        while (elapsed < swapFadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(elapsed / swapFadeTime);
            if (bookImages[a] != null) bookImages[a].color = new Color(1f, 1f, 1f, alpha);
            if (bookImages[b] != null) bookImages[b].color = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }
        swapRoutine = null;
        CheckSolution();
    }

    private void CheckSolution()
    {
        bool correct = true;
        for (int i = 0; i < 5; i++)
        {
            if (order[i] != i)
            {
                correct = false;
                break;
            }
        }
        if (!correct)
            return;

        solved = true;
        if (compartmentGroup != null)
        {
            compartmentGroup.alpha = 1f;
            compartmentGroup.blocksRaycasts = true;
            compartmentGroup.interactable = true;
        }
        if (hintText != null) hintText.text = "A panel behind the books slides open...";
    }

    /// <summary>Collects the crack piece into the inventory.</summary>
    public void CollectPiece()
    {
        if (!solved || collected)
            return;
        collected = true;
        GameInventory.Add("cracked_piece_3", "Cracked Piece");
        if (crackGroup != null) crackGroup.alpha = 0f;
        if (foundText != null) foundText.gameObject.SetActive(true);
        if (hintText != null) hintText.text = "Collected: Cracked Piece";
        if (compartmentGroup != null)
        {
            compartmentGroup.blocksRaycasts = false;
            compartmentGroup.interactable = false;
        }
        if (onPieceCollected != null) onPieceCollected.Invoke();
    }
}
