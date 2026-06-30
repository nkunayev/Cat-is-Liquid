using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DoorController : MonoBehaviour
{
    [Header("Door")]
    public Animator doorAnimator;
    public int requiredPins = 4;

    [Header("Passcode Settings")]
    [Tooltip("The 4-digit code the player is trying to reveal.")]
    public string[] secretCode = new string[4] { "5", "8", "2", "9" };
    private bool[] collectedSlots = new bool[4];

    [Header("Pin Progress HUD")]
    [Tooltip("Optional: assign a TMP text in scene. If empty, a HUD card is created automatically.")]
    public TMP_Text pinProgressText;
    public bool autoCreateHud = true;
    public Vector2 hudSize = new Vector2(260f, 86f);
    public Vector2 hudOffset = new Vector2(-24f, -22f);
    public Color hudBackgroundColor = new Color(0.08f, 0.1f, 0.16f, 0.82f);
    public Color hudAccentColor = new Color(0.38f, 0.9f, 0.78f, 1f);
    public Color hudCompleteColor = new Color(1f, 0.84f, 0.35f, 1f);

    private int currentActivePins = 0;
    private RectTransform hudCardRect;
    private Coroutine hudPulseRoutine;

    public int CurrentActivePins => currentActivePins;
    public bool HasRequiredPins => currentActivePins >= requiredPins;

    public bool IsPinSlotCollected(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < collectedSlots.Length && collectedSlots[slotIndex];
    }

    void Start()
    {
        EnsureHud();
        UpdatePinHud(false);
    }

    //accept the specific slot index that was found
    public void PinActivatedAtSlot(int slotIndex)
    {
        if (currentActivePins >= requiredPins) return;

        // Make sure the slot is valid and hasn't been collected yet
        if (slotIndex >= 0 && slotIndex < collectedSlots.Length && !collectedSlots[slotIndex])
        {
            collectedSlots[slotIndex] = true;
            currentActivePins++;

            /*if (doorAnimator != null)
            {
                doorAnimator.SetInteger("ActivePins", currentActivePins);
            }
            */

            UpdatePinHud(true);
            Debug.Log($"Pin at slot {slotIndex} activated! Total active: " + currentActivePins);
        }
    }

    void EnsureHud()
    {
        if (pinProgressText != null || !autoCreateHud) return;

        GameObject hudCanvasObject = new GameObject("PinHUDCanvas");
        Canvas hudCanvas = hudCanvasObject.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 30;

        CanvasScaler scaler = hudCanvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        hudCanvasObject.AddComponent<GraphicRaycaster>();

        GameObject cardObject = new GameObject("PinProgressCard");
        cardObject.transform.SetParent(hudCanvasObject.transform, false);
        hudCardRect = cardObject.AddComponent<RectTransform>();
        hudCardRect.anchorMin = new Vector2(1f, 1f);
        hudCardRect.anchorMax = new Vector2(1f, 1f);
        hudCardRect.pivot = new Vector2(1f, 1f);
        hudCardRect.sizeDelta = hudSize;
        hudCardRect.anchoredPosition = hudOffset;

        Image hudCardImage = cardObject.AddComponent<Image>();
        hudCardImage.color = hudBackgroundColor;

        float textWidth = Mathf.Max(100f, hudSize.x - 36f);
        CreateTmpLabel(
            cardObject.transform,
            "PinLabel",
            "ACCESS CODE", // Changed label slightly
            new Vector2(18f, -12f),
            new Vector2(textWidth, 26f),
            20f,
            TextAlignmentOptions.TopLeft
        );
        pinProgressText = CreateTmpLabel(
            cardObject.transform,
            "PinValue",
            "_ _ _ _", // Starts completely blank
            new Vector2(18f, -38f),
            new Vector2(textWidth, 40f),
            34f,
            TextAlignmentOptions.MidlineLeft
        );
        pinProgressText.fontStyle = FontStyles.Bold;
        pinProgressText.color = hudAccentColor;
    }

    TMP_Text CreateTmpLabel(Transform parent, string objectName, string text, Vector2 anchoredPos, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
    }

    void UpdatePinHud(bool animate)
    {
        if (pinProgressText == null) return;

        // Build the display string based on what slots are collected
        string currentDisplay = "";
        for (int i = 0; i < collectedSlots.Length; i++)
        {
            if (collectedSlots[i])
            {
                currentDisplay += secretCode[i] + " ";
            }
            else
            {
                currentDisplay += "_ ";
            }
        }

        pinProgressText.text = currentDisplay.Trim();
        pinProgressText.color = currentActivePins >= requiredPins ? hudCompleteColor : hudAccentColor;

        if (animate && gameObject.activeInHierarchy)
        {
            if (hudPulseRoutine != null) StopCoroutine(hudPulseRoutine);
            hudPulseRoutine = StartCoroutine(PulseHud());
        }
    }

    IEnumerator PulseHud()
    {
        if (hudCardRect == null) yield break;

        Vector3 baseScale = Vector3.one;
        Vector3 peakScale = Vector3.one * 1.08f;
        float elapsed = 0f;
        float duration = 0.12f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            hudCardRect.localScale = Vector3.Lerp(baseScale, peakScale, t);
            yield return null;
        }

        elapsed = 0f;
        duration = 0.18f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            hudCardRect.localScale = Vector3.Lerp(peakScale, baseScale, t);
            yield return null;
        }

        hudCardRect.localScale = baseScale;
        hudPulseRoutine = null;
    }

    public void OpenDoorFromKeypad()
    {
        if (doorAnimator != null)
        {
            doorAnimator.SetInteger("ActivePins", 4); 
        }
        Debug.Log("Passcode Accepted: Door is opening!");
    }
}
