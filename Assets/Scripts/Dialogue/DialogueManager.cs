using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// One line of dialogue: who is speaking and what they say.
/// </summary>
[Serializable]
public class DialogueLine
{
    public DialogueCharacter speaker;
    [TextArea(2, 5)]
    public string text;
}

/// <summary>
/// Drives a bottom-screen dialogue box: speaker portrait, name and text update
/// automatically per line, with smooth panel, typewriter and continue-arrow animation.
/// Advance with Space / Enter / left-click.
/// </summary>
public class DialogueManager : MonoBehaviour
{
    [Header("Conversation")]
    public List<DialogueLine> lines = new List<DialogueLine>();
    [Tooltip("Start the conversation automatically when the scene begins.")]
    public bool playOnStart = true;
    public UnityEvent onDialogueComplete = new UnityEvent();

    [Header("UI References")]
    public CanvasGroup panelGroup;
    public RectTransform panelRect;
    public Image portraitFrame;
    public Image portraitImage;
    public Text nameText;
    public Text bodyText;
    public CanvasGroup continueArrow;

    [Header("Animation")]
    public float appearDuration = 0.35f;
    public float hideDuration = 0.25f;
    public float slideDistance = 36f;
    [Tooltip("Characters revealed per second by the typewriter.")]
    public float charactersPerSecond = 55f;
    public float arrowBobAmount = 6f;
    public float arrowBobSpeed = 3f;

    private int currentLine = -1;
    private Coroutine typeRoutine;
    private Coroutine panelRoutine;
    private Coroutine arrowRoutine;
    private string fullText = "";
    private bool typing;
    private bool visible;
    private float basePanelY;
    private float arrowBaseY;
    private float cooldown;

    /// <summary>True while the dialogue box is on screen.</summary>
    public bool IsActive { get { return visible; } }

    /// <summary>True while the current line is being typed out.</summary>
    public bool IsTyping { get { return typing; } }

    private void Awake()
    {
        if (panelRect != null)
            basePanelY = panelRect.anchoredPosition.y;

        if (panelGroup != null)
            panelGroup.alpha = 0f;

        if (continueArrow != null)
        {
            arrowBaseY = ((RectTransform)continueArrow.transform).anchoredPosition.y;
            continueArrow.alpha = 0f;
        }
    }

    private void Start()
    {
        if (playOnStart)
            StartDialogue();
    }

    private void OnDestroy()
    {
        if (typeRoutine != null) StopCoroutine(typeRoutine);
        if (panelRoutine != null) StopCoroutine(panelRoutine);
        if (arrowRoutine != null) StopCoroutine(arrowRoutine);
    }

    private void Update()
    {
        if (cooldown > 0f)
            cooldown -= Time.unscaledDeltaTime;

        // Gentle floating motion on the continue arrow.
        if (continueArrow != null && continueArrow.alpha > 0.01f)
        {
            RectTransform rt = (RectTransform)continueArrow.transform;
            Vector2 p = rt.anchoredPosition;
            p.y = arrowBaseY + Mathf.Sin(Time.unscaledTime * arrowBobSpeed) * arrowBobAmount;
            rt.anchoredPosition = p;
        }

        if (!visible)
            return;

        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            pressed = true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            pressed = true;
#else
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            pressed = true;
        if (Input.GetMouseButtonDown(0))
            pressed = true;
#endif
        if (pressed)
            Advance();
    }

    /// <summary>Begins (or restarts) the conversation from the first line.</summary>
    public void StartDialogue()
    {
        currentLine = -1;
        ShowPanel();
        NextLine();
    }

    /// <summary>Finishes typing the current line, or moves to the next one.</summary>
    public void Advance()
    {
        if (!visible || cooldown > 0f)
            return;

        if (typing)
        {
            if (typeRoutine != null) StopCoroutine(typeRoutine);
            if (bodyText != null) bodyText.text = fullText;
            typing = false;
            FadeArrow(1f);
            cooldown = 0.08f;
            return;
        }

        NextLine();
        cooldown = 0.15f;
    }

    private void NextLine()
    {
        currentLine++;
        if (currentLine >= lines.Count)
        {
            HidePanel();
            if (onDialogueComplete != null)
                onDialogueComplete.Invoke();
            return;
        }

        ShowLine(lines[currentLine]);
    }

    private void ShowLine(DialogueLine line)
    {
        if (line == null || line.speaker == null)
            return;

        if (nameText != null)
        {
            nameText.text = line.speaker.displayName;
            nameText.color = line.speaker.nameColor;
        }

        if (portraitImage != null)
        {
            portraitImage.sprite = line.speaker.portrait;
            portraitImage.enabled = line.speaker.portrait != null;
        }

        if (portraitFrame != null)
            portraitFrame.color = line.speaker.accentColor;

        fullText = line.text ?? "";
        if (bodyText != null)
            bodyText.text = "";

        FadeArrow(0f);
        typing = true;
        if (typeRoutine != null) StopCoroutine(typeRoutine);
        typeRoutine = StartCoroutine(TypeText());
    }

    private IEnumerator TypeText()
    {
        int count = 0;
        float interval = 1f / Mathf.Max(1f, charactersPerSecond);
        while (count < fullText.Length)
        {
            count++;
            if (bodyText != null)
                bodyText.text = fullText.Substring(0, count);
            yield return new WaitForSecondsRealtime(interval);
        }
        typing = false;
        FadeArrow(1f);
    }

    private void FadeArrow(float target)
    {
        if (continueArrow == null)
            return;
        if (arrowRoutine != null) StopCoroutine(arrowRoutine);
        arrowRoutine = StartCoroutine(FadeGroup(continueArrow, continueArrow.alpha, target, 0.18f));
    }

    private void ShowPanel()
    {
        visible = true;
        if (panelRoutine != null) StopCoroutine(panelRoutine);
        panelRoutine = StartCoroutine(AnimatePanel(
            0f, 1f,
            basePanelY - slideDistance, basePanelY,
            appearDuration));
    }

    private void HidePanel()
    {
        visible = false;
        if (typeRoutine != null) StopCoroutine(typeRoutine);
        typing = false;
        FadeArrow(0f);
        if (panelRoutine != null) StopCoroutine(panelRoutine);
        panelRoutine = StartCoroutine(AnimatePanel(
            panelGroup != null ? panelGroup.alpha : 0f, 0f,
            basePanelY, basePanelY - slideDistance,
            hideDuration));
    }

    private IEnumerator AnimatePanel(float fromAlpha, float toAlpha, float fromY, float toY, float duration)
    {
        float elapsed = 0f;
        if (panelGroup != null) panelGroup.alpha = fromAlpha;
        if (panelRect != null) panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, fromY);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
            t = t * t * (3f - 2f * t); // smoothstep
            if (panelGroup != null) panelGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            if (panelRect != null) panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, Mathf.Lerp(fromY, toY, t));
            yield return null;
        }

        if (panelGroup != null) panelGroup.alpha = toAlpha;
        if (panelRect != null) panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, toY);
    }

    private IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
    {
        float elapsed = 0f;
        group.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration)));
            yield return null;
        }
        group.alpha = to;
    }
}
