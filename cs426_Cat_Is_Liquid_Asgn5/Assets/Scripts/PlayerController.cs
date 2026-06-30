using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float liquidMoveSpeed = 4f;
    public float jumpForce = 7f;

    [Header("Form Settings")]
    public Vector3 solidScale = new Vector3(1f, 1f, 1f);
    public Vector3 liquidScale = new Vector3(1f, 0.5f, 1f);
    public Color solidColor = Color.white;
    public Color liquidColor = Color.cyan;
    public float solidColliderHeight = 2f;
    public float liquidColliderHeight = 1f;
    public float solidColliderCenterY = 0f;
    public float liquidColliderCenterY = -0.25f;

    [Header("Optional Form Visuals")]
    public GameObject solidFormRoot;
    public GameObject liquidFormRoot;
    public Animator solidAnimator;
    public LiquidVisualController liquidVisualController;
    public bool hideRootRendererWhenUsingFormVisuals = true;

    [Header("Ground Check")]
    public float groundCheckDistance = 0.6f;
    public LayerMask groundLayer;
    public bool jumpResetOnAnyLayer = true;
    [Range(0f, 1f)] public float minimumGroundNormalY = 0.35f;

    [Header("View")]
    public Transform cameraPivot;

    [Header("Audio")]
    public AudioClip jumpSfx;
    [Range(0f, 1f)] public float jumpSfxVolume = 0.75f;
    public AudioClip liquidLoopSfx;
    [Range(0f, 1f)] public float liquidLoopSfxVolume = 0.35f;
    public AudioClip blockedReformSfx;
    [Range(0f, 1f)] public float blockedReformSfxVolume = 0.75f;

    [Header("Reform Check")]
    public LayerMask reformBlockerLayers = ~0;
    public Vector3 reformCheckCenter = new Vector3(0f, 0.9f, 0f);
    public Vector3 reformCheckHalfExtents = new Vector3(0.45f, 0.9f, 0.45f);

    [Header("Prototype Quiz (Placeholder)")]
    public Key quizToggleKey = Key.T;
    public bool quizSolved;
    [TextArea] public string quizQuestion = "Quiz: Which form can fit through small spaces?\nPress 1) Solid   2) Liquid";
    [TextArea] public string quizWrongMessage = "Wrong answer. Press T to retry.";

    private Rigidbody rb;
    private Renderer objectRenderer;
    private CapsuleCollider capsuleCollider;

    private bool isSolid = true;
    private bool showQuiz;
    private string quizFeedback = "";
    private InteractablePin nearbyPin;
    private MatchButton nearbyMatchButton;
    private Vector2 moveInput;
    private AudioSource sfxAudioSource;
    private AudioSource liquidLoopAudioSource;
    private bool jumpConsumed;
    private LiquidFormTimer liquidFormTimer;

    public bool IsSolid => isSolid;
    public event Action<bool> FormChanged;
    public event Action ReformToSolidBlocked;
    bool UsingSeparateFormVisuals => solidFormRoot != null || liquidFormRoot != null;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        objectRenderer = GetComponent<Renderer>();
        capsuleCollider = GetComponent<CapsuleCollider>();
        liquidFormTimer = GetComponent<LiquidFormTimer>();
        sfxAudioSource = GetComponent<AudioSource>();
        if (sfxAudioSource == null)
        {
            sfxAudioSource = gameObject.AddComponent<AudioSource>();
        }
        sfxAudioSource.playOnAwake = false;
        sfxAudioSource.loop = false;
        sfxAudioSource.spatialBlend = 0f;
        liquidLoopAudioSource = gameObject.AddComponent<AudioSource>();
        liquidLoopAudioSource.playOnAwake = false;
        liquidLoopAudioSource.loop = true;
        liquidLoopAudioSource.spatialBlend = 0f;
        liquidLoopAudioSource.volume = liquidLoopSfxVolume;

        rb.freezeRotation = true;
        SetSolidForm(false);
    }

    void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (showQuiz)
        {
            HandleQuizInput();
            moveInput = Vector2.zero;
            return;
        }

        ReadMovementInput();

        bool groundedNow = IsGrounded();

        if (groundedNow && rb != null && rb.linearVelocity.y <= 0.05f)
        {
            jumpConsumed = false;
        }

        bool formSwitchHeld = Keyboard.current.leftShiftKey.isPressed
            || Keyboard.current.rightShiftKey.isPressed;
        bool formSwitchReleased = Keyboard.current.leftShiftKey.wasReleasedThisFrame
            || Keyboard.current.rightShiftKey.wasReleasedThisFrame;

        if (formSwitchReleased && liquidFormTimer != null)
        {
            liquidFormTimer.NotifyLiquidFormInputReleased();
        }

        if (formSwitchHeld && isSolid && CanEnterLiquidForm())
        {
            SetLiquidForm();
        }
        else if (!formSwitchHeld && !isSolid)
        {
            TryReturnToSolid(formSwitchReleased);
        }

        if (!quizSolved && Keyboard.current[quizToggleKey].wasPressedThisFrame)
        {
            showQuiz = true;
            quizFeedback = "";
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame && isSolid && !jumpConsumed)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            jumpConsumed = true;
            PlayJumpSfx();
        }

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (nearbyPin != null)
            {
                nearbyPin.ActivatePin();
            }

            if (nearbyMatchButton != null)
            {
                nearbyMatchButton.PressButton();
            }
        }
    }

    void PlayJumpSfx()
    {
        PlayOneShotSfx(jumpSfx, jumpSfxVolume);
    }

    void PlayBlockedReformSfx()
    {
        PlayOneShotSfx(blockedReformSfx, blockedReformSfxVolume);
    }

    void PlayOneShotSfx(AudioClip clip, float volume)
    {
        if (clip == null || sfxAudioSource == null)
        {
            return;
        }

        sfxAudioSource.PlayOneShot(clip, volume);
    }

    void UpdateLiquidLoopSfx()
    {
        if (liquidLoopAudioSource == null)
        {
            return;
        }

        liquidLoopAudioSource.volume = liquidLoopSfxVolume;

        if (isSolid || liquidLoopSfx == null)
        {
            if (liquidLoopAudioSource.isPlaying)
            {
                liquidLoopAudioSource.Stop();
            }

            liquidLoopAudioSource.clip = null;
            return;
        }

        if (liquidLoopAudioSource.clip != liquidLoopSfx)
        {
            liquidLoopAudioSource.clip = liquidLoopSfx;
        }

        if (!liquidLoopAudioSource.isPlaying)
        {
            liquidLoopAudioSource.Play();
        }
    }

    void FixedUpdate()
    {
        Vector3 moveDirection;

        if (cameraPivot != null)
        {
            Vector3 forward = cameraPivot.forward;
            Vector3 right = cameraPivot.right;

            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();

            moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;
        }
        else
        {
            moveDirection = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        }

        float currentSpeed = isSolid ? moveSpeed : liquidMoveSpeed;
        Vector3 currentVelocity = rb.linearVelocity;

        rb.linearVelocity = new Vector3(moveDirection.x * currentSpeed, currentVelocity.y, moveDirection.z * currentSpeed);

        if (!isSolid && liquidVisualController != null)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            liquidVisualController.SetHorizontalSpeed(horizontalVelocity.magnitude);
        }
    }

    void ReadMovementInput()
    {
        if (Keyboard.current == null)
        {
            moveInput = Vector2.zero;
            return;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.aKey.isPressed)
        {
            horizontal -= 1f;
        }

        if (Keyboard.current.dKey.isPressed)
        {
            horizontal += 1f;
        }

        if (Keyboard.current.sKey.isPressed)
        {
            vertical -= 1f;
        }

        if (Keyboard.current.wKey.isPressed)
        {
            vertical += 1f;
        }

        moveInput = new Vector2(horizontal, vertical);
    }

    bool IsGrounded()
    {
        LayerMask groundMask = jumpResetOnAnyLayer ? ~0 : groundLayer;

        if (capsuleCollider != null)
        {
            float radius = Mathf.Max(0.05f, capsuleCollider.radius * 0.9f);
            Vector3 castOrigin = capsuleCollider.bounds.center;
            float castDistance = capsuleCollider.bounds.extents.y + groundCheckDistance;

            bool hitGround = Physics.SphereCast(
                castOrigin,
                radius,
                Vector3.down,
                out RaycastHit hit,
                castDistance,
                groundMask,
                QueryTriggerInteraction.Ignore
            );

            return hitGround && hit.normal.y >= minimumGroundNormalY;
        }

        bool hitFallbackGround = Physics.Raycast(
            transform.position,
            Vector3.down,
            out RaycastHit fallbackHit,
            groundCheckDistance,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        return hitFallbackGround && fallbackHit.normal.y >= minimumGroundNormalY;
    }

    void ToggleForm()
    {
        if (isSolid)
        {
            SetLiquidForm();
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

        if (CanReformToSolid())
        {
            SetSolidForm();
            return true;
        }

        if (sendBlockedEvent)
        {
            PlayBlockedReformSfx();
            ReformToSolidBlocked?.Invoke();
        }

        return false;
    }

    bool CanEnterLiquidForm()
    {
        return liquidFormTimer == null || liquidFormTimer.CanEnterLiquidForm;
    }

    void SetSolidForm(bool playTransitionEffects = true)
    {
        isSolid = true;

        ApplyVisualState(true, playTransitionEffects);

        if (capsuleCollider != null)
        {
            capsuleCollider.height = solidColliderHeight;
            capsuleCollider.center = new Vector3(capsuleCollider.center.x, solidColliderCenterY, capsuleCollider.center.z);
        }

        UpdateLiquidLoopSfx();
        FormChanged?.Invoke(isSolid);
    }

    void SetLiquidForm(bool playTransitionEffects = true)
    {
        isSolid = false;
        ApplyVisualState(false, playTransitionEffects);

        if (capsuleCollider != null)
        {
            capsuleCollider.height = liquidColliderHeight;
            capsuleCollider.center = new Vector3(capsuleCollider.center.x, liquidColliderCenterY, capsuleCollider.center.z);
        }

        UpdateLiquidLoopSfx();
        FormChanged?.Invoke(isSolid);
    }

    void ApplyVisualState(bool switchingToSolid, bool playTransitionEffects)
    {
        if (UsingSeparateFormVisuals)
        {
            if (solidFormRoot != null)
            {
                solidFormRoot.SetActive(switchingToSolid);
            }

            if (liquidFormRoot != null)
            {
                liquidFormRoot.SetActive(!switchingToSolid);
            }

            if (solidAnimator != null)
            {
                solidAnimator.enabled = switchingToSolid;
            }

            if (objectRenderer != null && hideRootRendererWhenUsingFormVisuals)
            {
                objectRenderer.enabled = false;
            }

            if (liquidVisualController != null)
            {
                if (switchingToSolid)
                {
                    if (playTransitionEffects)
                    {
                        liquidVisualController.PlayTransformSplash();
                    }

                    liquidVisualController.SetLiquidActive(false);
                }
                else
                {
                    liquidVisualController.SetLiquidActive(true);
                    liquidVisualController.SetHorizontalSpeed(0f);

                    if (playTransitionEffects)
                    {
                        liquidVisualController.PlayTransformSplash();
                    }
                }
            }

            return;
        }

        transform.localScale = switchingToSolid ? solidScale : liquidScale;

        if (objectRenderer != null)
        {
            objectRenderer.enabled = true;
            objectRenderer.material.color = switchingToSolid ? solidColor : liquidColor;
        }
    }

    void OnDisable()
    {
        if (liquidLoopAudioSource != null && liquidLoopAudioSource.isPlaying)
        {
            liquidLoopAudioSource.Stop();
        }
    }

    bool CanReformToSolid()
    {
        Vector3 worldCenter = transform.TransformPoint(reformCheckCenter);
        Collider[] hits = Physics.OverlapBox(
            worldCenter,
            reformCheckHalfExtents,
            transform.rotation,
            reformBlockerLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider hit in hits)
        {
            if (hit == capsuleCollider)
            {
                continue;
            }

            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                continue;
            }

            return false;
        }

        return true;
    }

    void OnTriggerEnter(Collider other)
    {
        InteractablePin pin = other.GetComponent<InteractablePin>();
        if (pin != null)
        {
            nearbyPin = pin;
        }

        MatchButton matchButton = other.GetComponent<MatchButton>();
        if (matchButton != null)
        {
            nearbyMatchButton = matchButton;
        }
    }

    void OnTriggerExit(Collider other)
    {
        InteractablePin pin = other.GetComponent<InteractablePin>();
        if (pin != null && nearbyPin == pin)
        {
            nearbyPin = null;
        }

        MatchButton matchButton = other.GetComponent<MatchButton>();
        if (matchButton != null && nearbyMatchButton == matchButton)
        {
            nearbyMatchButton = null;
        }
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
