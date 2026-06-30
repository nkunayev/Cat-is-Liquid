using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController))]
public class LiquidFormTimer : MonoBehaviour
{
    [Header("Timer Settings")]
    public bool useLiquidTimer = true;
    public float maxLiquidTime = 6f;
    public float drainPerSecond = 1f;
    public float refillPerSecond = 0.75f;
    public bool showTimerOnlyWhileLiquid = true;

    [Header("Auto Return")]
    public bool autoReturnToSolidWhenEmpty = true;
    public float autoReturnRetryDelay = 0.35f;

    private PlayerController playerController;
    private FormStateController formStateController;
    private float currentLiquidTime;
    private float nextAutoReturnTime;
    private bool hasShownBlockedWarningAtEmpty;
    private bool requireLiquidInputReleaseAfterEmpty;

    public float CurrentLiquidTime => currentLiquidTime;
    public float NormalizedTime => maxLiquidTime <= 0f ? 0f : Mathf.Clamp01(currentLiquidTime / maxLiquidTime);
    public bool ShouldDisplayTimer => useLiquidTimer && (!showTimerOnlyWhileLiquid || !GetIsSolid());
    public bool CanEnterLiquidForm => !useLiquidTimer || (currentLiquidTime > 0f && !requireLiquidInputReleaseAfterEmpty);

    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        formStateController = GetComponent<FormStateController>();
        currentLiquidTime = Mathf.Max(0f, maxLiquidTime);
    }

    void Update()
    {
        if (!useLiquidTimer || playerController == null)
        {
            return;
        }

        float delta = Time.deltaTime;

        if (GetIsSolid())
        {
            currentLiquidTime += refillPerSecond * delta;
            hasShownBlockedWarningAtEmpty = false;
        }
        else
        {
            currentLiquidTime -= drainPerSecond * delta;

            if (autoReturnToSolidWhenEmpty && currentLiquidTime <= 0f && Time.time >= nextAutoReturnTime)
            {
                requireLiquidInputReleaseAfterEmpty = true;
                bool sendBlockedWarning = !hasShownBlockedWarningAtEmpty;
                bool returnedToSolid = TryReturnToSolid(sendBlockedWarning);

                if (returnedToSolid)
                {
                    hasShownBlockedWarningAtEmpty = false;
                }
                else
                {
                    hasShownBlockedWarningAtEmpty = true;
                    nextAutoReturnTime = Time.time + autoReturnRetryDelay;
                }
            }
        }

        currentLiquidTime = Mathf.Clamp(currentLiquidTime, 0f, maxLiquidTime);
    }

    public void NotifyLiquidFormInputReleased()
    {
        requireLiquidInputReleaseAfterEmpty = false;
    }

    bool GetIsSolid()
    {
        if (playerController != null && playerController.isActiveAndEnabled)
        {
            return playerController.IsSolid;
        }

        if (formStateController != null && formStateController.isActiveAndEnabled)
        {
            return formStateController.IsSolid;
        }

        return true;
    }

    bool TryReturnToSolid(bool sendBlockedWarning)
    {
        if (playerController != null && playerController.isActiveAndEnabled)
        {
            return playerController.TryReturnToSolid(sendBlockedWarning);
        }

        if (formStateController != null && formStateController.isActiveAndEnabled)
        {
            return formStateController.TryReturnToSolid(sendBlockedWarning);
        }

        return false;
    }

    public void ResetTimer()
    {
        currentLiquidTime = Mathf.Max(0f, maxLiquidTime);
        hasShownBlockedWarningAtEmpty = false;
        nextAutoReturnTime = 0f;
        requireLiquidInputReleaseAfterEmpty = false;
    }
}
