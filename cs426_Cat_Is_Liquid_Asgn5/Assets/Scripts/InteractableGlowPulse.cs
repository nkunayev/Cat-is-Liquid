using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class InteractableGlowPulse : MonoBehaviour
{
    [Header("Targets")]
    public Renderer[] targetRenderers;
    public bool includeChildRenderers;

    [Header("Emission")]
    [ColorUsage(true, true)] public Color glowColor = new Color(0.18f, 0.85f, 1.2f, 1f);
    [Min(0f)] public float minEmission = 0.45f;
    [Min(0f)] public float maxEmission = 0.95f;
    [Min(0.01f)] public float pulseSpeed = 1f;
    public bool pulse = true;
    public bool tintGlowFromSurface = true;
    [Range(0f, 1f)] public float surfaceColorInfluence = 0.72f;
    [Min(1f)] public float surfaceBrightnessBoost = 1.35f;

    [Header("Accent Light")]
    public bool useAccentLight = true;
    public Light accentLight;
    public Vector3 accentLightLocalOffset = new Vector3(0f, 0.55f, 0f);
    public float accentLightMinIntensity = 0.2f;
    public float accentLightMaxIntensity = 0.45f;
    public float accentLightRange = 3f;

    private readonly List<Material> runtimeMaterials = new List<Material>();
    private readonly List<Color> baseEmissionColors = new List<Color>();
    private bool initialized;

    void Awake()
    {
        Initialize();
        ApplyGlow(maxEmission);
    }

    void OnEnable()
    {
        Initialize();
        ApplyGlow(maxEmission);
    }

    void Update()
    {
        if (!initialized)
        {
            return;
        }

        float emissionStrength = maxEmission;

        if (pulse)
        {
            float wave = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            emissionStrength = Mathf.Lerp(minEmission, maxEmission, wave);
        }

        ApplyGlow(emissionStrength);
    }

    void OnDisable()
    {
        RestoreEmission();

        if (accentLight != null)
        {
            accentLight.enabled = false;
        }
    }

    public void RefreshSetup()
    {
        RestoreEmission();
        runtimeMaterials.Clear();
        baseEmissionColors.Clear();
        initialized = false;
        Initialize();
        ApplyGlow(maxEmission);
    }

    void Initialize()
    {
        if (initialized)
        {
            if (accentLight != null && useAccentLight)
            {
                accentLight.enabled = true;
            }

            return;
        }

        runtimeMaterials.Clear();
        baseEmissionColors.Clear();

        Renderer[] renderers = ResolveRenderers();

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
            {
                continue;
            }

            Material[] materials = renderers[i].materials;

            for (int j = 0; j < materials.Length; j++)
            {
                Material material = materials[j];

                if (material == null || !material.HasProperty("_EmissionColor"))
                {
                    continue;
                }

                material.EnableKeyword("_EMISSION");
                runtimeMaterials.Add(material);
                baseEmissionColors.Add(material.GetColor("_EmissionColor"));
            }
        }

        SetupAccentLight();
        initialized = true;
    }

    Renderer[] ResolveRenderers()
    {
        if (targetRenderers != null && targetRenderers.Length > 0)
        {
            return targetRenderers;
        }

        if (includeChildRenderers)
        {
            return GetComponentsInChildren<Renderer>(true);
        }

        Renderer rendererOnObject = GetComponent<Renderer>();
        return rendererOnObject != null ? new[] { rendererOnObject } : System.Array.Empty<Renderer>();
    }

    void SetupAccentLight()
    {
        if (!useAccentLight)
        {
            if (accentLight != null)
            {
                accentLight.enabled = false;
            }

            return;
        }

        if (accentLight == null)
        {
            Transform child = transform.Find("GlowAccentLight");

            if (child == null)
            {
                GameObject accentLightObject = new GameObject("GlowAccentLight");
                child = accentLightObject.transform;
                child.SetParent(transform, false);
            }

            accentLight = child.GetComponent<Light>();

            if (accentLight == null)
            {
                accentLight = child.gameObject.AddComponent<Light>();
            }
        }

        accentLight.type = LightType.Point;
        accentLight.shadows = LightShadows.None;
        accentLight.renderMode = LightRenderMode.Auto;
        accentLight.color = glowColor;
        accentLight.range = accentLightRange;
        accentLight.transform.localPosition = accentLightLocalOffset;
        accentLight.enabled = true;
    }

    void ApplyGlow(float emissionStrength)
    {
        Color accentColor = glowColor;

        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            Color tintedGlow = glowColor;

            if (tintGlowFromSurface && TryGetSurfaceColor(runtimeMaterials[i], out Color surfaceColor))
            {
                Color boostedSurface = BoostSurfaceColor(surfaceColor);
                tintedGlow = Color.Lerp(glowColor, boostedSurface, surfaceColorInfluence);
            }

            runtimeMaterials[i].SetColor("_EmissionColor", baseEmissionColors[i] + (tintedGlow * emissionStrength));

            if (i == 0)
            {
                accentColor = tintedGlow;
            }
        }

        if (accentLight != null && useAccentLight)
        {
            float t = Mathf.InverseLerp(minEmission, Mathf.Max(minEmission + 0.0001f, maxEmission), emissionStrength);
            accentLight.color = accentColor;
            accentLight.range = accentLightRange;
            accentLight.intensity = Mathf.Lerp(accentLightMinIntensity, accentLightMaxIntensity, t);
            accentLight.enabled = true;
        }
    }

    bool TryGetSurfaceColor(Material material, out Color surfaceColor)
    {
        if (material.HasProperty("_BaseColor"))
        {
            surfaceColor = material.GetColor("_BaseColor");
            return true;
        }

        if (material.HasProperty("_Color"))
        {
            surfaceColor = material.GetColor("_Color");
            return true;
        }

        surfaceColor = glowColor;
        return false;
    }

    Color BoostSurfaceColor(Color surfaceColor)
    {
        Color softened = Color.Lerp(surfaceColor, Color.white, 0.18f);
        return new Color(
            softened.r * surfaceBrightnessBoost,
            softened.g * surfaceBrightnessBoost,
            softened.b * surfaceBrightnessBoost,
            1f
        );
    }

    void RestoreEmission()
    {
        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                runtimeMaterials[i].SetColor("_EmissionColor", baseEmissionColors[i]);
            }
        }
    }
}
