using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityCharacterController = UnityEngine.CharacterController;

[DisallowMultipleComponent]
[RequireComponent(typeof(UnityCharacterController))]
public class PlayerMovement3D : MonoBehaviour
{
    [Serializable]
    public class FormMovementSettings
    {
        public float maxSpeed = 6f;
        public float acceleration = 30f;
        public float deceleration = 36f;
        [Range(0f, 1f)] public float airControlPercent = 0.7f;
        public float jumpHeight = 1.35f;
        public float gravityMultiplier = 1f;
    }

    public enum MovementForm
    {
        Solid,
        Liquid
    }

    [Header("References")]
    public Transform moveReference;
    public Transform groundCheck;
    public Transform visualFacingRoot;
    public Transform interactionPoint;

    [Header("Ground Check")]
    public LayerMask groundLayers = ~0;
    public float groundCheckRadius = 0.2f;
    public bool jumpResetOnAnyLayer = true;
    [Range(0f, 1f)] public float minimumGroundNormalY = 0.35f;

    [Header("Interaction")]
    public float interactionRadius = 1.2f;
    public LayerMask interactionLayers = ~0;

    [Header("Audio")]
    public AudioClip jumpSfx;
    [Range(0f, 1f)] public float jumpSfxVolume = 0.75f;
    public AudioSource oneShotAudioSource;

    [Header("Gravity")]
    public float baseGravity = 25f;
    public float groundedVerticalVelocity = -2f;
    public float terminalVelocity = 30f;

    [Header("Turning")]
    public float turnSpeed = 14f;
    public float minTurnMoveSpeed = 0.15f;

    [Header("Solid Movement")]
    public FormMovementSettings solidSettings = new FormMovementSettings
    {
        maxSpeed = 6f,
        acceleration = 38f,
        deceleration = 42f,
        airControlPercent = 0.8f,
        jumpHeight = 1.35f,
        gravityMultiplier = 1f
    };

    [Header("Liquid Movement")]
    public FormMovementSettings liquidSettings = new FormMovementSettings
    {
        maxSpeed = 4f,
        acceleration = 12f,
        deceleration = 6f,
        airControlPercent = 0.45f,
        jumpHeight = 0.05f,
        gravityMultiplier = 1.1f
    };

    private UnityCharacterController characterController;
    private Vector2 moveInput;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private bool isGrounded;
    private bool jumpConsumed;
    private MovementForm currentForm = MovementForm.Solid;
    private Vector3 lastMoveWorldDirection = Vector3.forward;
    private PlayerController legacyPlayerController;

    public bool IsGrounded => isGrounded;
    public float HorizontalSpeed => new Vector3(horizontalVelocity.x, 0f, horizontalVelocity.z).magnitude;
    public MovementForm CurrentForm => currentForm;
    public bool InputLocked { get; set; }
    public event Action Jumped;
    public event Action ValidInteractionPerformed;

    void Awake()
    {
        characterController = GetComponent<UnityCharacterController>();
        legacyPlayerController = GetComponent<PlayerController>();

        if (visualFacingRoot == null)
        {
            visualFacingRoot = transform;
        }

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

        if (legacyPlayerController != null && jumpSfx == null)
        {
            jumpSfx = legacyPlayerController.jumpSfx;
            jumpSfxVolume = legacyPlayerController.jumpSfxVolume;
        }
    }

    void Update()
    {
        ReadMoveInput();
        UpdateGroundedState();
        HandleInteractionInput();
        HandleJumpInput();
        UpdateHorizontalMovement();
        UpdateVerticalMovement();
        MoveCharacter();
        UpdateGroundedState();
        RotateVisuals();
    }

    public void SetForm(MovementForm newForm)
    {
        currentForm = newForm;

        if (currentForm == MovementForm.Solid && verticalVelocity < groundedVerticalVelocity)
        {
            verticalVelocity = groundedVerticalVelocity;
        }
    }

    void ReadMoveInput()
    {
        if (InputLocked)
        {
            moveInput = Vector2.zero;
            return;
        }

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

        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }
    }

    void HandleJumpInput()
    {
        if (InputLocked || Keyboard.current == null)
        {
            return;
        }

        FormMovementSettings currentSettings = GetCurrentSettings();

        if (currentSettings.jumpHeight <= 0.01f)
        {
            return;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame && !jumpConsumed)
        {
            float jumpVelocity = Mathf.Sqrt(currentSettings.jumpHeight * 2f * baseGravity * currentSettings.gravityMultiplier);
            verticalVelocity = jumpVelocity;
            isGrounded = false;
            jumpConsumed = true;
            PlayJumpSfx();
            Jumped?.Invoke();
        }
    }

    void PlayJumpSfx()
    {
        if (jumpSfx == null || oneShotAudioSource == null)
        {
            return;
        }

        oneShotAudioSource.PlayOneShot(jumpSfx, jumpSfxVolume);
    }

    void HandleInteractionInput()
    {
        if (InputLocked ||
            MapInteractable.ShouldBlockInteraction ||
            Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        Vector3 origin = interactionPoint != null ? interactionPoint.position : transform.position + Vector3.up * 0.75f;
        Collider[] hits = Physics.OverlapSphere(
            origin,
            interactionRadius,
            interactionLayers,
            QueryTriggerInteraction.Collide
        );

        float closestDistance = float.MaxValue;
        InteractablePin closestPin = null;
        MatchButton closestMatchButton = null;
        MapInteractable closestMap = null;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null)
            {
                continue;
            }

            float distance = (GetSafeClosestPoint(hits[i], origin) - origin).sqrMagnitude;

            InteractablePin pin = hits[i].GetComponent<InteractablePin>();
            if (pin != null && distance < closestDistance)
            {
                closestDistance = distance;
                closestPin = pin;
                closestMatchButton = null;
                closestMap = null;
            }

            MatchButton matchButton = hits[i].GetComponent<MatchButton>();
            if (matchButton != null && distance < closestDistance)
            {
                closestDistance = distance;
                closestMatchButton = matchButton;
                closestPin = null;
                closestMap = null;
            }

            MapInteractable map = hits[i].GetComponent<MapInteractable>();
            if (map == null)
            {
                map = hits[i].GetComponentInParent<MapInteractable>();
            }

            if (map != null && distance < closestDistance)
            {
                closestDistance = distance;
                closestMap = map;
                closestPin = null;
                closestMatchButton = null;
            }
        }

        if (closestPin != null)
        {
            ValidInteractionPerformed?.Invoke();
            closestPin.ActivatePin();
            return;
        }

        if (closestMatchButton != null)
        {
            ValidInteractionPerformed?.Invoke();
            closestMatchButton.PressButton();
            return;
        }

        if (closestMap != null)
        {
            ValidInteractionPerformed?.Invoke();
            closestMap.ShowMap(this);
        }
    }

    Vector3 GetSafeClosestPoint(Collider col, Vector3 point)
    {
        if (col == null)
        {
            return point;
        }

        if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider)
        {
            return col.ClosestPoint(point);
        }

        MeshCollider meshCollider = col as MeshCollider;
        if (meshCollider != null)
        {
            if (meshCollider.convex)
            {
                return meshCollider.ClosestPoint(point);
            }

            // Non-convex mesh colliders do not support Physics.ClosestPoint.
            return meshCollider.bounds.ClosestPoint(point);
        }

        return col.bounds.ClosestPoint(point);
    }

    void UpdateHorizontalMovement()
    {
        FormMovementSettings currentSettings = GetCurrentSettings();
        Vector3 moveDirection = GetMoveDirection();
        Vector3 targetVelocity = moveDirection * currentSettings.maxSpeed;

        float controlPercent = isGrounded ? 1f : currentSettings.airControlPercent;
        float moveRate = moveDirection.sqrMagnitude > 0.001f ? currentSettings.acceleration : currentSettings.deceleration;
        moveRate *= controlPercent;

        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, moveRate * Time.deltaTime);

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            lastMoveWorldDirection = moveDirection;
        }
    }

    void UpdateVerticalMovement()
    {
        FormMovementSettings currentSettings = GetCurrentSettings();
        float gravity = baseGravity * currentSettings.gravityMultiplier;

        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = groundedVerticalVelocity;
            return;
        }

        verticalVelocity -= gravity * Time.deltaTime;
        verticalVelocity = Mathf.Max(verticalVelocity, -terminalVelocity);
    }

    void MoveCharacter()
    {
        Vector3 motion = horizontalVelocity + Vector3.up * verticalVelocity;
        CollisionFlags flags = characterController.Move(motion * Time.deltaTime);

        if ((flags & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
        {
            verticalVelocity = groundedVerticalVelocity;
        }
    }

    void RotateVisuals()
    {
        if (visualFacingRoot == null || HorizontalSpeed < minTurnMoveSpeed)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(lastMoveWorldDirection, Vector3.up);
        visualFacingRoot.rotation = Quaternion.Slerp(
            visualFacingRoot.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );
    }

    Vector3 GetMoveDirection()
    {
        if (moveInput.sqrMagnitude <= 0.001f)
        {
            return Vector3.zero;
        }

        if (moveReference == null)
        {
            return new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        }

        Vector3 forward = moveReference.forward;
        Vector3 right = moveReference.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        return (forward * moveInput.y + right * moveInput.x).normalized;
    }

    void UpdateGroundedState()
    {
        LayerMask groundMask = jumpResetOnAnyLayer ? ~0 : groundLayers;
        float probeRadius = Mathf.Max(0.05f, groundCheckRadius);
        float probeDistance = probeRadius + 0.12f;
        Vector3 castOrigin;

        if (groundCheck != null)
        {
            castOrigin = groundCheck.position + Vector3.up * probeDistance;
        }
        else
        {
            float footHeight = characterController.center.y - (characterController.height * 0.5f) + probeRadius;
            castOrigin = transform.position + Vector3.up * (footHeight + probeDistance);
        }

        bool groundedNow = Physics.SphereCast(
            castOrigin,
            probeRadius,
            Vector3.down,
            out RaycastHit hit,
            probeDistance * 2f,
            groundMask,
            QueryTriggerInteraction.Ignore
        ) && hit.normal.y >= minimumGroundNormalY;

        if (groundedNow && verticalVelocity <= 0f)
        {
            jumpConsumed = false;
        }

        isGrounded = groundedNow;
    }

    FormMovementSettings GetCurrentSettings()
    {
        return currentForm == MovementForm.Solid ? solidSettings : liquidSettings;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Vector3 checkPosition = groundCheck != null ? groundCheck.position : transform.position + Vector3.up * 0.1f;
        Gizmos.DrawWireSphere(checkPosition, groundCheckRadius);

        Gizmos.color = Color.cyan;
        Vector3 interactionOrigin = interactionPoint != null ? interactionPoint.position : transform.position + Vector3.up * 0.75f;
        Gizmos.DrawWireSphere(interactionOrigin, interactionRadius);
    }
}
