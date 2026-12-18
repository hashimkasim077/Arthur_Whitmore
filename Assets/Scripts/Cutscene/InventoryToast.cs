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
        if (group == null || label == null)
            return;
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine(itemName));
    }

    private IEnumerator ShowRoutine(string itemName)
    {
        label.text = "Added to inventory: " + itemName;
        group.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / 0.25f);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(displayTime);

        elapsed = 0f;
        while (elapsed < 0.4f)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(elapsed / 0.4f);
            yield return null;
        }
        group.alpha = 0f;
        routine = null;
    }
}
