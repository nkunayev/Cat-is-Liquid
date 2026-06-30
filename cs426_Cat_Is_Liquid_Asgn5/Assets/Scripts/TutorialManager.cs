using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
public class TutorialManager : MonoBehaviour
{
    public static bool IsTutorialComplete { get; private set; }

    private enum TutorialStep
    {
        Welcome,
        Move,
        Look,
        Jump,
        SwitchForm,
        ExplainForms,
        Interact,
        Objective,
        Complete
    }

    [Header("Detection")]
    [SerializeField] private float movementDistanceThreshold = 2.25f;
    [SerializeField] private float mouseLookThreshold = 260f;
    [SerializeField] private float interactionAvailabilityDistance = 25f;
    [SerializeField] private Key confirmKey = Key.Enter;
    [SerializeField] private Key alternateConfirmKey = Key.NumpadEnter;

    [Header("Flow")]
    [SerializeField] private float stepFadeDuration = 0.12f;
    [SerializeField] private float stepCompleteHoldSeconds = 0.2f;
    [SerializeField] private float stepInputBufferSeconds = 0.18f;
    [SerializeField] private float completionVisibleSeconds = 1.75f;

    [Header("Layout")]
    [SerializeField] private Vector2 panelSize = new Vector2(620f, 270f);
    [SerializeField] private Vector2 panelAnchoredPosition = new Vector2(24f, -24f);
    [SerializeField] private Color panelColor = new Color(0.08f, 0.1f, 0.16f, 0.84f);
    [SerializeField] private Color borderColor = new Color(0.32f, 0.42f, 0.55f, 0.92f);
    [SerializeField] private Color accentColor = new Color(0.38f, 0.9f, 0.78f, 1f);
    [SerializeField] private Color titleColor = new Color(0.93f, 0.97f, 1f, 1f);
    [SerializeField] private Color bodyColor = new Color(0.9f, 0.95f, 1f, 1f);
    [SerializeField] private Color hintColor = new Color(0.74f, 0.84f, 0.95f, 1f);
    [SerializeField] private Color completeColor = new Color(0.8f, 1f, 0.88f, 1f);

    private readonly List<TutorialStep> steps = new List<TutorialStep>();
    private PlayerMovement3D playerMovement;
    private FormStateController formStateController;
    private SimpleMouseLook mouseLook;
    private Transform playerTransform;

    private CanvasGroup panelGroup;
    private TMP_Text progressText;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private TMP_Text hintText;

    private int currentStepIndex = -1;
    private float accumulatedMovementDistance;
    private float accumulatedMouseLook;
    private float stepReadyAt;
    private bool stepTransitionInProgress;
    private Vector3 lastTrackedPosition;
    private bool isInitialized;

    private void Start()
    {
        StartCoroutine(InitializeRoutine());
    }

    private IEnumerator InitializeRoutine()
    {
        yield return null;

        playerMovement = Object.FindFirstObjectByType<PlayerMovement3D>();
        if (playerMovement == null)
        {
            Destroy(gameObject);
            yield break;
        }

        formStateController = playerMovement.GetComponent<FormStateController>();
        mouseLook = Object.FindFirstObjectByType<SimpleMouseLook>();
        playerTransform = playerMovement.transform;
        lastTrackedPosition = playerTransform.position;
        IsTutorialComplete = false;

        BuildSteps();
        BuildUi();
        Subscribe();

        isInitialized = true;
        ShowStep(0, true);
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (!isInitialized || stepTransitionInProgress || PauseManager.isPaused)
        {
            return;
        }

        if (playerTransform != null)
        {
            TrackMovementDistance();
        }

        switch (GetCurrentStep())
        {
            case TutorialStep.Welcome:
            case TutorialStep.ExplainForms:
            case TutorialStep.Objective:
                if (ConfirmPressed())
                {
                    CompleteCurrentStep();
                }
                break;

            case TutorialStep.Move:
                if (accumulatedMovementDistance >= movementDistanceThreshold)
                {
                    CompleteCurrentStep();
                }
                break;

            case TutorialStep.Look:
                if (mouseLook == null || !mouseLook.enabled)
                {
                    CompleteCurrentStep();
                    break;
                }

                TrackMouseLook();
                if (accumulatedMouseLook >= mouseLookThreshold)
                {
                    CompleteCurrentStep();
                }
                break;

            case TutorialStep.Complete:
                break;
        }
    }

    private void Subscribe()
    {
        if (playerMovement != null)
        {
            playerMovement.Jumped += OnPlayerJumped;
            playerMovement.ValidInteractionPerformed += OnValidInteractionPerformed;
        }

        if (formStateController != null)
        {
            formStateController.FormChanged += OnFormChanged;
        }
    }

    private void Unsubscribe()
    {
        if (playerMovement != null)
        {
            playerMovement.Jumped -= OnPlayerJumped;
            playerMovement.ValidInteractionPerformed -= OnValidInteractionPerformed;
        }

        if (formStateController != null)
        {
            formStateController.FormChanged -= OnFormChanged;
        }
    }

    private void BuildSteps()
    {
        steps.Clear();
        steps.Add(TutorialStep.Welcome);
        steps.Add(TutorialStep.Move);

        if (mouseLook != null && mouseLook.enabled)
        {
            steps.Add(TutorialStep.Look);
        }

        steps.Add(TutorialStep.Jump);
        steps.Add(TutorialStep.SwitchForm);
        steps.Add(TutorialStep.ExplainForms);

        if (ShouldIncludeInteractionStep())
        {
            steps.Add(TutorialStep.Interact);
        }

        steps.Add(TutorialStep.Objective);
        steps.Add(TutorialStep.Complete);
    }

    private bool ShouldIncludeInteractionStep()
    {
        if (playerTransform == null)
        {
            return false;
        }

        float closestDistance = float.MaxValue;
        bool foundInteractable = false;

        InteractablePin[] pins = Object.FindObjectsByType<InteractablePin>(FindObjectsSortMode.None);
        for (int i = 0; i < pins.Length; i++)
        {
            if (pins[i] == null || !pins[i].gameObject.activeInHierarchy)
            {
                continue;
            }

            foundInteractable = true;
            float distance = Vector3.Distance(playerTransform.position, pins[i].transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
            }
        }

        MatchButton[] buttons = Object.FindObjectsByType<MatchButton>(FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null || !buttons[i].gameObject.activeInHierarchy)
            {
                continue;
            }

            foundInteractable = true;
            float distance = Vector3.Distance(playerTransform.position, buttons[i].transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
            }
        }

        MapInteractable[] maps = Object.FindObjectsByType<MapInteractable>(FindObjectsSortMode.None);
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] == null || !maps[i].gameObject.activeInHierarchy)
            {
                continue;
            }

            foundInteractable = true;
            float distance = Vector3.Distance(playerTransform.position, maps[i].transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
            }
        }

        return foundInteractable && closestDistance <= interactionAvailabilityDistance;
    }

    private void BuildUi()
    {
        GameObject canvasObject = new GameObject("TutorialCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        RectTransform panelRect = CreateRect("TutorialPanel", canvasObject.transform);
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.sizeDelta = panelSize;
        panelRect.anchoredPosition = panelAnchoredPosition;

        Image panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.color = panelColor;
        panelImage.raycastTarget = false;

        panelGroup = panelRect.gameObject.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;

        RectTransform borderRect = CreateRect("Border", panelRect);
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = Vector2.zero;
        borderRect.offsetMax = Vector2.zero;
        Image borderImage = borderRect.gameObject.AddComponent<Image>();
        borderImage.color = borderColor;
        borderImage.raycastTarget = false;
        borderRect.SetAsFirstSibling();

        RectTransform innerRect = CreateRect("InnerPanel", panelRect);
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(4f, 4f);
        innerRect.offsetMax = new Vector2(-4f, -4f);
        Image innerImage = innerRect.gameObject.AddComponent<Image>();
        innerImage.color = panelColor;
        innerImage.raycastTarget = false;

        RectTransform accentRect = CreateRect("Accent", innerRect);
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(8f, 0f);
        accentRect.anchoredPosition = Vector2.zero;
        Image accentImage = accentRect.gameObject.AddComponent<Image>();
        accentImage.color = accentColor;
        accentImage.raycastTarget = false;

        progressText = CreateText(
            "Progress",
            innerRect,
            new Vector2(24f, -18f),
            new Vector2(560f, 24f),
            22f,
            TextAlignmentOptions.TopLeft,
            hintColor
        );

        titleText = CreateText(
            "Title",
            innerRect,
            new Vector2(24f, -52f),
            new Vector2(560f, 40f),
            32f,
            TextAlignmentOptions.TopLeft,
            titleColor
        );
        titleText.fontStyle = FontStyles.Bold;

        bodyText = CreateText(
            "Body",
            innerRect,
            new Vector2(24f, -98f),
            new Vector2(560f, 120f),
            24f,
            TextAlignmentOptions.TopLeft,
            bodyColor
        );
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        hintText = CreateText(
            "Hint",
            innerRect,
            new Vector2(24f, -228f),
            new Vector2(560f, 26f),
            21f,
            TextAlignmentOptions.TopLeft,
            accentColor
        );
        hintText.fontStyle = FontStyles.Bold;
    }

    private RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child.GetComponent<RectTransform>();
    }

    private TMP_Text CreateText(
        string objectName,
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color
    )
    {
        RectTransform rect = CreateRect(objectName, parent);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
        {
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }

        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private void ShowStep(int stepIndex, bool instant)
    {
        if (stepIndex < 0 || stepIndex >= steps.Count)
        {
            return;
        }

        currentStepIndex = stepIndex;
        ResetCurrentStepTracking();
        ApplyStepCopy(steps[currentStepIndex]);

        if (instant)
        {
            panelGroup.alpha = 1f;
            stepReadyAt = Time.unscaledTime + stepInputBufferSeconds;
            return;
        }

        StartCoroutine(FadeInCurrentStep());
    }

    private IEnumerator FadeInCurrentStep()
    {
        stepTransitionInProgress = true;

        float duration = Mathf.Max(0.01f, stepFadeDuration);
        float elapsed = 0f;
        panelGroup.alpha = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            panelGroup.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        panelGroup.alpha = 1f;
        stepReadyAt = Time.unscaledTime + stepInputBufferSeconds;
        stepTransitionInProgress = false;
    }

    private void ResetCurrentStepTracking()
    {
        accumulatedMovementDistance = 0f;
        accumulatedMouseLook = 0f;
        if (playerTransform != null)
        {
            lastTrackedPosition = playerTransform.position;
        }
    }

    private void ApplyStepCopy(TutorialStep step)
    {
        int displayStepCount = Mathf.Max(steps.Count - 1, 1);
        int displayIndex = Mathf.Clamp(currentStepIndex + 1, 1, displayStepCount);

        switch (step)
        {
            case TutorialStep.Welcome:
                progressText.text = "Step 1 of " + displayStepCount;
                titleText.text = "Welcome";
                bodyText.text = "Welcome to Cat Is Liquid.\nLet's learn the basics before you escape.";
                hintText.text = "Press Enter to begin.";
                hintText.color = accentColor;
                break;

            case TutorialStep.Move:
                progressText.text = "Step " + displayIndex + " of " + displayStepCount;
                titleText.text = "Move";
                bodyText.text = "Use WASD to move.";
                hintText.text = "Movement is tracked when you move meaningfully.";
                hintText.color = hintColor;
                break;

            case TutorialStep.Look:
                progressText.text = "Step " + displayIndex + " of " + displayStepCount;
                titleText.text = "Look Around";
                bodyText.text = "Move the mouse to look around.";
                hintText.text = "Turn the camera enough to continue.";
                hintText.color = hintColor;
                break;

            case TutorialStep.Jump:
                progressText.text = "Step " + displayIndex + " of " + displayStepCount;
                titleText.text = "Jump";
                bodyText.text = "Press Space to jump.";
                hintText.text = "You need a real jump to complete this step.";
                hintText.color = hintColor;
                break;

            case TutorialStep.SwitchForm:
                progressText.text = "Step " + displayIndex + " of " + displayStepCount;
                titleText.text = "Switch Form";
                bodyText.text = "Hold Shift to stay in liquid form.\nRelease Shift to return to solid.";
                hintText.text = "Enter liquid form once to continue.";
                hintText.color = hintColor;
                break;

            case TutorialStep.ExplainForms:
                progressText.text = "Step " + displayIndex + " of " + displayStepCount;
                titleText.text = "Know Your Forms";
                bodyText.text = "Solid form can jump and clear obstacles.\nLiquid form moves faster and can fit through tight spaces, but it cannot jump.";
                hintText.text = "Press Enter to continue.";
                hintText.color = accentColor;
                break;

            case TutorialStep.Interact:
                progressText.text = "Step " + displayIndex + " of " + displayStepCount;
                titleText.text = "Interact";
                bodyText.text = "Press E near an object to interact.";
                hintText.text = "A valid interaction is required.";
                hintText.color = hintColor;
                break;

            case TutorialStep.Objective:
                progressText.text = "Step " + displayIndex + " of " + displayStepCount;
                titleText.text = "Open The Vent";
                bodyText.text = "To open the vent entrance, finish this tutorial, then find the map on the table and press E to interact with it.";
                hintText.text = "Press Enter to continue.";
                hintText.color = accentColor;
                break;

            case TutorialStep.Complete:
                progressText.text = "Tutorial Complete";
                titleText.text = "You're Ready";
                bodyText.text = "Find the map on the table and press E. The vent entrance opens after you interact with the map.";
                hintText.text = "Then enter the vent.";
                hintText.color = completeColor;
                break;
        }
    }

    private void CompleteCurrentStep()
    {
        if (stepTransitionInProgress || currentStepIndex < 0 || currentStepIndex >= steps.Count)
        {
            return;
        }

        StartCoroutine(AdvanceStepRoutine());
    }

    private IEnumerator AdvanceStepRoutine()
    {
        stepTransitionInProgress = true;
        hintText.text = "Complete";
        hintText.color = completeColor;

        yield return new WaitForSecondsRealtime(stepCompleteHoldSeconds);

        int nextIndex = currentStepIndex + 1;
        if (nextIndex >= steps.Count)
        {
            StartCoroutine(HidePanelRoutine());
            yield break;
        }

        if (steps[nextIndex] == TutorialStep.Complete)
        {
            currentStepIndex = nextIndex;
            ApplyStepCopy(steps[currentStepIndex]);
            IsTutorialComplete = true;
            yield return new WaitForSecondsRealtime(completionVisibleSeconds);
            yield return HidePanelRoutine();
            yield break;
        }

        yield return FadeOutRoutine();
        stepTransitionInProgress = false;
        ShowStep(nextIndex, false);
    }

    private IEnumerator FadeOutRoutine()
    {
        float duration = Mathf.Max(0.01f, stepFadeDuration);
        float startAlpha = panelGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            panelGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            yield return null;
        }

        panelGroup.alpha = 0f;
    }

    private IEnumerator HidePanelRoutine()
    {
        yield return FadeOutRoutine();
        gameObject.SetActive(false);
    }

    private void TrackMovementDistance()
    {
        if (GetCurrentStep() != TutorialStep.Move)
        {
            lastTrackedPosition = playerTransform.position;
            return;
        }

        Vector3 currentPosition = playerTransform.position;
        Vector3 delta = currentPosition - lastTrackedPosition;
        lastTrackedPosition = currentPosition;

        if (!MovementKeyPressed())
        {
            return;
        }

        accumulatedMovementDistance += new Vector3(delta.x, 0f, delta.z).magnitude;
    }

    private void TrackMouseLook()
    {
        if (Mouse.current == null || !mouseLook.IsCursorLocked)
        {
            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        accumulatedMouseLook += Mathf.Abs(mouseDelta.x) + Mathf.Abs(mouseDelta.y);
    }

    private bool MovementKeyPressed()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        return Keyboard.current.wKey.isPressed ||
               Keyboard.current.aKey.isPressed ||
               Keyboard.current.sKey.isPressed ||
               Keyboard.current.dKey.isPressed;
    }

    private bool ConfirmPressed()
    {
        if (Time.unscaledTime < stepReadyAt || Keyboard.current == null)
        {
            return false;
        }

        return Keyboard.current[confirmKey].wasPressedThisFrame ||
               Keyboard.current[alternateConfirmKey].wasPressedThisFrame;
    }

    private TutorialStep GetCurrentStep()
    {
        if (currentStepIndex < 0 || currentStepIndex >= steps.Count)
        {
            return TutorialStep.Welcome;
        }

        return steps[currentStepIndex];
    }

    private void OnPlayerJumped()
    {
        if (GetCurrentStep() == TutorialStep.Jump)
        {
            CompleteCurrentStep();
        }
    }

    private void OnFormChanged(bool isSolid)
    {
        if (GetCurrentStep() == TutorialStep.SwitchForm)
        {
            CompleteCurrentStep();
        }
    }

    private void OnValidInteractionPerformed()
    {
        if (GetCurrentStep() == TutorialStep.Interact)
        {
            CompleteCurrentStep();
        }
    }

    private static class TutorialBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Object.FindFirstObjectByType<TutorialManager>() != null)
            {
                return;
            }

            if (Object.FindFirstObjectByType<PlayerMovement3D>() == null)
            {
                return;
            }

            GameObject managerObject = new GameObject("TutorialManager");
            managerObject.AddComponent<TutorialManager>();
        }
    }
}
