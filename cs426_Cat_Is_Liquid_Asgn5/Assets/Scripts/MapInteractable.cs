using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MapInteractable : MonoBehaviour
{
    public static bool IsAnyMapOpen { get; private set; }
    public static bool HasOpenedMap { get; private set; }
    public static bool ShouldBlockInteraction => IsAnyMapOpen || Time.frameCount <= suppressInteractionUntilFrame;

    private static int suppressInteractionUntilFrame = -1;

    [Header("Map")]
    public Texture mapTexture;
    public string title = "Laboratory Map";
    public string closeHint = "Press E or Esc to close";

    [Header("UI")]
    public Color backdropColor = new Color(0f, 0f, 0f, 0.72f);
    public Color panelColor = new Color(0.08f, 0.1f, 0.12f, 0.96f);
    public Color textColor = Color.white;
    public int sortingOrder = 60;
    public Vector2 maxMapSize = new Vector2(1500f, 850f);

    private Canvas mapCanvas;
    private PlayerMovement3D lockedPlayerMovement;
    private SimpleMouseLook disabledMouseLook;
    private int openedFrame = -1;
    private bool isOpen;

    void Update()
    {
        if (!isOpen || Keyboard.current == null)
        {
            return;
        }

        if (Time.frameCount > openedFrame &&
            (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
        {
            HideMap();
        }
    }

    void OnDisable()
    {
        HideMap();
    }

    public void ShowMap(PlayerMovement3D playerMovement = null)
    {
        if (mapTexture == null)
        {
            Debug.LogWarning($"{name}: MapInteractable needs a map texture assigned.");
            return;
        }

        if (mapCanvas == null)
        {
            CreateMapCanvas();
        }

        lockedPlayerMovement = playerMovement;
        if (lockedPlayerMovement != null)
        {
            lockedPlayerMovement.InputLocked = true;
        }

        SimpleMouseLook mouseLook = FindFirstObjectByType<SimpleMouseLook>();
        if (mouseLook != null && mouseLook.enabled)
        {
            disabledMouseLook = mouseLook;
            disabledMouseLook.enabled = false;
        }

        mapCanvas.gameObject.SetActive(true);
        isOpen = true;
        IsAnyMapOpen = true;
        HasOpenedMap = true;
        openedFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void HideMap()
    {
        if (mapCanvas != null)
        {
            mapCanvas.gameObject.SetActive(false);
        }

        if (lockedPlayerMovement != null)
        {
            lockedPlayerMovement.InputLocked = false;
            lockedPlayerMovement = null;
        }

        if (disabledMouseLook != null)
        {
            disabledMouseLook.enabled = true;
            disabledMouseLook = null;
        }

        isOpen = false;
        IsAnyMapOpen = false;
        suppressInteractionUntilFrame = Time.frameCount + 1;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneReset()
    {
        SceneManager.sceneLoaded -= ResetSceneProgress;
        SceneManager.sceneLoaded += ResetSceneProgress;
        ResetProgress();
    }

    private static void ResetSceneProgress(Scene scene, LoadSceneMode mode)
    {
        ResetProgress();
    }

    private static void ResetProgress()
    {
        IsAnyMapOpen = false;
        HasOpenedMap = false;
        suppressInteractionUntilFrame = -1;
    }

    void CreateMapCanvas()
    {
        GameObject canvasObject = new GameObject($"{name}_MapCanvas");
        mapCanvas = canvasObject.AddComponent<Canvas>();
        mapCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        mapCanvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        Image backdrop = CreateImage("Backdrop", canvasObject.transform, backdropColor);
        RectTransform backdropRect = backdrop.rectTransform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        Image panel = CreateImage("Panel", canvasObject.transform, panelColor);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(maxMapSize.x + 80f, maxMapSize.y + 140f);

        Text titleText = CreateText("Title", panelRect, title, 38, TextAnchor.MiddleCenter);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -22f);
        titleRect.sizeDelta = new Vector2(-60f, 46f);

        RawImage mapImage = new GameObject("MapImage").AddComponent<RawImage>();
        mapImage.transform.SetParent(panelRect, false);
        mapImage.texture = mapTexture;
        mapImage.color = Color.white;

        RectTransform mapRect = mapImage.rectTransform;
        mapRect.anchorMin = new Vector2(0.5f, 0.5f);
        mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapRect.pivot = new Vector2(0.5f, 0.5f);
        mapRect.anchoredPosition = new Vector2(0f, -6f);
        mapRect.sizeDelta = GetMapDisplaySize();

        Text hintText = CreateText("CloseHint", panelRect, closeHint, 24, TextAnchor.MiddleCenter);
        RectTransform hintRect = hintText.rectTransform;
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 24f);
        hintRect.sizeDelta = new Vector2(-60f, 40f);

        mapCanvas.gameObject.SetActive(false);
    }

    Image CreateImage(string objectName, Transform parent, Color color)
    {
        Image image = new GameObject(objectName).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    Text CreateText(string objectName, Transform parent, string message, int size, TextAnchor alignment)
    {
        Text text = new GameObject(objectName).AddComponent<Text>();
        text.transform.SetParent(parent, false);
        text.text = message;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = alignment;
        text.color = textColor;
        text.raycastTarget = false;
        return text;
    }

    Vector2 GetMapDisplaySize()
    {
        if (mapTexture == null || mapTexture.width <= 0 || mapTexture.height <= 0)
        {
            return maxMapSize;
        }

        float scale = Mathf.Min(maxMapSize.x / mapTexture.width, maxMapSize.y / mapTexture.height);
        return new Vector2(mapTexture.width * scale, mapTexture.height * scale);
    }
}
