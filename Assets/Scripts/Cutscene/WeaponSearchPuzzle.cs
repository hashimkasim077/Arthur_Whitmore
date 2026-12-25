using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// The hidden spot in the store room. Searching slides the loose panel aside
/// to reveal the bloodstained Crowbar - case evidence only (never a tool).</summary>
public class WeaponSearchPuzzle : MonoBehaviour
{
    public RectTransform frameRect;
    public GameObject takeWeaponButton;
    public Texture2D weaponTexture;
    public Text feedback;
    public UnityEvent onCollected = new UnityEvent();

    private bool frameMoved;
    private bool animating;

    /// <summary>Called by the frame button.</summary>
    public void SearchFrame()
    {
        if (animating)
            return;
        if (ProgressionState.blackwood_weapon_found)
        {
            if (feedback != null) feedback.text = "Nothing more hidden here.";
            return;
        }
        if (frameMoved)
            return;
        frameMoved = true;
        StartCoroutine(SlideFrameRoutine());
    }

    private IEnumerator SlideFrameRoutine()
    {
        animating = true;
        Vector2 from = frameRect.anchoredPosition;
        Vector2 to = from + new Vector2(-210f, 10f);
        const float duration = 0.55f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            frameRect.anchoredPosition = Vector2.Lerp(from, to, eased);
            frameRect.localRotation = Quaternion.Euler(0f, 0f, 3f * eased);
            yield return null;
        }
        frameRect.anchoredPosition = to;
        animating = false;
        if (takeWeaponButton != null)
            takeWeaponButton.SetActive(true);
        if (feedback != null) feedback.text = "A bloodstained crowbar, hidden behind the panel.";
    }

    /// <summary>Called by the revealed weapon button.</summary>
    public void CollectWeapon()
    {
        if (!frameMoved || ProgressionState.blackwood_weapon_found)
            return;
        ProgressionState.blackwood_weapon_found = true;
        GameInventory.Add("Crowbar", "Crowbar", weaponTexture);
        if (takeWeaponButton != null)
            takeWeaponButton.SetActive(false);
        if (feedback != null) feedback.text = "Collected: Crowbar (evidence - do not use)";
        if (onCollected != null)
            onCollected.Invoke();
    }
}
