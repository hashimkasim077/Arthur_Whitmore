using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatic comic slideshow for FA1-FA7.
/// Shows each image for displayDuration seconds with smooth fade transitions.
/// Skip button jumps straight to the gameplay scene.
/// Attach to an empty GameObject in the Cutscene scene.
/// </summary>
public class ComicSlideshow : MonoBehaviour
{
    [Header("Slides (FA1-FA7 in order)")]
    [Tooltip("Assign FA1 to FA7 textures in order.")]
    public List<Texture2D> slides = new List<Texture2D>();

    [Header("UI References")]
    [Tooltip("RawImage that fills the screen and displays the comic panels.")]
    public RawImage displayImage;
    [Tooltip("Button that skips the entire cutscene.")]
    public Button skipButton;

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

    private void Awake()
    {
        if (displayImage != null)
        {
            fadeGroup = displayImage.GetComponent<CanvasGroup>();
            if (fadeGroup == null)
                fadeGroup = displayImage.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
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

    private void OnDestroy()
    {
        if (skipButton != null)
            skipButton.onClick.RemoveListener(SkipCutscene);
    }

    public void Play()
    {
        if (playRoutine != null)
            StopCoroutine(playRoutine);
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
            // Hold fully visible for 5 seconds
            yield return new WaitForSecondsRealtime(displayDuration);
            // Fade out (skip fade-out on last slide for a cleaner scene switch,
            // but keep it for consistent pacing)
            yield return Fade(1f, 0f, halfFade);
        }

        LoadGameplay();
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeGroup == null)
            yield break;

        float elapsed = 0f;
        fadeGroup.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        fadeGroup.alpha = to;
    }

    /// <summary>Called by the Skip button. Loads gameplay immediately.</summary>
    public void SkipCutscene()
    {
        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }
        LoadGameplay();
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
