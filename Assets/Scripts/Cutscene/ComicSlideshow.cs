using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// A room in the house and where its doors lead. -1 means no door that way.
/// </summary>
[System.Serializable]
public class HouseRoom
{
    public string roomName;
    public Texture2D image;
    public int forwardRoom = -1;
    public int backRoom = -1;
    public int branchRoom = -1;
    public string branchLabel = "Upstairs";
    public bool showExit;
}

/// <summary>
/// Automatic comic slideshow for FA1-FA7.
/// Shows each image for displayDuration seconds with smooth fade transitions.
/// Skip button jumps straight to the gameplay scene.
/// When the final panel finishes, the screen fades to solid black and the
/// "ARTHUR WHITMORE — Buried in Silence" title card smoothly fades in.
/// The title card is followed by a second cutscene (FZ1-FZ4), then gameplay.
/// Attach to an empty GameObject in the Cutscene scene.
/// </summary>
public class ComicSlideshow : MonoBehaviour
{
    [Header("Slides (FA1-FA7 in order)")]
    [Tooltip("Assign FA1 to FA7 textures in order.")]
    public List<Texture2D> slides = new List<Texture2D>();

    [Header("Post-Title Cutscene (FZ1-FZ4 in order)")]
    [Tooltip("Shown after the title card. Assign FZ1 to FZ4 textures in order.")]
    public List<Texture2D> postTitleSlides = new List<Texture2D>();

    [Header("UI References")]
    [Tooltip("RawImage that fills the screen and displays the comic panels.")]
    public RawImage displayImage;
    [Tooltip("Button that skips the entire cutscene.")]
    public Button skipButton;

    [Header("Outro: Fade to Black + Title Card")]
    [Tooltip("Full-screen black overlay (with CanvasGroup) that fades the screen to solid black after the last slide.")]
    public CanvasGroup blackOverlay;
    [Tooltip("Title card UI (with CanvasGroup) that smoothly fades in over the black screen.")]
    public CanvasGroup titleCard;
    [Tooltip("Seconds to fade the screen to solid black after the last slide.")]
    public float blackFadeDuration = 1.5f;
    [Tooltip("Seconds to hold on solid black before the title card begins fading in.")]
    public float blackHoldDuration = 0.6f;
    [Tooltip("Seconds to smoothly fade the title card in.")]
    public float titleFadeDuration = 2f;
    [Tooltip("Seconds the title card stays fully visible.")]
    public float titleHoldDuration = 3f;
    [Tooltip("Optional: load the gameplay scene after the cutscene finishes. Off = end on the city map.")]
    public bool loadGameplayAfterTitle = true;

    [Header("Dialogue over Final Slide (FZ4)")]
    [Tooltip("Optional interactive interview shown over the last post-title slide.")]
    public InterrogationManager interrogationManager;
    [Tooltip("Fallback linear lines if no interrogation manager is assigned.")]
    public List<DialogueLine> finalSlideDialogue = new List<DialogueLine>();
    [Tooltip("Play the dialogue over the final slide.")]
    public bool playDialogueOnFinalSlide = true;

    [Header("Map After Conversation")]
    [Tooltip("Map image shown after the interview finishes.")]
    public Texture2D postConversationMap;
    [Tooltip("Marker icon over the map (CanvasGroup), faded in with the map.")]
    public CanvasGroup mapMarker;
    [Tooltip("Rooms in the house, with the room index each door leads to.")]
    public List<HouseRoom> houseRooms = new List<HouseRoom>();
    [Tooltip("Navigation overlay shown over the interior panels.")]
    public CanvasGroup houseNavigation;
    [Tooltip("Clock puzzle shown in the living room.")]
    public ClockPuzzle clockPuzzle;
    [Tooltip("Bookshelf puzzle shown in the bedroom.")]
    public BookshelfPuzzle bookshelfPuzzle;
    [Tooltip("Spoon/cabinet puzzle spread across the rooms.")]
    public SpoonPuzzle spoonPuzzle;
    public Button navBackButton;
    public Button navForwardButton;
    public Button navBranchButton;
    public Button navExitButton;
    public Text navBackLabel;
    public Text navForwardLabel;
    public Text navBranchLabel;
    [Tooltip("How long the map stays fully visible (seconds).")]
    public float postConversationDuration = 5f;

    [Header("Act 3 - Jonathan Vale Interview")]
    [Tooltip("Static backdrop shown behind the Jonathan Vale interview.")]
    public Texture2D valeInterviewBackdrop;
    private bool valeInterviewOpened;

    [Header("Act 4 - Edmund's Office")]
    [Tooltip("Runtime office view with the Act 4 puzzles and interviews.")]
    public EdmundOffice office;
    private bool officeChoiceOpen;
    private bool secretaryInterviewOpened;
    private bool officeChoiceBuilt;
    private CanvasGroup officeChoiceGroup;
    private RectTransform officeChoiceRoot;
    private Font officeChoiceFont;
    private int mapMarkerRevealVersion;

    [Header("Act 5/7 - Blackwood House")]
    [Tooltip("Static backdrop shown behind the Act 5 Evelyn Blackwood interview.")]
    public Texture2D evelynInterviewBackdrop;
    [Tooltip("Runtime Blackwood House investigation view (Act 7).")]
    public BlackwoodHouse blackwoodHouse;
    private bool evelynInterviewOpened;
    private bool valeReturnOpened;

    /// <summary>True while the Act 3 interview view is on screen.</summary>
    public bool IsValeInterviewOpen { get { return valeInterviewOpened; } }

    /// <summary>True while the Act 4 office view is on screen.</summary>
    public bool IsOfficeOpen { get { return office != null && office.IsOpen; } }

    /// <summary>True while the map choice overlay for Edmund's Office is shown.</summary>
    public bool IsOfficeChoiceOpen { get { return officeChoiceOpen; } }

    /// <summary>True while the Act 4 secretary interview is running.</summary>
    public bool IsSecretaryInterviewOpen { get { return secretaryInterviewOpened; } }

    /// <summary>True while the Act 5 Evelyn Blackwood interview is on screen.</summary>
    public bool IsEvelynInterviewOpen { get { return evelynInterviewOpened; } }

    /// <summary>True while the Act 6 Vale return interview is on screen.</summary>
    public bool IsValeReturnOpen { get { return valeReturnOpened; } }

    /// <summary>True while the Act 7 Blackwood House view is on screen.</summary>
    public bool IsBlackwoodHouseOpen { get { return blackwoodHouse != null && blackwoodHouse.IsOpen; } }

    [Header("Timing")]
    [Tooltip("How long each image stays fully visible (seconds).")]
    public float displayDuration = 5f;
    [Tooltip("Total fade time per transition (half out, half in).")]
    public float fadeDuration = 1f;

    [Header("Flow")]
    [Tooltip("Scene to load when the cutscene finishes or is skipped.")]
    public string gameplaySceneName = "SampleScene";
    public bool autoPlayOnStart = true;

    private CanvasGroup fadeGroup;
    private Coroutine playRoutine;
    private bool mapReached;
    private bool houseOpened;
    private int currentRoom;
    private Coroutine panelRoutine;

    private void Awake()
    {
        if (displayImage != null)
        {
            fadeGroup = displayImage.GetComponent<CanvasGroup>();
            if (fadeGroup == null)
                fadeGroup = displayImage.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
        }

        if (blackOverlay != null)
        {
            blackOverlay.alpha = 0f;
            blackOverlay.blocksRaycasts = false;
        }

        if (titleCard != null)
        {
            titleCard.alpha = 0f;
            titleCard.blocksRaycasts = false;
        }

        if (mapMarker != null)
        {
            mapMarker.alpha = 0f;
            mapMarker.blocksRaycasts = false;
            mapMarker.interactable = false;
        }

        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(SkipCutscene);
            skipButton.onClick.AddListener(SkipCutscene);
        }
    }

    private void Start()
    {
        if (autoPlayOnStart)
            Play();
    }

    private void Update()
    {
        // Escape skips the whole cutscene, even during the interview UI.
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current == null ||
            !UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            return;
#else
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;
#endif
        // Escape leaves the Act 3 interview instead of skipping the cutscene.
        if (valeInterviewOpened)
        {
            if (interrogationManager != null)
                interrogationManager.End();
            return;
        }

        // Escape leaves the Act 4 secretary / Act 5 / Act 6 interviews the same way.
        if (secretaryInterviewOpened || evelynInterviewOpened || valeReturnOpened)
        {
            if (interrogationManager != null)
                interrogationManager.End();
            return;
        }

        // Escape closes the Act 4 choice overlay and returns to the map.
        if (officeChoiceOpen)
        {
            CloseOfficeChoice();
            return;
        }

        // Escape closes the Act 4 office view.
        if (IsOfficeOpen)
        {
            office.Close();
            return;
        }

        // Escape closes the Act 7 Blackwood House view.
        if (IsBlackwoodHouseOpen)
        {
            blackwoodHouse.Close();
            return;
        }

        // While inside the house, Escape returns to the city map instead of
        // doing nothing (the map has already been reached).
        if (houseOpened)
        {
            ExitHouse();
            return;
        }
        SkipCutscene();
    }

    private void OnDestroy()
    {
        if (skipButton != null)
            skipButton.onClick.RemoveListener(SkipCutscene);
    }

    public void Play()
    {
        if (playRoutine != null)
            StopCoroutine(playRoutine);
        mapReached = false;
        houseOpened = false;
        currentRoom = 0;
        if (panelRoutine != null) StopCoroutine(panelRoutine);
        if (houseNavigation != null)
        {
            houseNavigation.alpha = 0f;
            houseNavigation.blocksRaycasts = false;
            houseNavigation.interactable = false;
        }
        playRoutine = StartCoroutine(PlaySlideshow());
    }

    private IEnumerator PlaySlideshow()
    {
        if (displayImage == null)
        {
            Debug.LogError("[ComicSlideshow] displayImage is not assigned.", this);
            LoadGameplay();
            yield break;
        }

        if (slides == null || slides.Count == 0)
        {
            Debug.LogError("[ComicSlideshow] No slides assigned.", this);
            LoadGameplay();
            yield break;
        }

        float halfFade = Mathf.Max(0.05f, fadeDuration * 0.5f);

        // Remember the final panel that actually has an image.
        int lastValidIndex = -1;
        for (int i = 0; i < slides.Count; i++)
        {
            if (slides[i] != null)
                lastValidIndex = i;
        }

        for (int i = 0; i < slides.Count; i++)
        {
            if (slides[i] == null)
            {
                Debug.LogWarning($"[ComicSlideshow] Slide {i} is null, skipping.", this);
                continue;
            }

            displayImage.texture = slides[i];

            // Fade in
            yield return Fade(0f, 1f, halfFade);
            // Hold fully visible
            yield return new WaitForSecondsRealtime(displayDuration);

            // Keep the final panel on screen so the outro can fade it out to black.
            if (i < lastValidIndex)
                yield return Fade(1f, 0f, halfFade);
        }

        // The last panel has finished: fade to solid black, then reveal the title card.
        yield return PlayOutro();

        // Then play the second cutscene (FZ1-FZ4) before entering gameplay.
        if (postTitleSlides != null && postTitleSlides.Count > 0)
            yield return PlayPostTitleCutscene();

        if (loadGameplayAfterTitle)
            LoadGameplay();
    }

    /// <summary>
    /// Clears the title card and plays the FZ slides with the same fade styling.
    /// </summary>
    private IEnumerator PlayPostTitleCutscene()
    {
        // Skipping is available again now that the title card is done.
        if (skipButton != null)
            skipButton.interactable = true;

        // Hide the title card and the previous comic panel while the screen is black.
        if (titleCard != null)
        {
            yield return FadeGroup(titleCard, 1f, 0f, titleFadeDuration);
            titleCard.blocksRaycasts = false;
        }

        if (fadeGroup != null && fadeGroup.alpha > 0f)
            yield return FadeGroup(fadeGroup, fadeGroup.alpha, 0f, blackFadeDuration);

        // Reveal the display area again.
        if (blackOverlay != null)
        {
            yield return FadeGroup(blackOverlay, 1f, 0f, blackFadeDuration);
            blackOverlay.blocksRaycasts = false;
        }

        float halfFade = Mathf.Max(0.05f, fadeDuration * 0.5f);
        int lastValidIndex = -1;
        for (int i = 0; i < postTitleSlides.Count; i++)
        {
            if (postTitleSlides[i] != null)
                lastValidIndex = i;
        }

        for (int i = 0; i < postTitleSlides.Count; i++)
        {
            if (postTitleSlides[i] == null)
            {
                Debug.LogWarning($"[ComicSlideshow] Post-title slide {i} is null, skipping.", this);
                continue;
            }

            displayImage.texture = postTitleSlides[i];

            yield return Fade(0f, 1f, halfFade);
            yield return new WaitForSecondsRealtime(displayDuration);

            // The final slide hosts the dialogue scene.
            if (i == lastValidIndex && playDialogueOnFinalSlide)
                yield return PlayFinalDialogue();

            if (i < lastValidIndex)
                yield return Fade(1f, 0f, halfFade);
        }

        // The city map (or the final panel) stays on screen as the ending.
    }

    /// <summary>
    /// Shows the dialogue box over the final FZ panel and waits until it closes.
    /// </summary>
    private IEnumerator PlayFinalDialogue()
    {
        if (!playDialogueOnFinalSlide)
            yield break;

        if (interrogationManager != null)
        {
            interrogationManager.Begin();
            while (interrogationManager.IsActive)
                yield return null;
        }
        else if (finalSlideDialogue != null && finalSlideDialogue.Count > 0)
        {
            // Legacy linear dialogue fallback.
            DialogueManager dm = FindAnyObjectByType<DialogueManager>();
            if (dm == null)
                yield break;
            dm.lines = finalSlideDialogue;
            dm.StartDialogue();
            while (dm.IsActive)
                yield return null;
        }

        // Reveal the city map once the conversation is over.
        yield return ShowPostConversationMap();

        yield return new WaitForSecondsRealtime(0.4f);
    }

    /// <summary>Crossfades from the final panel to the map and leaves it on screen.</summary>
    private IEnumerator ShowPostConversationMap()
    {
        if (postConversationMap == null)
            yield break;

        float halfFade = Mathf.Max(0.05f, fadeDuration * 0.5f);
        yield return Fade(1f, 0f, halfFade);

        displayImage.texture = postConversationMap;
        yield return Fade(0f, 1f, halfFade);
        yield return RevealMapMarker();
        mapReached = true;
        yield return new WaitForSecondsRealtime(postConversationDuration);
    }

    /// <summary>
    /// Fades the whole screen to solid black and then smoothly fades the title card in.
    /// </summary>
    private IEnumerator PlayOutro()
    {
        // Keep Skip available through the title card and the second cutscene.
        if (skipButton != null)
            skipButton.interactable = true;

        // 1. Fade the screen to solid black.
        if (blackOverlay != null)
        {
            blackOverlay.blocksRaycasts = true;
            yield return FadeGroup(blackOverlay, 0f, 1f, blackFadeDuration);
        }
        else if (fadeGroup != null)
        {
            // Fallback if no overlay is assigned: at least fade out the comic panel.
            yield return FadeGroup(fadeGroup, fadeGroup.alpha, 0f, blackFadeDuration);
        }

        if (blackHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(blackHoldDuration);

        // 2. Smoothly fade in the title card over the black screen.
        if (titleCard != null)
        {
            titleCard.blocksRaycasts = true;
            yield return FadeGroup(titleCard, 0f, 1f, titleFadeDuration);
        }

        if (titleHoldDuration > 0f)
            yield return new WaitForSecondsRealtime(titleHoldDuration);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeGroup == null)
            yield break;
        yield return FadeGroup(fadeGroup, from, to, duration);
    }

    private IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null)
            yield break;

        float elapsed = 0f;
        group.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        group.alpha = to;
    }

    /// <summary>
    /// Called by the Skip button / Escape. Ends the interview if it is running,
    /// otherwise jumps straight to the map ending. Never loads gameplay.
    /// </summary>
    public void SkipCutscene()
    {
        if (mapReached)
            return;

        if (interrogationManager != null && interrogationManager.IsActive)
        {
            // Let the running sequence continue into the map.
            interrogationManager.End();
            return;
        }

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }
        playRoutine = StartCoroutine(ShowMapEnding());
    }

    /// <summary>Fades everything away and reveals the map as the ending.</summary>
    private IEnumerator ShowMapEnding()
    {
        if (postConversationMap == null || displayImage == null)
            yield break;

        if (blackOverlay != null)
            yield return FadeGroup(blackOverlay, blackOverlay.alpha, 0f, 0.2f);
        if (titleCard != null)
            yield return FadeGroup(titleCard, titleCard.alpha, 0f, 0.2f);
        if (fadeGroup != null)
            yield return FadeGroup(fadeGroup, fadeGroup.alpha, 0f, 0.15f);

        displayImage.texture = postConversationMap;
        yield return Fade(0f, 1f, Mathf.Max(0.05f, fadeDuration * 0.5f));
        yield return RevealMapMarker();
        mapReached = true;
    }

    private IEnumerator RevealMapMarker()
    {
        int version = ++mapMarkerRevealVersion;
        if (mapMarker == null)
            yield break;
        mapMarker.blocksRaycasts = true;
        mapMarker.interactable = true;
        const float duration = 0.5f;
        float elapsed = 0f;
        mapMarker.alpha = 0f;
        while (elapsed < duration)
        {
            if (version != mapMarkerRevealVersion)
                yield break;
            elapsed += Time.unscaledDeltaTime;
            mapMarker.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }
        // Superseded by a view opening while the marker was fading in.
        if (version != mapMarkerRevealVersion)
            yield break;
        mapMarker.alpha = 1f;
    }

    /// <summary>Act 3: opens the Jonathan Vale interview from the city map.</summary>
    public void OpenValeInterview()
    {
        if (!mapReached || valeInterviewOpened || displayImage == null || interrogationManager == null)
            return;
        StartCoroutine(ValeInterviewRoutine());
    }

    private IEnumerator ValeInterviewRoutine()
    {
        valeInterviewOpened = true;

        // Hide the map marker so its hotspots cannot be clicked mid-interview.
        if (mapMarker != null)
        {
            mapMarker.blocksRaycasts = false;
            mapMarker.interactable = false;
            yield return FadeGroup(mapMarker, mapMarker.alpha, 0f, 0.25f);
        }

        yield return Fade(1f, 0f, 0.4f);
        if (valeInterviewBackdrop != null)
            displayImage.texture = valeInterviewBackdrop;
        yield return Fade(0f, 1f, 0.4f);

        // The manager speaks Vale's arrival line first, then shows the
        // same non-linear Question Box used for Mrs O'Rourke.
        interrogationManager.BeginVale();
        while (interrogationManager.IsActive)
            yield return null;

        // Act 3 complete -> Act 4 (Edmund's Office) is unlocked.
        ProgressionState.act3_vale_interviewed = true;
        ProgressionState.act4_office_unlocked = true;
        if (!GameInventory.Has("vale_interview_notes"))
            GameInventory.Add("vale_interview_notes", "Vale Interview Notes");
        valeInterviewOpened = false;

        yield return ReturnToMapAfterInterview();
    }

    private IEnumerator ReturnToMapAfterInterview()
    {
        yield return Fade(1f, 0f, 0.4f);
        if (postConversationMap != null)
            displayImage.texture = postConversationMap;
        yield return Fade(0f, 1f, 0.4f);
        yield return RevealMapMarker();
    }

    /// <summary>Act 4: selecting Edmund's Office on the map opens the choice overlay.</summary>
    public void OpenOffice()
    {
        if (!mapReached || office == null || office.IsOpen || displayImage == null)
            return;
        if (!ProgressionState.act3_vale_interviewed && !ProgressionState.act4_office_unlocked)
            return;
        if (officeChoiceOpen || secretaryInterviewOpened)
            return;

        officeChoiceOpen = true;
        HideMapMarkerForView();
        EnsureOfficeChoiceBuilt();
        ShowOfficeChoice(true);
    }

    /// <summary>Choice overlay option 1: talk to the Secretary in the Question Box.</summary>
    public void ChooseTalkToSecretary()
    {
        if (!officeChoiceOpen || secretaryInterviewOpened || interrogationManager == null)
            return;
        StartCoroutine(SecretaryRoutine());
    }

    /// <summary>Choice overlay option 2: inspect the office in the point-and-zoom view.</summary>
    public void ChooseInspectOffice()
    {
        if (!officeChoiceOpen || office == null || office.IsOpen)
            return;
        StartCoroutine(OfficeInspectionRoutine());
    }

    /// <summary>Closes the choice overlay and returns cleanly to the city map.</summary>
    public void CloseOfficeChoice()
    {
        if (!officeChoiceOpen)
            return;
        officeChoiceOpen = false;
        ShowOfficeChoice(false);
        StartCoroutine(RevealMapMarker());
    }

    private IEnumerator SecretaryRoutine()
    {
        secretaryInterviewOpened = true;
        officeChoiceOpen = false;
        ShowOfficeChoice(false);

        yield return Fade(1f, 0f, 0.4f);
        if (office != null && office.officeBackdrop != null)
            displayImage.texture = office.officeBackdrop;
        yield return Fade(0f, 1f, 0.4f);

        bool followUp = ProgressionState.affair_note_found;
        interrogationManager.BeginSecretary();
        while (interrogationManager.IsActive)
            yield return null;

        // Only the post-note visit reveals Evelyn and yields her notes.
        if (followUp)
        {
            ProgressionState.secretary_evelyn_revealed = true;
            if (!GameInventory.Has("secretary_notes"))
            {
                GameInventory.Add("secretary_notes", "Secretary Notes (Evelyn Blackwood)",
                    office != null ? office.secretaryNotesTexture : null);
            }
        }
        secretaryInterviewOpened = false;

        yield return ReturnToMapAfterInterview();
    }

    private IEnumerator OfficeInspectionRoutine()
    {
        officeChoiceOpen = false;
        ShowOfficeChoice(false);
        office.Open();
        while (office.IsOpen)
            yield return null;
        yield return RevealMapMarker();
    }

    private void HideMapMarkerForView()
    {
        // Invalidate any fade-in coroutine still running from the map.
        mapMarkerRevealVersion++;
        if (mapMarker == null)
            return;
        mapMarker.blocksRaycasts = false;
        mapMarker.interactable = false;
        mapMarker.alpha = 0f;
    }

    // ------------------------------------------------------------------
    // Act 4 office choice overlay (built at runtime on CutsceneCanvas)
    // ------------------------------------------------------------------

    private void EnsureOfficeChoiceBuilt()
    {
        if (officeChoiceBuilt)
            return;
        officeChoiceBuilt = true;

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[ComicSlideshow] No canvas found for the office choice overlay.");
            return;
        }

        Text sample = FindAnyObjectByType<Text>();
        if (sample == null || sample.font == null)
        {
            Text[] texts = FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && texts[i].font != null)
                {
                    sample = texts[i];
                    break;
                }
            }
        }
        officeChoiceFont = sample != null && sample.font != null
            ? sample.font
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject root = new GameObject("OfficeChoiceOverlay",
            typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(canvas.transform, false);
        officeChoiceRoot = root.GetComponent<RectTransform>();
        officeChoiceRoot.anchorMin = Vector2.zero;
        officeChoiceRoot.anchorMax = Vector2.one;
        officeChoiceRoot.offsetMin = Vector2.zero;
        officeChoiceRoot.offsetMax = Vector2.zero;
        officeChoiceGroup = root.GetComponent<CanvasGroup>();
        SetChoiceGroup(officeChoiceGroup, false);

        // Full-screen dimmer: swallows every click meant for the map.
        GameObject dim = new GameObject("Dim",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dim.transform.SetParent(root.transform, false);
        RectTransform dimRT = dim.GetComponent<RectTransform>();
        dimRT.anchorMin = Vector2.zero;
        dimRT.anchorMax = Vector2.one;
        dimRT.offsetMin = Vector2.zero;
        dimRT.offsetMax = Vector2.zero;
        Image dimImage = dim.GetComponent<Image>();
        dimImage.color = new Color(0.02f, 0.018f, 0.014f, 0.78f);
        dimImage.raycastTarget = true;

        // Centered panel.
        GameObject panel = new GameObject("Panel",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        RectTransform panelRT = panel.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.pivot = new Vector2(0.5f, 0.5f);
        panelRT.anchoredPosition = Vector2.zero;
        panelRT.sizeDelta = new Vector2(760f, 520f);
        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.07f, 0.06f, 0.05f, 0.98f);
        panelImage.raycastTarget = true;

        MakeChoiceText("Title", panel.transform, "EDMUND'S OFFICE",
            new Vector2(0.5f, 0.85f), new Vector2(640f, 60f), 42,
            FontStyle.Bold, new Color(0.96f, 0.88f, 0.64f, 1f));
        MakeChoiceText("Subtitle", panel.transform, "How will you proceed?",
            new Vector2(0.5f, 0.75f), new Vector2(640f, 40f), 23,
            FontStyle.Normal, new Color(0.82f, 0.78f, 0.69f, 1f));

        GameObject divider = new GameObject("Divider",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        divider.transform.SetParent(panel.transform, false);
        RectTransform divRT = divider.GetComponent<RectTransform>();
        divRT.anchorMin = new Vector2(0.5f, 0.675f);
        divRT.anchorMax = new Vector2(0.5f, 0.675f);
        divRT.pivot = new Vector2(0.5f, 0.5f);
        divRT.anchoredPosition = Vector2.zero;
        divRT.sizeDelta = new Vector2(540f, 2f);
        Image divImage = divider.GetComponent<Image>();
        divImage.color = new Color(0.96f, 0.88f, 0.64f, 0.35f);
        divImage.raycastTarget = false;

        MakeChoiceButton("TalkToSecretary", panel.transform, "Talk to Secretary",
            new Vector2(0.5f, 0.51f), new Vector2(540f, 88f), 30,
            new Color(0.17f, 0.135f, 0.09f, 0.98f),
            new Color(0.30f, 0.235f, 0.15f, 1f),
            ChooseTalkToSecretary);
        MakeChoiceButton("InspectOffice", panel.transform, "Inspect Office",
            new Vector2(0.5f, 0.34f), new Vector2(540f, 88f), 30,
            new Color(0.17f, 0.135f, 0.09f, 0.98f),
            new Color(0.30f, 0.235f, 0.15f, 1f),
            ChooseInspectOffice);
        MakeChoiceButton("CloseOfficeChoice", panel.transform, "Back to Map",
            new Vector2(0.5f, 0.15f), new Vector2(260f, 54f), 22,
            new Color(0.10f, 0.095f, 0.08f, 0.95f),
            new Color(0.20f, 0.18f, 0.14f, 1f),
            CloseOfficeChoice);
    }

    private void ShowOfficeChoice(bool show)
    {
        if (show && officeChoiceRoot != null)
            officeChoiceRoot.SetAsLastSibling();
        SetChoiceGroup(officeChoiceGroup, show);
    }

    private static void SetChoiceGroup(CanvasGroup group, bool show)
    {
        if (group == null)
            return;
        group.alpha = show ? 1f : 0f;
        group.blocksRaycasts = show;
        group.interactable = show;
    }

    private Text MakeChoiceText(string name, Transform parent, string content,
        Vector2 anchor, Vector2 size, int fontSize, FontStyle style, Color color)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Text text = go.GetComponent<Text>();
        text.text = content;
        text.font = officeChoiceFont;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private Button MakeChoiceButton(string name, Transform parent, string label,
        Vector2 anchor, Vector2 size, int fontSize, Color normal, Color highlighted,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.color = normal;
        image.raycastTarget = true;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = new Color(normal.r * 0.7f, normal.g * 0.7f, normal.b * 0.7f, normal.a);
        colors.selectedColor = normal;
        colors.disabledColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        MakeChoiceText("Label", go.transform, label, new Vector2(0.5f, 0.5f),
            new Vector2(size.x - 30f, size.y), fontSize, FontStyle.Normal,
            new Color(0.97f, 0.92f, 0.80f, 1f));
        return button;
    }

    /// <summary>Act 5: opens the Evelyn Blackwood interview (no investigation).</summary>
    public void OpenEvelynInterview()
    {
        if (!mapReached || evelynInterviewOpened || displayImage == null || interrogationManager == null)
            return;
        if (!ProgressionState.act4_blackwood_address_found)
            return;
        StartCoroutine(EvelynInterviewRoutine());
    }

    private IEnumerator EvelynInterviewRoutine()
    {
        evelynInterviewOpened = true;

        if (mapMarker != null)
        {
            mapMarker.blocksRaycasts = false;
            mapMarker.interactable = false;
            yield return FadeGroup(mapMarker, mapMarker.alpha, 0f, 0.25f);
        }

        yield return Fade(1f, 0f, 0.4f);
        if (evelynInterviewBackdrop != null)
            displayImage.texture = evelynInterviewBackdrop;
        yield return Fade(0f, 1f, 0.4f);

        interrogationManager.BeginEvelyn();
        while (interrogationManager.IsActive)
            yield return null;

        // Act 5 complete -> Act 6 (Vale return) is unlocked. No search here.
        ProgressionState.act5_blackwood_visited = true;
        ProgressionState.act6_vale_revisit_unlocked = true;
        evelynInterviewOpened = false;

        yield return ReturnToMapAfterInterview();
    }

    /// <summary>Act 6: opens the Jonathan Vale return interview (no search).</summary>
    public void OpenValeReturnInterview()
    {
        if (!mapReached || valeReturnOpened || displayImage == null || interrogationManager == null)
            return;
        if (!ProgressionState.act6_vale_revisit_unlocked)
            return;
        StartCoroutine(ValeReturnRoutine());
    }

    private IEnumerator ValeReturnRoutine()
    {
        valeReturnOpened = true;

        if (mapMarker != null)
        {
            mapMarker.blocksRaycasts = false;
            mapMarker.interactable = false;
            yield return FadeGroup(mapMarker, mapMarker.alpha, 0f, 0.25f);
        }

        yield return Fade(1f, 0f, 0.4f);
        if (valeInterviewBackdrop != null)
            displayImage.texture = valeInterviewBackdrop;
        yield return Fade(0f, 1f, 0.4f);

        interrogationManager.BeginValeReturn();
        while (interrogationManager.IsActive)
            yield return null;

        // Act 6 complete -> Act 7 (Blackwood Visit 2) is unlocked.
        ProgressionState.act6_vale_revisited = true;
        ProgressionState.act7_blackwood_visit2_unlocked = true;
        valeReturnOpened = false;

        yield return ReturnToMapAfterInterview();
    }

    /// <summary>Act 7: opens the empty Blackwood House investigation.</summary>
    public void OpenBlackwoodHouse()
    {
        if (!mapReached || blackwoodHouse == null || blackwoodHouse.IsOpen || displayImage == null)
            return;
        if (!ProgressionState.act7_blackwood_visit2_unlocked)
            return;
        StartCoroutine(BlackwoodHouseRoutine());
    }

    private IEnumerator BlackwoodHouseRoutine()
    {
        if (mapMarker != null)
        {
            mapMarker.blocksRaycasts = false;
            mapMarker.interactable = false;
            yield return FadeGroup(mapMarker, mapMarker.alpha, 0f, 0.25f);
        }

        blackwoodHouse.Open();
        while (blackwoodHouse.IsOpen)
            yield return null;

        yield return RevealMapMarker();
    }

    /// <summary>Index of the room currently shown inside the house.</summary>
    public int CurrentRoom { get { return currentRoom; } }

    /// <summary>True while the player is exploring the house interior.</summary>
    public bool HouseOpened { get { return houseOpened; } }

    /// <summary>True once the city map has been reached (markers may show).</summary>
    public bool MapReached { get { return mapReached; } }

    /// <summary>Called by the house marker on the map. Enters the living room.</summary>
    public void OpenHouse()
    {
        if (houseOpened || !mapReached || displayImage == null)
            return;
        if (houseRooms == null || houseRooms.Count == 0)
            return;

        houseOpened = true;
        currentRoom = 0;
        if (panelRoutine != null) StopCoroutine(panelRoutine);
        panelRoutine = StartCoroutine(ShowHouseInterior());
    }

    private IEnumerator ShowHouseInterior()
    {
        if (mapMarker != null)
        {
            mapMarker.blocksRaycasts = false;
            mapMarker.interactable = false;
            yield return FadeGroup(mapMarker, mapMarker.alpha, 0f, 0.25f);
        }

        if (fadeGroup != null)
            yield return FadeGroup(fadeGroup, fadeGroup.alpha, 0f, 0.25f);

        ApplyRoomTexture();
        UpdateNav();
        yield return Fade(0f, 1f, 0.5f);

        if (houseNavigation != null)
        {
            houseNavigation.alpha = 0f;
            houseNavigation.blocksRaycasts = true;
            houseNavigation.interactable = true;
            yield return FadeGroup(houseNavigation, 0f, 1f, 0.3f);
        }
        panelRoutine = null;
    }

    private void ApplyRoomTexture()
    {
        if (displayImage == null || houseRooms == null || currentRoom < 0 || currentRoom >= houseRooms.Count)
            return;
        Texture2D image = houseRooms[currentRoom].image;
        if (image != null)
            displayImage.texture = image;
    }

    /// <summary>Shows or hides doors based on the current room.</summary>
    private void UpdateNav()
    {
        if (houseRooms == null || currentRoom < 0 || currentRoom >= houseRooms.Count)
            return;
        HouseRoom room = houseRooms[currentRoom];

        if (navBackButton != null) navBackButton.gameObject.SetActive(room.backRoom >= 0);
        if (navForwardButton != null) navForwardButton.gameObject.SetActive(room.forwardRoom >= 0);
        if (navBranchButton != null) navBranchButton.gameObject.SetActive(room.branchRoom >= 0);
        if (navExitButton != null) navExitButton.gameObject.SetActive(room.showExit);

        if (navBackLabel != null) navBackLabel.text = room.backRoom >= 0 ? "<" : "";
        if (navForwardLabel != null) navForwardLabel.text = room.forwardRoom >= 0 ? ">" : "";
        if (navBranchLabel != null && room.branchRoom >= 0)
            navBranchLabel.text = room.branchLabel;

        if (clockPuzzle != null)
            clockPuzzle.SetRoom(currentRoom);
        if (bookshelfPuzzle != null)
            bookshelfPuzzle.SetRoom(currentRoom);
        if (spoonPuzzle != null)
            spoonPuzzle.NoteRoom(currentRoom);
    }

    private void EnterRoom(int index)
    {
        if (index < 0 || index >= houseRooms.Count)
            return;
        currentRoom = index;
        if (panelRoutine != null) StopCoroutine(panelRoutine);
        panelRoutine = StartCoroutine(SwapRoom());
    }

    /// <summary>Door forward (Living Room -> Dining Room -> Kitchen).</summary>
    public void GoForward()
    {
        if (!houseOpened || houseRooms == null || currentRoom < 0 || currentRoom >= houseRooms.Count)
            return;
        EnterRoom(houseRooms[currentRoom].forwardRoom);
    }

    /// <summary>Door backward along the current path.</summary>
    public void GoBack()
    {
        if (!houseOpened || houseRooms == null || currentRoom < 0 || currentRoom >= houseRooms.Count)
            return;
        EnterRoom(houseRooms[currentRoom].backRoom);
    }

    /// <summary>Alternate door, e.g. Dining Room -> Upstairs.</summary>
    public void GoBranch()
    {
        if (!houseOpened || houseRooms == null || currentRoom < 0 || currentRoom >= houseRooms.Count)
            return;
        EnterRoom(houseRooms[currentRoom].branchRoom);
    }

    /// <summary>Living Room only: return to the city map.</summary>
    public void ExitHouse()
    {
        if (!houseOpened)
            return;
        houseOpened = false;
        if (panelRoutine != null) StopCoroutine(panelRoutine);
        panelRoutine = StartCoroutine(ReturnToMap());
    }

    private IEnumerator SwapRoom()
    {
        if (fadeGroup != null)
            yield return FadeGroup(fadeGroup, fadeGroup.alpha, 0f, 0.18f);
        ApplyRoomTexture();
        UpdateNav();
        yield return Fade(0f, 1f, 0.28f);
        panelRoutine = null;
    }

    private IEnumerator ReturnToMap()
    {
        // Hide room hotspots/puzzle views so they do not float over the map.
        if (clockPuzzle != null) clockPuzzle.SetRoom(-1);
        if (bookshelfPuzzle != null) bookshelfPuzzle.SetRoom(-1);
        if (spoonPuzzle != null) spoonPuzzle.NoteRoom(-1);

        if (houseNavigation != null)
        {
            houseNavigation.blocksRaycasts = false;
            houseNavigation.interactable = false;
            yield return FadeGroup(houseNavigation, houseNavigation.alpha, 0f, 0.2f);
        }

        if (fadeGroup != null)
            yield return FadeGroup(fadeGroup, fadeGroup.alpha, 0f, 0.2f);

        displayImage.texture = postConversationMap;
        yield return Fade(0f, 1f, 0.35f);
        yield return RevealMapMarker();
        panelRoutine = null;
    }

    private void LoadGameplay()
    {
        if (string.IsNullOrEmpty(gameplaySceneName))
        {
            Debug.LogError("[ComicSlideshow] gameplaySceneName is empty.", this);
            return;
        }
        SceneManager.LoadScene(gameplaySceneName);
    }
}
