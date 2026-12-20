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

    [Header("Host systems")]
    public InterrogationManager interrogation;
    public InventoryToast toast;

    private enum View { Office, Numpuz, Cipher, Safe, Address, Symbol }

    private CanvasGroup officeGroup;
    private Font uiFont;
    private bool built;
    private bool open;

    private CanvasGroup numpuzPanel;
    private CanvasGroup cipherPanel;
    private CanvasGroup safePanel;
    private CanvasGroup addressPanel;
    private CanvasGroup symbolPanel;

    private RawImage symbolPopupImage;
    private Text symbolPopupDigit;
    private Text symbolPopupName;

    private Text hintText;
    private Button secretaryButton;
    private Button recordsButton;

    private SlidingNumberPuzzle sliding;
    private SymbolCipherPuzzle cipher;
    private OfficeSafePuzzle safe;
    private BlackwoodAddressPuzzle address;

    private InputField cipherInput;
    private InputField safeInput;
    private Text cipherFeedback;
    private Text safeFeedback;
    private Text addressFeedback;

    private bool secretaryPending;
    private bool secretaryWasActive;

    public bool IsOpen { get { return open; } }

    private void Awake()
    {
        if (interrogation == null) interrogation = FindAnyObjectByType<InterrogationManager>();
        if (toast == null) toast = FindAnyObjectByType<InventoryToast>();
    }

    private void Update()
    {
        if (!built)
            return;

        // Wait for the secretary interview to finish, then apply its results.
        if (secretaryPending && interrogation != null)
        {
            if (interrogation.IsActive)
                secretaryWasActive = true;
            else if (secretaryWasActive)
                FinishSecretary();
        }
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
        ShowHint("Edmund's Office. Inspect the room, the desk and the safe.");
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
        root.transform.SetSiblingIndex(Mathf.Min(2, canvas.childCount - 1));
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

        // --- Office hotspots -------------------------------------------------
        MakeImageButton("WallSymbol", root.transform, symbolTextures[0], new Vector2(0.10f, 0.72f), new Vector2(150f, 150f), delegate { InspectSymbol(0); });
        MakeImageButton("FrameSymbol", root.transform, symbolTextures[2], new Vector2(0.56f, 0.80f), new Vector2(150f, 150f), delegate { InspectSymbol(2); });
        MakeImageButton("DeskSymbol", root.transform, symbolTextures[1], new Vector2(0.80f, 0.30f), new Vector2(150f, 150f), delegate { InspectSymbol(1); });
        MakeImageButton("NumpuzPlaque", root.transform, numpuzHotspotTexture, new Vector2(0.30f, 0.24f), new Vector2(160f, 160f), OpenNumpuz);
        MakeImageButton("Safe", root.transform, safeTexture, new Vector2(0.88f, 0.55f), new Vector2(190f, 170f), OpenSafe);

        secretaryButton = MakeImageButton("Secretary", root.transform, secretaryPortraitTexture, new Vector2(0.50f, 0.15f), new Vector2(100f, 100f), StartSecretary);
        recordsButton = MakeImageButton("Records", root.transform, addressRecordTextures[0], new Vector2(0.68f, 0.15f), new Vector2(110f, 90f), OpenAddress);

        BuildNumpuz(root.transform);
        BuildCipher(root.transform);
        BuildSafe(root.transform);
        BuildAddress(root.transform);
        BuildSymbolPopup(root.transform);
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

    private void BuildCipher(Transform root)
    {
        cipherPanel = MakePanel("CipherPanel", root, new Vector2(900f, 700f));
        Transform p = cipherPanel.transform;
        MakeText("Title", p, "THE LEDGER DECODER", new Vector2(0.5f, 0.94f), new Vector2(800f, 50f), 30, TextAnchor.MiddleCenter);
        MakeImage("Ledger", p, ledgerDecoderTexture, new Vector2(0.5f, 0.75f), new Vector2(420f, 280f), false);

        for (int i = 0; i < CaseState.SymbolCount; i++)
        {
            Vector2 anchor = new Vector2(0.20f + i * 0.20f, 0.46f);
            RawImage img = MakeImage("Symbol" + i, p, symbolTextures[i], anchor, new Vector2(100f, 100f), false);
            Text digit = MakeText("Digit" + i, p, "?", new Vector2(anchor.x, anchor.y - 0.09f), new Vector2(80f, 40f), 30, TextAnchor.MiddleCenter);
            MakeText("Name" + i, p, CaseState.symbolNames[i], new Vector2(anchor.x, anchor.y - 0.15f), new Vector2(120f, 30f), 18, TextAnchor.MiddleCenter);
        }

        GameObject inputGO = MakeInputField("CipherInput", p, new Vector2(0.5f, 0.20f), new Vector2(300f, 56f));
        cipherInput = inputGO.GetComponent<InputField>();
        MakeTextButton("SubmitCipher", p, "Enter Code", new Vector2(0.5f, 0.12f), new Vector2(220f, 56f), delegate { cipher.SubmitCode(); });
        cipherFeedback = MakeText("Feedback", p, "", new Vector2(0.5f, 0.05f), new Vector2(800f, 40f), 20, TextAnchor.MiddleCenter);
        MakeTextButton("CloseCipher", p, "Back", new Vector2(0.88f, 0.92f), new Vector2(140f, 50f), delegate { ShowView(View.Office); });

        GameObject host = new GameObject("CipherLogic", typeof(RectTransform), typeof(SymbolCipherPuzzle));
        host.transform.SetParent(p, false);
        cipher = host.GetComponent<SymbolCipherPuzzle>();
        cipher.codeInput = cipherInput;
        cipher.feedback = cipherFeedback;
        cipher.symbolTextures = symbolTextures;
        for (int i = 0; i < CaseState.SymbolCount; i++)
        {
            cipher.symbolImages[i] = p.Find("Symbol" + i).GetComponent<RawImage>();
            cipher.symbolDigitTexts[i] = p.Find("Digit" + i).GetComponent<Text>();
        }
        cipher.onSolved.AddListener(OnCipherSolved);
        cipher.Refresh();
    }

    private void BuildSafe(Transform root)
    {
        safePanel = MakePanel("SafePanel", root, new Vector2(620f, 520f));
        Transform p = safePanel.transform;
        MakeText("Title", p, "THE DESK SAFE", new Vector2(0.5f, 0.90f), new Vector2(500f, 50f), 30, TextAnchor.MiddleCenter);
        MakeImage("SafeImage", p, safeTexture, new Vector2(0.5f, 0.62f), new Vector2(260f, 230f), false);

        GameObject inputGO = MakeInputField("SafeInput", p, new Vector2(0.5f, 0.28f), new Vector2(300f, 56f));
        safeInput = inputGO.GetComponent<InputField>();
        MakeTextButton("SubmitSafe", p, "Turn the Dial", new Vector2(0.5f, 0.18f), new Vector2(240f, 56f), delegate { safe.SubmitCode(); });
        safeFeedback = MakeText("Feedback", p, "", new Vector2(0.5f, 0.09f), new Vector2(560f, 40f), 20, TextAnchor.MiddleCenter);
        MakeTextButton("CloseSafe", p, "Back", new Vector2(0.88f, 0.92f), new Vector2(140f, 50f), delegate { ShowView(View.Office); });

        GameObject host = new GameObject("SafeLogic", typeof(RectTransform), typeof(OfficeSafePuzzle));
        host.transform.SetParent(p, false);
        safe = host.GetComponent<OfficeSafePuzzle>();
        safe.codeInput = safeInput;
        safe.feedback = safeFeedback;
        safe.affairNoteTexture = affairNoteTexture;
        safe.onUnlocked.AddListener(OnSafeUnlocked);
    }

    private void BuildAddress(Transform root)
    {
        addressPanel = MakePanel("AddressPanel", root, new Vector2(1000f, 680f));
        Transform p = addressPanel.transform;
        MakeText("Title", p, "THE BLACKWOOD RECORDS", new Vector2(0.5f, 0.94f), new Vector2(900f, 50f), 30, TextAnchor.MiddleCenter);

        for (int i = 0; i < addressRecordTextures.Length; i++)
        {
            MakeImage("Record" + i, p, addressRecordTextures[i], new Vector2(0.27f, 0.74f - i * 0.24f), new Vector2(340f, 190f), false);
        }

        string[] candidates = { "14 Marlowe Street", "27 Camden Road", "9 Blackwood Lane" };
        for (int i = 0; i < candidates.Length; i++)
        {
            string choice = candidates[i];
            MakeTextButton("Candidate" + i, p, choice, new Vector2(0.74f, 0.68f - i * 0.20f), new Vector2(320f, 60f), delegate { address.Select(choice); });
        }

        addressFeedback = MakeText("Feedback", p, "", new Vector2(0.5f, 0.06f), new Vector2(900f, 40f), 20, TextAnchor.MiddleCenter);
        MakeTextButton("CloseAddress", p, "Back", new Vector2(0.93f, 0.92f), new Vector2(120f, 50f), delegate { ShowView(View.Office); });

        GameObject host = new GameObject("AddressLogic", typeof(RectTransform), typeof(BlackwoodAddressPuzzle));
        host.transform.SetParent(p, false);
        address = host.GetComponent<BlackwoodAddressPuzzle>();
        address.feedback = addressFeedback;
        address.blackwoodAddressTexture = blackwoodAddressTexture;
        address.onSolved.AddListener(OnAddressSolved);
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
            ShowHint("All four symbols noted. The ledger decoder can be read now.");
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
            ShowView(View.Cipher);
        }
    }

    private void OnCipherSolved()
    {
        ShowHint("The ledger's code is proven. The desk safe should open now.");
    }

    private void OpenCipher()
    {
        EnsureBuilt();
        cipher.Refresh();
        ShowView(View.Cipher);
    }

    private void OpenSafe()
    {
        EnsureBuilt();
        ShowView(View.Safe);
    }

    private void OnSafeUnlocked()
    {
        ShowHint("An Affair Note from the safe - signed E.B.");
        Refresh();
    }

    private void StartSecretary()
    {
        EnsureBuilt();
        if (!ProgressionState.act4_affair_note_found)
        {
            ShowHint("No reason to trouble the secretary yet.");
            return;
        }
        if (secretaryPending || (interrogation != null && interrogation.IsActive))
            return;

        secretaryPending = true;
        secretaryWasActive = false;
        if (interrogation != null)
            interrogation.BeginSecretary();
        ShowHint("The secretary steps in.");
    }

    private void FinishSecretary()
    {
        secretaryPending = false;
        secretaryWasActive = false;
        ProgressionState.secretary_evelyn_revealed = true;
        GameInventory.Add("secretary_notes", "Secretary Notes (Evelyn Blackwood)", secretaryNotesTexture);
        ShowHint("Evelyn Blackwood. The records can be cross-checked now.");
        Refresh();
    }

    private void OpenAddress()
    {
        EnsureBuilt();
        if (!ProgressionState.secretary_evelyn_revealed)
        {
            ShowHint("I have no name or street to check against the records yet.");
            return;
        }
        ShowView(View.Address);
    }

    private void OnAddressSolved()
    {
        ShowHint("Case file complete. The Blackwood address is recorded.");
        Refresh();
    }

    // ------------------------------------------------------------------
    // Refresh
    // ------------------------------------------------------------------

    private void Refresh()
    {
        if (secretaryButton != null)
            secretaryButton.gameObject.SetActive(ProgressionState.act4_affair_note_found && !ProgressionState.secretary_evelyn_revealed);
        if (recordsButton != null)
            recordsButton.gameObject.SetActive(ProgressionState.secretary_evelyn_revealed);
    }

    private void ShowView(View view)
    {
        SetGroup(numpuzPanel, view == View.Numpuz);
        SetGroup(cipherPanel, view == View.Cipher);
        SetGroup(safePanel, view == View.Safe);
        SetGroup(addressPanel, view == View.Address);
        SetGroup(symbolPanel, view == View.Symbol);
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
