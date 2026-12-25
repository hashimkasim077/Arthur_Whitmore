using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cross-room progression flags shared by the mystery interactions.
/// Static so they survive room changes and scene reloads within a session.
/// </summary>
public static class ProgressionState
{
    public static bool act2_vale_lead_found;
    public static bool act3_vale_interviewed;
    public static bool act4_office_unlocked;
    public static bool act4_sliding_solved;
    public static bool act4_cipher_solved;
    public static bool affair_note_found;
    public static bool secretary_evelyn_revealed;
    public static bool evelyn_address_found;
    public static bool act4_office_complete;

    // Legacy Act 4 names kept as aliases so both the old and new state
    // properties always describe the same fact.
    public static bool act4_affair_note_found
    {
        get { return affair_note_found; }
        set { affair_note_found = value; }
    }

    public static bool act4_blackwood_address_found
    {
        get { return evelyn_address_found; }
        set { evelyn_address_found = value; }
    }
    public static bool act4_blackwood_house_unlocked;
    public static bool blackwood_map_available;
    public static bool act4_locker_opened;
    public static bool act4_cabinet_key_found;
    public static bool act4_drawer_key_found;
    public static bool act4_top_drawer_unlocked;
    public static bool act5_blackwood_visited;
    public static bool act6_vale_revisit_unlocked;
    public static bool act6_vale_revisited;
    public static bool act7_blackwood_visit2_unlocked;
    public static bool act7_pipe_puzzle_solved;
    public static bool blackwood_lockpick_found;
    public static bool act7_front_door_unlocked;
    public static bool act7_storeroom_unlocked;
    public static bool act7_water_reveal_active;
    public static bool blackwood_weapon_found;
    public static bool blackwood_body_found;
    public static bool act7_investigation_complete;
    public static bool bedroom_frame_locker_discovered;
    public static bool bedroom_frame_locker_unlocked;
    public static bool bedroom_drawer_unlocked;
    public static bool riddle_shown;

    public static void Reset()
    {
        act2_vale_lead_found = false;
        act3_vale_interviewed = false;
        act4_office_unlocked = false;
        act4_sliding_solved = false;
        act4_cipher_solved = false;
        affair_note_found = false;
        secretary_evelyn_revealed = false;
        evelyn_address_found = false;
        act4_office_complete = false;
        act4_blackwood_house_unlocked = false;
        blackwood_map_available = false;
        act4_locker_opened = false;
        act4_cabinet_key_found = false;
        act4_drawer_key_found = false;
        act4_top_drawer_unlocked = false;
        act5_blackwood_visited = false;
        act6_vale_revisit_unlocked = false;
        act6_vale_revisited = false;
        act7_blackwood_visit2_unlocked = false;
        act7_pipe_puzzle_solved = false;
        blackwood_lockpick_found = false;
        act7_front_door_unlocked = false;
        act7_storeroom_unlocked = false;
        act7_water_reveal_active = false;
        blackwood_weapon_found = false;
        blackwood_body_found = false;
        act7_investigation_complete = false;
        bedroom_frame_locker_discovered = false;
        bedroom_frame_locker_unlocked = false;
        bedroom_drawer_unlocked = false;
        riddle_shown = false;
    }
}

/// <summary>
/// Wires the optional mystery content on top of the existing house UI:
/// the brass-key bedroom drawer, the hidden locker behind the portrait, the
/// framed picture on the corridor wall with the bookshelf clue, the free
/// cracked piece on the dining table, the combined clock riddle and the
/// Jonathan Vale marker on the city map (shown only after the lead is found).
/// </summary>
public class MysteryProgression : MonoBehaviour
{
    public ComicSlideshow slideshow;
    public SpoonPuzzle spoonPuzzle;
    public InventoryToast toast;

    private GameObject bedroomDrawerHotspot;
    private GameObject bedroomPortraitHotspot;
    private GameObject hallwayFrameHotspot;
    private GameObject diningPieceHotspot;
    private GameObject valeMarker;
    private GameObject edmundOfficeMarker;
    private GameObject orourkeReturnMarker;
    private GameObject blackwoodMarker;
    private CanvasGroup mapMarkerGroup;
    private Font uiFont;

    private void Start()
    {
        if (slideshow == null) slideshow = FindAnyObjectByType<ComicSlideshow>();
        if (spoonPuzzle == null) spoonPuzzle = FindAnyObjectByType<SpoonPuzzle>();
        if (toast == null) toast = FindAnyObjectByType<InventoryToast>();

        Text sample = FindAnyObjectByType<Text>();
        if (sample != null) uiFont = sample.font;

        BuildHotspots();
        BuildValeMarker();
        GameInventory.Changed += OnInventoryChanged;
        RefreshHotspotVisibility();
    }

    private void OnDestroy()
    {
        GameInventory.Changed -= OnInventoryChanged;
    }

    private void Update()
    {
        RefreshHotspotVisibility();
        RefreshValeMarker();
    }

    // ------------------------------------------------------------------
    // Hotspots
    // ------------------------------------------------------------------

    private void BuildHotspots()
    {
        if (spoonPuzzle == null)
            return;

        if (spoonPuzzle.bedroomDrawerHotspot != null)
        {
            bedroomDrawerHotspot = CloneHotspot(
                spoonPuzzle.bedroomDrawerHotspot.gameObject,
                "BedroomLockedDrawerHotspot",
                new Vector2(0.72f, 0.18f),
                new Vector2(170f, 140f),
                "Drawer");
            WireButton(bedroomDrawerHotspot, OnBedroomDrawerClicked);

            bedroomPortraitHotspot = CloneHotspot(
                spoonPuzzle.bedroomDrawerHotspot.gameObject,
                "BedroomPortraitHotspot",
                new Vector2(0.35f, 0.62f),
                new Vector2(190f, 190f),
                "Portrait");
            WireButton(bedroomPortraitHotspot, OnBedroomPortraitClicked);

            // The framed picture on the corridor wall (Hallway, room 4) is
            // part of that room's background image. Add a clickable hotspot
            // over it, highlighted with a crop of the very same hallway art.
            hallwayFrameHotspot = CloneHotspot(
                spoonPuzzle.bedroomDrawerHotspot.gameObject,
                "HallwayFrameHotspot",
                new Vector2(0.40f, 0.625f),
                new Vector2(135f, 490f),
                "Frame");
            if (slideshow != null && slideshow.houseRooms != null && slideshow.houseRooms.Count > 4)
            {
                RawImage frameImage = hallwayFrameHotspot.GetComponent<RawImage>();
                if (frameImage != null)
                {
                    frameImage.texture = slideshow.houseRooms[4].image;
                    frameImage.uvRect = new Rect(0.37f, 0.40f, 0.07f, 0.45f);
                }
            }
            WireButton(hallwayFrameHotspot, OnHallwayFrameClicked);
        }

        if (spoonPuzzle.diningTableHotspot != null)
        {
            diningPieceHotspot = CloneHotspot(
                spoonPuzzle.diningTableHotspot.gameObject,
                "DiningFreePieceHotspot",
                new Vector2(0.5f, 0.32f),
                new Vector2(170f, 140f),
                "Cracked Piece");
            WireButton(diningPieceHotspot, OnFreePieceClicked);
        }
    }

    private GameObject CloneHotspot(GameObject template, string name, Vector2 anchor, Vector2 size, string labelText)
    {
        GameObject clone = Instantiate(template, template.transform.parent);
        clone.name = name;

        RectTransform rt = clone.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        CanvasGroup group = clone.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        RawImage image = clone.GetComponent<RawImage>();
        if (image != null)
            image.color = new Color(1f, 1f, 1f, 0.45f);

        AddLabel(clone.transform, labelText);

        clone.SetActive(false);
        return clone;
    }

    private void AddLabel(Transform parent, string text)
    {
        if (string.IsNullOrEmpty(text))
            return;

        GameObject labelObject = new GameObject("Label",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        labelObject.transform.SetParent(parent, false);

        RectTransform rt = labelObject.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Text label = labelObject.GetComponent<Text>();
        label.text = text;
        label.font = uiFont;
        label.fontSize = 20;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.94f, 0.81f, 0.9f);
        label.raycastTarget = false;
    }

    private void WireButton(GameObject target, UnityEngine.Events.UnityAction action)
    {
        if (target == null)
            return;
        Button button = target.GetComponent<Button>();
        if (button == null)
            return;
        // Replace the inherited persistent calls from the template as well.
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
    }

    private void RefreshHotspotVisibility()
    {
        if (slideshow == null)
            return;

        bool inHouse = slideshow.HouseOpened;
        int room = slideshow.CurrentRoom;

        SetHotspotVisible(bedroomDrawerHotspot,
            inHouse && room == 5 && !ProgressionState.bedroom_drawer_unlocked);
        SetHotspotVisible(bedroomPortraitHotspot, inHouse && room == 5);
        SetHotspotVisible(hallwayFrameHotspot, inHouse && room == 4);
        SetHotspotVisible(diningPieceHotspot,
            inHouse && room == 1 && !GameInventory.Has("cracked_piece_1"));
    }

    private static void SetHotspotVisible(GameObject target, bool show)
    {
        if (target != null && target.activeSelf != show)
            target.SetActive(show);
    }

    // ------------------------------------------------------------------
    // Interactions
    // ------------------------------------------------------------------

    private void OnBedroomDrawerClicked()
    {
        if (!GameInventory.Has("brass_key"))
        {
            ShowMessage("Locked. It needs a small brass key.");
            return;
        }

        if (ProgressionState.bedroom_drawer_unlocked)
        {
            ShowMessage("The drawer is empty now.");
            return;
        }

        ProgressionState.bedroom_drawer_unlocked = true;
        ProgressionState.act2_vale_lead_found = true;
        GameInventory.Add("jonathan_vale_lead", "Jonathan Vale Lead");
        ShowMessage("The brass key turns. Inside is a folded note naming Jonathan Vale and a meeting place.");
    }

    private void OnBedroomPortraitClicked()
    {
        ProgressionState.bedroom_frame_locker_discovered = true;
        ProgressionState.bedroom_frame_locker_unlocked = false;
        ShowMessage("A hidden locker behind the frame. It needs a different mechanism or key\u2014I can't open it yet.");
    }

    private void OnHallwayFrameClicked()
    {
        ShowMessage("A faded inscription on the picture frame lists the years in order: 1893, 1901, 1912, 1926, 1948.");
    }

    private void OnFreePieceClicked()
    {
        GameInventory.Add("cracked_piece_1", "Cracked Piece");
        ShowMessage("A cracked piece, hidden on the table.");
    }

    private void OnInventoryChanged()
    {
        if (ProgressionState.riddle_shown)
            return;
        if (!GameInventory.Has("cracked_piece_1") ||
            !GameInventory.Has("cracked_piece_2") ||
            !GameInventory.Has("cracked_piece_3"))
            return;

        ProgressionState.riddle_shown = true;
        if (toast != null)
            toast.ShowRiddle("I have 12 numbers and two hands. What am I?", "8:12");
    }

    // ------------------------------------------------------------------
    // City map marker
    // ------------------------------------------------------------------

    private void BuildValeMarker()
    {
        GameObject mapMarker = GameObject.Find("MapMarker");
        if (mapMarker == null)
            return;

        mapMarkerGroup = mapMarker.GetComponent<CanvasGroup>();
        Transform parent = mapMarker.transform.parent;

        valeMarker = CreateMapLabel(parent, "JonathanValeMarker", "Jonathan Vale",
            new Vector2(0.72f, 0.42f));
        WireButton(valeMarker, OnValeMarkerClicked);

        // Act 4: appears on the city map once the Vale interview is complete.
        edmundOfficeMarker = CreateMapLabel(parent, "EdmundOfficeMarker", "Edmund's Office",
            new Vector2(0.55f, 0.34f));
        WireButton(edmundOfficeMarker, OnEdmundOfficeClicked);

        // Act 4 -> Act 5: after the office is finished, the O'Rourke house can
        // be revisited (the bedroom frame locker with the brass key).
        orourkeReturnMarker = CreateMapLabel(parent, "OrourkeReturnMarker", "O'Rourke House (Return)",
            new Vector2(0.14f, 0.82f));
        WireButton(orourkeReturnMarker, OnOrourkeReturnClicked);

        // Stored for the climax: the Blackwood destination is unlocked with
        // the address, but the marker stays hidden until a later act.
        blackwoodMarker = CreateMapLabel(parent, "BlackwoodHouseMarker", "Blackwood House",
            new Vector2(0.84f, 0.62f));
        WireButton(blackwoodMarker, OnBlackwoodMarkerClicked);
    }

    /// <summary>Builds a clickable map marker: dark backing plate + label (like the house marker).</summary>
    private GameObject CreateMapLabel(Transform parent, string name, string text, Vector2 anchor)
    {
        GameObject marker = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        marker.transform.SetParent(parent, false);

        RectTransform rt = marker.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(360f, 64f);

        // Dark plate behind the label so the marker stays readable on the
        // light parchment map texture (bare sand text was nearly invisible).
        Image plate = marker.GetComponent<Image>();
        plate.color = new Color(0.08f, 0.055f, 0.03f, 0.88f);
        plate.raycastTarget = true;

        Button button = marker.GetComponent<Button>();
        button.targetGraphic = plate;
        button.transition = Selectable.Transition.None;

        GameObject labelGO = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        labelGO.transform.SetParent(marker.transform, false);
        RectTransform labelRT = labelGO.GetComponent<RectTransform>();
        labelRT.anchorMin = Vector2.zero;
        labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = Vector2.zero;
        labelRT.offsetMax = Vector2.zero;

        Text label = labelGO.GetComponent<Text>();
        label.text = text;
        label.font = uiFont;
        label.fontSize = 28;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.95f, 0.87f, 0.62f, 1f);
        label.raycastTarget = false;

        marker.SetActive(false);
        return marker;
    }

    private void OnValeMarkerClicked()
    {
        if (slideshow == null)
            return;
        if (ProgressionState.act6_vale_revisit_unlocked)
            slideshow.OpenValeReturnInterview();
        else
            slideshow.OpenValeInterview();
    }

    private void OnEdmundOfficeClicked()
    {
        if (!ProgressionState.act3_vale_interviewed && !ProgressionState.act4_office_unlocked)
        {
            ShowMessage("I have no reason to call at Edmund's Office yet.");
            return;
        }
        if (slideshow != null)
            slideshow.OpenOffice();
    }

    private void OnOrourkeReturnClicked()
    {
        if (slideshow != null)
            slideshow.OpenHouse();
    }

    private void OnBlackwoodMarkerClicked()
    {
        if (slideshow == null)
            return;

        if (ProgressionState.act7_investigation_complete)
        {
            ShowMessage("Evidence secured. Ready for final cutscene.");
            return;
        }
        if (!ProgressionState.act5_blackwood_visited)
        {
            if (ProgressionState.act4_blackwood_address_found)
                slideshow.OpenEvelynInterview();
            return;
        }
        if (ProgressionState.act7_blackwood_visit2_unlocked)
        {
            slideshow.OpenBlackwoodHouse();
            return;
        }
        ShowMessage("Mrs. Blackwood has turned me away for now. Vale first.");
    }

    private void RefreshValeMarker()
    {
        bool mapVisible = mapMarkerGroup == null || mapMarkerGroup.alpha > 0.01f;
        // Fallback: once the map texture is actually on screen and no view is
        // open, markers belong visible even if the marker-group fade stalled.
        if (!mapVisible && slideshow != null && slideshow.MapReached && !slideshow.HouseOpened &&
            slideshow.displayImage != null && slideshow.postConversationMap != null &&
            slideshow.displayImage.texture == slideshow.postConversationMap)
            mapVisible = true;
        bool viewClosed = slideshow == null ||
            (!slideshow.IsValeInterviewOpen && !slideshow.IsOfficeOpen &&
             !slideshow.IsOfficeChoiceOpen && !slideshow.IsSecretaryInterviewOpen &&
             !slideshow.IsEvelynInterviewOpen && !slideshow.IsValeReturnOpen &&
             !slideshow.IsBlackwoodHouseOpen);
        if (valeMarker != null)
        {
            bool show = ProgressionState.act2_vale_lead_found && mapVisible && viewClosed;
            if (valeMarker.activeSelf != show)
                valeMarker.SetActive(show);
        }
        if (edmundOfficeMarker != null)
        {
            bool show = ProgressionState.act4_office_unlocked && mapVisible && viewClosed;
            if (edmundOfficeMarker.activeSelf != show)
                edmundOfficeMarker.SetActive(show);
        }
        if (orourkeReturnMarker != null)
        {
            bool show = ProgressionState.act4_office_complete && mapVisible && viewClosed;
            if (orourkeReturnMarker.activeSelf != show)
                orourkeReturnMarker.SetActive(show);
        }
        if (blackwoodMarker != null)
        {
            bool show = ProgressionState.blackwood_map_available && mapVisible && viewClosed;
            if (blackwoodMarker.activeSelf != show)
                blackwoodMarker.SetActive(show);
        }
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private void ShowMessage(string message)
    {
        if (toast != null)
            toast.ShowMessage(message);
        else
            Debug.Log("[MysteryProgression] " + message);
    }
}
