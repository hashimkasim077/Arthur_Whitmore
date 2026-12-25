using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Act 7 - Blackwood House (Visit 2, empty house). Staged static-image
/// investigation: front-door exterior (wall hint + lock-picking), kitchen
/// (pipe mechanism, water reveal, tools, store-room bolts), store room
/// (crowbar hiding spot, digging tool) and the kitchen-floor body discovery.
/// Stops before the final ending cutscene.
/// </summary>
public class BlackwoodHouse : MonoBehaviour
{
    [Header("Act 7 stage backdrops")]
    public Texture2D exteriorTexture;
    public Texture2D kitchenTexture;
    public Texture2D storeRoomTexture;

    [Header("Act 7 image assets")]
    public Texture2D lockHintTexture;
    public Texture2D pinTexture;
    public Texture2D lockpickWireTexture;
    public Texture2D boltBarTexture;
    public Texture2D storeDoorTexture;
    public Texture2D pipeElbowTexture;
    public Texture2D pipeTeeTexture;
    public Texture2D pipeCrossTexture;
    public Texture2D hidingSpotTexture;
    public Texture2D crowbarTexture;
    public Texture2D hammerTexture;
    public Texture2D diggingTexture;
    public Texture2D tileIntactTexture;
    public Texture2D tileCrackedTexture;
    public Texture2D tileBrokenTexture;
    public Texture2D soilTexture;
    public Texture2D soilDiggingTexture;
    public Texture2D bodyTexture;
    public Texture2D doorTexture;

    [Header("Host systems")]
    public InventoryToast toast;

    private enum View { Exterior, Kitchen, StoreRoom, WallHint, LockPick, Bolt, Pipe, Weapon, Body }

    private CanvasGroup houseGroup;
    private CanvasGroup wallHintPanel;
    private CanvasGroup lockPickPanel;
    private CanvasGroup boltPanel;
    private CanvasGroup pipePanel;
    private CanvasGroup weaponPanel;
    private CanvasGroup bodyPanel;
    private GameObject exteriorHotspots;
    private GameObject kitchenHotspots;
    private GameObject storeHotspots;
    private RawImage bgImage;
    private RawImage waterOverlay;
    private Font uiFont;
    private bool built;
    private bool open;

    private Text hintText;
    private Button wallHotspot;
    private Button pipeHotspot;
    private Button hammerHotspot;
    private Button floorHotspot;
    private Button weaponSpotHotspot;
    private Button diggingHotspot;

    private LockPickPuzzle lockPick;
    private SlidingBoltPuzzle bolt;
    private PipeTilePuzzle pipe;
    private WeaponSearchPuzzle weapon;
    private BodyDiscoveryPuzzle body;
    private Text weaponFeedback;
    private Text bodyFeedback;

    public bool IsOpen { get { return open; } }

    private void Awake()
    {
        if (toast == null) toast = FindAnyObjectByType<InventoryToast>();
    }

    public bool CanEnter()
    {
        return ProgressionState.act7_blackwood_visit2_unlocked;
    }

    public void Open()
    {
        if (!CanEnter())
        {
            ShowHint("The Blackwood house is not open to me yet.");
            return;
        }
        EnsureBuilt();
        open = true;
        SetGroup(houseGroup, true);
        if (ProgressionState.act7_front_door_unlocked)
            ShowView(ProgressionState.act7_storeroom_unlocked ? View.StoreRoom : View.Kitchen);
        else
            ShowView(View.Exterior);
        RefreshHotspots();
        if (ProgressionState.act7_investigation_complete)
            ShowHint("Evidence secured. Ready for final cutscene.");
        else if (ProgressionState.act7_front_door_unlocked)
            ShowHint("Inside at last. The house is empty - search it properly.");
        else
            ShowHint("The Blackwood house. Evelyn is not home - the door is locked.");
    }

    public void Close()
    {
        if (!open)
            return;
        open = false;
        SetGroup(houseGroup, false);
    }

    private void ShowHint(string text)
    {
        if (hintText != null)
            hintText.text = text;
        else
            Debug.Log("[BlackwoodHouse] " + text);
    }

    // ------------------------------------------------------------------
    // Build
    // ------------------------------------------------------------------

    private void EnsureBuilt()
    {
        if (built)
            return;
        built = true;

        Text sample = FindAnyObjectByType<Text>();
        uiFont = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Canvas found = FindAnyObjectByType<Canvas>();
        if (found == null)
        {
            Debug.LogWarning("[BlackwoodHouse] No canvas found.");
            return;
        }
        Transform canvas = found.transform;

        GameObject root = new GameObject("BlackwoodHouseView",
            typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(canvas, false);
        root.transform.SetAsLastSibling();
        RectTransform rootRT = root.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.offsetMin = Vector2.zero;
        rootRT.offsetMax = Vector2.zero;
        houseGroup = root.GetComponent<CanvasGroup>();
        SetGroup(houseGroup, false);

        bgImage = MakeImage("Background", root.transform, exteriorTexture, new Vector2(0.5f, 0.5f), new Vector2(1920f, 1080f), false);
        bgImage.rectTransform.anchorMin = Vector2.zero;
        bgImage.rectTransform.anchorMax = Vector2.one;
        bgImage.rectTransform.offsetMin = Vector2.zero;
        bgImage.rectTransform.offsetMax = Vector2.zero;

        hintText = MakeText("Hint", root.transform, "", new Vector2(0.5f, 0.055f), new Vector2(1500f, 60f), 26, TextAnchor.MiddleCenter);
        MakeTextButton("Close", root.transform, "Close", new Vector2(0.93f, 0.93f), new Vector2(140f, 56f), Close);

        BuildExteriorHotspots(root.transform);
        BuildKitchenHotspots(root.transform);
        BuildStoreHotspots(root.transform);
        BuildWallHint(root.transform);
        BuildLockPick(root.transform);
        BuildBolt(root.transform);
        BuildPipe(root.transform);
        BuildWeapon(root.transform);
        BuildBody(root.transform);
    }

    private GameObject MakeHotspotGroup(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    private void BuildExteriorHotspots(Transform root)
    {
        exteriorHotspots = MakeHotspotGroup("ExteriorHotspots", root);
        MakeImageButton("FrontDoor", exteriorHotspots.transform, doorTexture,
            new Vector2(0.50f, 0.52f), new Vector2(220f, 340f), ClickFrontDoor);
        wallHotspot = MakeImageButton("WallHotspot", exteriorHotspots.transform, lockpickWireTexture,
            new Vector2(0.30f, 0.30f), new Vector2(140f, 140f), OpenWallHint);
        MakeText("WallHintLabel", exteriorHotspots.transform, "By the wall", new Vector2(0.30f, 0.22f), new Vector2(200f, 34f), 20, TextAnchor.MiddleCenter);
    }

    private void BuildKitchenHotspots(Transform root)
    {
        kitchenHotspots = MakeHotspotGroup("KitchenHotspots", root);

        // Water sheen across the floor, revealed by the pipe puzzle.
        waterOverlay = MakeImage("WaterOverlay", kitchenHotspots.transform, tileIntactTexture,
            new Vector2(0.50f, 0.16f), new Vector2(820f, 200f), false);
        waterOverlay.color = new Color(0.45f, 0.70f, 0.92f, 0.0f);
        waterOverlay.gameObject.SetActive(false);

        pipeHotspot = MakeImageButton("PipeHotspot", kitchenHotspots.transform, pipeElbowTexture,
            new Vector2(0.16f, 0.60f), new Vector2(140f, 140f), OpenPipe);
        MakeImageButton("StoreDoorHotspot", kitchenHotspots.transform, doorTexture,
            new Vector2(0.89f, 0.55f), new Vector2(150f, 230f), ClickStoreDoor);
        hammerHotspot = MakeImageButton("HammerHotspot", kitchenHotspots.transform, hammerTexture,
            new Vector2(0.62f, 0.36f), new Vector2(130f, 180f), CollectHammer);
        floorHotspot = MakeImageButton("FloorHotspot", kitchenHotspots.transform, tileIntactTexture,
            new Vector2(0.45f, 0.20f), new Vector2(250f, 130f), OpenBody);
    }

    private void BuildStoreHotspots(Transform root)
    {
        storeHotspots = MakeHotspotGroup("StoreHotspots", root);
        weaponSpotHotspot = MakeImageButton("WeaponSpotHotspot", storeHotspots.transform, hidingSpotTexture,
            new Vector2(0.42f, 0.62f), new Vector2(220f, 160f), OpenWeapon);
        diggingHotspot = MakeImageButton("DiggingHotspot", storeHotspots.transform, diggingTexture,
            new Vector2(0.24f, 0.42f), new Vector2(120f, 220f), CollectDiggingTool);
        MakeImageButton("KitchenDoorHotspot", storeHotspots.transform, doorTexture,
            new Vector2(0.89f, 0.55f), new Vector2(150f, 230f), delegate { ShowView(View.Kitchen); });
    }

    private void BuildWallHint(Transform root)
    {
        wallHintPanel = MakePanel("WallHintPanel", root, new Vector2(680f, 640f));
        Transform p = wallHintPanel.transform;
        MakeText("Title", p, "BY THE FRONT DOOR", new Vector2(0.5f, 0.93f), new Vector2(560f, 50f), 30, TextAnchor.MiddleCenter);
        // Visual guide only: the lock diagram beside the door. Viewing it is
        // never required to use the lock-pick on the lock itself.
        MakeImage("LockDiagram", p, lockHintTexture, new Vector2(0.5f, 0.58f), new Vector2(460f, 320f), false);
        MakeText("Guide", p, "Pins, springs, and a long-disused lock. A bent wire lies by the wall.", new Vector2(0.5f, 0.30f), new Vector2(600f, 60f), 21, TextAnchor.MiddleCenter);

        GameObject host = new GameObject("WallHintLogic", typeof(RectTransform));
        host.transform.SetParent(p, false);
        MakeImageButton("TakeWire", p, lockpickWireTexture,
            new Vector2(0.38f, 0.16f), new Vector2(150f, 120f), CollectLockpick);
        MakeText("TakeWireLabel", p, "Wire / Lock-pick", new Vector2(0.38f, 0.06f), new Vector2(220f, 34f), 20, TextAnchor.MiddleCenter);
        MakeTextButton("CloseWallHint", p, "Back", new Vector2(0.68f, 0.16f), new Vector2(180f, 56f), delegate { ShowView(View.Exterior); });
    }

    private void BuildLockPick(Transform root)
    {
        lockPickPanel = MakePanel("LockPickPanel", root, new Vector2(700f, 640f));
        Transform p = lockPickPanel.transform;
        MakeText("Title", p, "THE FRONT-DOOR LOCK", new Vector2(0.5f, 0.93f), new Vector2(560f, 50f), 30, TextAnchor.MiddleCenter);
        MakeImage("LockMechanism", p, lockHintTexture, new Vector2(0.5f, 0.58f), new Vector2(520f, 360f), false);

        GameObject host = new GameObject("LockPickLogic", typeof(RectTransform), typeof(LockPickPuzzle));
        host.transform.SetParent(p, false);
        lockPick = host.GetComponent<LockPickPuzzle>();
        lockPick.feedback = MakeText("LockFeedback", p, "", new Vector2(0.5f, 0.10f), new Vector2(600f, 44f), 21, TextAnchor.MiddleCenter);
        lockPick.onUnlocked.AddListener(OnFrontDoorUnlocked);

        for (int i = 0; i < 4; i++)
        {
            Vector2 anchor = new Vector2(0.32f + i * 0.12f, 0.42f);
            RawImage pin = MakeImage("Pin" + i, p, pinTexture, anchor, new Vector2(64f, 120f), true);
            Button button = pin.gameObject.AddComponent<Button>();
            button.targetGraphic = pin;
            button.transition = Selectable.Transition.None;
            int index = i;
            button.onClick.AddListener(delegate { lockPick.LiftPin(index); });
            lockPick.pinImages[i] = pin;
        }
        lockPick.CapturePins();
        MakeTextButton("CloseLockPick", p, "Back", new Vector2(0.5f, 0.035f), new Vector2(180f, 48f), delegate { ShowView(View.Exterior); });
    }

    private void BuildBolt(Transform root)
    {
        boltPanel = MakePanel("BoltPanel", root, new Vector2(780f, 620f));
        Transform p = boltPanel.transform;
        MakeText("Title", p, "THE STORE-ROOM BOLTS", new Vector2(0.5f, 0.93f), new Vector2(620f, 50f), 30, TextAnchor.MiddleCenter);
        MakeText("Help", p, "Slide each bolt around its neighbours until all four line up.", new Vector2(0.5f, 0.855f), new Vector2(640f, 40f), 20, TextAnchor.MiddleCenter);
        MakeImage("StoreDoor", p, storeDoorTexture, new Vector2(0.28f, 0.50f), new Vector2(250f, 420f), false);

        GameObject host = new GameObject("BoltLogic", typeof(RectTransform), typeof(SlidingBoltPuzzle));
        host.transform.SetParent(p, false);
        bolt = host.GetComponent<SlidingBoltPuzzle>();
        bolt.feedback = MakeText("BoltFeedback", p, "", new Vector2(0.55f, 0.08f), new Vector2(520f, 44f), 21, TextAnchor.MiddleCenter);
        bolt.onUnlocked.AddListener(OnBoltUnlocked);

        for (int i = 0; i < 4; i++)
        {
            Vector2 anchor = new Vector2(0.62f, 0.72f - i * 0.17f);
            RawImage bar = MakeImage("Bolt" + i, p, boltBarTexture, anchor, new Vector2(260f, 52f), true);
            Button button = bar.gameObject.AddComponent<Button>();
            button.targetGraphic = bar;
            button.transition = Selectable.Transition.None;
            int index = i;
            button.onClick.AddListener(delegate { bolt.ClickBolt(index); });
            bolt.boltRects[i] = bar.rectTransform;
        }
        bolt.CaptureBolts();
        MakeTextButton("CloseBolt", p, "Back", new Vector2(0.5f, 0.025f), new Vector2(180f, 48f), delegate { ShowView(View.Kitchen); });
    }

    private void BuildPipe(Transform root)
    {
        pipePanel = MakePanel("PipePanel", root, new Vector2(640f, 720f));
        Transform p = pipePanel.transform;
        MakeText("Title", p, "THE PIPE MECHANISM", new Vector2(0.5f, 0.94f), new Vector2(560f, 50f), 30, TextAnchor.MiddleCenter);
        MakeText("Help", p, "Click a segment to rotate it. Join the inlet to the far side.", new Vector2(0.5f, 0.875f), new Vector2(560f, 40f), 20, TextAnchor.MiddleCenter);

        GameObject host = new GameObject("PipeGrid", typeof(RectTransform), typeof(PipeTilePuzzle));
        host.transform.SetParent(p, false);
        RectTransform hostRT = host.GetComponent<RectTransform>();
        hostRT.anchorMin = new Vector2(0.5f, 0.52f);
        hostRT.anchorMax = new Vector2(0.5f, 0.52f);
        hostRT.sizeDelta = new Vector2(470f, 470f);

        pipe = host.GetComponent<PipeTilePuzzle>();
        pipe.elbowTexture = pipeElbowTexture;
        pipe.teeTexture = pipeTeeTexture;
        pipe.crossTexture = pipeCrossTexture;
        pipe.onSolved.AddListener(OnPipeSolved);

        for (int i = 0; i < 9; i++)
        {
            int row = i / 3, col = i % 3;
            Vector2 anchor = new Vector2(0.5f + (col - 1) * 0.333f, 0.5f - (row - 1) * 0.333f);
            RawImage cell = MakeImage("PipeCell" + i, host.transform, null, anchor, new Vector2(145f, 145f), true);
            Button button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = cell;
            button.transition = Selectable.Transition.None;
            int index = i;
            button.onClick.AddListener(delegate { pipe.Rotate(index); });
            pipe.cellImages[i] = cell;
            pipe.cellButtons[i] = button;
        }

        MakeTextButton("ClosePipe", p, "Back", new Vector2(0.5f, 0.06f), new Vector2(200f, 56f), delegate { ShowView(View.Kitchen); });
    }

    private void BuildWeapon(Transform root)
    {
        weaponPanel = MakePanel("WeaponPanel", root, new Vector2(680f, 600f));
        Transform p = weaponPanel.transform;
        MakeText("Title", p, "THE HIDING SPOT", new Vector2(0.5f, 0.93f), new Vector2(560f, 50f), 30, TextAnchor.MiddleCenter);
        MakeTextButton("CloseWeapon", p, "Back", new Vector2(0.90f, 0.93f), new Vector2(120f, 50f), delegate { ShowView(View.StoreRoom); });

        GameObject host = new GameObject("WeaponLogic", typeof(RectTransform), typeof(WeaponSearchPuzzle));
        host.transform.SetParent(p, false);
        weapon = host.GetComponent<WeaponSearchPuzzle>();
        weapon.weaponTexture = crowbarTexture;
        weapon.onCollected.AddListener(OnEvidenceChanged);
        weaponFeedback = MakeText("WeaponFeedback", p, "", new Vector2(0.5f, 0.14f), new Vector2(600f, 44f), 21, TextAnchor.MiddleCenter);
        weapon.feedback = weaponFeedback;

        // Crowbar revealed behind the loose panel (created first so the panel covers it).
        Button takeWeapon = MakeImageButton("TakeCrowbar", p, crowbarTexture,
            new Vector2(0.54f, 0.52f), new Vector2(250f, 180f), delegate { weapon.CollectWeapon(); });
        takeWeapon.gameObject.SetActive(false);
        weapon.takeWeaponButton = takeWeapon.gameObject;

        RawImage spot = MakeImage("HidingSpot", p, hidingSpotTexture,
            new Vector2(0.5f, 0.52f), new Vector2(400f, 280f), true);
        Button spotButton = spot.gameObject.AddComponent<Button>();
        spotButton.targetGraphic = spot;
        spotButton.transition = Selectable.Transition.None;
        spotButton.onClick.AddListener(delegate { weapon.SearchFrame(); });
        weapon.frameRect = spot.rectTransform;
    }

    private void BuildBody(Transform root)
    {
        bodyPanel = MakePanel("BodyPanel", root, new Vector2(920f, 680f));
        Transform p = bodyPanel.transform;
        MakeText("Title", p, "THE KITCHEN FLOOR", new Vector2(0.5f, 0.94f), new Vector2(640f, 50f), 30, TextAnchor.MiddleCenter);
        MakeTextButton("CloseBody", p, "Back", new Vector2(0.91f, 0.94f), new Vector2(120f, 50f), delegate { ShowView(View.Kitchen); });

        GameObject host = new GameObject("BodyLogic", typeof(RectTransform), typeof(BodyDiscoveryPuzzle));
        host.transform.SetParent(p, false);
        body = host.GetComponent<BodyDiscoveryPuzzle>();
        body.tileIntactTexture = tileIntactTexture;
        body.tileCrackedTexture = tileCrackedTexture;
        body.tileBrokenTexture = tileBrokenTexture;
        body.soilTexture = soilTexture;
        body.soilDiggingTexture = soilDiggingTexture;
        body.toast = toast;
        body.onDiscovered.AddListener(OnEvidenceChanged);
        bodyFeedback = MakeText("BodyFeedback", p, "", new Vector2(0.5f, 0.045f), new Vector2(840f, 44f), 21, TextAnchor.MiddleCenter);
        body.feedback = bodyFeedback;

        // Tool selection row.
        Texture2D[] toolTextures = { hammerTexture, diggingTexture, crowbarTexture };
        string[] toolLabels = { "Hammer", "Digging Tool", "Crowbar (evidence)" };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Vector2 anchor = new Vector2(0.22f + i * 0.28f, 0.84f);
            Button toolButton = MakeImageButton("Tool" + i, p, toolTextures[i], anchor, new Vector2(130f, 105f),
                delegate { body.SelectTool(index); });
            body.toolButtons[i] = toolButton;
            MakeText("ToolLabel" + i, p, toolLabels[i], new Vector2(anchor.x, 0.765f), new Vector2(200f, 32f), 19, TextAnchor.MiddleCenter);
        }

        // Body silhouette + soil (created before tiles so tiles can cover them).
        RawImage hiddenBody = MakeImage("Body", p, bodyTexture,
            new Vector2(0.5f, 0.42f), new Vector2(190f, 380f), false);
        hiddenBody.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -88f);
        body.bodyImage = hiddenBody.gameObject;
        hiddenBody.gameObject.SetActive(false);

        RawImage soil = MakeImage("Soil", p, soilTexture,
            new Vector2(0.5f, 0.42f), new Vector2(430f, 190f), true);
        Button soilButton = soil.gameObject.AddComponent<Button>();
        soilButton.targetGraphic = soil;
        soilButton.transition = Selectable.Transition.None;
        soilButton.onClick.AddListener(delegate { body.ClickSoil(); });
        body.soilImage = soil;
        soil.gameObject.SetActive(false);

        for (int i = 0; i < 3; i++)
        {
            Vector2 anchor = new Vector2(0.26f + i * 0.24f, 0.52f);
            RawImage tile = MakeImage("KitchenTile" + i, p, tileIntactTexture, anchor, new Vector2(220f, 180f), true);
            Button tileButton = tile.gameObject.AddComponent<Button>();
            tileButton.targetGraphic = tile;
            tileButton.transition = Selectable.Transition.None;
            int index = i;
            tileButton.onClick.AddListener(delegate { body.ClickTile(index); });
            body.tileImages[i] = tile;
        }

        Button examine = MakeTextButton("ExamineBody", p, "Examine", new Vector2(0.5f, 0.20f), new Vector2(220f, 56f), delegate { body.ExamineBody(); });
        examine.gameObject.SetActive(false);
        body.examineButton = examine.gameObject;
        body.ResetPuzzle();
    }

    // ------------------------------------------------------------------
    // Interactions
    // ------------------------------------------------------------------

    private void ClickFrontDoor()
    {
        EnsureBuilt();
        if (ProgressionState.act7_front_door_unlocked)
        {
            ShowView(View.Kitchen);
            ShowHint("Inside at last.");
            return;
        }
        if (GameInventory.Has("LockPick"))
        {
            lockPick.ResetPins();
            ShowView(View.LockPick);
            return;
        }
        ShowHint("Locked tight. Something thin might lift those pins - check the wall by the door.");
    }

    private void OpenWallHint()
    {
        EnsureBuilt();
        ShowView(View.WallHint);
    }

    private void CollectLockpick()
    {
        GameInventory.Add("LockPick", "Wire / Lock-pick", lockpickWireTexture);
        ProgressionState.blackwood_lockpick_found = true;
        ShowView(View.Exterior);
        RefreshHotspots();
        ShowHint("Taken: Wire / Lock-pick. Now the front-door lock.");
    }

    private void OnFrontDoorUnlocked()
    {
        ShowView(View.Kitchen);
        ShowHint("The lock clicks open. Inside, the empty house.");
        RefreshHotspots();
    }

    private void ClickStoreDoor()
    {
        EnsureBuilt();
        if (ProgressionState.act7_storeroom_unlocked)
        {
            ShowView(View.StoreRoom);
            return;
        }
        bolt.Build();
        ShowView(View.Bolt);
    }

    private void OnBoltUnlocked()
    {
        ShowView(View.StoreRoom);
        ShowHint("The bolts draw back - the store room stands open.");
        RefreshHotspots();
    }

    private void CollectHammer()
    {
        GameInventory.Add("Hammer", "Hammer", hammerTexture);
        RefreshHotspots();
        ShowHint("Taken: Hammer");
    }

    private void CollectDiggingTool()
    {
        GameInventory.Add("DiggingTool", "Digging Tool", diggingTexture);
        RefreshHotspots();
        ShowHint("Taken: Digging Tool");
    }

    private void OpenPipe()
    {
        EnsureBuilt();
        if (ProgressionState.act7_pipe_puzzle_solved)
        {
            ShowHint("The mechanism already turns freely.");
            return;
        }
        pipe.Build();
        ShowView(View.Pipe);
    }

    private void OnPipeSolved()
    {
        ProgressionState.act7_water_reveal_active = true;
        ShowView(View.Kitchen);
        StartCoroutine(WaterRevealRoutine());
        RefreshHotspots();
    }

    private IEnumerator WaterRevealRoutine()
    {
        if (waterOverlay == null)
            yield break;
        waterOverlay.gameObject.SetActive(true);
        const float duration = 0.9f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            waterOverlay.color = new Color(0.45f, 0.70f, 0.92f, 0.38f * t);
            yield return null;
        }
        waterOverlay.color = new Color(0.45f, 0.70f, 0.92f, 0.38f);
        ShowHint("Water spreads across the kitchen floor - and pools around a few loose tiles.");
    }

    private void OpenWeapon()
    {
        EnsureBuilt();
        ShowView(View.Weapon);
        if (ProgressionState.blackwood_weapon_found && weaponFeedback != null)
            weaponFeedback.text = "Nothing more hidden here.";
    }

    private void OpenBody()
    {
        EnsureBuilt();
        if (!ProgressionState.act7_water_reveal_active)
        {
            ShowHint("The kitchen tiles sit undisturbed, dry as bone. Nothing loose here yet.");
            return;
        }
        body.ResetPuzzle();
        ShowView(View.Body);
    }

    private void OnEvidenceChanged()
    {
        RefreshHotspots();
        CheckCompletion();
    }

    private void CheckCompletion()
    {
        if (ProgressionState.act7_investigation_complete)
            return;
        if (ProgressionState.blackwood_weapon_found && ProgressionState.blackwood_body_found)
        {
            ProgressionState.act7_investigation_complete = true;
            ShowHint("Evidence secured. Ready for final cutscene.");
            if (toast != null)
                toast.ShowMessage("Evidence secured. Ready for final cutscene.");
            RefreshHotspots();
        }
    }

    private void RefreshHotspots()
    {
        if (wallHotspot != null)
            wallHotspot.gameObject.SetActive(!GameInventory.Has("LockPick"));
        if (pipeHotspot != null)
            pipeHotspot.gameObject.SetActive(!ProgressionState.act7_pipe_puzzle_solved);
        if (hammerHotspot != null)
            hammerHotspot.gameObject.SetActive(!GameInventory.Has("Hammer"));
        if (floorHotspot != null)
        {
            floorHotspot.gameObject.SetActive(!ProgressionState.blackwood_body_found);
            Graphic graphic = floorHotspot.targetGraphic;
            if (graphic != null && ProgressionState.act7_water_reveal_active && !ProgressionState.blackwood_body_found)
                graphic.color = new Color(0.65f, 0.85f, 1f, 1f);
        }
        if (weaponSpotHotspot != null)
            weaponSpotHotspot.gameObject.SetActive(!ProgressionState.blackwood_weapon_found);
        if (diggingHotspot != null)
            diggingHotspot.gameObject.SetActive(!GameInventory.Has("DiggingTool"));
        if (waterOverlay != null && ProgressionState.act7_water_reveal_active && !waterOverlay.gameObject.activeSelf)
        {
            waterOverlay.gameObject.SetActive(true);
            waterOverlay.color = new Color(0.45f, 0.70f, 0.92f, 0.38f);
        }
    }

    private void ShowView(View view)
    {
        SetGroup(wallHintPanel, view == View.WallHint);
        SetGroup(lockPickPanel, view == View.LockPick);
        SetGroup(boltPanel, view == View.Bolt);
        SetGroup(pipePanel, view == View.Pipe);
        SetGroup(weaponPanel, view == View.Weapon);
        SetGroup(bodyPanel, view == View.Body);

        bool exterior = view == View.Exterior || view == View.WallHint || view == View.LockPick;
        bool kitchen = view == View.Kitchen || view == View.Bolt || view == View.Pipe || view == View.Body;
        bool store = view == View.StoreRoom || view == View.Weapon;
        if (exteriorHotspots != null) exteriorHotspots.SetActive(exterior);
        if (kitchenHotspots != null) kitchenHotspots.SetActive(kitchen);
        if (storeHotspots != null) storeHotspots.SetActive(store);

        if (bgImage != null)
        {
            if (exterior && exteriorTexture != null) bgImage.texture = exteriorTexture;
            else if (kitchen && kitchenTexture != null) bgImage.texture = kitchenTexture;
            else if (store && storeRoomTexture != null) bgImage.texture = storeRoomTexture;
        }
    }

    private static void SetGroup(CanvasGroup group, bool show)
    {
        if (group == null)
            return;
        group.alpha = show ? 1f : 0f;
        group.blocksRaycasts = show;
        group.interactable = show;
    }

    // ------------------------------------------------------------------
    // uGUI factories (static image assets only)
    // ------------------------------------------------------------------

    private RawImage MakeImage(string name, Transform parent, Texture2D texture, Vector2 anchor, Vector2 size, bool raycast)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        RawImage image = go.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = raycast;
        return image;
    }

    private Button MakeImageButton(string name, Transform parent, Texture2D texture, Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        RawImage image = MakeImage(name, parent, texture, anchor, size, true);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(onClick);
        return button;
    }

    private Text MakeText(string name, Transform parent, string content, Vector2 anchor, Vector2 size, int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Text text = go.GetComponent<Text>();
        text.text = content;
        text.font = uiFont;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = new Color(0.96f, 0.92f, 0.82f, 1f);
        text.raycastTarget = false;
        return text;
    }

    private Button MakeTextButton(string name, Transform parent, string label, Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        Text text = MakeText(name, parent, label, anchor, size, 26, TextAnchor.MiddleCenter);
        text.raycastTarget = true;
        Button button = text.gameObject.AddComponent<Button>();
        button.targetGraphic = text;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(onClick);
        return button;
    }

    private CanvasGroup MakePanel(string name, Transform parent, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        GameObject bg = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        RectTransform bgRT = bg.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        Image image = bg.GetComponent<Image>();
        image.color = new Color(0.03f, 0.04f, 0.05f, 0.96f);

        CanvasGroup group = go.GetComponent<CanvasGroup>();
        SetGroup(group, false);
        return group;
    }
}
