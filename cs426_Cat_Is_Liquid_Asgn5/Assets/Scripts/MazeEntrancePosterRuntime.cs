using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public static class MazeEntrancePosterRuntime
{
    private const string TargetSceneName = "Cat is Liquid";
    private const string RootName = "MazeEntrancePoster_Auto";

    private static readonly Vector3 PosterPosition = new Vector3(-46.68f, 7.25f, 66.35f);
    private static readonly Quaternion PosterRotation = Quaternion.Euler(0f, 180f, 0f);
    private static readonly Vector3 PosterScale = new Vector3(0.01f, 0.01f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreatePosterAfterSceneLoad()
    {
        CreateOrUpdatePosterForScene(SceneManager.GetActiveScene());
    }

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void EnsurePosterInEditor()
    {
        if (Application.isPlaying)
        {
            return;
        }

        CreateOrUpdatePosterForScene(SceneManager.GetActiveScene());
        EditorSceneManager.sceneOpened -= OnEditorSceneOpened;
        EditorSceneManager.sceneOpened += OnEditorSceneOpened;
    }

    private static void OnEditorSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (Application.isPlaying)
        {
            return;
        }

        CreateOrUpdatePosterForScene(scene);
    }
#endif

    private static void CreateOrUpdatePosterForScene(Scene activeScene)
    {
        if (!activeScene.IsValid() || activeScene.name != TargetSceneName)
        {
            return;
        }

        GameObject root = GameObject.Find(RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
        }

        root.transform.SetPositionAndRotation(PosterPosition, PosterRotation);

        Canvas canvas = GetOrAdd<Canvas>(root);
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = null;

        CanvasScaler scaler = GetOrAdd<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.dynamicPixelsPerUnit = 10f;

        GetOrAdd<GraphicRaycaster>(root);

        RectTransform rootRect = GetOrAdd<RectTransform>(root);
        rootRect.sizeDelta = new Vector2(300f, 150f);
        rootRect.localScale = PosterScale;

        RectTransform bgRect = CreateOrGetImage(root.transform, "PosterBG_Auto", new Color(0.08f, 0.10f, 0.16f, 0.92f));
        bgRect.anchorMin = new Vector2(0.5f, 0.5f);
        bgRect.anchorMax = new Vector2(0.5f, 0.5f);
        bgRect.pivot = new Vector2(0.5f, 0.5f);
        bgRect.anchoredPosition = Vector2.zero;
        bgRect.sizeDelta = new Vector2(300f, 150f);
        bgRect.SetAsFirstSibling();

        RectTransform textRect = CreateOrGetText(root.transform, "PosterText_Auto", out TextMeshProUGUI tmp);
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(300f, 150f);

        tmp.text = "Maze";
        tmp.color = Color.white;
        tmp.fontSize = 84f;
        tmp.enableAutoSizing = false;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.isTextObjectScaleStatic = true;
        tmp.raycastTarget = false;
    }

    private static RectTransform CreateOrGetImage(Transform parent, string childName, Color color)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            child = new GameObject(childName).transform;
            child.SetParent(parent, false);
        }

        Image image = GetOrAdd<Image>(child.gameObject);
        image.color = color;
        return GetOrAdd<RectTransform>(child.gameObject);
    }

    private static RectTransform CreateOrGetText(Transform parent, string childName, out TextMeshProUGUI tmp)
    {
        Transform child = parent.Find(childName);
        if (child == null)
        {
            child = new GameObject(childName).transform;
            child.SetParent(parent, false);
        }

        tmp = GetOrAdd<TextMeshProUGUI>(child.gameObject);
        tmp.font = TMP_Settings.defaultFontAsset;
        if (tmp.font == null && Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") != null)
        {
            tmp.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }
        if (tmp.font == null)
        {
            TMP_FontAsset[] loadedFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (loadedFonts != null && loadedFonts.Length > 0)
            {
                tmp.font = loadedFonts[0];
            }
        }
        tmp.enabled = true;

        return GetOrAdd<RectTransform>(child.gameObject);
    }

    private static T GetOrAdd<T>(GameObject obj) where T : Component
    {
        T existing = obj.GetComponent<T>();
        if (existing != null)
        {
            return existing;
        }

        return obj.AddComponent<T>();
    }
}
