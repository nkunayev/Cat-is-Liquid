using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MenuManager : MonoBehaviour
{   
    [Header("Panels")]
    public GameObject settingsPanel;

    [Header("Volume")]
    public Slider volumeSlider;
    public TextMeshProUGUI volumeText;

    [Header("Opening Content")]
    [TextArea] public string openingStory =
        "A highly intelligent cat is trapped inside a research lab.\n" +
        "When the lab is temporarily empty, the cat makes a risky escape attempt.\n" +
        "Switch between solid and liquid form to slip through obstacles and reach the exit.";

    [Header("Typography / Style")]
    public TMP_FontAsset fontOverride;
    public bool applyBoldTypography = true;
    public float titleFontSize = 44f;
    public float storyFontSize = 15f;
    public float buttonFontSize = 20f;
    public float buttonCharacterSpacing = 1.2f;
    public Color titleColor = new Color(0.86f, 0.97f, 1f, 1f);
    public Color titleAccentColor = new Color(0.47f, 0.93f, 0.88f, 1f);
    public Color storyColor = new Color(0.9f, 0.95f, 1f, 1f);
    public Color buttonTextColor = Color.black;
    public string instructionButtonLabel = "Settings";
    public Vector2 buttonSize = new Vector2(160f, 30f);
    public float startButtonY = -146f;
    public float storyToButtonsGap = 20f;
    public float buttonVerticalGap = 36f;

    [Header("Opening Icon")]
    public Sprite menuCatSprite;
    public Texture2D menuCatTexture;
    public string menuCatIconResourcePath = "UI/Cat_Icon";
    public Vector2 menuCatIconSize = new Vector2(146f, 146f);
    public Vector2 menuCatIconAnchoredPosition = new Vector2(200f, 112f);
    public bool placeCatNextToButtons = true;
    public bool menuCatLeftOfButtons = true;
    public Vector2 menuCatButtonOffset = new Vector2(0f, -18f);
    public float menuCatGapFromButton = -35f;
    public float menuCatRuntimeRightNudge = 35f;
    public float menuCatClearanceFromButtons = 2f;
    public Color menuCatIconTint = new Color(1f, 1f, 1f, 0.95f);

    [Header("Runtime Layout Stabilizer")]
    public int openingUiReapplyFrames = 3;

    [Header("Credits Mode")]
    public bool hideButtonsInCredits = true;
    public float creditsStartDelay = 0.2f;

    [Header("Optional Direct References")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI storyText;
    public TextMeshProUGUI startButtonText;
    public TextMeshProUGUI quitButtonText;
    public TextMeshProUGUI instructionButtonText;
    public TextMeshProUGUI backButtonText;
    public TextMeshProUGUI volumeLabelText;

    public AudioSource uiSource;
    public AudioClip clickSound;
    public AudioClip backSound;
    int openingUiReapplyCounter;
    bool isCreditsMode;
    bool settingsPanelOpen;

    //Start
    void Start()
    {
        SetMenuCursorState();
        float savedVolume = PlayerPrefs.GetFloat("GameVolume", 1.0f);
        AudioListener.volume = savedVolume;

        if (volumeSlider != null)
            volumeSlider.value = savedVolume;

        if (volumeText != null)
            volumeText.text = (savedVolume * 100).ToString("0") + "%";

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        isCreditsMode = EndingFlowState.ConsumeCreditsFlag();
        ApplyOpeningUi();
        openingUiReapplyCounter = isCreditsMode ? 0 : Mathf.Max(0, openingUiReapplyFrames);

        if (isCreditsMode)
        {
            ActivateCreditsMode();
        }
    }

    void LateUpdate()
    {
        if (openingUiReapplyCounter <= 0)
        {
            return;
        }

        ApplyOpeningUi();
        openingUiReapplyCounter--;
    }

    void SetMenuCursorState()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    //sound for buttons
    public void PlayClickSound()
    {
        if (uiSource != null && clickSound != null)
        {
            uiSource.PlayOneShot(clickSound);
        }
    }

    public void PlayBackSound()
    {
        if (uiSource != null && backSound != null)
        {
            uiSource.PlayOneShot(backSound);
        }
    }

    //Start game
    public void PlayGame()
    {
        if (isCreditsMode)
        {
            return;
        }

        PlayClickSound();
        Time.timeScale = 1f;
        LaunchFlowGuard.MarkStartedFromMenu();
        SceneManager.LoadScene(1);
    }

    //Close game
    public void QuitGame()
    {
        if (isCreditsMode)
        {
            Application.Quit();
            return;
        }

        PlayBackSound();
        Application.Quit();
        Debug.Log("Quit Button Pressed!");
    }

    //Setting
    public void OpenSettings()
    {
        if (isCreditsMode)
        {
            return;
        }

        PlayClickSound();
        settingsPanelOpen = true;
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }

        SetMainOpeningVisuals(false);
    }

    public void CloseSettings()
    {
        PlayBackSound();
        settingsPanelOpen = false;
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        SetMainOpeningVisuals(true);
        ApplyOpeningUi();
    }

    public void OnSliderChanged(float value)
    {
        PlayerPrefs.SetFloat("GameVolume", value);
        AudioListener.volume = value;
        if (volumeText != null)
        {
            volumeText.text = (value * 100).ToString("0") + "%";
        }
    }

    void ApplyOpeningUi()
    {
        TMP_FontAsset chosenFont = fontOverride != null ? fontOverride : TMP_Settings.defaultFontAsset;
        AutoBindTextTargets();

        EnsureStoryText(chosenFont);

        ApplyTextStyle(titleText, chosenFont, titleFontSize, titleColor, true, 3.5f);
        ApplyTextStyle(storyText, chosenFont, storyFontSize, storyColor, false, 0f);
        ApplyTextStyle(startButtonText, chosenFont, buttonFontSize, buttonTextColor, true, buttonCharacterSpacing);
        ApplyTextStyle(quitButtonText, chosenFont, buttonFontSize, buttonTextColor, true, buttonCharacterSpacing);
        ApplyTextStyle(instructionButtonText, chosenFont, buttonFontSize, buttonTextColor, true, buttonCharacterSpacing);
        ApplyTextStyle(backButtonText, chosenFont, buttonFontSize, buttonTextColor, true, buttonCharacterSpacing);
        ApplyTextStyle(volumeLabelText, chosenFont, buttonFontSize, storyColor, true, 0.2f);

        NormalizeTitleLayout();
        NormalizeStoryLayout();
        if (!settingsPanelOpen)
        {
            NormalizeButtonLayout();
            EnsureMenuCatIcon();
        }

        if (instructionButtonText != null)
        {
            instructionButtonText.text = instructionButtonLabel;
        }
    }

    void EnsureStoryText(TMP_FontAsset chosenFont)
    {
        if (storyText != null)
        {
            storyText.text = openingStory;
            storyText.raycastTarget = false;
            NormalizeStoryLayout();
            return;
        }

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null || canvas.gameObject.scene != gameObject.scene)
        {
            return;
        }

        Transform existing = canvas.transform.Find("OpeningStoryText");
        GameObject storyObject = existing != null ? existing.gameObject : new GameObject("OpeningStoryText");

        if (existing == null)
        {
            storyObject.transform.SetParent(canvas.transform, false);
        }

        RectTransform rect = storyObject.GetComponent<RectTransform>();
        if (rect == null)
        {
            rect = storyObject.AddComponent<RectTransform>();
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(780f, 120f);
        rect.anchoredPosition = new Vector2(0f, 18f);

        TextMeshProUGUI storyTmp = storyObject.GetComponent<TextMeshProUGUI>();
        if (storyTmp == null)
        {
            storyTmp = storyObject.AddComponent<TextMeshProUGUI>();
        }

        if (chosenFont != null)
        {
            storyTmp.font = chosenFont;
        }

        storyTmp.text = openingStory;
        storyTmp.fontSize = storyFontSize;
        storyTmp.color = storyColor;
        storyTmp.alignment = TextAlignmentOptions.Center;
        storyTmp.textWrappingMode = TextWrappingModes.Normal;
        storyTmp.overflowMode = TextOverflowModes.Overflow;
        storyTmp.fontStyle = FontStyles.Normal;
        storyTmp.raycastTarget = false;
        storyTmp.lineSpacing = 8f;
        storyText = storyTmp;
    }

    void AutoBindTextTargets()
    {
        TextMeshProUGUI[] texts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TextMeshProUGUI tmp in texts)
        {
            if (tmp == null || tmp.gameObject.scene != gameObject.scene)
            {
                continue;
            }

            string lower = tmp.text.Trim().ToLowerInvariant();

            if (titleText == null && lower == "cat is liquid")
            {
                titleText = tmp;
                continue;
            }

            if (startButtonText == null && lower == "start")
            {
                startButtonText = tmp;
                continue;
            }

            if (quitButtonText == null && lower == "quit")
            {
                quitButtonText = tmp;
                continue;
            }

            if (instructionButtonText == null && (lower == "settings" || lower == "instruction"))
            {
                instructionButtonText = tmp;
                continue;
            }

            if (backButtonText == null && lower == "back")
            {
                backButtonText = tmp;
                continue;
            }

            if (volumeLabelText == null && lower.StartsWith("volume"))
            {
                volumeLabelText = tmp;
            }
        }
    }

    void SetMainOpeningVisuals(bool visible)
    {
        if (titleText != null)
        {
            titleText.gameObject.SetActive(visible);
        }

        if (storyText != null)
        {
            storyText.gameObject.SetActive(visible);
        }

        SetButtonActive(startButtonText, visible);
        SetButtonActive(instructionButtonText, visible);
        SetButtonActive(quitButtonText, visible);

        GameObject icon = GameObject.Find("MenuCatIcon");
        if (icon != null)
        {
            icon.SetActive(visible);
        }
    }

    void ApplyTextStyle(
        TextMeshProUGUI tmp,
        TMP_FontAsset font,
        float size,
        Color color,
        bool bold,
        float characterSpacing
    )
    {
        if (tmp == null)
        {
            return;
        }

        if (font != null)
        {
            tmp.font = font;
        }

        tmp.fontSize = size;
        tmp.color = color;
        tmp.characterSpacing = characterSpacing;
        tmp.fontStyle = bold && applyBoldTypography ? FontStyles.Bold : FontStyles.Normal;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
    }

    void NormalizeTitleLayout()
    {
        if (titleText == null)
        {
            return;
        }

        RectTransform titleRect = titleText.rectTransform;
        if (titleRect == null)
        {
            return;
        }

        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(920f, 120f);
        titleRect.anchoredPosition = new Vector2(0f, 118f);
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.overflowMode = TextOverflowModes.Overflow;
        titleText.enableVertexGradient = true;
        titleText.colorGradient = new VertexGradient(titleAccentColor, titleColor, titleColor, titleAccentColor);
        titleText.outlineWidth = 0.18f;
        titleText.outlineColor = new Color(0.03f, 0.12f, 0.16f, 0.95f);
        titleText.text = "<b>CAT IS LIQUID</b>";
    }

    void NormalizeStoryLayout()
    {
        if (storyText == null)
        {
            return;
        }

        RectTransform storyRect = storyText.rectTransform;
        if (storyRect == null)
        {
            return;
        }

        storyRect.anchorMin = new Vector2(0.5f, 0.5f);
        storyRect.anchorMax = new Vector2(0.5f, 0.5f);
        storyRect.pivot = new Vector2(0.5f, 0.5f);
        storyRect.sizeDelta = new Vector2(820f, 136f);
        storyRect.anchoredPosition = new Vector2(0f, 34f);
        storyText.alignment = TextAlignmentOptions.Center;
        storyText.textWrappingMode = TextWrappingModes.Normal;
        storyText.overflowMode = TextOverflowModes.Overflow;
        storyText.lineSpacing = 7f;
    }

    void NormalizeButtonLayout()
    {
        RectTransform startRect = GetButtonRectFromText(startButtonText);
        RectTransform instructionRect = GetButtonRectFromText(instructionButtonText);
        RectTransform quitRect = GetButtonRectFromText(quitButtonText);
        float startY = GetComputedStartButtonY();

        // If buttons share a shifted container, reset the container's horizontal drift first.
        RectTransform buttonContainer = startRect != null ? startRect.parent as RectTransform : null;
        if (buttonContainer != null)
        {
            VerticalLayoutGroup layoutGroup = buttonContainer.GetComponent<VerticalLayoutGroup>();
            if (layoutGroup != null)
            {
                layoutGroup.enabled = false;
            }

            LayoutGroup genericLayout = buttonContainer.GetComponent<LayoutGroup>();
            if (genericLayout != null)
            {
                genericLayout.enabled = false;
            }

            Vector2 containerPos = buttonContainer.anchoredPosition;
            buttonContainer.anchoredPosition = new Vector2(0f, containerPos.y);
            buttonContainer.localScale = Vector3.one;
        }

        if (startRect != null)
        {
            ForceButtonRect(startRect, startY);
        }

        if (instructionRect != null)
        {
            ForceButtonRect(instructionRect, startY - buttonVerticalGap);
        }

        if (quitRect != null)
        {
            ForceButtonRect(quitRect, startY - (buttonVerticalGap * 2f));
        }
    }

    float GetComputedStartButtonY()
    {
        float startY = startButtonY;
        if (storyText != null)
        {
            RectTransform storyRect = storyText.rectTransform;
            // Story block bottom edge -> place first button right below it for stable layout.
            startY = storyRect.anchoredPosition.y - (storyRect.sizeDelta.y * 0.5f) - storyToButtonsGap;
        }
        return startY;
    }

    RectTransform GetButtonRectFromText(TextMeshProUGUI label)
    {
        if (label == null)
        {
            return null;
        }

        RectTransform labelRect = label.rectTransform;
        if (labelRect == null)
        {
            return null;
        }

        // Button text is typically a child of the actual button rect.
        if (labelRect.parent is RectTransform parentRect)
        {
            return parentRect;
        }

        return labelRect;
    }

    void ForceButtonRect(RectTransform rect, float y)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = buttonSize;
        rect.anchoredPosition = new Vector2(0f, y);
    }

    void EnsureMenuCatIcon()
    {
        Canvas canvas = null;
        if (titleText != null)
        {
            canvas = titleText.canvas;
        }
        if (canvas == null)
        {
            canvas = Object.FindFirstObjectByType<Canvas>();
        }
        if (canvas == null || canvas.gameObject.scene != gameObject.scene)
        {
            return;
        }

        Sprite catSprite = menuCatSprite;
        if (catSprite == null)
        {
            catSprite = Resources.Load<Sprite>(menuCatIconResourcePath);
        }
        if (catSprite == null)
        {
            catSprite = Resources.Load<Sprite>("Cat_Icon");
        }
        if (catSprite == null)
        {
            catSprite = Resources.Load<Sprite>("UI/cat_icon");
        }
        if (catSprite == null)
        {
            Texture2D catTexture = menuCatTexture != null ? menuCatTexture : Resources.Load<Texture2D>(menuCatIconResourcePath);
            if (catTexture != null)
            {
                catSprite = Sprite.Create(
                    catTexture,
                    new Rect(0f, 0f, catTexture.width, catTexture.height),
                    new Vector2(0.5f, 0.5f),
                    100f
                );
            }
        }
#if UNITY_EDITOR
        // Editor fallback: load directly from asset path in case Resources import is stale.
        if (catSprite == null)
        {
            catSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/Cat_Icon.png");
        }
        if (catSprite == null)
        {
            Texture2D editorTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/Cat_Icon.png");
            if (editorTex != null)
            {
                catSprite = Sprite.Create(
                    editorTex,
                    new Rect(0f, 0f, editorTex.width, editorTex.height),
                    new Vector2(0.5f, 0.5f),
                    100f
                );
            }
        }
#endif
        if (catSprite == null)
        {
            Debug.LogWarning("MenuManager: Could not load cat icon. Assign Menu Cat Sprite in inspector or verify Assets/Resources/UI/Cat_Icon.png");
            return;
        }

        Transform existingOnTarget = canvas.transform.Find("MenuCatIcon");
        Transform existingAnywhere = null;
        if (existingOnTarget == null)
        {
            GameObject any = GameObject.Find("MenuCatIcon");
            if (any != null)
            {
                existingAnywhere = any.transform;
            }
        }

        GameObject iconObject = existingOnTarget != null
            ? existingOnTarget.gameObject
            : (existingAnywhere != null ? existingAnywhere.gameObject : new GameObject("MenuCatIcon"));

        if (iconObject.transform.parent != canvas.transform)
        {
            iconObject.transform.SetParent(canvas.transform, false);
        }

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        if (iconRect == null)
        {
            iconRect = iconObject.AddComponent<RectTransform>();
        }

        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        float spriteW = Mathf.Max(1f, catSprite.rect.width);
        float spriteH = Mathf.Max(1f, catSprite.rect.height);
        float boxW = Mathf.Max(1f, menuCatIconSize.x);
        float boxH = Mathf.Max(1f, menuCatIconSize.y);
        float fitScale = Mathf.Min(boxW / spriteW, boxH / spriteH);
        Vector2 computedIconSize = new Vector2(spriteW * fitScale, spriteH * fitScale);

        if (placeCatNextToButtons)
        {
            RectTransform instructionRect = GetInstructionButtonRect();
            if (instructionRect != null)
            {
                float buttonHalf = instructionRect.sizeDelta.x * 0.5f;
                float catHalf = computedIconSize.x * 0.5f;
                float sideSign = menuCatLeftOfButtons ? -1f : 1f;
                float catX = instructionRect.anchoredPosition.x
                    + sideSign * (buttonHalf + catHalf + menuCatGapFromButton)
                    + menuCatButtonOffset.x
                    + menuCatRuntimeRightNudge;
                float catY = instructionRect.anchoredPosition.y + menuCatButtonOffset.y;

                // Hard clamp so the icon never overlaps button text area.
                if (menuCatLeftOfButtons)
                {
                    float maxCatX = instructionRect.anchoredPosition.x - (buttonHalf + catHalf + menuCatClearanceFromButtons);
                    catX = Mathf.Min(catX, maxCatX);
                }
                else
                {
                    float minCatX = instructionRect.anchoredPosition.x + (buttonHalf + catHalf + menuCatClearanceFromButtons);
                    catX = Mathf.Max(catX, minCatX);
                }

                iconRect.anchoredPosition = new Vector2(catX, catY);
            }
            else
            {
                float sideSign = menuCatLeftOfButtons ? -1f : 1f;
                iconRect.anchoredPosition = menuCatIconAnchoredPosition + new Vector2(sideSign * menuCatRuntimeRightNudge, 0f);
            }
        }
        else
        {
            iconRect.anchoredPosition = menuCatIconAnchoredPosition;
        }

        if (!placeCatNextToButtons)
        {
            float sideSign = menuCatLeftOfButtons ? -1f : 1f;
            iconRect.anchoredPosition += new Vector2(sideSign * menuCatRuntimeRightNudge, 0f);
        }

        iconRect.sizeDelta = computedIconSize;
        iconRect.localScale = Vector3.one;
        iconRect.localRotation = Quaternion.Euler(0f, 0f, -4f);
        iconRect.SetAsLastSibling();

        Image iconImage = iconObject.GetComponent<Image>();
        if (iconImage == null)
        {
            iconImage = iconObject.AddComponent<Image>();
        }

        iconImage.sprite = catSprite;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.color = menuCatIconTint;
        iconObject.SetActive(true);
    }

    RectTransform GetInstructionButtonRect()
    {
        RectTransform instructionRect = GetButtonRectFromText(instructionButtonText);
        if (instructionRect != null)
        {
            return instructionRect;
        }

        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        string target = instructionButtonLabel != null ? instructionButtonLabel.Trim().ToLowerInvariant() : "instruction";
        foreach (Button b in buttons)
        {
            if (b == null || b.gameObject.scene != gameObject.scene)
            {
                continue;
            }

            TextMeshProUGUI tmp = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                string label = tmp.text != null ? tmp.text.Trim().ToLowerInvariant() : string.Empty;
                if (label == target || label == "instruction" || label == "settings")
                {
                    return b.transform as RectTransform;
                }
            }

            string btnName = b.gameObject.name.ToLowerInvariant();
            if (btnName.Contains("instruction") || btnName.Contains("settings"))
            {
                return b.transform as RectTransform;
            }
        }

        return null;
    }

    void ActivateCreditsMode()
    {
        SetMenuCursorState();
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        if (titleText != null)
        {
            titleText.gameObject.SetActive(false);
        }

        if (storyText != null)
        {
            storyText.gameObject.SetActive(false);
        }

        HideMenuCatIcon();

        if (hideButtonsInCredits)
        {
            SetButtonActive(startButtonText, false);
            SetButtonActive(instructionButtonText, false);
            SetButtonActive(quitButtonText, false);
        }

        StartCoroutine(BeginCreditsAfterDelay());
    }

    IEnumerator BeginCreditsAfterDelay()
    {
        if (creditsStartDelay > 0f)
        {
            yield return new WaitForSeconds(creditsStartDelay);
        }

        Canvas targetCanvas = titleText != null ? titleText.canvas : Object.FindFirstObjectByType<Canvas>();
        if (targetCanvas == null)
        {
            yield break;
        }

        CreditsRollController creditsRoll = GetComponent<CreditsRollController>();
        if (creditsRoll == null)
        {
            creditsRoll = gameObject.AddComponent<CreditsRollController>();
        }

        TMP_FontAsset chosenFont = fontOverride != null ? fontOverride : TMP_Settings.defaultFontAsset;
        creditsRoll.Begin(targetCanvas, chosenFont, ReplayFromCredits, QuitFromCredits);
    }

    void ReplayFromCredits()
    {
        isCreditsMode = false;
        Time.timeScale = 1f;
        LaunchFlowGuard.MarkStartedFromMenu();
        SceneManager.LoadScene(1);
    }

    void QuitFromCredits()
    {
        Application.Quit();
    }

    void HideMenuCatIcon()
    {
        GameObject icon = GameObject.Find("MenuCatIcon");
        if (icon != null)
        {
            icon.SetActive(false);
        }
    }

    void SetButtonActive(TextMeshProUGUI label, bool active)
    {
        if (label == null)
        {
            return;
        }

        RectTransform rect = GetButtonRectFromText(label);
        if (rect != null)
        {
            rect.gameObject.SetActive(active);
            return;
        }

        label.gameObject.SetActive(active);
    }
}
