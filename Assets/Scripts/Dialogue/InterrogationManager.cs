using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// One question the player can ask, and the witness's reply.
/// </summary>
[Serializable]
public class QuestionEntry
{
    [TextArea(2, 4)]
    [Tooltip("What the detective says when this option is chosen.")]
    public string question;

    [TextArea(2, 5)]
    [Tooltip("The witness's answer.")]
    public string answer;
}

/// <summary>
/// Runs a witness interview: an opening statement, then a selectable list of
/// questions. Each chosen question is spoken by the detective and answered by
/// the witness, after which the remaining options are shown again.
/// </summary>
public class InterrogationManager : MonoBehaviour
{
    [Header("References")]
    public DialogueManager dialogue;
    public DialogueCharacter detective;
    public DialogueCharacter witness;

    [Header("Opening Statement")]
    [TextArea(2, 5)]
    public string openingLine;
    public bool playOnStart = true;

    [Header("Questions")]
    public List<QuestionEntry> questions = new List<QuestionEntry>();

    [Header("Act 3 - Jonathan Vale")]
    public DialogueCharacter valeWitness;
    [TextArea(2, 5)]
    public string valeOpeningLine = "Inspector, I'm Jonathan Vale. Please sit — I imagine you have questions.";
    [Tooltip("Text on the button that ends the Vale interview.")]
    public string valeExitLabel = "That will be all, Mr. Vale.";
    public List<QuestionEntry> valeQuestions = new List<QuestionEntry>();

    [Header("Act 4 - Secretary")]
    public DialogueCharacter secretaryWitness;
    [TextArea(2, 5)]
    public string secretaryOpeningLine = "Mr. Ashcombe's office. How may I help you, Inspector?";
    [Tooltip("Text on the button that ends the secretary interview.")]
    public string secretaryExitLabel = "That will be all, miss.";
    [Tooltip("Baseline office/Edmund questions shown on the first visit.")]
    public List<QuestionEntry> secretaryQuestions = new List<QuestionEntry>();
    [Tooltip("Affair/Evelyn Blackwood questions unlocked once the Affair Note is found.")]
    public List<QuestionEntry> secretaryFollowUpQuestions = new List<QuestionEntry>();
    public UnityEvent onSecretaryComplete = new UnityEvent();

    [Header("Act 5 - Evelyn Blackwood")]
    public DialogueCharacter evelynWitness;
    [TextArea(2, 5)]
    public string evelynOpeningLine = "Inspector. Forgive me if I keep this brief - my husband dislikes callers.";
    [Tooltip("Text on the button that ends the Evelyn Blackwood interview.")]
    public string evelynExitLabel = "That will be all, Mrs. Blackwood.";
    public List<QuestionEntry> evelynQuestions = new List<QuestionEntry>();

    [Header("Act 6 - Jonathan Vale (return)")]
    [TextArea(2, 5)]
    public string valeReturnOpeningLine = "Inspector again. I hope this is quicker than the last time.";
    public List<QuestionEntry> valeReturnQuestions = new List<QuestionEntry>();

    [Header("Options UI")]
    public GameObject optionsPanel;
    public CanvasGroup optionsGroup;
    public RectTransform optionsGrid;
    public Button optionTemplate;
    public Button exitButton;
    public Font optionFont;
    public Color optionTextColor = new Color(1f, 0.937f, 0.808f, 1f);
    [Tooltip("Height of each option row inside the scroll view.")]
    public float optionHeight = 56f;

    [Header("Flow")]
    [Tooltip("Text on the button that ends the interview.")]
    public string exitLabel = "That will be all, Mrs O'Rourke.";
    [Tooltip("Seconds a line stays on screen after typing finishes.")]
    public float lineHoldDuration = 1.2f;
    public UnityEvent onInterrogationComplete = new UnityEvent();

    private bool[] asked;
    private bool active;
    private bool busy;
    private Coroutine sequence;
    private Coroutine fadeRoutine;
    private readonly List<Button> generatedButtons = new List<Button>();

    // The same Question Box serves both interviews. These hold the data set
    // selected for the interview currently in progress.
    private bool valeMode;
    private bool secretaryMode;
    private bool secretaryFollowUpActive;
    private bool evelynMode;
    private bool valeReturnMode;
    private List<QuestionEntry> activeQuestions;
    private DialogueCharacter activeWitness;
    private string activeOpeningLine;
    private string activeExitLabel;

    /// <summary>True while the interview is running.</summary>
    public bool IsActive { get { return active; } }

    /// <summary>True while the Act 3 Jonathan Vale interview is running.</summary>
    public bool IsValeInterview { get { return valeMode && active; } }

    /// <summary>True while the Act 4 secretary interview is running.</summary>
    public bool IsSecretaryInterview { get { return secretaryMode && active; } }

    /// <summary>True while the secretary's post-note follow-up questions are included.</summary>
    public bool IsSecretaryFollowUpActive { get { return secretaryMode && active && secretaryFollowUpActive; } }

    /// <summary>True while the Act 5 Evelyn Blackwood interview is running.</summary>
    public bool IsEvelynInterview { get { return evelynMode && active; } }

    /// <summary>True while the Act 6 Jonathan Vale return interview is running.</summary>
    public bool IsValeReturnInterview { get { return valeReturnMode && active; } }

    private void Awake()
    {
        EnsureDefaultQuestions();
        EnsureValeQuestions();
        EnsureSecretaryQuestions();
        EnsureEvelynQuestions();
        EnsureValeReturnQuestions();
        EnsureInputModule();
        EnsureScrollView();
    }

    /// <summary>
    /// Restores the interview content if the scene has no serialized questions.
    /// </summary>
    private void EnsureDefaultQuestions()
    {
        if (questions != null && questions.Count > 0)
            return;

        string[] q =
        {
            "First, madam, tell me about your husband. What sort of man is Edmund O'Rourke?",
            "How old is your husband, and what is his occupation?",
            "When was Edmund last seen?",
            "Where did he say he was going?",
            "Did he have any enemies or disputes?",
            "Did he seem distant or secretive lately?",
            "Were there any other women, or the possibility of an affair?",
            "Has he ever mentioned the Blackwoods (Evelyn or Thomas)?",
            "What was he wearing or carrying?",
            "Did anyone visit the house recently?",
            "Why didn't you come sooner?",
            "Permission to search the house?",
            "What is your morning routine like?",
            "Did you have any trouble with the servants?",
            "Did you and your husband ever quarrel?",
            "Did he leave anything important behind?",
            "Did he receive any strange letters or visitors?",
            "Did you discover anything missing from your home?",
            "What was your marriage like over the years?",
            "Was there anything troubling him lately?",
            "Has anyone contacted you since his disappearance?"
        };
        string[] a =
        {
            "He is a quiet, hardworking and generally kind man, though he can be rather secretive at times.",
            "He is forty-two years old and works as a businessman.",
            "He was last seen leaving our home on Tuesday morning; he never returned.",
            "He said it was a routine business matter, a meeting with Jonathan Vale.",
            "No, he had no enemies, and his business seemed peaceful.",
            "No, he was simply busy and distracted with work; there was no secretiveness.",
            "I was shocked and hurt to be asked, but I firmly deny any affair. I know nothing of it.",
            "I barely know the Blackwoods; they are distant acquaintances, neighbors at most.",
            "He was dressed in Victorian attire; his coat, hat, pocket watch, ledger and keys.",
            "Mrs. Abigail Crane might have noticed some street activity, but nothing unusual inside the house.",
            "I thought he stayed late working, so I waited overnight before coming to see you.",
            "You may search; I grant you access to O'Rourke's House map.",
            "Each morning I see to the house; tea, the fire, and letters from the post.",
            "No, the servants were kind and kept everything in order.",
            "No, our relations were cordial; we had no quarrels.",
            "No, everything was in its place; he left as he usually did.",
            "No, nothing unusual; I saw no visitors and no strange letters.",
            "No, nothing was missing from our home.",
            "It was a long and ordinary marriage; nothing unusual.",
            "He seemed busy with work, though I did not know of anything troubling him.",
            "No, no one has contacted me."
        };

        questions = new List<QuestionEntry>();
        for (int i = 0; i < q.Length; i++)
        {
            QuestionEntry entry = new QuestionEntry();
            entry.question = q[i];
            entry.answer = a[i];
            questions.Add(entry);
        }
    }

    /// <summary>
    /// Act 3 data: five lead questions, three character questions and the
    /// wrap-up label. Kept in code, like the original O'Rourke question set,
    /// so it needs no serialized question list in the scene.
    /// </summary>
    private void EnsureValeQuestions()
    {
        if (valeQuestions != null && valeQuestions.Count > 0)
            return;

        string[] q =
        {
            "Did Edmund meet you on the evening he disappeared?",
            "Any recent arguments or financial disputes?",
            "Did you notice anything unusual about Edmund's behavior?",
            "Do you know anything about an affair or personal troubles?",
            "May I search your residence?",
            "How long have you and Edmund been partners?",
            "How would you describe the company's reputation?",
            "What is your usual routine at the office?"
        };
        string[] a =
        {
            "I can't confirm any final meeting, Inspector. Whatever business we had was settled days ago and quite routine.",
            "No. Our business is steady and our partnership has never been quarrelsome. You may ask anyone at the firm.",
            "He seemed distracted of late — preoccupied with some private matter. He did not confide in me.",
            "I know nothing of any affair or personal trouble. Edmund kept such matters entirely to himself.",
            "Without a warrant, Inspector? I think not. My private quarters are not open to speculation.",
            "Nearly twenty years. We built the firm together, from two rooms and a ledger.",
            "Impeccable, Inspector. Our word has always been our bond.",
            "Tea at seven, letters by eight, the accounts before noon. Tuesday was no different."
        };

        valeQuestions = new List<QuestionEntry>();
        for (int i = 0; i < q.Length; i++)
        {
            QuestionEntry entry = new QuestionEntry();
            entry.question = q[i];
            entry.answer = a[i];
            valeQuestions.Add(entry);
        }
    }

    /// <summary>
    /// Act 4 data: baseline office/Edmund questions are always available.
    /// The affair/Evelyn Blackwood questions are added automatically once
    /// the Affair Note has been found, starting on the next visit.
    /// </summary>
    private void EnsureSecretaryQuestions()
    {
        if (secretaryQuestions == null || secretaryQuestions.Count == 0)
        {
            string[] q =
            {
                "What exactly do you do here?",
                "How long have you worked for Edmund?",
                "Did he seem worried lately?",
                "What sort of man is Edmund to work for?",
                "Who else works in this office?"
            };
            string[] a =
            {
                "I keep the ledgers, answer the letters and type the correspondence. Nothing more.",
                "Eleven years, Inspector. Since before Mr. Ashcombe took the lease.",
                "Preoccupied, perhaps. He would stare at the post, then lock himself in with the safe.",
                "Quiet and exacting. He kept his own counsel and expected the same of everyone here.",
                "Only Mr. Vale and the clerks downstairs. Edmund kept this room to himself."
            };

            secretaryQuestions = new List<QuestionEntry>();
            for (int i = 0; i < q.Length; i++)
            {
                QuestionEntry entry = new QuestionEntry();
                entry.question = q[i];
                entry.answer = a[i];
                secretaryQuestions.Add(entry);
            }
        }

        if (secretaryFollowUpQuestions == null)
            secretaryFollowUpQuestions = new List<QuestionEntry>();

        if (secretaryFollowUpQuestions.Count == 0)
        {
            string[] fq =
            {
                "I found a note in Edmund's office. It mentions an affair.",
                "Did Evelyn Blackwood ever visit Edmund here at the office?",
                "Did Edmund meet anyone the night he vanished?",
                "You're certain the woman's name was Evelyn Blackwood?"
            };
            string[] fa =
            {
                "I... I'd rather not speak of it, Inspector. But yes - Edmund was seeing someone. Mrs. Evelyn Blackwood, I believe.",
                "A veiled woman came by several times. She signed a delivery slip once: Evelyn Blackwood. Her husband Thomas called for her, too.",
                "He left early that evening, saying he had an appointment. A Blackwood carriage was waiting at the kerb.",
                "Quite certain. She signed for a parcel in her own hand - Evelyn Blackwood."
            };

            for (int i = 0; i < fq.Length; i++)
            {
                QuestionEntry entry = new QuestionEntry();
                entry.question = fq[i];
                entry.answer = fa[i];
                secretaryFollowUpQuestions.Add(entry);
            }
        }
    }

    /// <summary>
    /// Act 5 data: Evelyn Blackwood deflects every lead question and turns
    /// suspicion back toward Jonathan Vale. No investigation is offered.
    /// </summary>
    private void EnsureEvelynQuestions()
    {
        if (evelynQuestions != null && evelynQuestions.Count > 0)
            return;

        string[] q =
        {
            "Has Edmund been here?",
            "Did you know him well?",
            "Did he have enemies?",
            "Were you seeing Edmund O'Rourke?",
            "How long have you lived at this address?",
            "Is your husband at home?"
        };
        string[] a =
        {
            "Mr. O'Rourke? He called here once, weeks ago, on a matter of business. Not since - certainly not on the night he vanished.",
            "As well as one knows a friend of my husband's business circle. No more than that, Inspector.",
            "Enemies? Ask Mr. Vale about their partnership. Edmund complained to Thomas that the firm was being squeezed - by the very man he trusted most.",
            "You go too far. Edmund was a business acquaintance. If anyone here had cause to resent him, it was not me.",
            "The house has been in my husband's family for twenty years. We keep to ourselves.",
            "Thomas is at his office. He keeps very long hours - longer than is healthy, I sometimes think."
        };

        evelynQuestions = new List<QuestionEntry>();
        for (int i = 0; i < q.Length; i++)
        {
            QuestionEntry entry = new QuestionEntry();
            entry.question = q[i];
            entry.answer = a[i];
            evelynQuestions.Add(entry);
        }
    }

    /// <summary>
    /// Act 6 data: Vale confronted with Evelyn's remarks. Still no search -
    /// he refuses again, and the interview loops suspicion back to Act 7.
    /// </summary>
    private void EnsureValeReturnQuestions()
    {
        if (valeReturnQuestions != null && valeReturnQuestions.Count > 0)
            return;

        string[] q =
        {
            "Mrs. Blackwood speaks of a rivalry between you and Edmund.",
            "What about your business disputes?",
            "Where were you on Tuesday evening?",
            "I demand to search your residence.",
            "How is business faring?",
            "Has anything changed at the office since Edmund vanished?"
        };
        string[] a =
        {
            "Evelyn Blackwood deflects beautifully, Inspector. Edmund and I disagreed like partners do - over ledgers, not blood.",
            "Every firm has its disputes. Ours were settled in ink, in daylight, before witnesses.",
            "At my club until ten, then home. Half a dozen respectable men will swear to it.",
            "Demand away. Without a warrant you will not set foot in my house - and no magistrate will grant one on gossip.",
            "Steady, Inspector. Better than steady, in fact. Trade finds its level.",
            "The ledgers balance. The routine holds. Life, regrettably, goes on."
        };

        valeReturnQuestions = new List<QuestionEntry>();
        for (int i = 0; i < q.Length; i++)
        {
            QuestionEntry entry = new QuestionEntry();
            entry.question = q[i];
            entry.answer = a[i];
            valeReturnQuestions.Add(entry);
        }
    }

    /// <summary>
    /// The project uses the new Input System. A leftover StandaloneInputModule
    /// throws every frame and blocks all UI clicks, so replace it if present.
    /// </summary>
    private void EnsureInputModule()
    {
#if ENABLE_INPUT_SYSTEM
        UnityEngine.EventSystems.EventSystem es =
            UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es == null)
        {
            var created = new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            created.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().pointerBehavior =
                UnityEngine.InputSystem.UI.UIPointerBehavior.AllPointersAsIs;
            return;
        }

        UnityEngine.EventSystems.StandaloneInputModule legacy =
            es.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        if (legacy != null)
        {
            legacy.enabled = false;
            Destroy(legacy);
        }

        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        // Give every pointing device its own pointer (instead of collapsing all
        // mice into one shared pointer) so two mice - or a mouse plus touch -
        // can drive two UI drag targets at the same time, e.g. the clock hands.
        es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().pointerBehavior =
            UnityEngine.InputSystem.UI.UIPointerBehavior.AllPointersAsIs;
#endif
    }

    private void Start()
    {
        if (playOnStart)
            Begin();
    }

    private void Update()
    {
        if (!active || busy || optionsPanel == null || !optionsPanel.activeSelf)
            return;

#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.Keyboard kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null)
            return;

        int slot = -1;
        if (kb.digit1Key.wasPressedThisFrame) slot = 0;
        if (kb.digit2Key.wasPressedThisFrame) slot = 1;
        if (kb.digit3Key.wasPressedThisFrame) slot = 2;
        if (kb.digit4Key.wasPressedThisFrame) slot = 3;
        if (kb.digit5Key.wasPressedThisFrame) slot = 4;
        if (kb.digit6Key.wasPressedThisFrame) slot = 5;
        if (kb.digit7Key.wasPressedThisFrame) slot = 6;
        if (kb.digit8Key.wasPressedThisFrame) slot = 7;
        if (kb.digit9Key.wasPressedThisFrame) slot = 8;
        if (slot < 0)
            return;

        // Options stay visible when asked, so the number on screen is index + 1.
        if (slot < activeQuestions.Count && !asked[slot])
            Choose(slot);
#endif
    }

    /// <summary>
    /// Builds a single-column scroll view for the options if the scene does not
    /// already provide one. Keeps the component usable with older scene layouts.
    /// </summary>
    private void EnsureScrollView()
    {
        if (optionsPanel == null && optionsGrid != null && optionsGrid.parent != null)
            optionsPanel = optionsGrid.parent.gameObject;
        if (optionsPanel == null)
            return;

        if (optionsGroup == null)
            optionsGroup = optionsPanel.GetComponent<CanvasGroup>();
        if (optionTemplate == null)
        {
            Transform template = optionsPanel.transform.Find("OptionTemplate");
            if (template != null)
                optionTemplate = template.GetComponent<Button>();
        }
        if (optionTemplate == null)
            return;

        if (optionsPanel.transform.Find("ScrollArea") == null)
        {
            GameObject scroll = new GameObject("ScrollArea",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.ScrollRect));
            scroll.transform.SetParent(optionsPanel.transform, false);
            RectTransform scrollRT = scroll.GetComponent<RectTransform>();
            scrollRT.anchorMin = Vector2.zero;
            scrollRT.anchorMax = Vector2.one;
            scrollRT.offsetMin = new Vector2(70f, 80f);
            scrollRT.offsetMax = new Vector2(-100f, -80f);
            UnityEngine.UI.Image scrollImage = scroll.GetComponent<UnityEngine.UI.Image>();
            scrollImage.color = new Color(0f, 0f, 0f, 0.01f);
            scrollImage.raycastTarget = true;

            GameObject viewport = new GameObject("Viewport",
                typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            viewport.transform.SetParent(scroll.transform, false);
            RectTransform viewportRT = viewport.GetComponent<RectTransform>();
            viewportRT.anchorMin = Vector2.zero;
            viewportRT.anchorMax = Vector2.one;
            viewportRT.offsetMin = Vector2.zero;
            viewportRT.offsetMax = Vector2.zero;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRT = content.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta = new Vector2(0f, 100f);

            UnityEngine.UI.ScrollRect scrollRect = scroll.GetComponent<UnityEngine.UI.ScrollRect>();
            scrollRect.viewport = viewportRT;
            scrollRect.content = contentRT;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;

            RectTransform templateRT = optionTemplate.GetComponent<RectTransform>();
            templateRT.anchorMin = new Vector2(0f, 1f);
            templateRT.anchorMax = new Vector2(1f, 1f);
            templateRT.pivot = new Vector2(0.5f, 1f);
            templateRT.sizeDelta = new Vector2(-16f, optionHeight);
            templateRT.anchoredPosition = Vector2.zero;

            optionsGrid = contentRT;
        }
        else
        {
            Transform existing = optionsPanel.transform.Find("ScrollArea/Viewport/Content");
            if (existing != null)
                optionsGrid = existing.GetComponent<RectTransform>();
        }
    }

    private void OnDestroy()
    {
        if (sequence != null) StopCoroutine(sequence);
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
    }

    /// <summary>Starts (or restarts) the O'Rourke interview.</summary>
    public void Begin()
    {
        PrepareInterview(0, questions, witness, openingLine, exitLabel);
    }

    /// <summary>Starts the Act 3 Jonathan Vale interview in the same Question Box.</summary>
    public void BeginVale()
    {
        EnsureValeQuestions();
        DialogueCharacter vale = valeWitness != null ? valeWitness : witness;
        PrepareInterview(1, valeQuestions, vale, valeOpeningLine, valeExitLabel);
    }

    /// <summary>Starts the Act 4 secretary interview in the same Question Box.</summary>
    public void BeginSecretary()
    {
        EnsureSecretaryQuestions();
        bool followUp = ProgressionState.affair_note_found;
        List<QuestionEntry> data = new List<QuestionEntry>();
        if (secretaryQuestions != null)
            data.AddRange(secretaryQuestions);
        if (followUp && secretaryFollowUpQuestions != null)
            data.AddRange(secretaryFollowUpQuestions);
        DialogueCharacter secretary = secretaryWitness != null ? secretaryWitness : witness;
        PrepareInterview(2, data, secretary, secretaryOpeningLine, secretaryExitLabel);
        secretaryFollowUpActive = followUp;
    }

    /// <summary>Starts the Act 5 Evelyn Blackwood interview (no investigation).</summary>
    public void BeginEvelyn()
    {
        EnsureEvelynQuestions();
        DialogueCharacter evelyn = evelynWitness != null ? evelynWitness : witness;
        PrepareInterview(3, evelynQuestions, evelyn, evelynOpeningLine, evelynExitLabel);
    }

    /// <summary>Starts the Act 6 Jonathan Vale return interview (still no search).</summary>
    public void BeginValeReturn()
    {
        EnsureValeReturnQuestions();
        DialogueCharacter vale = valeWitness != null ? valeWitness : witness;
        PrepareInterview(4, valeReturnQuestions, vale, valeReturnOpeningLine, valeExitLabel);
    }

    private void PrepareInterview(int kind, List<QuestionEntry> data,
        DialogueCharacter speaker, string opening, string exitText)
    {
        if (sequence != null) StopCoroutine(sequence);
        valeMode = kind == 1;
        secretaryMode = kind == 2;
        if (!secretaryMode)
            secretaryFollowUpActive = false;
        evelynMode = kind == 3;
        valeReturnMode = kind == 4;
        activeQuestions = data != null ? data : new List<QuestionEntry>();
        activeWitness = speaker;
        activeOpeningLine = opening;
        activeExitLabel = exitText;
        sequence = StartCoroutine(RunInterview());
    }

    private IEnumerator RunInterview()
    {
        active = true;
        busy = false;
        asked = new bool[activeQuestions.Count];

        if (!string.IsNullOrEmpty(activeOpeningLine))
            yield return PlayLine(activeWitness, activeOpeningLine);

        ShowOptions();
        while (active)
            yield return null;

        HideOptions();
        yield return new WaitForSecondsRealtime(0.25f);
        sequence = null;
        if (onInterrogationComplete != null)
            onInterrogationComplete.Invoke();
        if (secretaryMode && onSecretaryComplete != null)
            onSecretaryComplete.Invoke();
    }

    private IEnumerator PlayLine(DialogueCharacter speaker, string text)
    {
        if (dialogue == null)
            yield break;

        DialogueLine line = new DialogueLine();
        line.speaker = speaker;
        line.text = text;
        dialogue.lines.Clear();
        dialogue.lines.Add(line);
        dialogue.StartDialogue();

        while (dialogue.IsActive && dialogue.IsTyping)
            yield return null;

        yield return new WaitForSecondsRealtime(lineHoldDuration);

        if (dialogue.IsActive)
            dialogue.Advance();

        while (dialogue.IsActive)
            yield return null;
    }

    private void ShowOptions()
    {
        ClearButtons();

        for (int i = 0; i < activeQuestions.Count; i++)
        {
            CreateOption(i);
        }

        if (optionsPanel != null)
            optionsPanel.SetActive(true);

        if (optionsGrid != null)
        {
            optionsGrid.sizeDelta = new Vector2(
                optionsGrid.sizeDelta.x,
                16f + generatedButtons.Count * (optionHeight + 6f));

            UnityEngine.UI.ScrollRect scrollRect = optionsGrid.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 1f;
        }

        if (exitButton != null)
        {
            Text label = exitButton.GetComponentInChildren<Text>();
            if (label != null)
                label.text = activeExitLabel;
        }

        FadeOptions(1f);
    }

    private void CreateOption(int index)
    {
        if (optionTemplate == null || optionsGrid == null)
            return;

        Button button = Instantiate(optionTemplate, optionsGrid);
        button.gameObject.SetActive(true);
        button.name = "Question_" + (index + 1);

        RectTransform rt = button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(-16f, optionHeight);
        rt.anchoredPosition = new Vector2(0f, -8f - generatedButtons.Count * (optionHeight + 6f));

        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.font = optionFont;
            label.color = optionTextColor;
            label.text = (index + 1).ToString("00") + "   " + activeQuestions[index].question;
            if (asked[index])
            {
                // Already-asked questions stay visible but are dimmed and
                // marked as asked so the player can see the full set.
                label.color = new Color(0.5f, 0.5f, 0.5f, 1f);
                label.text += " (asked)";
            }
        }

        if (asked[index])
            button.interactable = false;

        int chosen = index;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(delegate { Choose(chosen); });
        generatedButtons.Add(button);
    }

    private void ClearButtons()
    {
        for (int i = 0; i < generatedButtons.Count; i++)
        {
            if (generatedButtons[i] != null)
                Destroy(generatedButtons[i].gameObject);
        }
        generatedButtons.Clear();
    }

    /// <summary>Called by an option button.</summary>
    public void Choose(int index)
    {
        if (!active || busy || index < 0 || index >= activeQuestions.Count || asked[index])
            return;
        StartCoroutine(AskAndAnswer(index));
    }

    private IEnumerator AskAndAnswer(int index)
    {
        busy = true;
        asked[index] = true;
        HideOptions();
        yield return new WaitForSecondsRealtime(0.2f);

        yield return PlayLine(detective, activeQuestions[index].question);
        yield return PlayLine(activeWitness, activeQuestions[index].answer);

        busy = false;
        if (!active)
            yield break;

        bool allAsked = true;
        for (int i = 0; i < asked.Length; i++)
        {
            if (!asked[i])
            {
                allAsked = false;
                break;
            }
        }

        if (allAsked)
            End();
        else
            ShowOptions();
    }

    /// <summary>Called by the exit button.</summary>
    public void End()
    {
        if (!active)
            return;
        active = false;
        ClearButtons();
    }

    private void HideOptions()
    {
        if (optionsPanel == null)
            return;
        FadeOptions(0f);
    }

    private void FadeOptions(float target)
    {
        if (optionsGroup == null)
        {
            if (optionsPanel != null)
                optionsPanel.SetActive(target > 0f);
            return;
        }

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        float from = optionsGroup.alpha;
        float elapsed = 0f;
        const float duration = 0.22f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            optionsGroup.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        optionsGroup.alpha = target;
        if (target <= 0f && optionsPanel != null)
            optionsPanel.SetActive(false);
    }
}
