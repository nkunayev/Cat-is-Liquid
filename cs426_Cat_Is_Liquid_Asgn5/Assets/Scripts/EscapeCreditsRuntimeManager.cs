using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EscapeCreditsRuntimeManager : MonoBehaviour
{
    static EscapeCreditsRuntimeManager instance;

    [Header("Matching")]
    public string outsideGroundName = "Outside_Ground";
    public float groundProximity = 0.9f;

    [Header("Timing")]
    public float showMessageDelay = 1f;
    public float messageToCreditsDelay = 1.8f;
    public int creditsSceneBuildIndex = 0;

    [Header("Rules")]
    public bool requireDoorUnlocked = true;

    [Header("Message")]
    public string escapedMessage = "Cat is Escaped!";
    public float messageFontSize = 62f;
    public Color messageColor = new Color(0.74f, 0.98f, 0.95f, 1f);
    public Color messageOutlineColor = new Color(0.03f, 0.12f, 0.16f, 0.95f);

    Transform player;
    DoorController doorController;
    Collider outsideCollider;
    Renderer outsideRenderer;
    bool sequenceStarted;
    bool initialized;
    bool loggedNoGround;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (instance != null)
        {
            return;
        }

        GameObject go = new GameObject("EscapeCreditsRuntimeManager");
        instance = go.AddComponent<EscapeCreditsRuntimeManager>();
    }

    void Start()
    {
        StartCoroutine(InitializeNextFrame());
    }

    IEnumerator InitializeNextFrame()
    {
        // Wait one frame so scene objects are fully available in both editor play and build.
        yield return null;

        CacheReferencesIfNeeded();
        initialized = true;

        Debug.Log($"EscapeCreditsRuntimeManager: Initialized in scene '{SceneManager.GetActiveScene().name}'. OutsideGround found: {(outsideCollider != null || outsideRenderer != null)}");
    }

    void Update()
    {
        if (sequenceStarted)
        {
            return;
        }

        if (!initialized)
        {
            return;
        }

        CacheReferencesIfNeeded();

        if (player == null)
        {
            return;
        }

        if (outsideCollider == null && outsideRenderer == null)
        {
            if (!loggedNoGround)
            {
                loggedNoGround = true;
                Debug.LogWarning($"EscapeCreditsRuntimeManager: Could not find '{outsideGroundName}'.");
            }
            return;
        }

        if (requireDoorUnlocked && !IsDoorUnlocked())
        {
            return;
        }

        if (IsPlayerOnOutsideGround(player.position))
        {
            sequenceStarted = true;
            Debug.Log("EscapeCreditsRuntimeManager: Escape detected, starting credits sequence.");
            StartCoroutine(EscapeSequence());
        }
    }

    void CacheReferencesIfNeeded()
    {
        if (player == null)
        {
            PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
            if (playerController != null)
            {
                player = playerController.transform;
            }
            else
            {
                FormStateController formController = Object.FindFirstObjectByType<FormStateController>();
                if (formController != null)
                {
                    player = formController.transform;
                }
                else
                {
                    PlayerMovement3D movementController = Object.FindFirstObjectByType<PlayerMovement3D>();
                    if (movementController != null)
                    {
                        player = movementController.transform;
                    }
                }
            }
        }

        if (doorController == null)
        {
            doorController = Object.FindFirstObjectByType<DoorController>();
        }

        if (outsideCollider == null && outsideRenderer == null)
        {
            GameObject outside = FindOutsideGroundObject();
            if (outside != null)
            {
                outsideCollider = outside.GetComponent<Collider>();
                outsideRenderer = outside.GetComponent<Renderer>();
                loggedNoGround = false;
            }
        }
    }

    GameObject FindOutsideGroundObject()
    {
        GameObject exact = GameObject.Find(outsideGroundName);
        if (exact != null)
        {
            return exact;
        }

        GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            GameObject go = all[i];
            if (go == null)
            {
                continue;
            }

            string n = go.name.ToLowerInvariant();
            if (n.Contains("outside_ground") || (n.Contains("outside") && n.Contains("ground")))
            {
                return go;
            }
        }

        return null;
    }

    bool IsDoorUnlocked()
    {
        if (doorController == null)
        {
            return true;
        }

        return doorController.CurrentActivePins >= doorController.requiredPins;
    }

    bool IsPlayerOnOutsideGround(Vector3 playerPosition)
    {
        if (outsideRenderer != null)
        {
            Bounds b = outsideRenderer.bounds;
            bool inXZ = playerPosition.x >= b.min.x && playerPosition.x <= b.max.x &&
                        playerPosition.z >= b.min.z && playerPosition.z <= b.max.z;
            bool inY = playerPosition.y >= b.min.y - groundProximity &&
                       playerPosition.y <= b.max.y + groundProximity;
            if (inXZ && inY)
            {
                return true;
            }
        }

        if (outsideCollider != null)
        {
            Bounds b = outsideCollider.bounds;
            bool inXZ = playerPosition.x >= b.min.x && playerPosition.x <= b.max.x &&
                        playerPosition.z >= b.min.z && playerPosition.z <= b.max.z;
            bool inY = playerPosition.y >= b.min.y - groundProximity &&
                       playerPosition.y <= b.max.y + groundProximity;
            return inXZ && inY;
        }

        return false;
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
