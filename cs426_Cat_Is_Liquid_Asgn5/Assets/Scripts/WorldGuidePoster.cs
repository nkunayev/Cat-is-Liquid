using TMPro;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class WorldGuidePoster : MonoBehaviour
{
    [Header("Poster Size (world units)")]
    public Vector2 posterSize = new Vector2(4.2f, 2.6f);
    public Vector3 localOffset = new Vector3(0f, 0f, -0.02f);

    [Header("Theme Colors")]
    public Color backgroundColor = new Color(0.08f, 0.10f, 0.16f, 0.92f);
    public Color borderColor = new Color(0.35f, 0.42f, 0.55f, 1f);
    public Color titleColor = new Color(0.77f, 0.94f, 1f, 1f);
    public Color accentColor = new Color(0.38f, 0.90f, 0.78f, 1f);
    public Color bodyColor = new Color(0.93f, 0.96f, 1f, 1f);

    [Header("Text")]
    public string title = "LAB ESCAPE GUIDE";
    public float titleFontSize = 52f;
    public float bodyFontSize = 30f;
    [TextArea(7, 14)]
    public string body =
        "Controls\n" +
        "WASD Move  |  Space Jump  |  Hold Shift Liquid Form  |  E Interact\n\n" +
        "Rules\n" +
        "- Collect 4 access keys (pins) to open the exit.\n" +
        "- Avoid security camera detection.\n\n" +
        "Forms\n" +
        "- Solid: can jump and clear obstacles.\n" +
        "- Liquid: cannot jump but can fit through tight spaces.";

    private const string CanvasName = "GuidePosterCanvas";
    private const string BgName = "PosterBG";
    private const string BorderName = "PosterBorder";
    private const string TitleName = "PosterTitle";
    private const string BodyName = "PosterBody";

    void Awake()
    {
        BuildOrRefresh();
    }

    void OnEnable()
    {
        BuildOrRefresh();
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorApplication.delayCall += DelayedEditorRefresh;
        }
#endif
    }

#if UNITY_EDITOR
    void DelayedEditorRefresh()
    {
        if (this == null || gameObject == null)
        {
            return;
        }

        BuildOrRefresh();
    }
#endif

    [ContextMenu("Rebuild Poster")]
    public void RebuildPoster()
    {
        BuildOrRefresh();
    }

    void BuildOrRefresh()
    {
        Transform canvasTransform = transform.Find(CanvasName);
        if (canvasTransform == null)
        {
            GameObject canvasObject = new GameObject(CanvasName);
            canvasTransform = canvasObject.transform;
            canvasTransform.SetParent(transform, false);
        }

        canvasTransform.localPosition = localOffset;
        canvasTransform.localRotation = Quaternion.identity;
        canvasTransform.localScale = Vector3.one;

        Canvas canvas = GetOrAdd<Canvas>(canvasTransform.gameObject);
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = null;

        GetOrAdd<GraphicRaycaster>(canvasTransform.gameObject);
        CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvasTransform.gameObject);
        scaler.dynamicPixelsPerUnit = 10f;

        RectTransform canvasRect = canvasTransform.GetComponent<RectTransform>();
        if (canvasRect == null)
        {
            canvasRect = canvasTransform.gameObject.AddComponent<RectTransform>();
        }
        canvasRect.sizeDelta = new Vector2(1000f, 620f);

        RectTransform bgRect = CreateOrGetImage(canvasTransform, BgName, backgroundColor);
        bgRect.anchorMin = new Vector2(0f, 0f);
        bgRect.anchorMax = new Vector2(1f, 1f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        RectTransform borderRect = CreateOrGetImage(canvasTransform, BorderName, borderColor);
        borderRect.anchorMin = new Vector2(0f, 0f);
        borderRect.anchorMax = new Vector2(1f, 1f);
        borderRect.offsetMin = new Vector2(5f, 5f);
        borderRect.offsetMax = new Vector2(-5f, -5f);
        borderRect.SetAsFirstSibling();

        RectTransform titleRect = CreateOrGetText(canvasTransform, TitleName, out TextMeshProUGUI titleTmp);
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.offsetMin = new Vector2(36f, -86f);
        titleRect.offsetMax = new Vector2(-36f, -20f);
        titleTmp.text = $"<color=#{ColorUtility.ToHtmlStringRGB(accentColor)}>■</color>  {title}";
        titleTmp.fontSize = titleFontSize;
        titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        titleTmp.color = titleColor;

        RectTransform bodyRect = CreateOrGetText(canvasTransform, BodyName, out TextMeshProUGUI bodyTmp);
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(36f, 28f);
        bodyRect.offsetMax = new Vector2(-36f, -96f);
        bodyTmp.text = GetSanitizedBody();
        bodyTmp.fontSize = bodyFontSize;
        bodyTmp.alignment = TextAlignmentOptions.TopLeft;
        bodyTmp.color = bodyColor;
        bodyTmp.textWrappingMode = TextWrappingModes.Normal;
        bodyTmp.overflowMode = TextOverflowModes.Overflow;

        // Convert canvas pixel size to world size.
        canvasTransform.localScale = new Vector3(
            posterSize.x / canvasRect.sizeDelta.x,
            posterSize.y / canvasRect.sizeDelta.y,
            1f
        );
    }

    RectTransform CreateOrGetImage(Transform parent, string childName, Color color)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            child = new GameObject(childName).transform;
            child.SetParent(parent, false);
        }

        Image image = GetOrAdd<Image>(child.gameObject);
        image.color = color;
        return child.GetComponent<RectTransform>();
    }

    RectTransform CreateOrGetText(Transform parent, string childName, out TextMeshProUGUI tmp)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            child = new GameObject(childName).transform;
            child.SetParent(parent, false);
        }

        tmp = GetOrAdd<TextMeshProUGUI>(child.gameObject);
        tmp.font = TMP_Settings.defaultFontAsset;
        if (tmp.font == null)
        {
            tmp.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }
        tmp.enabled = true;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.fontStyle = FontStyles.Bold;
        return child.GetComponent<RectTransform>();
    }

    string GetSanitizedBody()
    {
        string sanitizedBody = body ?? string.Empty;
        sanitizedBody = sanitizedBody.Replace("  |  T Quiz", string.Empty);
        sanitizedBody = sanitizedBody.Replace("|  T Quiz", string.Empty);
        sanitizedBody = sanitizedBody.Replace("T Quiz", string.Empty);
        sanitizedBody = sanitizedBody.Replace("  \n", "\n");
        return sanitizedBody;
    }

    T GetOrAdd<T>(GameObject obj) where T : Component
    {
        T existing = obj.GetComponent<T>();
        if (existing != null)
        {
            return existing;
        }

        return obj.AddComponent<T>();
    }
}
