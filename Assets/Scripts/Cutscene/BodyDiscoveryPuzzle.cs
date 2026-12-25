using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// The water-marked kitchen tiles. Static frame swaps driven by tool
/// selection: Hammer cracks the tiles, DiggingTool clears the soil, and the
/// Crowbar is evidence only - using it is refused with a toast. The body is
/// revealed under the soil once the digging frames complete.
/// </summary>
public class BodyDiscoveryPuzzle : MonoBehaviour
{
    public const string HammerId = "Hammer";
    public const string DiggingToolId = "DiggingTool";
    public const string CrowbarId = "Crowbar";

    [Tooltip("The three kitchen tile images whose frames advance.")]
    public RawImage[] tileImages = new RawImage[3];
    [Tooltip("Frame textures: 0 = intact, 1 = cracked, 2 = broken (soil).")]
    public Texture2D tileIntactTexture;
    public Texture2D tileCrackedTexture;
    public Texture2D tileBrokenTexture;
    [Tooltip("Soil frame textures: 0 = soil heap, 1 = digging deeper.")]
    public Texture2D soilTexture;
    public Texture2D soilDiggingTexture;
    public RawImage soilImage;
    public GameObject bodyImage;
    public GameObject examineButton;
    public Button[] toolButtons = new Button[3];
    public string[] toolIds = { HammerId, DiggingToolId, CrowbarId };
    public Text feedback;
    public InventoryToast toast;
    public UnityEvent onDiscovered = new UnityEvent();

    private string selectedToolId;
    private int tileStage;   // 0 intact -> 1 cracked -> 2 broken
    private int digStage;    // 0 soil -> 1 digging -> 2 body revealed
    private bool bodyRevealed;

    public string SelectedToolId { get { return selectedToolId; } }
    public int TileStage { get { return tileStage; } }
    public int DigStage { get { return digStage; } }

    /// <summary>Resets the tile/soil frames (call after building the images).</summary>
    public void ResetPuzzle()
    {
        tileStage = 0;
        digStage = 0;
        bodyRevealed = false;
        selectedToolId = null;
        RefreshFrames();
        RefreshToolHighlight();
        if (soilImage != null) soilImage.gameObject.SetActive(false);
        if (bodyImage != null) bodyImage.SetActive(false);
        if (examineButton != null) examineButton.SetActive(false);
    }

    /// <summary>Called by a tool button. Hammer/Digging Tool must be in inventory; the Crowbar can be selected but never used.</summary>
    public void SelectTool(int index)
    {
        if (index < 0 || index >= toolIds.Length)
            return;
        string wanted = toolIds[index];
        if ((wanted == HammerId || wanted == DiggingToolId) && !GameInventory.Has(wanted))
        {
            if (feedback != null) feedback.text = wanted == HammerId ? "I don't have a hammer." : "I don't have a digging tool.";
            return;
        }
        selectedToolId = wanted;
        RefreshToolHighlight();
        if (feedback != null)
        {
            if (selectedToolId == CrowbarId)
                feedback.text = "The crowbar is evidence. I shouldn't use it as a tool.";
            else if (selectedToolId == HammerId)
                feedback.text = "Hammer in hand. Break the marked tiles.";
            else if (selectedToolId == DiggingToolId)
                feedback.text = "Digging tool ready. Clear the exposed soil.";
        }
    }

    /// <summary>Called by a kitchen tile button.</summary>
    public void ClickTile(int index)
    {
        if (ProgressionState.blackwood_body_found)
            return;
        if (selectedToolId == CrowbarId)
        {
            RejectCrowbar();
            return;
        }
        if (tileStage >= 2)
        {
            if (feedback != null) feedback.text = "The tiles are broken through. Dig the soil now.";
            return;
        }
        if (selectedToolId != HammerId)
        {
            if (feedback != null) feedback.text = "These tiles need a hammer, not bare hands.";
            return;
        }
        tileStage++;
        RefreshFrames();
        if (tileStage == 1 && feedback != null) feedback.text = "The tiles crack under the hammer.";
        else if (tileStage == 2)
        {
            if (soilImage != null) soilImage.gameObject.SetActive(true);
            if (feedback != null) feedback.text = "Broken through - loose soil beneath. A digging tool could clear it.";
        }
    }

    /// <summary>Called by the exposed soil button.</summary>
    public void ClickSoil()
    {
        if (ProgressionState.blackwood_body_found || bodyRevealed)
            return;
        if (selectedToolId == CrowbarId)
        {
            RejectCrowbar();
            return;
        }
        if (tileStage < 2)
        {
            if (feedback != null) feedback.text = "Solid tiles. Break them first.";
            return;
        }
        if (selectedToolId != DiggingToolId)
        {
            if (feedback != null) feedback.text = "Soil this loose needs a digging tool.";
            return;
        }
        digStage++;
        RefreshFrames();
        if (digStage == 1 && feedback != null) feedback.text = "The soil gives way under the digging tool...";
        else if (digStage >= 2)
        {
            bodyRevealed = true;
            if (soilImage != null) soilImage.gameObject.SetActive(false);
            if (bodyImage != null) bodyImage.SetActive(true);
            if (examineButton != null) examineButton.SetActive(true);
            if (feedback != null) feedback.text = "Something wrapped in sacking lies beneath. Examine it.";
        }
    }

    /// <summary>Called by the examine button once the body is revealed.</summary>
    public void ExamineBody()
    {
        if (!bodyRevealed || ProgressionState.blackwood_body_found)
            return;
        ProgressionState.blackwood_body_found = true;
        if (examineButton != null) examineButton.SetActive(false);
        if (feedback != null) feedback.text = "Edmund O'Rourke lies beneath the kitchen floor.";
        if (onDiscovered != null) onDiscovered.Invoke();
    }

    private void RejectCrowbar()
    {
        string line = "That's evidence\u2014I shouldn't use it.";
        if (feedback != null) feedback.text = line;
        if (toast != null) toast.ShowMessage(line);
        else Debug.Log("[BodyDiscovery] " + line);
    }

    private void RefreshFrames()
    {
        Texture2D tileTex = tileStage == 0 ? tileIntactTexture : (tileStage == 1 ? tileCrackedTexture : tileBrokenTexture);
        for (int i = 0; i < tileImages.Length; i++)
            if (tileImages[i] != null)
                tileImages[i].texture = tileTex;
        if (soilImage != null)
            soilImage.texture = digStage >= 1 ? soilDiggingTexture : soilTexture;
    }

    private void RefreshToolHighlight()
    {
        for (int i = 0; i < toolButtons.Length; i++)
        {
            if (toolButtons[i] == null)
                continue;
            bool selected = toolIds != null && i < toolIds.Length && selectedToolId == toolIds[i];
            toolButtons[i].transform.localScale = selected ? new Vector3(1.12f, 1.12f, 1f) : Vector3.one;
            Graphic graphic = toolButtons[i].targetGraphic;
            if (graphic != null)
                graphic.color = selected ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
        }
    }
}
