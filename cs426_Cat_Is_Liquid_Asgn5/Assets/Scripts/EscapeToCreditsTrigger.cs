using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EscapeToCreditsTrigger : MonoBehaviour
{
    [Header("Detection")]
    public string playerTag = "Player";
    public bool requireDoorUnlocked = true;
    public DoorController exitDoorController;

    [Header("Timing")]
    public float showMessageDelay = 1f;
    public float messageToCreditsDelay = 1.8f;
    public int creditsSceneBuildIndex = 0;

    [Header("Bounds Poll Fallback")]
    public bool enableBoundsPolling = true;
    public float maxGroundContactDistance = 0.85f;

    [Header("Escape Message")]
    public string escapedMessage = "Cat is Escaped!";
    public float messageFontSize = 62f;
    public Color messageColor = new Color(0.74f, 0.98f, 0.95f, 1f);
    public Color messageOutlineColor = new Color(0.03f, 0.12f, 0.16f, 0.95f);

    bool started;
    Collider outsideGroundCollider;
    Renderer outsideGroundRenderer;
    Transform cachedPlayer;

    void Awake()
    {
        outsideGroundCollider = GetComponent<Collider>();
        outsideGroundRenderer = GetComponent<Renderer>();

        if (exitDoorController == null)
        {
            exitDoorController = Object.FindFirstObjectByType<DoorController>();
        }
    }

    void Update()
    {
        if (started || !enableBoundsPolling || outsideGroundCollider == null)
        {
            return;
        }

        if (cachedPlayer == null)
        {
            cachedPlayer = FindPlayerTransform();
            if (cachedPlayer == null)
            {
                return;
            }
        }

        if (outsideGroundCollider != null)
        {
            Vector3 closest = outsideGroundCollider.ClosestPoint(cachedPlayer.position);
            float distance = Vector3.Distance(closest, cachedPlayer.position);
            if (distance <= maxGroundContactDistance)
            {
                TryStartSequence(cachedPlayer);
                return;
            }
        }

        if (outsideGroundRenderer != null)
        {
            Bounds b = outsideGroundRenderer.bounds;
            Vector3 p = cachedPlayer.position;
            bool inXZ = p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z;
            bool inYBand = p.y >= (b.min.y - maxGroundContactDistance) && p.y <= (b.max.y + maxGroundContactDistance);
            if (inXZ && inYBand)
            {
                TryStartSequence(cachedPlayer);
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        TryStartSequence(other != null ? other.transform : null);
    }

    void OnCollisionEnter(Collision collision)
    {
        TryStartSequence(collision != null ? collision.transform : null);
    }

    void TryStartSequence(Transform hitTransform)
    {
        if (started || !IsPlayer(hitTransform))
        {
            return;
        }

        if (requireDoorUnlocked && !IsDoorUnlocked())
        {
            Debug.Log("EscapeToCreditsTrigger: Player reached Outside_Ground but door is not unlocked yet.");
            return;
        }

        started = true;
        Debug.Log("EscapeToCreditsTrigger: Escape detected. Starting end sequence.");
        StartCoroutine(EscapeSequence());
    }

    bool IsPlayer(Transform hitTransform)
    {
        if (hitTransform == null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(playerTag) && hitTransform.CompareTag(playerTag))
        {
            return true;
        }

        if (hitTransform.GetComponentInParent<PlayerController>() != null)
        {
            return true;
        }

        if (hitTransform.GetComponentInParent<FormStateController>() != null)
        {
            return true;
        }

        if (hitTransform.GetComponentInParent<PlayerMovement3D>() != null)
        {
            return true;
        }

        return false;
    }

    Transform FindPlayerTransform()
    {
        PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
        if (playerController != null)
        {
            return playerController.transform;
        }

        FormStateController formController = Object.FindFirstObjectByType<FormStateController>();
        if (formController != null)
        {
            return formController.transform;
        }

        PlayerMovement3D movementController = Object.FindFirstObjectByType<PlayerMovement3D>();
        if (movementController != null)
        {
            return movementController.transform;
        }

        return null;
    }

    bool IsDoorUnlocked()
    {
        if (exitDoorController == null)
        {
            return true;
        }

        return exitDoorController.CurrentActivePins >= exitDoorController.requiredPins;
    }

    IEnumerator EscapeSequence()
    {
        yield return new WaitForSeconds(showMessageDelay);

        Canvas messageCanvas = CreateMessageCanvas();
        yield return new WaitForSeconds(messageToCreditsDelay);

        if (messageCanvas != null)
        {
            Destroy(messageCanvas.gameObject);
        }

        EndingFlowState.QueueCreditsOnNextMenuLoad();
        SceneManager.LoadScene(creditsSceneBuildIndex);
    }

    Canvas CreateMessageCanvas()
    {
        GameObject canvasObject = new GameObject("EscapeMessageCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject textObject = new GameObject("EscapeMessageText");
        textObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(980f, 140f);
        rect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.font = ResolveFont();
        tmp.text = escapedMessage;
        tmp.fontSize = messageFontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = messageColor;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = messageOutlineColor;
        tmp.raycastTarget = false;

        return canvas;
    }

    TMP_FontAsset ResolveFont()
    {
        TMP_FontAsset f = TMP_Settings.defaultFontAsset;
        if (f == null)
        {
            f = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }
        return f;
    }
}
