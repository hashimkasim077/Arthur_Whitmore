using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows a short toast whenever an item is added to the inventory.</summary>
public class InventoryToast : MonoBehaviour
{
    public CanvasGroup group;
    public Text label;
    public float displayTime = 2.5f;

    private Coroutine routine;

    private void Awake()
    {
        if (group != null) group.alpha = 0f;
    }

    private void OnEnable()
    {
        GameInventory.ItemAdded += Show;
    }

    private void OnDisable()
    {
        GameInventory.ItemAdded -= Show;
    }

    private void Show(string itemName)
    {
        ShowText("Added to inventory: " + itemName);
    }

    /// <summary>Shows an arbitrary message through the same toast.</summary>
    public void ShowMessage(string message)
    {
        ShowText(message);
    }

    /// <summary>Shows the front of a riddle, then its answer.</summary>
    public void ShowRiddle(string front, string back)
    {
        if (group == null || label == null)
            return;
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(RiddleRoutine(front, back));
    }

    private void ShowText(string message)
    {
        if (group == null || label == null)
            return;
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine(message, displayTime));
    }

    private IEnumerator RiddleRoutine(string front, string back)
    {
        yield return ShowRoutine(front, displayTime);
        yield return ShowRoutine(back, displayTime);
        routine = null;
    }

    private IEnumerator ShowRoutine(string message, float hold)
    {
        label.text = message;
        group.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / 0.25f);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(hold);

        elapsed = 0f;
        while (elapsed < 0.4f)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(elapsed / 0.4f);
            yield return null;
        }
        group.alpha = 0f;
    }
}
