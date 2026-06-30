using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CreditsRollController : MonoBehaviour
{
    [Header("Title")]
    public string titleText = "CAT IS LIQUID";
    public float titleFontSize = 44f;
    public Vector2 titleSize = new Vector2(920f, 120f);
    public float titleY = 118f;
    public Color titleColor = new Color(0.86f, 0.97f, 1f, 1f);
    public Color titleAccentColor = new Color(0.47f, 0.93f, 0.88f, 1f);
    public Color titleOutlineColor = new Color(0.03f, 0.12f, 0.16f, 0.95f);

    [Header("Credits Layout")]
    public Vector2 viewportSize = new Vector2(760f, 180f);
    public Vector2 viewportPosition = new Vector2(0f, -6f);
    public float bodyFontSize = 20f;
    public float lineSpacing = 6f;

    [Header("Style")]
    public Color bodyColor = new Color(0.88f, 0.98f, 1f, 1f);
    public Color bodyOutlineColor = new Color(0.03f, 0.12f, 0.16f, 0.9f);

    [Header("Animation")]
    public float preRollDelay = 0.3f;
    public float rollDuration = 22f;

    [Header("Buttons")]
    public Vector2 buttonSize = new Vector2(160f, 30f);
    public float buttonGap = 22f;
    public float buttonY = -132f;
    public float buttonFontSize = 20f;
    public Color buttonColor = new Color(0.42f, 0.84f, 0.87f, 1f);
    public Color buttonTextColor = Color.black;
    public string replayLabel = "Replay";
    public string quitLabel = "Quit";

    [TextArea(10, 40)]
    public string creditsText =
        "cs426 - Video Game Design and Development\n\n" +
        "Team : Cat is Liquid\n\n" +
        "Produced by:\n" +
        "Tiff Li\n" +
        "Yebeen Seo\n" +
        "Nurali Kunayev\n\n" +
        "Assets and Sounds (Unity Asset Store)\n" +
        "- 3D Laboratory Environment with Appratus\n" +
        "- Small Kit 3D Stylized Petshop Asset (Bublisher)\n" +
        "- Free_cat (Ladymito)\n" +
        "- Keys (Gabies_Assets)\n" +
        "- Low-Fi Sci-Fi Starter Pack (ULTRA FORGE STUDIO)\n" +
        "- HALFTONE SFX PACK LITE (VOiD1 Gaming)\n" +
        "- WaterVFX\n" +
        "- FreeLabAssets";

    [Header("Runtime Style Copy")]
    public bool copyStyleFromExistingMenuButtons = true;

    GameObject rootObject;
    Sprite templateButtonSprite;
    Image.Type templateButtonImageType = Image.Type.Simple;
    Color templateButtonImageColor = Color.white;
    ColorBlock templateButtonColors;
    bool hasTemplateButtonStyle;

    public void Begin(
        Canvas targetCanvas,
        TMP_FontAsset fontOverride = null,
        UnityAction onReplay = null,
        UnityAction onQuit = null
    )
    {
        if (targetCanvas == null)
        {
            return;
        }

        CreateCreditsUI(targetCanvas, fontOverride, onReplay, onQuit);
    }

    void CreateCreditsUI(Canvas canvas, TMP_FontAsset fontOverride, UnityAction onReplay, UnityAction onQuit)
    {
        if (rootObject != null)
        {
            Destroy(rootObject);
        }

        rootObject = new GameObject("CreditsRollRoot");
        rootObject.transform.SetParent(canvas.transform, false);
        RectTransform rootRect = rootObject.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 0f);
        rootRect.anchorMax = new Vector2(1f, 1f);
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        TMP_FontAsset chosenFont = ResolveFont(fontOverride);
        CacheTemplateButtonStyle();

        CreateTitle(rootObject.transform, chosenFont);
        CreateScrollingCredits(rootObject.transform, chosenFont);
        CreateButtons(rootObject.transform, chosenFont, onReplay, onQuit);
    }

    void CreateTitle(Transform parent, TMP_FontAsset chosenFont)
    {
        GameObject titleObject = new GameObject("CreditsTitle");
        titleObject.transform.SetParent(parent, false);
        RectTransform titleRect = titleObject.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = titleSize;
        titleRect.anchoredPosition = new Vector2(0f, titleY);

        TextMeshProUGUI titleTmp = titleObject.AddComponent<TextMeshProUGUI>();
        titleTmp.font = chosenFont;
        titleTmp.text = titleText;
        titleTmp.fontSize = titleFontSize;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
        titleTmp.overflowMode = TextOverflowModes.Overflow;
        titleTmp.characterSpacing = 3.5f;
        titleTmp.color = titleColor;
        titleTmp.enableVertexGradient = true;
        titleTmp.colorGradient = new VertexGradient(titleAccentColor, titleColor, titleColor, titleAccentColor);
        titleTmp.outlineWidth = 0.18f;
        titleTmp.outlineColor = titleOutlineColor;
        titleTmp.raycastTarget = false;
    }

    void CreateScrollingCredits(Transform parent, TMP_FontAsset chosenFont)
    {
        GameObject viewportObject = new GameObject("CreditsViewport");
        viewportObject.transform.SetParent(parent, false);
        RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
        viewportRect.anchorMin = new Vector2(0.5f, 0.5f);
        viewportRect.anchorMax = new Vector2(0.5f, 0.5f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.sizeDelta = viewportSize;
        viewportRect.anchoredPosition = viewportPosition;
        viewportObject.AddComponent<RectMask2D>();

        GameObject textObject = new GameObject("CreditsText");
        textObject.transform.SetParent(viewportObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 1f);
        textRect.anchorMax = new Vector2(0.5f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.sizeDelta = new Vector2(viewportSize.x - 24f, 1400f);

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.font = chosenFont;
        tmp.text = creditsText;
        tmp.fontSize = bodyFontSize;
        tmp.fontStyle = FontStyles.Normal;
        tmp.color = bodyColor;
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Top;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.lineSpacing = lineSpacing;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.outlineWidth = 0.16f;
        tmp.outlineColor = bodyOutlineColor;
        tmp.raycastTarget = false;
        tmp.ForceMeshUpdate();

        float contentHeight = Mathf.Max(tmp.preferredHeight + 64f, 320f);
        textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, contentHeight);

        StartCoroutine(AutoScroll(textRect, viewportSize.y, contentHeight));
    }

    void CreateButtons(Transform parent, TMP_FontAsset chosenFont, UnityAction onReplay, UnityAction onQuit)
    {
        CreateButton(parent, "ReplayButton", replayLabel, new Vector2(-(buttonSize.x * 0.5f + buttonGap * 0.5f), buttonY), chosenFont, onReplay);
        CreateButton(parent, "QuitButton", quitLabel, new Vector2(buttonSize.x * 0.5f + buttonGap * 0.5f, buttonY), chosenFont, onQuit);
    }

    void CreateButton(Transform parent, string objectName, string label, Vector2 anchoredPosition, TMP_FontAsset chosenFont, UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);
        RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = buttonSize;
        buttonRect.anchoredPosition = anchoredPosition;

        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = buttonColor;

        Button button = buttonObject.AddComponent<Button>();
        ApplyButtonVisualStyle(button, buttonImage);
        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        GameObject textObject = new GameObject("Label");
        textObject.transform.SetParent(buttonObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.font = chosenFont;
        tmp.text = label;
        tmp.fontSize = buttonFontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.color = buttonTextColor;
        tmp.raycastTarget = false;
    }

    void CacheTemplateButtonStyle()
    {
        if (!copyStyleFromExistingMenuButtons)
        {
            return;
        }

        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button b = buttons[i];
            if (b == null || b.gameObject.name == "ReplayButton" || b.gameObject.name == "QuitButton")
            {
                continue;
            }

            string n = b.gameObject.name.ToLowerInvariant();
            if (!n.Contains("start") && !n.Contains("resume") && !n.Contains("menu") && !n.Contains("instruction") && !n.Contains("quit"))
            {
                continue;
            }

            Image img = b.targetGraphic as Image;
            if (img == null)
            {
                img = b.GetComponent<Image>();
            }
            if (img == null)
            {
                continue;
            }

            templateButtonSprite = img.sprite;
            templateButtonImageType = img.type;
            templateButtonImageColor = img.color;
            templateButtonColors = b.colors;
            hasTemplateButtonStyle = true;
            return;
        }
    }

    void ApplyButtonVisualStyle(Button button, Image buttonImage)
    {
        if (hasTemplateButtonStyle && templateButtonSprite != null)
        {
            buttonImage.sprite = templateButtonSprite;
            buttonImage.type = templateButtonImageType;
            buttonImage.color = templateButtonImageColor;
            button.targetGraphic = buttonImage;
            button.colors = templateButtonColors;
            return;
        }

        buttonImage.color = buttonColor;
        buttonImage.type = Image.Type.Sliced;
        ColorBlock cb = button.colors;
        cb.normalColor = buttonColor;
        cb.highlightedColor = new Color(buttonColor.r * 1.05f, buttonColor.g * 1.05f, buttonColor.b * 1.05f, 1f);
        cb.pressedColor = new Color(buttonColor.r * 0.9f, buttonColor.g * 0.9f, buttonColor.b * 0.9f, 1f);
        cb.selectedColor = cb.highlightedColor;
        cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f);
        button.colors = cb;
    }

    TMP_FontAsset ResolveFont(TMP_FontAsset overrideFont)
    {
        if (overrideFont != null)
        {
            return overrideFont;
        }

        TMP_FontAsset f = TMP_Settings.defaultFontAsset;
        if (f == null)
        {
            f = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }
        return f;
    }

    IEnumerator AutoScroll(RectTransform textRect, float viewHeight, float contentHeight)
    {
        // With pivot at top, start just below the masked viewport.
        textRect.anchoredPosition = new Vector2(0f, -viewHeight * 0.5f - 20f);
        if (preRollDelay > 0f)
        {
            yield return new WaitForSeconds(preRollDelay);
        }

        float fromY = -viewHeight * 0.5f - 20f;
        float toY = contentHeight + viewHeight * 0.5f + 30f;
        float elapsed = 0f;
        float duration = Mathf.Max(3f, rollDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float y = Mathf.Lerp(fromY, toY, t);
            textRect.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }

        textRect.anchoredPosition = new Vector2(0f, toY);
    }
}
