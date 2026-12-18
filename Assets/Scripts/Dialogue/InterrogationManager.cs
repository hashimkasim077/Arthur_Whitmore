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

    /// <summary>True while the interview is running.</summary>
    public bool IsActive { get { return active; } }

    private void Awake()
    {
        EnsureDefaultQuestions();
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
            "Has he ever disappeared without warning before?",
            "Have you noticed any unusual behaviour from him recently?",
            "You mentioned Tuesday morning. At precisely what hour did he leave?",
            "Where was this business meeting supposed to take place?",
            "Did he tell you whom he intended to meet?",
            "Was he carrying anything unusual when he left?",
            "Did he take his usual belongings, or did he leave something important behind?",
            "Did your husband have any enemies, madam?",
            "Was he involved in any disputes or disagreements recently?",
            "Did anyone threaten him, directly or otherwise?",
            "Was there anyone he particularly feared?",
            "Forgive my bluntness, Mrs O'Rourke, but were relations between you and your husband cordial?",
            "Did you quarrel before his departure?",
            "Was there anything troubling him lately?",
            "Did he receive any strange letters or visitors in the days before he vanished?",
            "You said something peculiar occurred. What exactly do you mean?",
            "Did you discover anything missing from your home?",
            "Has anyone contacted you since his disappearance?",
            "Have you received any letters, telegrams, or messages concerning your husband?"
        };
        string[] a =
        {
            "He is a quiet, hardworking and generally kind man, though he can be rather secretive at times.",
            "He is forty-two years old and works as a businessman.",
            "No, he has never disappeared like this before. He has always returned home.",
            "Yes, he had become nervous and distracted. He often seemed lost in thought.",
            "He left at approximately nine o'clock in the morning.",
            "It was supposed to take place at a private office near the town centre.",
            "No, he did not mention the person's name.",
            "He carried his usual leather briefcase and a small black notebook.",
            "He took his coat, hat and pocket watch but strangely left his favourite walking stick behind.",
            "He was not a man who made enemies easily, but he had disagreements with some business associates.",
            "Yes, he had a serious disagreement over money with a business partner.",
            "I cannot say for certain, but he once told me that someone had been watching him.",
            "He seemed uncomfortable whenever the name Mr. Blackwood was mentioned.",
            "Yes, our marriage was generally happy, although recently he had become distant and withdrawn.",
            "Yes, we had a small disagreement the evening before he left because he refused to tell me where he was going.",
            "Yes, he appeared deeply troubled by something, but he never explained what it was.",
            "Yes, he received a strange letter two days before his disappearance and immediately burned it in the fireplace.",
            "I found his study in complete disorder the following morning. His papers were scattered everywhere.",
            "Yes, his small silver key, which he usually kept in his desk drawer, was missing.",
            "No one has contacted me directly, but I noticed a strange man standing outside our house twice.",
            "Yes, yesterday I received an unsigned letter containing the words: 'Your husband knows too much. Do not look for him.'"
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
            new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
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

        int visible = -1;
        for (int i = 0; i < questions.Count; i++)
        {
            if (asked[i])
                continue;
            visible++;
            if (visible == slot)
            {
                Choose(i);
                break;
            }
        }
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

    /// <summary>Starts (or restarts) the interview.</summary>
    public void Begin()
    {
        if (sequence != null) StopCoroutine(sequence);
        sequence = StartCoroutine(RunInterview());
    }

    private IEnumerator RunInterview()
    {
        active = true;
        busy = false;
        asked = new bool[questions.Count];

        if (!string.IsNullOrEmpty(openingLine))
            yield return PlayLine(witness, openingLine);

        ShowOptions();
        while (active)
            yield return null;

        HideOptions();
        yield return new WaitForSecondsRealtime(0.25f);
        sequence = null;
        if (onInterrogationComplete != null)
            onInterrogationComplete.Invoke();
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

        for (int i = 0; i < questions.Count; i++)
        {
            if (asked[i])
                continue;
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
                label.text = exitLabel;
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
            label.text = (index + 1).ToString("00") + "   " + questions[index].question;
        }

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
        if (!active || busy || index < 0 || index >= questions.Count || asked[index])
            return;
        StartCoroutine(AskAndAnswer(index));
    }

    private IEnumerator AskAndAnswer(int index)
    {
        busy = true;
        asked[index] = true;
        HideOptions();
        yield return new WaitForSecondsRealtime(0.2f);

        yield return PlayLine(detective, questions[index].question);
        yield return PlayLine(witness, questions[index].answer);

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
