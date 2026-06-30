using UnityEngine;
using UnityEngine.InputSystem;

public class SimpleMouseLook : MonoBehaviour
{
    [Header("Look")]
    public Transform playerBody;
    public float mouseSensitivity = 2f;
    public float minPitch = -70f;
    public float maxPitch = 70f;
    public bool lockCursorOnStart = true;

    [Header("Camera Collision")]
    public bool preventWallClipping = true;
    public Transform collisionFocus;
    public Vector3 collisionFocusLocalOffset = new Vector3(0f, 1.2f, 0f);
    public LayerMask cameraCollisionLayers = 1 << 6;
    public float collisionRadius = 0.1f;
    public float collisionPadding = 0.01f;
    public float minCollisionDistance = 0.45f;
    public float collisionReturnSpeed = 16f;

    private float xRotation;
    private bool cursorLocked;
    private bool skipLookFrame;
    private Vector3 desiredLocalPosition;
    public bool IsCursorLocked => cursorLocked;

    void Start()
    {
        desiredLocalPosition = transform.localPosition;
        SyncPitchWithCamera();
        SetCursorLocked(lockCursorOnStart);
    }

    void Update()
    {
        if (Mouse.current == null || playerBody == null)
        {
            return;
        }

        if (PauseManager.isPaused)
        {
            if (cursorLocked)
            {
                SetCursorLocked(false);
            }

            return;
        }

        HandleCursorInput();

        if (!cursorLocked)
        {
            return;
        }

        if (skipLookFrame)
        {
            skipLookFrame = false;
            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float rotationScale = mouseSensitivity * Time.deltaTime;
        float mouseX = mouseDelta.x * rotationScale;
        float mouseY = mouseDelta.y * rotationScale;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, minPitch, maxPitch);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        playerBody.Rotate(Vector3.up * mouseX);
    }

    void LateUpdate()
    {
        UpdateCameraCollision();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            SetCursorLocked(false);
        }
    }

    void OnDisable()
    {
        SetCursorLocked(false);
    }

    void HandleCursorInput()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            SetCursorLocked(false);
            return;
        }

        if (!cursorLocked &&
            (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
        {
            SetCursorLocked(true);
        }
    }

    void SetCursorLocked(bool shouldLock)
    {
        cursorLocked = shouldLock;
        Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !shouldLock;
        skipLookFrame = true;
    }

    void SyncPitchWithCamera()
    {
        // Sync pitch with the camera's starting local rotation so the first look frame stays smooth.
        float initialPitch = transform.localEulerAngles.x;
        if (initialPitch > 180f)
        {
            initialPitch -= 360f;
        }

        xRotation = Mathf.Clamp(initialPitch, minPitch, maxPitch);
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    void UpdateCameraCollision()
    {
        if (!preventWallClipping || playerBody == null)
        {
            transform.localPosition = desiredLocalPosition;
            return;
        }

        Transform positionRoot = transform.parent != null ? transform.parent : playerBody;
        Transform focusRoot = collisionFocus != null ? collisionFocus : playerBody;
        Vector3 desiredWorldPosition = positionRoot.TransformPoint(desiredLocalPosition);
        Vector3 focusWorldPosition = focusRoot.TransformPoint(collisionFocusLocalOffset);
        Vector3 toCamera = desiredWorldPosition - focusWorldPosition;
        float desiredDistance = toCamera.magnitude;

        if (desiredDistance <= Mathf.Epsilon)
        {
            transform.localPosition = desiredLocalPosition;
            return;
        }

        Vector3 collisionAdjustedWorldPosition = desiredWorldPosition;
        Vector3 direction = toCamera / desiredDistance;
        RaycastHit[] hits = Physics.SphereCastAll(
            focusWorldPosition,
            collisionRadius,
            direction,
            desiredDistance,
            cameraCollisionLayers,
            QueryTriggerInteraction.Ignore);

        float closestDistance = desiredDistance;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];

            if (hit.collider == null || hit.collider.transform.IsChildOf(playerBody))
            {
                continue;
            }

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
            }
        }

        if (closestDistance < desiredDistance)
        {
            float adjustedDistance = Mathf.Max(minCollisionDistance, closestDistance - collisionPadding);
            collisionAdjustedWorldPosition = focusWorldPosition + direction * adjustedDistance;
        }

        Vector3 targetLocalPosition = positionRoot.InverseTransformPoint(collisionAdjustedWorldPosition);
        float t = 1f - Mathf.Exp(-collisionReturnSpeed * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetLocalPosition, t);
    }
}
