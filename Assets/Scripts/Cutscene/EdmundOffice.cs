using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Act 4 - Edmund's Office. Builds a full-screen office view on top of the
/// existing CutsceneCanvas at runtime (the same approach MysteryProgression
/// uses for its hotspots): a background image, four symbol hotspots, the
/// sliding-dial grid, the ledger decoder, the desk safe and the Blackwood
/// address records. Every visible element is a static image asset bound to a
/// uGUI RawImage slot.
/// </summary>
public class EdmundOffice : MonoBehaviour
{
    /// <summary>Exact inventory id of the cabinet key kept in the locker.</summary>
    public const string CabinetKeyId = "OfficeCabinetKey";

    [Header("Act 4 image assets")]
    public Texture2D officeBackdrop;
    public Texture2D[] symbolTextures = new Texture2D[CaseState.SymbolCount];
    public Texture2D[] tileTextures = new Texture2D[8];
    public Texture2D numpuzHotspotTexture;
    public Texture2D ledgerDecoderTexture;
    public Texture2D safeTexture;
    public Texture2D affairNoteTexture;
    public Texture2D secretaryNotesTexture;
    public Texture2D secretaryPortraitTexture;
    public Texture2D[] addressRecordTextures = new Texture2D[3];
    public Texture2D blackwoodAddressTexture;

    [Header("Office cabinet & locker (stock images)")]
    public Texture2D cabinetFrontTexture;
    public Texture2D drawerEmptyTexture;
    public Texture2D drawerFilesTexture;
    public Texture2D drawerHandleTexture;
    public Texture2D lockPlateTexture;
    public Texture2D cabinetKeyTexture;
    public Texture2D lockerDoorTexture;
    public Texture2D lockerInteriorTexture;
    public Texture2D moneyTexture;

    [Header("Host systems")]
    public InterrogationManager interrogation;
    public InventoryToast toast;

    private enum View { Office, Numpuz, Symbol, Cabinet, Locker }

    private CanvasGroup officeGroup;
    private Font uiFont;
    private bool built;
    private bool open;

    private CanvasGroup numpuzPanel;
    private CanvasGroup symbolPanel;
    private CanvasGroup cabinetPanel;
    private CanvasGroup lockerPanel;

    // Cabinet / locker state (drawers: 0 = top, 1 = middle, 2 = bottom)
    private readonly RectTransform[] drawerFronts = new RectTransform[3];
    private readonly Vector2[] drawerClosedPos = new Vector2[3];
    private readonly bool[] drawerOpenFlags = new bool[3];
    private readonly bool[] drawerAnimating = new bool[3];
    private GameObject topLockPlate;
    private GameObject middleContentsNote;
    private Text cabinetHint;
    private Button takeTopAffairNoteButton;
    private readonly Button[] addressEntryButtons = new Button[3];
    private InputField lockerInput;
    private Text lockerFeedback;
    private RawImage lockerDoorImage;
    private RectTransform lockerDoorRect;
    private Vector2 lockerDoorClosedPos;
    private Button takeKeyButton;
    private Button takeMoneyButton;
    private bool lockerAnimating;

    private RawImage symbolPopupImage;
    private Text symbolPopupDigit;
    private Text symbolPopupName;

    private Text hintText;

    private SlidingNumberPuzzle sliding;
    private SymbolCipherPuzzle cipher;
    private BlackwoodAddressPuzzle address;

    public bool IsOpen { get { return open; } }

    private void Awake()
    {
        if (interrogation == null) interrogation = FindAnyObjectByType<InterrogationManager>();
        if (toast == null) toast = FindAnyObjectByType<InventoryToast>();
    }

    // ------------------------------------------------------------------
    // Open / close
    // ------------------------------------------------------------------

    public bool CanEnter()
    {
        return ProgressionState.act3_vale_interviewed || ProgressionState.act4_office_unlocked;
    }

    public void Open()
    {
        if (!CanEnter())
        {
            ShowHint("I have no reason to call at Edmund's Office yet.");
            return;
        }
        EnsureBuilt();
        open = true;
        SetGroup(officeGroup, true);
        ShowView(View.Office);
        Refresh();
        ShowHint("Edmund's Office. Inspect the room, the desk, the cabinet and the locker.");
    }

    public void Close()
    {
        if (!open)
            return;
        if (interrogation != null && interrogation.IsActive)
            return;
        open = false;
        SetGroup(officeGroup, false);
    }

    private void ShowHint(string text)
    {
        if (hintText != null)
            hintText.text = text;
        else
            Debug.Log("[EdmundOffice] " + text);
    }

    // -----------------------------------------------------------------
    // Build
    // -----------------------------------------------------------------

    private void EnsureBuilt()
    {
        if (built)
            return;
        built = true;

        Text sample = FindAnyObjectByType<Text>();
        uiFont = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Transform canvas = null;
        Canvas found = FindAnyObjectByType<Canvas>();
        if (found != null) canvas = found.transform;
        if (canvas == null)
        {
            Debug.LogWarning("[EdmundOffice] No canvas found.");
            return;
        }

        GameObject root = new GameObject("EdmundOfficeView",
            typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(canvas, false);
        // Modal view: keep it above the house hotspots/markers so clicks in
        // the office cannot be stolen by overlapping room hotspots.
        root.transform.SetAsLastSibling();
        RectTransform rootRT = root.GetComponent<RectTransform>();
        rootRT.anchorMin = Vector2.zero;
        rootRT.anchorMax = Vector2.one;
        rootRT.offsetMin = Vector2.zero;
        rootRT.offsetMax = Vector2.zero;
        officeGroup = root.GetComponent<CanvasGroup>();
        SetGroup(officeGroup, false);

        MakeImage("Background", root.transform, officeBackdrop, new Vector2(0.5f, 0.5f), new Vector2(1920f, 1080f), false).rectTransform.anchorMin = Vector2.zero;
        RawImage bg = root.transform.Find("Background").GetComponent<RawImage>();
        bg.rectTransform.anchorMin = Vector2.zero;
        bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.offsetMin = Vector2.zero;
        bg.rectTransform.offsetMax = Vector2.zero;

        hintText = MakeText("Hint", root.transform, "", new Vector2(0.5f, 0.055f), new Vector2(1500f, 60f), 26, TextAnchor.MiddleCenter);
        MakeTextButton("Close", root.transform, "Close", new Vector2(0.93f, 0.93f), new Vector2(140f, 56f), Close);

        // --- Office hotspots (aligned to the Edmund's Office backdrop) -------
        // Wall compass rose, framed wall chart, sealed letter on the desk,
        // the sliding-tile board on the desk, desk safe drawer, the big
        // brass locker/safe, and the bookcase cabinet on the right.
        MakeImageButton("WallSymbol", root.transform, symbolTextures[0], new Vector2(0.545f, 0.69f), new Vector2(110f, 110f), delegate { InspectSymbol(0); });
        MakeImageButton("FrameSymbol", root.transform, symbolTextures[2], new Vector2(0.40f, 0.665f), new Vector2(150f, 150f), delegate { InspectSymbol(2); });
        MakeImageButton("DeskSymbol", root.transform, symbolTextures[1], new Vector2(0.58f, 0.40f), new Vector2(115f, 115f), delegate { InspectSymbol(1); });
        MakeImageButton("NumpuzPlaque", root.transform, numpuzHotspotTexture, new Vector2(0.80f, 0.315f), new Vector2(135f, 100f), OpenNumpuz);
        MakeImageButton("Locker", root.transform, lockerDoorTexture != null ? lockerDoorTexture : safeTexture, new Vector2(0.20f, 0.44f), new Vector2(195f, 250f), OpenLocker);
        MakeImageButton("Cabinet", root.transform, cabinetFrontTexture, new Vector2(0.95f, 0.32f), new Vector2(120f, 210f), OpenCabinet);

        BuildNumpuz(root.transform);
        BuildSymbolPopup(root.transform);
        BuildCabinet(root.transform);
        BuildLocker(root.transform);
    }

    private void BuildNumpuz(Transform root)
    {
        numpuzPanel = MakePanel("NumpuzPanel", root, new Vector2(560f, 640f));
        Transform p = numpuzPanel.transform;
        MakeText("Title", p, "THE STRANGE DIAL", new Vector2(0.5f, 0.94f), new Vector2(500f, 50f), 30, TextAnchor.MiddleCenter);
        MakeText("Help", p, "Slide the tiles back into order. The empty slot moves.", new Vector2(0.5f, 0.87f), new Vector2(500f, 40f), 20, TextAnchor.MiddleCenter);

        GameObject host = new GameObject("SlidingGrid", typeof(RectTransform), typeof(SlidingNumberPuzzle));
        host.transform.SetParent(p, false);
        RectTransform hostRT = host.GetComponent<RectTransform>();
        hostRT.anchorMin = new Vector2(0.5f, 0.55f);
        hostRT.anchorMax = new Vector2(0.5f, 0.55f);
        hostRT.sizeDelta = new Vector2(460f, 460f);

        sliding = host.GetComponent<SlidingNumberPuzzle>();
        sliding.tileTextures = tileTextures;
        sliding.onSolved.AddListener(OnSlidingSolved);

        for (int i = 0; i < 9; i++)
        {
            int row = i / 3, col = i % 3;
            Vector2 anchor = new Vector2(0.5f + (col - 1) * 0.333f, 0.5f - (row - 1) * 0.333f);
            RawImage cell = MakeImage("Cell" + i, host.transform, null, anchor, new Vector2(140f, 140f), true);
            Button button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = cell;
            button.transition = Selectable.Transition.None;
            int index = i;
            button.onClick.AddListener(delegate { sliding.Move(index); });
            sliding.cellImages[i] = cell;
            sliding.cellButtons[i] = button;
        }

        MakeTextButton("CloseNumpuz", p, "Back", new Vector2(0.5f, 0.06f), new Vector2(200f, 56f), delegate { ShowView(View.Office); });
    }

    private void BuildSymbolPopup(Transform root)
    {
        symbolPanel = MakePanel("SymbolPopup", root, new Vector2(520f, 460f));
        Transform p = symbolPanel.transform;
        symbolPopupImage = MakeImage("PopupImage", p, null, new Vector2(0.5f, 0.60f), new Vector2(220f, 220f), false);
        symbolPopupDigit = MakeText("PopupDigit", p, "?", new Vector2(0.5f, 0.30f), new Vector2(220f, 60f), 46, TextAnchor.MiddleCenter);
        symbolPopupName = MakeText("PopupName", p, "", new Vector2(0.5f, 0.20f), new Vector2(320f, 40f), 24, TextAnchor.MiddleCenter);
        MakeTextButton("CloseSymbol", p, "Back", new Vector2(0.5f, 0.07f), new Vector2(180f, 52f), delegate { ShowView(View.Office); });
    }

    private void BuildCabinet(Transform root)
    {
        cabinetPanel = MakePanel("CabinetPanel", root, new Vector2(1040f, 780f));
        Transform p = cabinetPanel.transform;
        MakeText("Title", p, "THE OFFICE CABINET", new Vector2(0.5f, 0.95f), new Vector2(800f, 50f), 32, TextAnchor.MiddleCenter);
        MakeTextButton("CloseCabinet", p, "Back", new Vector2(0.92f, 0.94f), new Vector2(120f, 50f), delegate { ShowView(View.Office); });

        // Interior images: the Affair Note (top), empty dark wood (middle),
        // and the bottom drawer's files.
        Texture2D[] interiors =
        {
            affairNoteTexture != null ? affairNoteTexture : drawerEmptyTexture,
            drawerEmptyTexture,
            drawerFilesTexture != null ? drawerFilesTexture : drawerEmptyTexture
        };
        string[] drawerNames = { "Top Drawer", "Middle Drawer", "Bottom Drawer" };

        for (int i = 0; i < 3; i++)
        {
            float rowY = 0.78f - i * 0.24f; // top / middle / bottom

            // Cavity behind the front; revealed as the front slides open.
            RawImage cavity = MakeImage("DrawerInterior" + i, p, interiors[i],
                new Vector2(0.34f, rowY), new Vector2(560f, 150f), false);
            cavity.color = new Color(1f, 1f, 1f, 0.95f);

            // Drawer front (slides down + scales up when opened).
            RawImage front = MakeImage("DrawerFront" + i, p, cabinetFrontTexture,
                new Vector2(0.34f, rowY), new Vector2(560f, 150f), true);
            int drawer = i;
            Button button = front.gameObject.AddComponent<Button>();
            button.targetGraphic = front;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(delegate { ToggleDrawer(drawer); });
            drawerFronts[i] = front.rectTransform;
            drawerClosedPos[i] = front.rectTransform.anchoredPosition;

            // Pull handle (stock image) centred on the front.
            MakeImage("Handle" + i, front.transform, drawerHandleTexture,
                new Vector2(0.5f, 0.5f), new Vector2(90f, 64f), false);

            // Drawer label on the right of the front.
            MakeText("DrawerLabel" + i, p, drawerNames[i], new Vector2(0.74f, rowY + 0.055f),
                new Vector2(260f, 40f), 24, TextAnchor.MiddleLeft);
        }

        // Lock plate on the top drawer front (hidden once unlocked).
        topLockPlate = MakeImage("TopLockPlate", drawerFronts[0], lockPlateTexture,
            new Vector2(0.5f, 0.72f), new Vector2(110f, 110f), false).gameObject;
        topLockPlate.SetActive(!ProgressionState.act4_top_drawer_unlocked);

        cabinetHint = MakeText("CabinetHint", p, "", new Vector2(0.5f, 0.055f),
            new Vector2(920f, 60f), 22, TextAnchor.MiddleCenter);

        // Top drawer contents: the Affair Note (gates the Secretary).
        takeTopAffairNoteButton = MakeImageButton("TakeAffairNote", p, affairNoteTexture,
            new Vector2(0.74f, 0.68f), new Vector2(180f, 120f), CollectTopDrawerAffairNote);
        MakeText("AffairNoteLabel", p, "Affair Note", new Vector2(0.74f, 0.60f),
            new Vector2(260f, 36f), 20, TextAnchor.MiddleCenter);

        // Bottom drawer contents: the address list entries. Selecting the
        // right one is gated on the Secretary revealing Evelyn's name.
        GameObject addressHost = new GameObject("AddressLogic", typeof(RectTransform), typeof(BlackwoodAddressPuzzle));
        addressHost.transform.SetParent(p, false);
        address = addressHost.GetComponent<BlackwoodAddressPuzzle>();
        address.feedback = cabinetHint;
        address.blackwoodAddressTexture = blackwoodAddressTexture;
        address.onSolved.AddListener(OnAddressSolved);

        for (int i = 0; i < addressEntryButtons.Length; i++)
        {
            int index = i;
            string candidate = address.candidateAddresses != null && index < address.candidateAddresses.Length
                ? address.candidateAddresses[index] : string.Empty;
            Texture2D recordTexture = addressRecordTextures != null && index < addressRecordTextures.Length
                ? addressRecordTextures[index] : drawerFilesTexture;
            Button entry = MakeImageButton("AddressEntry" + i, p, recordTexture,
                new Vector2(0.74f, 0.52f - i * 0.17f), new Vector2(260f, 105f),
                delegate { address.Select(candidate); });
            MakeText("AddressEntryLabel" + i, entry.transform, candidate,
                new Vector2(0.5f, 0.18f), new Vector2(250f, 34f), 19, TextAnchor.MiddleCenter);
            addressEntryButtons[i] = entry;
        }
        RefreshCabinetContents();
    }

    private void BuildLocker(Transform root)
    {
        lockerPanel = MakePanel("LockerPanel", root, new Vector2(700f, 820f));
        Transform p = lockerPanel.transform;
        MakeText("Title", p, "THE OFFICE LOCKER", new Vector2(0.5f, 0.95f), new Vector2(600f, 50f), 32, TextAnchor.MiddleCenter);
        MakeTextButton("CloseLocker", p, "Back", new Vector2(0.89f, 0.95f), new Vector2(120f, 50f), delegate { ShowView(View.Office); });

        // Interior (revealed when the door slides open): Money + Cabinet Key only.
        MakeImage("LockerInterior", p, lockerInteriorTexture != null ? lockerInteriorTexture : drawerEmptyTexture,
            new Vector2(0.5f, 0.62f), new Vector2(360f, 380f), false);
        takeMoneyButton = MakeImageButton("TakeMoney", p, moneyTexture,
            new Vector2(0.38f, 0.68f), new Vector2(140f, 105f), CollectMoney);
        takeMoneyButton.gameObject.SetActive(false);
        MakeText("MoneyLabel", p, "Money", new Vector2(0.38f, 0.605f), new Vector2(140f, 30f), 18, TextAnchor.MiddleCenter);
        takeKeyButton = MakeImageButton("TakeKey", p, cabinetKeyTexture,
            new Vector2(0.54f, 0.60f), new Vector2(150f, 150f), CollectCabinetKey);
        takeKeyButton.gameObject.SetActive(false);
        MakeText("KeyLabel", p, "Cabinet Key", new Vector2(0.54f, 0.505f), new Vector2(170f, 30f), 18, TextAnchor.MiddleCenter);

        // Door (slides right + tips when unlocked).
        lockerDoorImage = MakeImage("LockerDoor", p, lockerDoorTexture,
            new Vector2(0.5f, 0.62f), new Vector2(360f, 380f), false);
        lockerDoorRect = lockerDoorImage.rectTransform;
        lockerDoorClosedPos = lockerDoorRect.anchoredPosition;
        MakeImage("LockerDial", lockerDoorImage.transform, lockPlateTexture,
            new Vector2(0.5f, 0.5f), new Vector2(150f, 150f), false);

        // Symbol-to-number decoder: the four collected symbols and their digits.
        MakeText("DecoderTitle", p, "SYMBOL DECODER", new Vector2(0.5f, 0.345f), new Vector2(500f, 36f), 22, TextAnchor.MiddleCenter);
        var decoderImages = new RawImage[CaseState.SymbolCount];
        var decoderDigits = new Text[CaseState.SymbolCount];
        for (int i = 0; i < CaseState.SymbolCount; i++)
        {
            Vector2 anchor = new Vector2(0.20f + i * 0.20f, 0.285f);
            decoderImages[i] = MakeImage("DecoderSymbol" + i, p, symbolTextures[i], anchor, new Vector2(92f, 92f), false);
            decoderDigits[i] = MakeText("DecoderDigit" + i, p, "?", new Vector2(anchor.x, 0.215f), new Vector2(80f, 38f), 28, TextAnchor.MiddleCenter);
            MakeText("DecoderName" + i, p, CaseState.symbolNames[i], new Vector2(anchor.x, 0.185f), new Vector2(120f, 28f), 16, TextAnchor.MiddleCenter);
        }

        GameObject inputGO = MakeInputField("LockerInput", p, new Vector2(0.5f, 0.135f), new Vector2(300f, 54f));
        lockerInput = inputGO.GetComponent<InputField>();
        MakeTextButton("SubmitLocker", p, "Turn the Dial", new Vector2(0.5f, 0.075f), new Vector2(240f, 50f), SubmitLockerCode);
        lockerFeedback = MakeText("LockerFeedback", p, "", new Vector2(0.5f, 0.025f),
            new Vector2(620f, 34f), 20, TextAnchor.MiddleCenter);

        // Symbol tracking logic drives the decoder display above.
        GameObject host = new GameObject("CipherLogic", typeof(RectTransform), typeof(SymbolCipherPuzzle));
        host.transform.SetParent(p, false);
        cipher = host.GetComponent<SymbolCipherPuzzle>();
        cipher.codeInput = lockerInput;
        cipher.feedback = lockerFeedback;
        cipher.symbolTextures = symbolTextures;
        for (int i = 0; i < CaseState.SymbolCount; i++)
        {
            cipher.symbolImages[i] = decoderImages[i];
            cipher.symbolDigitTexts[i] = decoderDigits[i];
        }
        cipher.Refresh();
    }

    // ------------------------------------------------------------------
    // Cabinet & locker interactions
    // ------------------------------------------------------------------

    private void OpenCabinet()
    {
        EnsureBuilt();
        ShowView(View.Cabinet);
        RefreshCabinetContents();
        ShowHint("The office cabinet. The top drawer is locked.");
    }

    private void OpenLocker()
    {
        EnsureBuilt();
        ShowView(View.Locker);
        RefreshLocker();
        ShowHint("A locker with a four-figure symbol dial.");
    }

    private void ToggleDrawer(int index)
    {
        if (index < 0 || index > 2 || drawerAnimating[index])
            return;

        if (index == 0 && !ProgressionState.act4_top_drawer_unlocked)
        {
            bool hasKey = ProgressionState.act4_cabinet_key_found && GameInventory.Has(CabinetKeyId);
            if (hasKey)
            {
                ProgressionState.act4_top_drawer_unlocked = true;
                if (topLockPlate != null) topLockPlate.SetActive(false);
            }
            else
            {
                StartCoroutine(ShakeDrawer(index));
                CabinetHint("Locked. It requires a key.");
                return;
            }
        }

        drawerOpenFlags[index] = !drawerOpenFlags[index];
        StartCoroutine(AnimateDrawer(index, drawerOpenFlags[index]));
    }

    private IEnumerator AnimateDrawer(int index, bool openDrawer)
    {
        drawerAnimating[index] = true;
        RectTransform front = drawerFronts[index];
        Vector2 fromPos = front.anchoredPosition;
        Vector3 fromScale = front.localScale;
        Quaternion fromRot = front.localRotation;
        Vector2 toPos = drawerClosedPos[index] + (openDrawer ? new Vector2(0f, -88f) : Vector2.zero);
        Vector3 toScale = openDrawer ? new Vector3(1.10f, 1.10f, 1f) : Vector3.one;
        Quaternion toRot = openDrawer
            ? Quaternion.Euler(0f, 0f, -2.5f)
            : Quaternion.identity;

        const float duration = 0.55f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t); // smoothstep, like the dialogue panel
            front.anchoredPosition = Vector2.Lerp(fromPos, toPos, eased);
            front.localScale = Vector3.Lerp(fromScale, toScale, eased);
            front.localRotation = Quaternion.Slerp(fromRot, toRot, eased);
            yield return null;
        }
        front.anchoredPosition = toPos;
        front.localScale = toScale;
        front.localRotation = toRot;
        drawerAnimating[index] = false;

        if (openDrawer)
        {
            if (index == 0)
                CabinetHint("An Affair Note rests inside. Take it.");
            else if (index == 1)
                CabinetHint("Nothing inside.");
            else
                CabinetHint("Files, paper documents and an address list fill the bottom drawer.");
        }
        RefreshCabinetContents();
    }

    private IEnumerator ShakeDrawer(int index)
    {
        drawerAnimating[index] = true;
        RectTransform front = drawerFronts[index];
        Vector2 basePos = front.anchoredPosition;
        const float duration = 0.35f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float amp = (1f - t) * 10f;
            front.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 40f) * amp, 0f);
            yield return null;
        }
        front.anchoredPosition = basePos;
        drawerAnimating[index] = false;
    }

    private void CabinetHint(string text)
    {
        if (cabinetHint != null)
            cabinetHint.text = text;
        ShowHint(text);
    }

    private void RefreshCabinetContents()
    {
        if (takeTopAffairNoteButton != null)
            takeTopAffairNoteButton.gameObject.SetActive(
                drawerOpenFlags[0] && !GameInventory.Has("affair_note"));
        for (int i = 0; i < addressEntryButtons.Length; i++)
        {
            if (addressEntryButtons[i] != null)
                addressEntryButtons[i].gameObject.SetActive(
                    drawerOpenFlags[2] && !ProgressionState.evelyn_address_found);
        }
    }

    private void CollectTopDrawerAffairNote()
    {
        if (!drawerOpenFlags[0])
            return;
        GrantAffairNote();
        CabinetHint("Collected: Affair Note");
        Refresh();
        RefreshCabinetContents();
    }

    private void SubmitLockerCode()
    {
        if (lockerAnimating)
            return;
        if (ProgressionState.act4_locker_opened)
        {
            if (lockerFeedback != null) lockerFeedback.text = "The locker is already open.";
            return;
        }
        // The symbols/decoder are visual hints only: they are never a
        // prerequisite. The correct 4-digit code opens the locker at any time.
        if (lockerInput == null)
            return;
        if (lockerInput.text.Trim() != CaseState.DecodedCode())
        {
            if (lockerFeedback != null) lockerFeedback.text = "The dial resists. Wrong combination.";
            return;
        }

        ProgressionState.act4_cipher_solved = true;
        ProgressionState.act4_locker_opened = true;
        ProgressionState.act4_cabinet_key_found = true;
        StartCoroutine(OpenLockerDoor());
    }

    private IEnumerator OpenLockerDoor()
    {
        lockerAnimating = true;
        Vector2 fromPos = lockerDoorRect.anchoredPosition;
        Vector2 toPos = lockerDoorClosedPos + new Vector2(300f, -18f);
        const float duration = 0.65f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            lockerDoorRect.anchoredPosition = Vector2.Lerp(fromPos, toPos, eased);
            lockerDoorRect.localRotation = Quaternion.Euler(0f, 0f, -7f * eased);
            yield return null;
        }
        lockerDoorRect.anchoredPosition = toPos;
        lockerDoorRect.localRotation = Quaternion.Euler(0f, 0f, -7f);
        lockerAnimating = false;
        // Opening the locker grants its contents (not just the animation):
        // Money and the OfficeCabinetKey. The interior buttons below remain
        // as explicit collect handlers for anything that could not be
        // granted here (e.g. a full inventory).
        GrantLockerContents();
        RefreshLocker();
        ShowHint("The locker swings open. Inside: money and a cabinet key.");
    }

    /// <summary>Grants the locker's contents (Money + Cabinet Key); safe to call repeatedly. The Affair Note is in the top drawer, not here.</summary>
    private void GrantLockerContents()
    {
        if (!ProgressionState.act4_locker_opened)
            return;
        GrantMoney();
        GrantCabinetKey();
    }

    private void GrantMoney()
    {
        GameInventory.Add("money", "Money", moneyTexture);
    }

    private void GrantCabinetKey()
    {
        GameInventory.Add(CabinetKeyId, "Office Cabinet Key", cabinetKeyTexture);
        ProgressionState.act4_cabinet_key_found = true;
        ProgressionState.act4_drawer_key_found = true;
    }

    private void GrantAffairNote()
    {
        GameInventory.Add("affair_note", "Affair Note", affairNoteTexture);
        ProgressionState.affair_note_found = true;
    }

    private void CollectMoney()
    {
        if (!ProgressionState.act4_locker_opened)
            return;
        GrantMoney();
        RefreshLocker();
        ShowHint("Collected: Money");
    }

    private void CollectCabinetKey()
    {
        if (!ProgressionState.act4_locker_opened)
            return;
        GrantCabinetKey();
        RefreshLocker();
        ShowHint("Collected: Office Cabinet Key. It should fit the top drawer.");
    }

    private void RefreshLocker()
    {
        bool opened = ProgressionState.act4_locker_opened;
        if (lockerDoorRect != null && opened && !lockerAnimating)
        {
            lockerDoorRect.anchoredPosition = lockerDoorClosedPos + new Vector2(300f, -18f);
            lockerDoorRect.localRotation = Quaternion.Euler(0f, 0f, -7f);
        }
        if (takeMoneyButton != null)
            takeMoneyButton.gameObject.SetActive(opened && !GameInventory.Has("money"));
        if (takeKeyButton != null)
            takeKeyButton.gameObject.SetActive(opened && !GameInventory.Has(CabinetKeyId));
        if (lockerFeedback != null)
        {
            if (opened && GameInventory.Has(CabinetKeyId) && GameInventory.Has("money"))
                lockerFeedback.text = "Empty - money and key are taken.";
            else if (opened)
                lockerFeedback.text = "Inside: money and a cabinet key.";
        }
    }

    // ------------------------------------------------------------------
    // Interactions
    // ------------------------------------------------------------------

    private void InspectSymbol(int index)
    {
        EnsureBuilt();
        bool fresh = cipher.Collect(index);
        symbolPopupImage.texture = symbolTextures[index];
        symbolPopupImage.enabled = true;
        symbolPopupDigit.text = CaseState.symbolDigits[index].ToString();
        symbolPopupName.text = CaseState.symbolNames[index] + (fresh ? " - a symbol with a number" : " (already noted)");
        ShowView(View.Symbol);
        if (CaseState.AllSymbolsFound())
            ShowHint("All four symbols noted. The locker decoder can be read now.");
    }

    private void OpenNumpuz()
    {
        EnsureBuilt();
        if (ProgressionState.act4_sliding_solved)
        {
            ShowHint("The dial already lines up.");
            return;
        }
        sliding.Build();
        ShowView(View.Numpuz);
    }

    private void OnSlidingSolved()
    {
        ProgressionState.act4_sliding_solved = true;
        cipher.Collect(3);
        ShowHint("The dial clicks into order - a fourth symbol appears: " + CaseState.symbolNames[3] + " " + CaseState.symbolDigits[3] + ".");
        if (CaseState.AllSymbolsFound())
        {
            cipher.Refresh();
            ShowView(View.Locker);
            ShowHint("All four symbols noted. The locker decoder spells the code.");
        }
    }

    private void OnAddressSolved()
    {
        ShowHint("Case file complete. The Blackwood address is recorded.");
        RefreshCabinetContents();
    }

    // ------------------------------------------------------------------
    // Refresh
    // ------------------------------------------------------------------

    private void Refresh()
    {
        // The Blackwood House marker itself is toggled by MysteryProgression
        // from ProgressionState.blackwood_map_available.
    }

    private void ShowView(View view)
    {
        SetGroup(numpuzPanel, view == View.Numpuz);
        SetGroup(symbolPanel, view == View.Symbol);
        SetGroup(cabinetPanel, view == View.Cabinet);
        SetGroup(lockerPanel, view == View.Locker);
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

    private GameObject MakeInputField(string name, Transform parent, Vector2 anchor, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(InputField));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.10f, 0.12f, 0.14f, 0.98f);

        GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textGO.transform.SetParent(go.transform, false);
        RectTransform trt = textGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12f, 4f);
        trt.offsetMax = new Vector2(-12f, -4f);

        Text text = textGO.GetComponent<Text>();
        text.font = uiFont;
        text.fontSize = 28;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft;
        text.supportRichText = false;

        InputField field = go.GetComponent<InputField>();
        field.textComponent = text;
        field.contentType = InputField.ContentType.IntegerNumber;
        field.characterLimit = 4;
        return go;
    }
}
