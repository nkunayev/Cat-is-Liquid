using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class BetaVisualPolishController : MonoBehaviour
{
    public const string TargetScenePath = "Assets/Cat is Liquid.unity";

    private static readonly Color InteractableGlowColor = new Color(0.24f, 0.9f, 1.35f, 1f);
    private static readonly Color SoftGlowColor = new Color(0.18f, 0.68f, 1.05f, 1f);
    private static readonly Color PuzzleLightColor = new Color(1f, 0.85f, 0.55f, 1f);
    private static readonly Color HazardLightColor = new Color(1f, 0.25f, 0.25f, 1f);
    private bool applied;

    void Start()
    {
        if (applied)
        {
            return;
        }

        applied = true;
        ApplyEnvironmentLighting();
        ApplyInteractableGlow();
    }

    void ApplyEnvironmentLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.13f, 0.17f, 0.24f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.07f, 0.09f, 0.13f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.04f, 0.05f, 1f);
        RenderSettings.ambientIntensity = 0.78f;
        RenderSettings.reflectionIntensity = 0.8f;

        Light directionalLight = FindDirectionalLight();
        if (directionalLight != null)
        {
            directionalLight.color = new Color(0.85f, 0.91f, 1f, 1f);
            directionalLight.intensity = 0.92f;
            directionalLight.shadows = LightShadows.Soft;
            directionalLight.shadowStrength = 0.75f;
            directionalLight.shadowBias = 0.06f;
            directionalLight.shadowNormalBias = 0.55f;
        }

        TuneNamedLights("Point_Light_Quiz", PuzzleLightColor, 1.25f, 13.5f);
        TuneNamedLights("Point Light", HazardLightColor, 0.8f, 11f);

        MatchingPuzzle matchingPuzzle = Object.FindFirstObjectByType<MatchingPuzzle>();
        if (matchingPuzzle != null)
        {
            CreateOrUpdateAccentLight(
                matchingPuzzle.transform,
                "PuzzleAreaAccent",
                new Vector3(0f, 1.6f, 0f),
                PuzzleLightColor,
                0.9f,
                8f
            );
        }

        DoorController doorController = Object.FindFirstObjectByType<DoorController>();
        if (doorController != null)
        {
            CreateOrUpdateAccentLight(
                doorController.transform,
                "DoorAccessAccent",
                new Vector3(0f, 1.8f, 0f),
                InteractableGlowColor,
                0.95f,
                6.5f
            );
        }

        SecurityCameraFSM securityCamera = Object.FindFirstObjectByType<SecurityCameraFSM>();
        if (securityCamera != null)
        {
            CreateOrUpdateAccentLight(
                securityCamera.transform,
                "CameraHazardAccent",
                new Vector3(0f, 0.65f, 0f),
                HazardLightColor,
                0.45f,
                5.5f
            );
        }
    }

    void ApplyInteractableGlow()
    {
        InteractablePin[] pins = Object.FindObjectsByType<InteractablePin>(FindObjectsSortMode.None);
        for (int i = 0; i < pins.Length; i++)
        {
            if (pins[i] == null)
            {
                continue;
            }

            ConfigureGlow(
                pins[i].gameObject,
                includeChildRenderers: false,
                InteractableGlowColor,
                0.8f,
                1.85f,
                1.1f,
                useAccentLight: true,
                new Vector3(0f, 0.4f, 0f),
                0.32f,
                0.7f,
                3.1f
            );
        }

        MatchButton[] matchButtons = Object.FindObjectsByType<MatchButton>(FindObjectsSortMode.None);
        for (int i = 0; i < matchButtons.Length; i++)
        {
            if (matchButtons[i] == null)
            {
                continue;
            }

            ConfigureGlow(
                matchButtons[i].gameObject,
                includeChildRenderers: false,
                InteractableGlowColor,
                0.7f,
                1.55f,
                1f,
                useAccentLight: true,
                new Vector3(0f, 0.35f, 0f),
                0.22f,
                0.5f,
                2.8f
            );
        }

        AnswerPlatform[] answerPlatforms = Object.FindObjectsByType<AnswerPlatform>(FindObjectsSortMode.None);
        for (int i = 0; i < answerPlatforms.Length; i++)
        {
            if (answerPlatforms[i] == null)
            {
                continue;
            }

            ConfigureGlow(
                answerPlatforms[i].gameObject,
                includeChildRenderers: false,
                SoftGlowColor,
                0.35f,
                0.75f,
                0.8f,
                useAccentLight: false,
                Vector3.zero,
                0f,
                0f,
                0f
            );
        }

        AdaptiveQuizManager quizManager = Object.FindFirstObjectByType<AdaptiveQuizManager>();
        if (quizManager != null && quizManager.boardRenderer != null)
        {
            ConfigureGlow(
                quizManager.boardRenderer.gameObject,
                includeChildRenderers: false,
                SoftGlowColor,
                0.28f,
                0.6f,
                0.55f,
                useAccentLight: false,
                Vector3.zero,
                0f,
                0f,
                0f
            );
        }
    }

    void ConfigureGlow(
        GameObject target,
        bool includeChildRenderers,
        Color glowColor,
        float minEmission,
        float maxEmission,
        float pulseSpeed,
        bool useAccentLight,
        Vector3 accentLightOffset,
        float accentLightMinIntensity,
        float accentLightMaxIntensity,
        float accentLightRange
    )
    {
        if (target == null)
        {
            return;
        }

        InteractableGlowPulse glowPulse = target.GetComponent<InteractableGlowPulse>();
        if (glowPulse == null)
        {
            glowPulse = target.AddComponent<InteractableGlowPulse>();
        }

        glowPulse.targetRenderers = null;
        glowPulse.includeChildRenderers = includeChildRenderers;
        glowPulse.glowColor = glowColor;
        glowPulse.minEmission = minEmission;
        glowPulse.maxEmission = maxEmission;
        glowPulse.pulseSpeed = pulseSpeed;
        glowPulse.pulse = maxEmission > minEmission + 0.01f;
        glowPulse.tintGlowFromSurface = true;
        glowPulse.surfaceColorInfluence = 0.78f;
        glowPulse.surfaceBrightnessBoost = 1.45f;
        glowPulse.useAccentLight = useAccentLight;
        glowPulse.accentLightLocalOffset = accentLightOffset;
        glowPulse.accentLightMinIntensity = accentLightMinIntensity;
        glowPulse.accentLightMaxIntensity = accentLightMaxIntensity;
        glowPulse.accentLightRange = accentLightRange;
        glowPulse.RefreshSetup();
    }

    void TuneNamedLights(string nameToken, Color color, float intensity, float range)
    {
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null || !lights[i].name.Contains(nameToken))
            {
                continue;
            }

            lights[i].color = color;
            lights[i].intensity = intensity;
            lights[i].range = range;
            lights[i].shadows = LightShadows.None;
        }
    }

    void CreateOrUpdateAccentLight(Transform parent, string lightName, Vector3 localOffset, Color color, float intensity, float range)
    {
        if (parent == null)
        {
            return;
        }

        Transform lightTransform = parent.Find(lightName);

        if (lightTransform == null)
        {
            GameObject lightObject = new GameObject(lightName);
            lightTransform = lightObject.transform;
            lightTransform.SetParent(parent, false);
        }

        lightTransform.localPosition = localOffset;

        Light accentLight = lightTransform.GetComponent<Light>();
        if (accentLight == null)
        {
            accentLight = lightTransform.gameObject.AddComponent<Light>();
        }

        accentLight.type = LightType.Point;
        accentLight.color = color;
        accentLight.intensity = intensity;
        accentLight.range = range;
        accentLight.shadows = LightShadows.None;
        accentLight.renderMode = LightRenderMode.Auto;
    }

    Light FindDirectionalLight()
    {
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].name == "Directional Light")
            {
                return lights[i];
            }
        }

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional)
            {
                return lights[i];
            }
        }

        return null;
    }
}

public static class BetaVisualPolishBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (scene.path != BetaVisualPolishController.TargetScenePath)
        {
            return;
        }

        if (Object.FindFirstObjectByType<BetaVisualPolishController>() != null)
        {
            return;
        }

        GameObject polishControllerObject = new GameObject("BetaVisualPolish");
        polishControllerObject.AddComponent<BetaVisualPolishController>();
    }
}
