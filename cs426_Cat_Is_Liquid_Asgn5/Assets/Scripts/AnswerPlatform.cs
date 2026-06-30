using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class AnswerPlatform : MonoBehaviour
{
    [Header("Quiz")]
    public int platformIndex;

    [Header("Interactive Shader States")]
    public Renderer platformRenderer;
    [ColorUsage(true, true)] public Color idleColor = new Color(0.18f, 0.68f, 1.05f, 1f);
    [ColorUsage(true, true)] public Color selectedColor = new Color(0.35f, 1f, 1.25f, 1f);
    [ColorUsage(true, true)] public Color correctColor = new Color(0.2f, 1f, 0.35f, 1f);
    [ColorUsage(true, true)] public Color wrongColor = new Color(1f, 0.18f, 0.12f, 1f);
    [Min(0f)] public float idleEmission = 0.55f;
    [Min(0f)] public float selectedEmission = 1.25f;
    [Min(0f)] public float feedbackEmission = 2.2f;
    [Min(0.05f)] public float feedbackDuration = 0.75f;
    [Min(0.05f)] public float answerCooldown = 0.35f;

    private AdaptiveQuizManager quizManager;
    private InteractableGlowPulse glowScript;
    private Material runtimeMaterial;
    private Coroutine feedbackRoutine;
    private bool playerOnPlatform;
    private float nextAllowedAnswerTime;

    void Start()
    {
        quizManager = Object.FindFirstObjectByType<AdaptiveQuizManager>();
        glowScript = GetComponent<InteractableGlowPulse>();

        if (glowScript == null)
        {
            glowScript = gameObject.AddComponent<InteractableGlowPulse>();
        }

        CacheRenderer();
        ConfigureGlow(idleColor, idleEmission, idleEmission + 0.25f, 0.8f);
        ApplyShaderState(idleColor, idleEmission);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerOnPlatform = true;

        if (Time.time < nextAllowedAnswerTime)
        {
            ApplySelectedState();
            return;
        }

        if (quizManager == null)
        {
            quizManager = Object.FindFirstObjectByType<AdaptiveQuizManager>();
        }

        if (quizManager == null)
        {
            ApplySelectedState();
            return;
        }

        bool isCorrect = platformIndex == quizManager.GetCurrentCorrectIndex();
        quizManager.CheckAnswer(platformIndex);
        nextAllowedAnswerTime = Time.time + answerCooldown;

        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
        }

        feedbackRoutine = StartCoroutine(PlayAnswerFeedback(isCorrect));
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerOnPlatform = false;

        if (feedbackRoutine == null)
        {
            ApplyIdleState();
        }
    }

    IEnumerator PlayAnswerFeedback(bool isCorrect)
    {
        Color feedbackColor = isCorrect ? correctColor : wrongColor;
        ConfigureGlow(feedbackColor, feedbackEmission * 0.65f, feedbackEmission, 1.35f);
        ApplyShaderState(feedbackColor, feedbackEmission);

        yield return new WaitForSeconds(feedbackDuration);

        feedbackRoutine = null;

        if (playerOnPlatform)
        {
            ApplySelectedState();
        }
        else
        {
            ApplyIdleState();
        }
    }

    void ApplySelectedState()
    {
        ConfigureGlow(selectedColor, selectedEmission * 0.65f, selectedEmission, 1.15f);
        ApplyShaderState(selectedColor, selectedEmission);
    }

    void ApplyIdleState()
    {
        ConfigureGlow(idleColor, idleEmission, idleEmission + 0.25f, 0.8f);
        ApplyShaderState(idleColor, idleEmission);
    }

    void ConfigureGlow(Color color, float minEmission, float maxEmission, float pulseSpeed)
    {
        if (glowScript == null)
        {
            return;
        }

        glowScript.targetRenderers = platformRenderer != null ? new[] { platformRenderer } : null;
        glowScript.includeChildRenderers = platformRenderer == null;
        glowScript.glowColor = color;
        glowScript.minEmission = minEmission;
        glowScript.maxEmission = maxEmission;
        glowScript.pulseSpeed = pulseSpeed;
        glowScript.pulse = true;
        glowScript.tintGlowFromSurface = true;
        glowScript.surfaceColorInfluence = 0.78f;
        glowScript.surfaceBrightnessBoost = 1.45f;
        glowScript.useAccentLight = false;
        glowScript.RefreshSetup();
    }

    void ApplyShaderState(Color color, float emissionStrength)
    {
        CacheRenderer();

        if (runtimeMaterial == null)
        {
            return;
        }

        if (runtimeMaterial.HasProperty("_BaseColor"))
        {
            runtimeMaterial.SetColor("_BaseColor", color);
        }

        if (runtimeMaterial.HasProperty("_Color"))
        {
            runtimeMaterial.SetColor("_Color", color);
        }

        if (runtimeMaterial.HasProperty("_EmissionColor"))
        {
            runtimeMaterial.EnableKeyword("_EMISSION");
            runtimeMaterial.SetColor("_EmissionColor", color * emissionStrength);
        }
    }

    void CacheRenderer()
    {
        if (platformRenderer == null)
        {
            platformRenderer = GetComponent<Renderer>();
        }

        if (platformRenderer == null)
        {
            return;
        }

        if (runtimeMaterial == null)
        {
            runtimeMaterial = platformRenderer.material;
        }
    }

    bool IsPlayer(Collider other)
    {
        if (other == null)
        {
            return false;
        }

        Transform root = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform.root;
        return other.CompareTag("Player") || (root != null && root.CompareTag("Player"));
    }
}
