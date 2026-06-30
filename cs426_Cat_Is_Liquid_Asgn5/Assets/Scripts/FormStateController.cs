using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityCharacterController = UnityEngine.CharacterController;

[DisallowMultipleComponent]
[RequireComponent(typeof(UnityCharacterController))]
[RequireComponent(typeof(PlayerMovement3D))]
public class FormStateController : MonoBehaviour
{
    [Header("Visual Roots")]
    public GameObject solidFormRoot;
    public GameObject liquidFormRoot;
    public Animator solidAnimator;
    public LiquidVisualController liquidVisualController;

    [Header("Solid Animation")]
    public bool stopSolidWalkAnimationWhenNoMoveInput = true;
    public float solidAnimatorMovingSpeed = 1f;
    [Range(0f, 0.3f)] public float solidAnimatorIdleSpeed = 0.08f;

    [Header("Input")]
    public Key switchFormKey = Key.LeftShift;

    [Header("Solid Controller Shape")]
    public float solidHeight = 1.8f;
    public float solidRadius = 0.35f;
    public Vector3 solidCenter = new Vector3(0f, 0.9f, 0f);
    public float solidStepOffset = 0.3f;

    [Header("Liquid Controller Shape")]
    public float liquidHeight = 0.95f;
    public float liquidRadius = 0.35f;
    public Vector3 liquidCenter = new Vector3(0f, 0.48f, 0f);
    public float liquidStepOffset = 0.08f;

    [Header("Reform Check")]
    public Transform reformCheck;
    public LayerMask reformBlockerLayers = ~0;
    public float reformCheckPadding = 0.02f;
    public bool logBlockedReform = true;
    public string blockedReformMessage = "Cannot Reform Here";

    [Header("Audio")]
    public AudioClip blockedReformSfx;
    [Range(0f, 1f)] public float blockedReformSfxVolume = 0.75f;
    public AudioSource oneShotAudioSource;

    [Header("Prototype Quiz (Compatibility)")]
    public bool enablePrototypeQuiz = false;
    public Key quizToggleKey = Key.T;
    public bool quizSolved;
    [TextArea] public string quizQuestion = "Quiz: Which form can fit through small spaces?\nPress 1) Solid   2) Liquid";
    [TextArea] public string quizWrongMessage = "Wrong answer. Press T to retry.";

    private UnityCharacterController characterController;
    private PlayerMovement3D playerMovement;
    private bool isSolid = true;
    private bool showQuiz;
    private string quizFeedback = string.Empty;
    private PlayerController legacyPlayerController;
    private LiquidFormTimer liquidFormTimer;
    private static readonly int WalkStateFullPathHash = Animator.StringToHash("Base Layer.walk");
    private static readonly int WalkStateShortHash = Animator.StringToHash("walk");
    public bool IsSolid => isSolid;
    public event Action<bool> FormChanged;
    public event Action ReformBlocked;
    public event Action ReformToSolidBlocked
    {
        add => ReformBlocked += value;
        remove => ReformBlocked -= value;
    }

    void Awake()
    {
        characterController = GetComponent<UnityCharacterController>();
        playerMovement = GetComponent<PlayerMovement3D>();
        legacyPlayerController = GetComponent<PlayerController>();
        liquidFormTimer = GetComponent<LiquidFormTimer>();

        if (oneShotAudioSource == null)
        {
            oneShotAudioSource = GetComponent<AudioSource>();
        }

        if (oneShotAudioSource == null)
        {
            oneShotAudioSource = gameObject.AddComponent<AudioSource>();
        }

        oneShotAudioSource.playOnAwake = false;
        oneShotAudioSource.loop = false;
        oneShotAudioSource.spatialBlend = 0f;

        if (legacyPlayerController != null && blockedReformSfx == null)
        {
            blockedReformSfx = legacyPlayerController.blockedReformSfx;
            blockedReformSfxVolume = legacyPlayerController.blockedReformSfxVolume;
        }
    }

    void Start()
    {
        ApplySolidState(true);
    }

    void Update()
    {
        HandleQuizState();

        bool formSwitchHeld = IsFormSwitchHeld();
        bool formSwitchReleased = WasFormSwitchReleasedThisFrame();

        if (formSwitchReleased && liquidFormTimer != null)
        {
            liquidFormTimer.NotifyLiquidFormInputReleased();
        }

        if (formSwitchHeld && isSolid && CanEnterLiquidForm())
        {
            ApplyLiquidState();
        }
        else if (!formSwitchHeld && !isSolid)
        {
            TryReturnToSolid(formSwitchReleased);
        }

        if (!isSolid && liquidVisualController != null)
        {
            liquidVisualController.SetHorizontalSpeed(playerMovement.HorizontalSpeed);
        }

        UpdateSolidAnimatorPlayback();
    }

    void HandleQuizState()
    {
        if (!enablePrototypeQuiz)
        {
            showQuiz = false;

            if (playerMovement != null)
            {
                playerMovement.InputLocked = false;
            }

            return;
        }

        if (playerMovement != null)
        {
            playerMovement.InputLocked = showQuiz;
        }

        if (Keyboard.current == null)
        {
            return;
        }

        if (showQuiz)
        {
            HandleQuizInput();
            return;
        }

        if (!quizSolved && Keyboard.current[quizToggleKey].wasPressedThisFrame)
        {
            showQuiz = true;
            quizFeedback = string.Empty;
        }
    }

    bool IsFormSwitchHeld()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        if (switchFormKey == Key.LeftShift || switchFormKey == Key.RightShift)
        {
            return Keyboard.current.leftShiftKey.isPressed
                || Keyboard.current.rightShiftKey.isPressed;
        }

        return Keyboard.current[switchFormKey].isPressed;
    }

    bool WasFormSwitchReleasedThisFrame()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        if (switchFormKey == Key.LeftShift || switchFormKey == Key.RightShift)
        {
            return Keyboard.current.leftShiftKey.wasReleasedThisFrame
                || Keyboard.current.rightShiftKey.wasReleasedThisFrame;
        }

        return Keyboard.current[switchFormKey].wasReleasedThisFrame;
    }

    bool CanEnterLiquidForm()
    {
        return liquidFormTimer == null || liquidFormTimer.CanEnterLiquidForm;
    }

    void HandleQuizInput()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.digit2Key.wasPressedThisFrame)
        {
            quizSolved = true;
            showQuiz = false;
            quizFeedback = "Quiz solved!";
            return;
        }

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            showQuiz = false;
            quizFeedback = quizWrongMessage;
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            showQuiz = false;
        }
    }

    public void ToggleForm()
    {
        if (isSolid)
        {
            ApplyLiquidState();
            return;
        }

        TryReturnToSolid();
    }

    public bool TryReturnToSolid(bool sendBlockedEvent = true)
    {
        if (isSolid)
        {
            return true;
        }

        if (!CanReformToSolid())
        {
            if (sendBlockedEvent)
            {
                if (logBlockedReform)
                {
                    Debug.LogWarning(blockedReformMessage, this);
                }

                PlayBlockedReformSfx();

                if (liquidVisualController != null)
                {
                    liquidVisualController.PlayBlockedReformFeedback();
                }

                ReformBlocked?.Invoke();
            }

            return false;
        }

        ApplySolidState();
        return true;
    }

    public bool CanReformToSolid()
    {
        Vector3 center = reformCheck != null ? reformCheck.position : transform.TransformPoint(solidCenter);
        float radius = Mathf.Max(0.01f, solidRadius - reformCheckPadding);
        float offsetFromCenter = Mathf.Max(0f, (solidHeight * 0.5f) - radius);

        Vector3 top = center + transform.up * offsetFromCenter;
        Vector3 bottom = center - transform.up * offsetFromCenter;

        bool controllerWasEnabled = characterController.enabled;
        characterController.enabled = false;

        bool blocked = Physics.CheckCapsule(
            bottom,
            top,
            radius,
            reformBlockerLayers,
            QueryTriggerInteraction.Ignore
        );

        characterController.enabled = controllerWasEnabled;
        return !blocked;
    }

    void PlayBlockedReformSfx()
    {
        if (blockedReformSfx == null || oneShotAudioSource == null)
        {
            return;
        }

        oneShotAudioSource.PlayOneShot(blockedReformSfx, blockedReformSfxVolume);
    }

    void ApplySolidState(bool instantSetup = false)
    {
        if (!instantSetup && liquidVisualController != null)
        {
            liquidVisualController.PlayTransformSplash();
            liquidVisualController.SetLiquidActive(false);
        }

        isSolid = true;

        ConfigureCharacterController(solidHeight, solidRadius, solidCenter, solidStepOffset);

        if (solidFormRoot != null)
        {
            solidFormRoot.SetActive(true);
        }

        if (liquidFormRoot != null)
        {
            liquidFormRoot.SetActive(false);
        }

        if (solidAnimator != null)
        {
            solidAnimator.enabled = true;
        }

        if (playerMovement != null)
        {
            playerMovement.SetForm(PlayerMovement3D.MovementForm.Solid);
        }

        // Apply movement animation speed immediately on reform frame to avoid visible delay.
        UpdateSolidAnimatorPlayback();

        FormChanged?.Invoke(true);
    }

    void ApplyLiquidState()
    {
        isSolid = false;

        ConfigureCharacterController(liquidHeight, liquidRadius, liquidCenter, liquidStepOffset);

        if (solidFormRoot != null)
        {
            solidFormRoot.SetActive(false);
        }

        if (liquidFormRoot != null)
        {
            liquidFormRoot.SetActive(true);
        }

        if (solidAnimator != null)
        {
            solidAnimator.enabled = false;
        }

        if (playerMovement != null)
        {
            playerMovement.SetForm(PlayerMovement3D.MovementForm.Liquid);
        }

        if (liquidVisualController != null)
        {
            liquidVisualController.SetLiquidActive(true);
            liquidVisualController.PlayTransformSplash();
            liquidVisualController.SetHorizontalSpeed(0f);
        }

        FormChanged?.Invoke(false);
    }

    void ConfigureCharacterController(float height, float radius, Vector3 center, float stepOffset)
    {
        float previousBottomY = transform.position.y + characterController.center.y - (characterController.height * 0.5f);
        bool controllerWasEnabled = characterController.enabled;

        characterController.enabled = false;
        characterController.height = height;
        characterController.radius = radius;
        characterController.center = center;
        characterController.stepOffset = Mathf.Min(stepOffset, height);

        Vector3 adjustedPosition = transform.position;
        adjustedPosition.y = previousBottomY - (center.y - (height * 0.5f));
        transform.position = adjustedPosition;

        characterController.enabled = controllerWasEnabled;
    }

    void UpdateSolidAnimatorPlayback()
    {
        if (solidAnimator == null || !solidAnimator.enabled)
        {
            return;
        }

        if (!stopSolidWalkAnimationWhenNoMoveInput || !isSolid)
        {
            solidAnimator.speed = solidAnimatorMovingSpeed;
            return;
        }

        bool hasMoveInput = IsMoveInputHeld();
        solidAnimator.speed = hasMoveInput ? solidAnimatorMovingSpeed : solidAnimatorIdleSpeed;

        if (hasMoveInput)
        {
            ForceWalkStateIfAvailable();
        }
    }

    bool IsMoveInputHeld()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        if (playerMovement != null && playerMovement.InputLocked)
        {
            return false;
        }

        return Keyboard.current.wKey.isPressed
            || Keyboard.current.aKey.isPressed
            || Keyboard.current.sKey.isPressed
            || Keyboard.current.dKey.isPressed;
    }

    void ForceWalkStateIfAvailable()
    {
        if (solidAnimator == null || !solidAnimator.enabled)
        {
            return;
        }

        int walkStateHash = 0;
        if (solidAnimator.HasState(0, WalkStateFullPathHash))
        {
            walkStateHash = WalkStateFullPathHash;
        }
        else if (solidAnimator.HasState(0, WalkStateShortHash))
        {
            walkStateHash = WalkStateShortHash;
        }
        else
        {
            return;
        }

        AnimatorStateInfo current = solidAnimator.GetCurrentAnimatorStateInfo(0);
        if (current.fullPathHash == walkStateHash || current.shortNameHash == walkStateHash)
        {
            return;
        }

        // Start walking immediately when there is movement input to remove reform delay.
        solidAnimator.Play(walkStateHash, 0, 0f);
    }

    void OnDrawGizmosSelected()
    {
        DrawCapsuleGizmo(reformCheck != null ? reformCheck.position : transform.TransformPoint(solidCenter), solidHeight, solidRadius, Color.cyan);
        DrawCapsuleGizmo(transform.TransformPoint(liquidCenter), liquidHeight, liquidRadius, new Color(0.2f, 0.5f, 1f));
    }

    void DrawCapsuleGizmo(Vector3 center, float height, float radius, Color color)
    {
        Gizmos.color = color;

        float offsetFromCenter = Mathf.Max(0f, (height * 0.5f) - radius);
        Vector3 top = center + transform.up * offsetFromCenter;
        Vector3 bottom = center - transform.up * offsetFromCenter;

        Gizmos.DrawWireSphere(top, radius);
        Gizmos.DrawWireSphere(bottom, radius);
        Gizmos.DrawLine(top + transform.right * radius, bottom + transform.right * radius);
        Gizmos.DrawLine(top - transform.right * radius, bottom - transform.right * radius);
        Gizmos.DrawLine(top + transform.forward * radius, bottom + transform.forward * radius);
        Gizmos.DrawLine(top - transform.forward * radius, bottom - transform.forward * radius);
    }

    void OnGUI()
    {
        if (!string.IsNullOrEmpty(quizFeedback))
        {
            GUI.Label(new Rect(12, 16, 700, 24), quizFeedback);
        }

        if (showQuiz)
        {
            GUI.Box(new Rect(12, 48, 520, 120), quizQuestion + "\n(ESC to close)");
        }
    }
}
