using UnityEngine;
using UnityEngine.Events;
using System;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class SecurityCameraFSM : MonoBehaviour
{
    public enum CameraState
    {
        Idle,
        Sweep,
        Alert,
        Cooldown
    }

    [Header("References")]
    public Transform pivot;
    public Transform eyePoint;
    public Transform player;
    public Transform playerRespawnPoint;
    public Renderer stateRenderer;
    public Light stateLight;

    [Header("State Durations")]
    public float idleDuration = 1.2f;
    public float alertDuration = 1.0f;
    public float cooldownDuration = 2.0f;
    public bool trackPlayerInAlert = true;
    public float alertTrackSpeed = 120f;

    [Header("Sweep")]
    public float sweepAngle = 55f;
    public float sweepSpeed = 55f;

    [Header("Detection")]
    public float viewDistance = 11f;
    [Range(1f, 180f)] public float viewAngle = 60f;
    public LayerMask occlusionMask = ~0;
    public bool requireLineOfSight = true;
    public float alertTriggerDelay = 5f;

    [Header("Alert Action")]
    public bool teleportPlayerOnAlert = true;
    public Vector3 fallbackRespawnPosition = new Vector3(-19.79f, 1f, -0.46f);
    public UnityEvent onAlert;

    [Header("Alert UI")]
    public bool autoCreateAlertUI = true;
    public float warningVisibleSeconds = 1.4f;
    public Vector2 warningCardSize = new Vector2(760f, 96f);
    public Vector2 warningCardOffset = new Vector2(0f, 42f);
    public Color warningCardColor = new Color(0.08f, 0.10f, 0.16f, 0.86f);
    public Color warningBorderColor = new Color(0.84f, 0.25f, 0.29f, 0.95f);
    public Color warningTextColor = new Color(1f, 0.78f, 0.80f, 1f);
    public Color warningAccentColor = new Color(1f, 0.34f, 0.39f, 1f);
    public string warningMessage = "CAMERA DETECTED - RESPAWN IMMINENT";
    public Color warningVignetteColor = new Color(0.95f, 0.08f, 0.12f, 0.22f);
    public float warningVignettePulseSpeed = 7.5f;

    [Header("Alert Audio")]
    public AudioClip cameraDetectedSfx;
    [Range(0f, 1f)] public float cameraDetectedSfxVolume = 0.8f;
    public bool cameraDetectedSfxIs2D = true;

    [Header("Debug Colors")]
    public Color idleColor = Color.white;
    public Color sweepColor = Color.cyan;
    public Color alertColor = Color.red;
    public Color cooldownColor = Color.yellow;

    [Header("Detection Visual")]
    public bool showDetectionRays = true;
    public float rayWidth = 0.03f;
    public Color detectionRayColor = new Color(1f, 0f, 0f, 0.8f);

    private CameraState currentState;
    private float stateTimer;
    private bool sweepTowardRight = true;
    private bool alertActionDone;
    private float alertCountdownRemaining;
    private float baseYaw;
    private LineRenderer centerRay;
    private LineRenderer leftRay;
    private LineRenderer rightRay;
    private Canvas warningCanvas;
    private RectTransform warningCardRect;
    private Image warningCardImage;
    private Image warningBorderImage;
    private TMP_Text warningText;
    private TMP_Text warningTimerText;
    private Image warningVignetteImage;
    private float warningHideAt;
    private bool warningVisible;
    private AudioSource alertAudioSource;
    private float alertAudioStopAt;
    private Vector3 cachedStartRespawnPosition;
    private Quaternion cachedStartRespawnRotation;
    private bool hasCachedStartRespawnPoint;
    private Coroutine forceRespawnCoroutine;

    void Start()
    {
        if (pivot == null)
        {
            pivot = transform;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        CacheStartRespawnPointIfPossible();

        baseYaw = NormalizeAngle(pivot.localEulerAngles.y);
        SetupAlertAudio();
        SetupDetectionRays();
        SetupWarningUI();
        EnterState(CameraState.Idle);
    }

    void Update()
    {
        stateTimer += Time.deltaTime;

        switch (currentState)
        {
            case CameraState.Idle:
                UpdateIdle();
                break;
            case CameraState.Sweep:
                UpdateSweep();
                break;
            case CameraState.Alert:
                UpdateAlert();
                break;
            case CameraState.Cooldown:
                UpdateCooldown();
                break;
        }

        UpdateDetectionRays();
        UpdateWarningUI();
    }

    void UpdateIdle()
    {
        if (CanSeePlayer())
        {
            EnterState(CameraState.Alert);
            return;
        }

        if (stateTimer >= idleDuration)
        {
            EnterState(CameraState.Sweep);
        }
    }

    void UpdateSweep()
    {
        float minYaw = baseYaw - sweepAngle;
        float maxYaw = baseYaw + sweepAngle;
        float targetYaw = sweepTowardRight ? maxYaw : minYaw;
        float currentYaw = NormalizeAngle(pivot.localEulerAngles.y);
        float nextYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, sweepSpeed * Time.deltaTime);
        pivot.localEulerAngles = new Vector3(pivot.localEulerAngles.x, nextYaw, pivot.localEulerAngles.z);

        if (Mathf.Abs(Mathf.DeltaAngle(nextYaw, targetYaw)) <= 0.05f)
        {
            sweepTowardRight = !sweepTowardRight;
        }

        if (CanSeePlayer())
        {
            EnterState(CameraState.Alert);
        }
    }

    void UpdateAlert()
    {
        if (trackPlayerInAlert && player != null && pivot != null)
        {
            // Stabilize detection by rotating the camera toward the player while in alert.
            Vector3 toPlayer = player.position - pivot.position;
            toPlayer.y = 0f;

            if (toPlayer.sqrMagnitude > 0.0001f)
            {
                float targetYaw = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
                float currentYaw = NormalizeAngle(pivot.eulerAngles.y);
                float nextYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, alertTrackSpeed * Time.deltaTime);
                Vector3 euler = pivot.eulerAngles;
                pivot.eulerAngles = new Vector3(euler.x, nextYaw, euler.z);
            }
        }

        bool canSeePlayer = CanSeePlayer();

        if (canSeePlayer)
        {
            alertCountdownRemaining -= Time.deltaTime;
            if (alertCountdownRemaining < 0f)
            {
                alertCountdownRemaining = 0f;
            }
        }
        else if (!alertActionDone)
        {
            // Player escaped line of sight before countdown reached 0.0s.
            EnterState(CameraState.Sweep);
            return;
        }

        if (!alertActionDone)
        {
            // Trigger exactly when UI would display 0.0s.
            if (GetDisplayedAlertSecondsRemaining() > 0f)
            {
                return;
            }

            ExecuteAlertAction();
        }

        if (stateTimer >= alertDuration)
        {
            EnterState(CameraState.Cooldown);
        }
    }

    void UpdateCooldown()
    {
        if (stateTimer >= cooldownDuration)
        {
            EnterState(CameraState.Sweep);
        }
    }

    bool CanSeePlayer()
    {
        if (player == null || pivot == null)
        {
            return false;
        }

        Vector3 origin = eyePoint != null ? eyePoint.position : pivot.position;
        Vector3 target = player.position + Vector3.up * 0.5f;
        Vector3 toPlayer = target - origin;
        float distance = toPlayer.magnitude;

        if (distance <= 0.001f || distance > viewDistance)
        {
            return false;
        }

        float angle = Vector3.Angle(pivot.forward, toPlayer.normalized);
        if (angle > viewAngle * 0.5f)
        {
            return false;
        }

        if (!requireLineOfSight)
        {
            return true;
        }

        RaycastHit[] hits = Physics.RaycastAll(origin, toPlayer.normalized, distance, occlusionMask, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0)
        {
            return false;
        }

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitTransform = hits[i].transform;

            // Ignore self hits from camera body colliders.
            if (hitTransform == transform || hitTransform.IsChildOf(transform))
            {
                continue;
            }

            return hitTransform == player || hitTransform.IsChildOf(player);
        }

        return false;
    }

    void EnterState(CameraState newState)
    {
        currentState = newState;
        stateTimer = 0f;
        alertCountdownRemaining = Mathf.Max(0f, alertTriggerDelay);

        if (newState != CameraState.Alert)
        {
            alertActionDone = false;
            warningVisible = false;
            SetWarningVisible(false);
            StopAlertAudio();
        }
        else
        {
            ShowWarningUI();
        }

        ApplyStateVisual(newState);
    }

    void ApplyStateVisual(CameraState state)
    {
        Color color = sweepColor;

        switch (state)
        {
            case CameraState.Idle:
                color = idleColor;
                break;
            case CameraState.Sweep:
                color = sweepColor;
                break;
            case CameraState.Alert:
                color = alertColor;
                break;
            case CameraState.Cooldown:
                color = cooldownColor;
                break;
        }

        if (stateRenderer != null)
        {
            stateRenderer.material.color = color;
        }

        if (stateLight != null)
        {
            stateLight.color = color;
            stateLight.enabled = true;
        }
    }

    float NormalizeAngle(float angle)
    {
        if (angle > 180f)
        {
            angle -= 360f;
        }

        return angle;
    }

    void OnDrawGizmosSelected()
    {
        Transform source = pivot != null ? pivot : transform;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(source.position, viewDistance);

        Vector3 leftBoundary = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * source.forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * source.forward;

        Gizmos.color = Color.red;
        Gizmos.DrawRay(source.position, leftBoundary * viewDistance);
        Gizmos.DrawRay(source.position, rightBoundary * viewDistance);
    }

    void SetupDetectionRays()
    {
        centerRay = CreateRayRenderer("DetectionRay_Center");
        leftRay = CreateRayRenderer("DetectionRay_Left");
        rightRay = CreateRayRenderer("DetectionRay_Right");
    }

    LineRenderer CreateRayRenderer(string objectName)
    {
        GameObject rayObject = new GameObject(objectName);
        rayObject.transform.SetParent(transform, false);
        LineRenderer lr = rayObject.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.startWidth = rayWidth;
        lr.endWidth = rayWidth;
        lr.alignment = LineAlignment.View;
        lr.textureMode = LineTextureMode.Stretch;
        lr.numCornerVertices = 0;
        lr.numCapVertices = 0;
        lr.sortingOrder = 5000;

        Shader lineShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (lineShader == null)
        {
            lineShader = Shader.Find("Sprites/Default");
        }
        if (lineShader != null)
        {
            Material lineMaterial = new Material(lineShader);
            if (lineMaterial.HasProperty("_BaseColor"))
            {
                lineMaterial.SetColor("_BaseColor", detectionRayColor);
            }
            if (lineMaterial.HasProperty("_Color"))
            {
                lineMaterial.SetColor("_Color", detectionRayColor);
            }
            lr.material = lineMaterial;
            lr.startColor = detectionRayColor;
            lr.endColor = detectionRayColor;
        }

        return lr;
    }

    void UpdateDetectionRays()
    {
        if (centerRay == null || leftRay == null || rightRay == null)
        {
            return;
        }

        bool enabled = showDetectionRays;
        centerRay.enabled = enabled;
        leftRay.enabled = enabled;
        rightRay.enabled = enabled;

        if (!enabled)
        {
            return;
        }

        Transform source = pivot != null ? pivot : transform;
        Vector3 origin = eyePoint != null ? eyePoint.position : source.position;
        Vector3 forward = source.forward.normalized;
        Vector3 leftBoundary = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * forward;

        Vector3 centerEnd = origin + forward * viewDistance;
        Vector3 leftEnd = origin + leftBoundary * viewDistance;
        Vector3 rightEnd = origin + rightBoundary * viewDistance;

        centerRay.startWidth = rayWidth;
        centerRay.endWidth = rayWidth;
        leftRay.startWidth = rayWidth;
        leftRay.endWidth = rayWidth;
        rightRay.startWidth = rayWidth;
        rightRay.endWidth = rayWidth;

        centerRay.startColor = detectionRayColor;
        centerRay.endColor = detectionRayColor;
        leftRay.startColor = detectionRayColor;
        leftRay.endColor = detectionRayColor;
        rightRay.startColor = detectionRayColor;
        rightRay.endColor = detectionRayColor;

        centerRay.SetPosition(0, origin);
        centerRay.SetPosition(1, centerEnd);
        leftRay.SetPosition(0, origin);
        leftRay.SetPosition(1, leftEnd);
        rightRay.SetPosition(0, origin);
        rightRay.SetPosition(1, rightEnd);

        if (centerRay.material != null)
        {
            if (centerRay.material.HasProperty("_BaseColor"))
            {
                centerRay.material.SetColor("_BaseColor", detectionRayColor);
            }
            if (centerRay.material.HasProperty("_Color"))
            {
                centerRay.material.SetColor("_Color", detectionRayColor);
            }
        }
        if (leftRay.material != null)
        {
            if (leftRay.material.HasProperty("_BaseColor"))
            {
                leftRay.material.SetColor("_BaseColor", detectionRayColor);
            }
            if (leftRay.material.HasProperty("_Color"))
            {
                leftRay.material.SetColor("_Color", detectionRayColor);
            }
        }
        if (rightRay.material != null)
        {
            if (rightRay.material.HasProperty("_BaseColor"))
            {
                rightRay.material.SetColor("_BaseColor", detectionRayColor);
            }
            if (rightRay.material.HasProperty("_Color"))
            {
                rightRay.material.SetColor("_Color", detectionRayColor);
            }
        }
    }

    void SetupWarningUI()
    {
        if (!autoCreateAlertUI)
        {
            return;
        }

        GameObject canvasObject = new GameObject("SecurityWarningCanvas");
        warningCanvas = canvasObject.AddComponent<Canvas>();
        warningCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        warningCanvas.sortingOrder = 40;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject cardObject = new GameObject("SecurityWarningCard");
        cardObject.transform.SetParent(canvasObject.transform, false);
        warningCardRect = cardObject.AddComponent<RectTransform>();
        warningCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        warningCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        warningCardRect.pivot = new Vector2(0.5f, 0.5f);
        warningCardRect.sizeDelta = warningCardSize;
        warningCardRect.anchoredPosition = warningCardOffset;
        warningCardRect.localScale = Vector3.one;

        warningCardImage = cardObject.AddComponent<Image>();
        warningCardImage.color = warningCardColor;

        GameObject vignetteObject = new GameObject("WarningVignette");
        vignetteObject.transform.SetParent(canvasObject.transform, false);
        RectTransform vignetteRect = vignetteObject.AddComponent<RectTransform>();
        vignetteRect.anchorMin = new Vector2(0f, 0f);
        vignetteRect.anchorMax = new Vector2(1f, 1f);
        vignetteRect.offsetMin = Vector2.zero;
        vignetteRect.offsetMax = Vector2.zero;
        warningVignetteImage = vignetteObject.AddComponent<Image>();
        warningVignetteImage.color = warningVignetteColor;
        warningVignetteImage.raycastTarget = false;
        vignetteRect.SetAsFirstSibling();

        GameObject borderObject = new GameObject("WarningBorder");
        borderObject.transform.SetParent(cardObject.transform, false);
        RectTransform borderRect = borderObject.AddComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(0f, 0f);
        borderRect.anchorMax = new Vector2(1f, 1f);
        borderRect.offsetMin = new Vector2(4f, 4f);
        borderRect.offsetMax = new Vector2(-4f, -4f);
        warningBorderImage = borderObject.AddComponent<Image>();
        warningBorderImage.color = warningBorderColor;
        borderRect.SetAsFirstSibling();

        GameObject textObject = new GameObject("WarningText");
        textObject.transform.SetParent(cardObject.transform, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        // Keep warning title in upper area to avoid crowding with timer.
        // Slight left bias without breaking stretched layout alignment.
        textRect.offsetMin = new Vector2(18f, 34f);
        textRect.offsetMax = new Vector2(-30f, -8f);

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = $"<color=#{ColorUtility.ToHtmlStringRGB(warningAccentColor)}>■</color> {warningMessage}";
        tmp.fontSize = 30f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 18f;
        tmp.fontSizeMax = 34f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = warningTextColor;
        tmp.raycastTarget = false;
        warningText = tmp;

        GameObject timerObject = new GameObject("WarningTimerText");
        timerObject.transform.SetParent(cardObject.transform, false);
        RectTransform timerRect = timerObject.AddComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(0f, 0f);
        timerRect.anchorMax = new Vector2(1f, 1f);
        // Center timer with cleaner top/bottom breathing room.
        timerRect.offsetMin = new Vector2(22f, 14f);
        timerRect.offsetMax = new Vector2(-22f, -42f);

        TextMeshProUGUI timerTmp = timerObject.AddComponent<TextMeshProUGUI>();
        timerTmp.font = TMP_Settings.defaultFontAsset;
        timerTmp.text = $"{Mathf.Max(0f, alertTriggerDelay):0.0}s";
        timerTmp.fontSize = 20f;
        timerTmp.enableAutoSizing = false;
        timerTmp.fontStyle = FontStyles.Bold;
        timerTmp.alignment = TextAlignmentOptions.Center;
        timerTmp.textWrappingMode = TextWrappingModes.NoWrap;
        timerTmp.color = warningAccentColor;
        timerTmp.raycastTarget = false;
        warningTimerText = timerTmp;

        SetWarningVisible(false);
    }

    void ShowWarningUI()
    {
        if (warningCardRect == null)
        {
            return;
        }

        if (warningText != null)
        {
            warningText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(warningAccentColor)}>■</color> {warningMessage}";
        }

        if (warningTimerText != null)
        {
            warningTimerText.text = $"{Mathf.Max(0f, alertTriggerDelay):0.0}s";
        }

        warningVisible = true;
        warningHideAt = Time.unscaledTime + Mathf.Max(warningVisibleSeconds, alertTriggerDelay + 0.15f);
        alertAudioStopAt = Time.unscaledTime + Mathf.Max(0f, alertTriggerDelay);
        PlayAlertAudio();
        SetWarningVisible(true);
    }

    void UpdateWarningUI()
    {
        if (warningCardRect == null || !warningVisible)
        {
            return;
        }

        if (warningTimerText != null)
        {
            if (currentState == CameraState.Alert && !alertActionDone)
            {
                float displayRemain = GetDisplayedAlertSecondsRemaining();
                warningTimerText.text = $"{displayRemain:0.0}s";
                warningTimerText.gameObject.SetActive(true);

                // Safety net: if UI reached 0.0s, force the same action immediately.
                if (displayRemain <= 0f)
                {
                    ExecuteAlertAction();
                }
            }
            else
            {
                warningTimerText.gameObject.SetActive(false);
            }
        }

        if (currentState == CameraState.Alert && !alertActionDone)
        {
            if (Time.unscaledTime < alertAudioStopAt)
            {
                PlayAlertAudio();
            }
            else
            {
                StopAlertAudio();
            }
        }
        else
        {
            StopAlertAudio();
        }

        if (Time.unscaledTime >= warningHideAt)
        {
            warningVisible = false;
            SetWarningVisible(false);
            return;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9.0f);
        float borderAlpha = Mathf.Lerp(0.55f, 1f, pulse);
        float cardAlpha = Mathf.Lerp(0.72f, warningCardColor.a, pulse);
        float scale = Mathf.Lerp(1f, 1.03f, pulse);

        if (warningBorderImage != null)
        {
            Color border = warningBorderColor;
            border.a = borderAlpha;
            warningBorderImage.color = border;
        }

        if (warningVignetteImage != null)
        {
            float vignettePulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * warningVignettePulseSpeed);
            Color vignette = warningVignetteColor;
            vignette.a = Mathf.Lerp(warningVignetteColor.a * 0.55f, warningVignetteColor.a, vignettePulse);
            warningVignetteImage.color = vignette;
        }

        if (warningCardImage != null)
        {
            Color card = warningCardColor;
            card.a = cardAlpha;
            warningCardImage.color = card;
        }

        warningCardRect.localScale = new Vector3(scale, scale, 1f);
    }

    void SetWarningVisible(bool visible)
    {
        if (warningCardRect == null)
        {
            return;
        }

        warningCardRect.gameObject.SetActive(visible);
        warningCardRect.localScale = Vector3.one;
        if (warningVignetteImage != null)
        {
            warningVignetteImage.gameObject.SetActive(visible);
        }
    }

    void SetupAlertAudio()
    {
        alertAudioSource = GetComponent<AudioSource>();
        if (alertAudioSource == null)
        {
            alertAudioSource = gameObject.AddComponent<AudioSource>();
        }

        alertAudioSource.playOnAwake = false;
        alertAudioSource.loop = true;
        alertAudioSource.spatialBlend = cameraDetectedSfxIs2D ? 0f : 1f;
        alertAudioSource.volume = cameraDetectedSfxVolume;
    }

    void PlayAlertAudio()
    {
        if (alertAudioSource == null || cameraDetectedSfx == null)
        {
            return;
        }

        alertAudioSource.spatialBlend = cameraDetectedSfxIs2D ? 0f : 1f;
        alertAudioSource.volume = cameraDetectedSfxVolume;

        if (alertAudioSource.clip != cameraDetectedSfx)
        {
            alertAudioSource.clip = cameraDetectedSfx;
        }

        if (!alertAudioSource.isPlaying)
        {
            alertAudioSource.Play();
        }
    }

    void StopAlertAudio()
    {
        if (alertAudioSource != null && alertAudioSource.isPlaying)
        {
            alertAudioSource.Stop();
        }
    }

    float GetDisplayedAlertSecondsRemaining()
    {
        float remain = Mathf.Clamp(alertCountdownRemaining, 0f, alertTriggerDelay);
        return Mathf.Max(0f, Mathf.Round(remain * 10f) * 0.1f);
    }

    void ExecuteAlertAction()
    {
        if (alertActionDone)
        {
            return;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        alertActionDone = true;
        onAlert?.Invoke();

        if (teleportPlayerOnAlert && player != null)
        {
            RespawnPlayerToConfiguredStart();
        }

        // Start counting alert state duration after action fires.
        stateTimer = 0f;
    }

    void CacheStartRespawnPointIfPossible()
    {
        if (player == null)
        {
            return;
        }

        if (playerRespawnPoint != null)
        {
            return;
        }

        Transform respawnTarget = ResolveRespawnTarget();
        cachedStartRespawnPosition = respawnTarget.position;
        cachedStartRespawnRotation = respawnTarget.rotation;
        hasCachedStartRespawnPoint = true;
    }

    void RespawnPlayerToConfiguredStart()
    {
        if (player == null)
        {
            return;
        }

        Transform respawnTarget = ResolveRespawnTarget();

        Vector3 destinationPosition;
        Quaternion destinationRotation;

        if (playerRespawnPoint != null)
        {
            destinationPosition = playerRespawnPoint.position;
            destinationRotation = playerRespawnPoint.rotation;
        }
        else
        {
            destinationPosition = fallbackRespawnPosition;
            destinationRotation = respawnTarget.rotation;
        }

        if (playerRespawnPoint == null && hasCachedStartRespawnPoint && fallbackRespawnPosition == Vector3.zero)
        {
            destinationPosition = cachedStartRespawnPosition;
            destinationRotation = cachedStartRespawnRotation;
        }

        ApplyRespawnTransform(respawnTarget, destinationPosition, destinationRotation);
        StartOrRestartForceRespawn(respawnTarget, destinationPosition, destinationRotation, 0.45f);
    }

    void StartOrRestartForceRespawn(Transform respawnTarget, Vector3 destinationPosition, Quaternion destinationRotation, float durationSeconds)
    {
        if (forceRespawnCoroutine != null)
        {
            StopCoroutine(forceRespawnCoroutine);
        }

        forceRespawnCoroutine = StartCoroutine(ForceRespawnForDuration(respawnTarget, destinationPosition, destinationRotation, durationSeconds));
    }

    IEnumerator ForceRespawnForDuration(Transform respawnTarget, Vector3 destinationPosition, Quaternion destinationRotation, float durationSeconds)
    {
        if (respawnTarget == null)
        {
            yield break;
        }

        CharacterController characterController = respawnTarget.GetComponent<CharacterController>();
        bool hadCharacterController = characterController != null;
        bool wasCharacterControllerEnabled = hadCharacterController && characterController.enabled;
        if (hadCharacterController && wasCharacterControllerEnabled)
        {
            characterController.enabled = false;
        }

        float endTime = Time.unscaledTime + Mathf.Max(0f, durationSeconds);

        while (Time.unscaledTime <= endTime)
        {
            if (respawnTarget == null)
            {
                yield break;
            }

            ApplyRespawnTransform(respawnTarget, destinationPosition, destinationRotation);
            yield return null;
        }

        if (respawnTarget != null)
        {
            ApplyRespawnTransform(respawnTarget, destinationPosition, destinationRotation);
        }

        if (hadCharacterController && characterController != null && wasCharacterControllerEnabled)
        {
            characterController.enabled = true;
        }

        forceRespawnCoroutine = null;
    }

    void ApplyRespawnTransform(Transform respawnTarget, Vector3 destinationPosition, Quaternion destinationRotation)
    {
        Rigidbody rb = respawnTarget.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
        }

        respawnTarget.SetPositionAndRotation(destinationPosition, destinationRotation);
    }

    Transform ResolveRespawnTarget()
    {
        if (player == null)
        {
            return transform;
        }

        CharacterController cc = player.GetComponentInParent<CharacterController>();
        if (cc != null)
        {
            return cc.transform;
        }

        Rigidbody rb = player.GetComponentInParent<Rigidbody>();
        if (rb != null)
        {
            return rb.transform;
        }

        return player;
    }
}
