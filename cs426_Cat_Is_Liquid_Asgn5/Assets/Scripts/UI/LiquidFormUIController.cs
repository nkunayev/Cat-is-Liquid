using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class LiquidFormUIController : MonoBehaviour
{
    [Header("Scene References")]
    public PlayerController playerController;
    public FormStateController formStateController;
    public LiquidFormTimer liquidTimer;

    [Header("Liquid State Notice")]
    public GameObject liquidIndicatorRoot;
    public TextMeshProUGUI liquidStateText;
    public string liquidStateMessage = "LIQUID FORM";
    public Image[] borderImages;

    [Header("Liquid Aura")]
    public RectTransform liquidAuraRoot;
    public Image[] liquidAuraImages;
    public float auraPulseSpeed = 2f;
    public float auraMinAlpha = 0.12f;
    public float auraMaxAlpha = 0.3f;
    public float auraScaleAmount = 0.05f;

    [Header("Liquid Timer")]
    public GameObject liquidTimerRoot;
    public Image liquidTimerFill;
    public TextMeshProUGUI liquidTimerValueText;
    public TextMeshProUGUI liquidTimerTitleText;

    [Header("UI Theme Match (Pin HUD)")]
    public bool alignTimerUnderPinHud = true;
    public Vector2 timerCardSize = new Vector2(260f, 86f);
    public Vector2 timerCardOffset = new Vector2(-21f, -118f);
    public Color timerCardColor = new Color(0.08f, 0.10f, 0.16f, 0.82f);
    public Color timerTrackColor = new Color(0.20f, 0.25f, 0.34f, 1f);
    public Color timerFillColor = new Color(0.38f, 0.90f, 0.78f, 1f);
    public Color timerTitleColor = new Color(0.93f, 0.96f, 1f, 1f);
    public Color timerValueColor = new Color(0.38f, 0.90f, 0.78f, 1f);

    [Header("Reform Warning")]
    public GameObject reformWarningRoot;
    public TextMeshProUGUI reformWarningText;
    public string reformWarningMessage = "Cannot Reform Here";
    public float reformWarningDuration = 1.5f;

    private bool isLiquid;
    private float warningHideAt;
    private bool alignedToPinHud;

    void Awake()
    {
        if (playerController == null)
        {
            playerController = Object.FindFirstObjectByType<PlayerController>();
        }

        if (formStateController == null)
        {
            formStateController = Object.FindFirstObjectByType<FormStateController>();
        }

        if (liquidTimer == null && playerController != null)
        {
            liquidTimer = playerController.GetComponent<LiquidFormTimer>();
        }

        if (liquidTimer == null && formStateController != null)
        {
            liquidTimer = formStateController.GetComponent<LiquidFormTimer>();
        }

        if (liquidTimerTitleText == null && liquidTimerRoot != null)
        {
            TextMeshProUGUI[] tmpTexts = liquidTimerRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < tmpTexts.Length; i++)
            {
                if (tmpTexts[i] == liquidTimerValueText)
                {
                    continue;
                }

                liquidTimerTitleText = tmpTexts[i];
                break;
            }
        }
    }

    void OnEnable()
    {
        if (playerController != null && playerController.isActiveAndEnabled)
        {
            playerController.FormChanged += HandleFormChanged;
            playerController.ReformToSolidBlocked += ShowReformBlockedWarning;
            HandleFormChanged(playerController.IsSolid);
            return;
        }

        if (formStateController != null && formStateController.isActiveAndEnabled)
        {
            formStateController.FormChanged += HandleFormChanged;
            formStateController.ReformBlocked += ShowReformBlockedWarning;
            HandleFormChanged(formStateController.IsSolid);
        }
    }

    void OnDisable()
    {
        if (playerController != null)
        {
            playerController.FormChanged -= HandleFormChanged;
            playerController.ReformToSolidBlocked -= ShowReformBlockedWarning;
        }

        if (formStateController != null)
        {
            formStateController.FormChanged -= HandleFormChanged;
            formStateController.ReformBlocked -= ShowReformBlockedWarning;
        }
    }

    void Start()
    {
        if (liquidStateText != null)
        {
            liquidStateText.text = liquidStateMessage;
        }

        if (reformWarningText != null)
        {
            reformWarningText.text = reformWarningMessage;
        }

        if (liquidIndicatorRoot != null)
        {
            liquidIndicatorRoot.SetActive(false);
        }

        if (reformWarningRoot != null)
        {
            reformWarningRoot.SetActive(false);
        }

        RefreshTimerUI();
        ApplyTimerThemeAndLayout();
    }

    void Update()
    {
        if (alignTimerUnderPinHud && !alignedToPinHud)
        {
            ApplyTimerThemeAndLayout();
        }

        UpdateLiquidAura();
        RefreshTimerUI();

        if (reformWarningRoot != null && reformWarningRoot.activeSelf && Time.unscaledTime >= warningHideAt)
        {
            reformWarningRoot.SetActive(false);
        }
    }

    void HandleFormChanged(bool isSolid)
    {
        isLiquid = !isSolid;

        if (liquidIndicatorRoot != null)
        {
            // Remove top-left "LIQUID FORM" banner for cleaner HUD.
            liquidIndicatorRoot.SetActive(false);
        }

        if (liquidAuraRoot != null)
        {
            liquidAuraRoot.gameObject.SetActive(isLiquid);
        }

        if (!isLiquid && reformWarningRoot != null)
        {
            reformWarningRoot.SetActive(false);
        }
    }

    void UpdateLiquidAura()
    {
        float alpha = 0f;
        float scale = 1f;

        if (isLiquid)
        {
            float t = Mathf.PingPong(Time.unscaledTime * auraPulseSpeed, 1f);
            alpha = Mathf.Lerp(auraMinAlpha, auraMaxAlpha, t);
            scale = Mathf.Lerp(1f, 1f + auraScaleAmount, t);
        }

        if (liquidAuraRoot != null)
        {
            liquidAuraRoot.localScale = new Vector3(scale, scale, 1f);
        }

        if (liquidAuraImages != null)
        {
            for (int i = 0; i < liquidAuraImages.Length; i++)
            {
                if (liquidAuraImages[i] == null)
                {
                    continue;
                }

                Color color = liquidAuraImages[i].color;
                color.a = alpha;
                liquidAuraImages[i].color = color;
            }
        }

        if (borderImages != null)
        {
            for (int i = 0; i < borderImages.Length; i++)
            {
                if (borderImages[i] == null)
                {
                    continue;
                }

                Color color = borderImages[i].color;
                color.a = alpha * 0.7f;
                borderImages[i].color = color;
            }
        }
    }

    void RefreshTimerUI()
    {
        if (liquidTimerRoot == null)
        {
            return;
        }

        bool showTimer = liquidTimer != null && liquidTimer.ShouldDisplayTimer;
        liquidTimerRoot.SetActive(showTimer);

        if (!showTimer)
        {
            return;
        }

        if (liquidTimerFill != null)
        {
            liquidTimerFill.fillAmount = liquidTimer.NormalizedTime;
        }

        if (liquidTimerValueText != null)
        {
            liquidTimerValueText.text = liquidTimer.CurrentLiquidTime.ToString("0.0") + "s";
        }
    }

    public void ShowReformBlockedWarning()
    {
        if (reformWarningRoot == null)
        {
            return;
        }

        if (reformWarningText != null)
        {
            reformWarningText.text = reformWarningMessage;
        }

        reformWarningRoot.SetActive(true);
        warningHideAt = Time.unscaledTime + reformWarningDuration;
    }

    void ApplyTimerThemeAndLayout()
    {
        if (liquidTimerRoot == null)
        {
            return;
        }

        RectTransform timerRect = liquidTimerRoot.GetComponent<RectTransform>();
        if (timerRect != null && alignTimerUnderPinHud)
        {
            RectTransform pinCardRect = FindPinCardRect();
            if (pinCardRect != null)
            {
                timerRect.SetParent(pinCardRect.parent, false);
                timerRect.anchorMin = pinCardRect.anchorMin;
                timerRect.anchorMax = pinCardRect.anchorMax;
                timerRect.pivot = pinCardRect.pivot;
                timerRect.sizeDelta = pinCardRect.sizeDelta;
                timerRect.anchoredPosition = pinCardRect.anchoredPosition + new Vector2(0f, -(pinCardRect.sizeDelta.y + 10f));
                timerRect.SetAsLastSibling();
                alignedToPinHud = true;
            }
            else
            {
                // Fallback placement if pin card is not available yet.
                timerRect.anchorMin = new Vector2(1f, 1f);
                timerRect.anchorMax = new Vector2(1f, 1f);
                timerRect.pivot = new Vector2(1f, 1f);
                timerRect.sizeDelta = timerCardSize;
                timerRect.anchoredPosition = timerCardOffset;
                timerRect.SetAsLastSibling();
            }
        }

        Image timerRootImage = liquidTimerRoot.GetComponent<Image>();
        if (timerRootImage != null)
        {
            timerRootImage.color = timerCardColor;
        }

        if (liquidTimerFill != null)
        {
            liquidTimerFill.color = timerFillColor;
            RectTransform fillRect = liquidTimerFill.GetComponent<RectTransform>();
            if (fillRect != null)
            {
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(1f, 1f);
                fillRect.offsetMin = new Vector2(3f, 3f);
                fillRect.offsetMax = new Vector2(-3f, -3f);
            }

            Transform fillParent = liquidTimerFill.transform.parent;
            if (fillParent != null)
            {
                Image trackImage = fillParent.GetComponent<Image>();
                if (trackImage != null)
                {
                    trackImage.color = timerTrackColor;
                }
            }
        }

        TMP_FontAsset sharedFont = TMP_Settings.defaultFontAsset;
        if (liquidTimerTitleText != null)
        {
            if (sharedFont != null) liquidTimerTitleText.font = sharedFont;
            liquidTimerTitleText.text = "LIQUID TIME";
            liquidTimerTitleText.color = timerTitleColor;
            liquidTimerTitleText.fontSize = 20f;
            liquidTimerTitleText.fontStyle = FontStyles.Normal;

            RectTransform titleRect = liquidTimerTitleText.GetComponent<RectTransform>();
            if (titleRect != null)
            {
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.pivot = new Vector2(0f, 1f);
                titleRect.offsetMin = new Vector2(18f, -30f);
                titleRect.offsetMax = new Vector2(-12f, -10f);
                liquidTimerTitleText.alignment = TextAlignmentOptions.Left;
            }
        }

        if (liquidTimerValueText != null)
        {
            if (sharedFont != null) liquidTimerValueText.font = sharedFont;
            liquidTimerValueText.color = timerValueColor;
            liquidTimerValueText.fontSize = 20f;
            liquidTimerValueText.fontStyle = FontStyles.Bold;

            RectTransform valueRect = liquidTimerValueText.GetComponent<RectTransform>();
            if (valueRect != null)
            {
                valueRect.anchorMin = new Vector2(0f, 1f);
                valueRect.anchorMax = new Vector2(1f, 1f);
                valueRect.pivot = new Vector2(0.5f, 1f);
                valueRect.offsetMin = new Vector2(12f, -54f);
                valueRect.offsetMax = new Vector2(-12f, -37f);
                liquidTimerValueText.alignment = TextAlignmentOptions.Center;
            }
        }

        if (liquidTimerFill != null)
        {
            Transform trackTransform = liquidTimerFill.transform.parent;
            if (trackTransform != null)
            {
                RectTransform trackRect = trackTransform.GetComponent<RectTransform>();
                if (trackRect != null)
                {
                    trackRect.anchorMin = new Vector2(0f, 0f);
                    trackRect.anchorMax = new Vector2(1f, 0f);
                    trackRect.pivot = new Vector2(0.5f, 0f);
                    trackRect.offsetMin = new Vector2(14f, 10f);
                    trackRect.offsetMax = new Vector2(-14f, 22f);
                }
            }
        }
    }

    RectTransform FindPinCardRect()
    {
        GameObject pinCard = GameObject.Find("PinProgressCard");
        if (pinCard == null)
        {
            return null;
        }

        return pinCard.GetComponent<RectTransform>();
    }
}
