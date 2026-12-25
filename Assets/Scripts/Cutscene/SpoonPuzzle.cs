using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Kitchen cupboard puzzle. Three engraved slots (Sun, Star, Moon) need their
/// matching spoons, each hidden in a different room. Solving opens the locked
/// cabinet and reveals a collectible cracked piece.
/// </summary>
public class SpoonPuzzle : MonoBehaviour
{
    [Header("Room Hotspots")]
    public CanvasGroup kitchenTableHotspot;
    public Button kitchenTableButton;
    public CanvasGroup diningTableHotspot;
    public Button diningTableButton;
    public CanvasGroup bedroomDrawerHotspot;
    public Button bedroomDrawerButton;

    [Header("Spoon Popup")]
    public CanvasGroup spoonPopupGroup;
    public RawImage spoonPopupImage;
    public Button spoonPopupButton;
    public Texture2D[] spoonImages = new Texture2D[3];

    public CanvasGroup cabinetHotspot;
    public Button cabinetButton;

    [Header("Extra Kitchen Cabinets")]
    public CanvasGroup extraLeftHotspot;
    public Button extraLeftButton;
    public CanvasGroup extraRightHotspot;
    public Button extraRightButton;
    public CanvasGroup extraCabinetView;
    public RawImage extraCabinetImage;
    public Text extraCabinetLabel;
    public Button extraCabinetCloseButton;

    [Header("Puzzle View")]
    public CanvasGroup puzzleGroup;
    public Button closeButton;
    public RawImage[] cabinetImages = new RawImage[3];
    public Button[] slotButtons = new Button[3];
    public Image[] slotBackgrounds = new Image[3];
    public Image[] placedSpoons = new Image[3];
    public Texture2D spoonTexture;
    public Text hintText;

    [Header("Locked Cabinet")]
    public RectTransform lockedDoor;
    public float doorSlideDistance = 260f;
    public CanvasGroup pieceGroup;
    public Button pieceButton;
    public Text foundText;
    public UnityEvent onPieceCollected = new UnityEvent();

    private bool[] found = new bool[3];
    private bool[] placed = new bool[3];
    private bool puzzleOpen;
    private bool visible;
    private bool unlocked;
    private bool collected;
    private float doorOffset;
    private int pendingSpoon = -1;
    private bool spoonPopupOpen;

    /// <summary>True once all spoons are in place.</summary>
    public bool IsUnlocked { get { return unlocked; } }

    private void Awake()
    {
        ResetPuzzle();
        SetVisible(false);
    }

    private void Update()
    {
        if (lockedDoor != null)
        {
            float target = unlocked ? doorSlideDistance : 0f;
            doorOffset = Mathf.Lerp(doorOffset, target, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            Vector2 p = lockedDoor.anchoredPosition;
            p.x = doorOffset;
            lockedDoor.anchoredPosition = p;
        }
        if (pieceGroup != null && unlocked && !collected)
            pieceGroup.alpha = Mathf.MoveTowards(pieceGroup.alpha, 1f, Time.unscaledDeltaTime * 2f);
    }

    /// <summary>Hotspots per room: Kitchen=2, Dining=1, Bedroom=5.</summary>
    public void SetRoom(int roomIndex)
    {
        visible = true;
        SetGroup(kitchenTableHotspot, roomIndex == 2 && !found[0]);
        SetGroup(cabinetHotspot, roomIndex == 2);
        SetGroup(diningTableHotspot, roomIndex == 1 && !found[2]);
        SetGroup(bedroomDrawerHotspot, roomIndex == 5 && !found[1]);
        SetGroup(extraLeftHotspot, roomIndex == 2);
        SetGroup(extraRightHotspot, roomIndex == 2);
        if (roomIndex != 2)
            HideExtraCabinet();
        if (roomIndex != 2)
        {
            puzzleOpen = false;
            if (puzzleGroup != null)
            {
                puzzleGroup.alpha = 0f;
                puzzleGroup.blocksRaycasts = false;
                puzzleGroup.interactable = false;
            }
            if (closeButton != null) closeButton.gameObject.SetActive(false);
        }
    }

    private void SetGroup(CanvasGroup group, bool show)
    {
        if (group == null) return;
        group.alpha = show ? 1f : 0f;
        group.blocksRaycasts = show;
        group.interactable = show;
    }

    /// <summary>Shows a close-up of the first non-locked kitchen cabinet.</summary>
    public void OpenLeftCabinet()
    {
        ShowExtraCabinet(new Rect(0.02f, 0.05f, 0.31f, 0.85f), "An empty cupboard. Dust and a missing teacup.");
    }

    /// <summary>Shows a close-up of the second non-locked kitchen cabinet.</summary>
    public void OpenRightCabinet()
    {
        ShowExtraCabinet(new Rect(0.66f, 0.05f, 0.31f, 0.85f), "Rows of chipped crockery. Nothing of interest.");
    }

    private void ShowExtraCabinet(Rect uv, string description)
    {
        if (extraCabinetImage != null)
        {
            extraCabinetImage.uvRect = uv;
            if (cabinetImages != null && cabinetImages.Length > 0 && cabinetImages[0] != null)
                extraCabinetImage.texture = cabinetImages[0].texture;
        }
        if (extraCabinetLabel != null) extraCabinetLabel.text = description;
        if (extraCabinetView != null)
        {
            extraCabinetView.alpha = 1f;
            extraCabinetView.blocksRaycasts = true;
            extraCabinetView.interactable = true;
        }
        SetGroup(extraLeftHotspot, false);
        SetGroup(extraRightHotspot, false);
        SetGroup(cabinetHotspot, false);
    }

    /// <summary>Closes the extra cabinet close-up.</summary>
    public void HideExtraCabinet()
    {
        if (extraCabinetView == null)
            return;
        extraCabinetView.alpha = 0f;
        extraCabinetView.blocksRaycasts = false;
        extraCabinetView.interactable = false;
        if (cachedRoom == 2)
        {
            SetGroup(extraLeftHotspot, true);
            SetGroup(extraRightHotspot, true);
            SetGroup(cabinetHotspot, true);
        }
    }

    public void OpenPuzzle()
    {
        if (!visible) return;
        HideExtraCabinet();
        puzzleOpen = true;
        if (puzzleGroup != null)
        {
            puzzleGroup.alpha = 1f;
            puzzleGroup.blocksRaycasts = true;
            puzzleGroup.interactable = true;
        }
        if (closeButton != null) closeButton.gameObject.SetActive(true);
        SetGroup(cabinetHotspot, false);
        SetGroup(kitchenTableHotspot, false);
    }

    public void ClosePuzzle()
    {
        puzzleOpen = false;
        if (puzzleGroup != null)
        {
            puzzleGroup.alpha = 0f;
            puzzleGroup.blocksRaycasts = false;
            puzzleGroup.interactable = false;
        }
        if (closeButton != null) closeButton.gameObject.SetActive(false);
        SetGroup(cabinetHotspot, true);
        SetGroup(kitchenTableHotspot, !found[0]);
    }

    private void SetVisible(bool value)
    {
        visible = value;
        if (!value)
        {
            puzzleOpen = false;
            if (puzzleGroup != null)
            {
                puzzleGroup.alpha = 0f;
                puzzleGroup.blocksRaycasts = false;
            }
            if (closeButton != null) closeButton.gameObject.SetActive(false);
            // Hide every room hotspot too, otherwise the scene-authored
            // cabinet/table hotspots stay visible over the opening
            // slideshow, the city map and other views. SetRoom re-shows
            // the correct hotspots when a room is actually entered.
            SetGroup(kitchenTableHotspot, false);
            SetGroup(cabinetHotspot, false);
            SetGroup(diningTableHotspot, false);
            SetGroup(bedroomDrawerHotspot, false);
            SetGroup(extraLeftHotspot, false);
            SetGroup(extraRightHotspot, false);
            if (extraCabinetView != null)
            {
                extraCabinetView.alpha = 0f;
                extraCabinetView.blocksRaycasts = false;
                extraCabinetView.interactable = false;
            }
        }
    }

    /// <summary>Restores the puzzle to its starting state.</summary>
    public void ResetPuzzle()
    {
        for (int i = 0; i < 3; i++)
        {
            found[i] = false;
            placed[i] = false;
            if (placedSpoons != null && i < placedSpoons.Length && placedSpoons[i] != null)
                placedSpoons[i].enabled = false;
        }
        unlocked = false;
        collected = false;
        doorOffset = 0f;
        if (lockedDoor != null)
            lockedDoor.anchoredPosition = new Vector2(0f, lockedDoor.anchoredPosition.y);
        if (pieceGroup != null) pieceGroup.alpha = 0f;
        if (foundText != null) foundText.gameObject.SetActive(false);
        if (hintText != null) hintText.text = "Find the three engraved spoons hidden in the house.";
        UpdateSlots();
    }

    private void UpdateSlots()
    {
        for (int i = 0; i < 3; i++)
        {
            if (slotButtons != null && i < slotButtons.Length && slotButtons[i] != null)
                slotButtons[i].interactable = found[i] && !placed[i];
            if (slotBackgrounds != null && i < slotBackgrounds.Length && slotBackgrounds[i] != null)
                slotBackgrounds[i].color = placed[i]
                    ? new Color(0.35f, 0.28f, 0.16f, 1f)
                    : new Color(0.08f, 0.07f, 0.06f, 1f);
        }
    }

    private void Collect(int id, string spoonName)
    {
        if (found[id]) return;
        found[id] = true;
        GameInventory.Add("spoon_" + id, spoonName);
        if (hintText != null) hintText.text = spoonName + " found. Open the cupboard in the kitchen.";
        UpdateSlots();
        SetRoomCached();
    }

    private int cachedRoom = -1;

    private void SetRoomCached()
    {
        if (cachedRoom >= 0) SetRoom(cachedRoom);
    }

    /// <summary>Opens the spoon image popup for one of the hidden spoons.</summary>
    public void ShowSpoonPopup(int id)
    {
        if (id < 0 || id > 2 || found[id])
            return;
        pendingSpoon = id;
        spoonPopupOpen = true;

        if (spoonPopupImage != null)
        {
            Texture2D tex = spoonImages != null && id < spoonImages.Length && spoonImages[id] != null
                ? spoonImages[id]
                : spoonTexture;
            spoonPopupImage.texture = tex;
            // A different crop of the spoon photograph for each engraving.
            if (id == 0) spoonPopupImage.uvRect = new Rect(0.02f, 0.02f, 0.70f, 0.92f);
            else if (id == 1) spoonPopupImage.uvRect = new Rect(0.18f, 0.05f, 0.72f, 0.88f);
            else spoonPopupImage.uvRect = new Rect(0.05f, 0.10f, 0.80f, 0.82f);
        }
        if (spoonPopupGroup != null)
        {
            spoonPopupGroup.alpha = 1f;
            spoonPopupGroup.blocksRaycasts = true;
            spoonPopupGroup.interactable = true;
        }
        SetGroup(kitchenTableHotspot, false);
        SetGroup(diningTableHotspot, false);
        SetGroup(bedroomDrawerHotspot, false);
    }

    public void ShowSunSpoon() { ShowSpoonPopup(0); }
    public void ShowStarSpoon() { ShowSpoonPopup(1); }
    public void ShowMoonSpoon() { ShowSpoonPopup(2); }

    /// <summary>Collects the spoon shown in the popup.</summary>
    public void CollectPendingSpoon()
    {
        if (!spoonPopupOpen || pendingSpoon < 0)
            return;
        int id = pendingSpoon;
        string name = id == 0 ? "Sun Spoon" : (id == 1 ? "Star Spoon" : "Moon Spoon");
        Collect(id, name);
        spoonPopupOpen = false;
        pendingSpoon = -1;
        if (spoonPopupGroup != null)
        {
            spoonPopupGroup.alpha = 0f;
            spoonPopupGroup.blocksRaycasts = false;
            spoonPopupGroup.interactable = false;
        }
        if (cachedRoom == 2) SetGroup(kitchenTableHotspot, !found[0]);
        else if (cachedRoom == 1) SetGroup(diningTableHotspot, !found[2]);
        else if (cachedRoom == 5) SetGroup(bedroomDrawerHotspot, !found[1]);
    }

    public void CollectSunSpoon() { Collect(0, "Sun Spoon"); }
    public void CollectStarSpoon() { Collect(1, "Star Spoon"); }
    public void CollectMoonSpoon() { Collect(2, "Moon Spoon"); }

    private void Place(int id)
    {
        if (!found[id] || placed[id] || unlocked) return;
        placed[id] = true;
        if (placedSpoons != null && id < placedSpoons.Length && placedSpoons[id] != null)
        {
            placedSpoons[id].sprite = Sprite.Create(
                spoonTexture,
                new Rect(0, 0, spoonTexture.width, spoonTexture.height),
                new Vector2(0.5f, 0.5f));
            placedSpoons[id].enabled = true;
        }
        UpdateSlots();

        if (placed[0] && placed[1] && placed[2])
        {
            unlocked = true;
            if (hintText != null) hintText.text = "The lock clicks open...";
            if (pieceGroup != null)
            {
                pieceGroup.blocksRaycasts = true;
                pieceGroup.interactable = true;
            }
        }
        else if (hintText != null)
        {
            int remaining = 0;
            for (int i = 0; i < 3; i++) if (!placed[i]) remaining++;
            hintText.text = remaining + " spoon slot" + (remaining == 1 ? "" : "s") + " remaining.";
        }
    }

    public void PlaceSun() { Place(0); }
    public void PlaceStar() { Place(1); }
    public void PlaceMoon() { Place(2); }

    /// <summary>Collects the cracked piece revealed in the cabinet.</summary>
    public void CollectPiece()
    {
        if (!unlocked || collected) return;
        collected = true;
        GameInventory.Add("cracked_piece_2", "Cracked Piece");
        if (pieceGroup != null)
        {
            pieceGroup.alpha = 0f;
            pieceGroup.blocksRaycasts = false;
            pieceGroup.interactable = false;
        }
        if (foundText != null) foundText.gameObject.SetActive(true);
        if (hintText != null) hintText.text = "Collected: Cracked Piece";
        if (onPieceCollected != null) onPieceCollected.Invoke();
    }

    private void OnEnable()
    {
        // Keep the room context after scene serialization.
        cachedRoom = -1;
    }

    /// <summary>Called by ComicSlideshow on room changes to remember the room.</summary>
    public void NoteRoom(int roomIndex)
    {
        cachedRoom = roomIndex;
        SetRoom(roomIndex);
    }
}
