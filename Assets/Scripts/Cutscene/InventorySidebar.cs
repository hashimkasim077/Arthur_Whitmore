using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Left-sidebar inventory: ten slots total, six shown at a time.
/// Up/down arrows scroll through the remaining slots.
/// </summary>
public class InventorySidebar : MonoBehaviour
{
    [Header("Slot UI (exactly six)")]
    public Image[] slotBackgrounds = new Image[6];
    public Text[] slotLabels = new Text[6];
    public Image[] slotIcons = new Image[6];

    [Header("Navigation")]
    public Button upButton;
    public Button downButton;
    public Text rangeLabel;

    [Header("Styling")]
    public Color emptyColor = new Color(0.06f, 0.07f, 0.08f, 0.8f);
    public Color filledColor = new Color(0.18f, 0.14f, 0.09f, 0.92f);
    public Color emptyTextColor = new Color(0.55f, 0.53f, 0.48f, 0.8f);
    public Color filledTextColor = new Color(1f, 0.937f, 0.808f, 1f);
    public string emptyLabel = "EMPTY";

    private const int Visible = 6;
    private int offset;

    private void OnEnable()
    {
        GameInventory.Changed += Refresh;
    }

    private void OnDisable()
    {
        GameInventory.Changed -= Refresh;
    }

    private void Start()
    {
        offset = 0;
        Refresh();
    }

    /// <summary>Scrolls the window up by one slot.</summary>
    public void ScrollUp()
    {
        if (offset <= 0) return;
        offset--;
        Refresh();
    }

    /// <summary>Scrolls the window down by one slot.</summary>
    public void ScrollDown()
    {
        if (offset >= GameInventory.Capacity - Visible) return;
        offset++;
        Refresh();
    }

    private void Refresh()
    {
        int maxOffset = GameInventory.Capacity - Visible;
        if (offset > maxOffset) offset = maxOffset;
        if (offset < 0) offset = 0;

        for (int i = 0; i < Visible; i++)
        {
            int index = offset + i;
            string name = GameInventory.GetName(index);

            if (slotBackgrounds != null && i < slotBackgrounds.Length && slotBackgrounds[i] != null)
                slotBackgrounds[i].color = string.IsNullOrEmpty(name) ? emptyColor : filledColor;

            if (slotLabels != null && i < slotLabels.Length && slotLabels[i] != null)
            {
                slotLabels[i].text = string.IsNullOrEmpty(name) ? emptyLabel : name;
                slotLabels[i].color = string.IsNullOrEmpty(name) ? emptyTextColor : filledTextColor;
            }

            if (slotIcons != null && i < slotIcons.Length && slotIcons[i] != null)
            {
                Texture2D icon = GameInventory.GetIcon(index);
                if (icon != null)
                {
                    slotIcons[i].sprite = Sprite.Create(icon,
                        new Rect(0f, 0f, icon.width, icon.height), new Vector2(0.5f, 0.5f));
                    slotIcons[i].enabled = true;
                }
                else
                {
                    slotIcons[i].sprite = null;
                    slotIcons[i].enabled = !string.IsNullOrEmpty(name);
                }
            }
        }

        if (rangeLabel != null)
            rangeLabel.text = (offset + 1) + "-" + (offset + Visible) + " / " + GameInventory.Capacity;

        if (upButton != null) upButton.interactable = offset > 0;
        if (downButton != null) downButton.interactable = offset < maxOffset;
    }
}
