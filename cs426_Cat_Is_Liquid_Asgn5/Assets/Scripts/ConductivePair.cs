using System;
using UnityEngine;

[DisallowMultipleComponent]
public class ConductivePair : MonoBehaviour
{
    [Header("Pair")]
    public string pairName = "Pair";
    public ElectricityPuzzleController puzzleController;
    public bool countsTowardSolution = true;
    public Collider triggerZone;
    public Collider[] triggerZones;
    public string playerTag = "Player";
    public float wrongRouteCooldown = 1.2f;

    [Header("Visuals")]
    public Renderer[] indicatorRenderers;
    public Light[] indicatorLights;
    public Color inactiveColor = new Color(0.18f, 0.18f, 0.18f, 1f);
    public Color activeColor = Color.cyan;
    public Color failColor = Color.red;
    public float inactiveLightIntensity = 0f;
    public float activeLightIntensity = 2f;

    private Collider triggerCollider;
    private bool isPowered;
    private float nextWrongRouteTime;

    public bool IsPowered => isPowered;
    public event Action<ConductivePair> Powered;

    void Awake()
    {
        CacheTriggerCollider();

        ConfigureTriggerZones(true);

        ApplyVisualState(false);
    }

    void OnTriggerEnter(Collider other)
    {
        TryPowerFrom(other);
    }

    void OnTriggerStay(Collider other)
    {
        TryPowerFrom(other);
    }

    public void SetPuzzleController(ElectricityPuzzleController controller)
    {
        puzzleController = controller;
    }

    public void RefreshVisuals()
    {
        CacheTriggerCollider();
        ConfigureTriggerZones(!isPowered);

        ApplyVisualState(isPowered);
    }

    void TryPowerFrom(Collider other)
    {
        if (isPowered || other == null || !IsLiquidPlayer(other))
        {
            return;
        }

        if (!countsTowardSolution)
        {
            NotifyWrongRoute();
            return;
        }

        isPowered = true;
        ApplyVisualState(true);

        ConfigureTriggerZones(false);

        Debug.Log($"Conductive pair powered: {pairName}", this);
        Powered?.Invoke(this);

        if (puzzleController != null)
        {
            puzzleController.NotifyPairPowered(this);
        }
    }

    public void ResetPower()
    {
        if (!countsTowardSolution)
        {
            ConfigureTriggerZones(true);
            ApplyVisualState(false);
            return;
        }

        isPowered = false;
        ConfigureTriggerZones(true);
        ApplyVisualState(false);
    }

    public void ShowFailVisual()
    {
        ApplyColor(failColor, activeLightIntensity);
    }

    void NotifyWrongRoute()
    {
        if (Time.time < nextWrongRouteTime)
        {
            return;
        }

        nextWrongRouteTime = Time.time + wrongRouteCooldown;
        ShowFailVisual();

        if (puzzleController != null)
        {
            puzzleController.NotifyWrongRouteActivated(this);
        }
    }

    void CacheTriggerCollider()
    {
        triggerCollider = triggerZone != null ? triggerZone : triggerCollider;

        if (triggerCollider == null)
        {
            triggerCollider = GetComponent<Collider>();
        }

        if ((triggerZones == null || triggerZones.Length == 0) && triggerCollider != null)
        {
            triggerZones = new[] { triggerCollider };
        }
    }

    void ConfigureTriggerZones(bool enabled)
    {
        if (triggerZones != null && triggerZones.Length > 0)
        {
            for (int i = 0; i < triggerZones.Length; i++)
            {
                if (triggerZones[i] != null)
                {
                    triggerZones[i].isTrigger = true;
                    triggerZones[i].enabled = enabled;
                }
            }

            return;
        }

        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
            triggerCollider.enabled = enabled;
        }
    }

    bool IsLiquidPlayer(Collider other)
    {
        Transform root = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform.root;
        bool taggedPlayer = string.IsNullOrEmpty(playerTag)
            || other.CompareTag(playerTag)
            || (root != null && root.CompareTag(playerTag));

        if (!taggedPlayer)
        {
            return false;
        }

        FormStateController formState = other.GetComponentInParent<FormStateController>();
        if (formState != null && formState.enabled)
        {
            return !formState.IsSolid;
        }

        PlayerController legacyController = other.GetComponentInParent<PlayerController>();
        if (legacyController != null && legacyController.enabled)
        {
            return !legacyController.IsSolid;
        }

        PlayerMovement3D movement = other.GetComponentInParent<PlayerMovement3D>();
        return movement != null && movement.enabled && movement.CurrentForm == PlayerMovement3D.MovementForm.Liquid;
    }

    void ApplyVisualState(bool powered)
    {
        Color targetColor = powered ? activeColor : inactiveColor;
        float targetIntensity = powered ? activeLightIntensity : inactiveLightIntensity;
        ApplyColor(targetColor, targetIntensity);
    }

    void ApplyColor(Color targetColor, float targetIntensity)
    {
        if (indicatorRenderers != null)
        {
            for (int i = 0; i < indicatorRenderers.Length; i++)
            {
                if (indicatorRenderers[i] != null)
                {
                    indicatorRenderers[i].material.color = targetColor;
                }
            }
        }

        if (indicatorLights != null)
        {
            for (int i = 0; i < indicatorLights.Length; i++)
            {
                if (indicatorLights[i] != null)
                {
                    indicatorLights[i].color = targetColor;
                    indicatorLights[i].intensity = targetIntensity;
                    indicatorLights[i].enabled = targetIntensity > 0f;
                }
            }
        }
    }
}
