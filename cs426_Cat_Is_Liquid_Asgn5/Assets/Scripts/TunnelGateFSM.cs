using UnityEngine;

public class TunnelGateFSM : MonoBehaviour
{
    public enum GateState
    {
        Opening,
        Closing
    }

    [Header("Timing")]
    public float phaseDuration = 2.5f;

    [Header("Positions")]
    public bool useConfiguredClosedPosition = true;
    public Vector3 closedPosition = new Vector3(-24.66f, 1.04f, 11.44f);
    public float openHeightOffset = 2f;

    [Header("Movement")]
    public bool useSmoothStep = true;

    [Header("Progression Lock")]
    public bool requireTutorialComplete = true;
    public bool requireMapInteraction = true;
    public bool stayOpenAfterUnlock = true;

    private GateState state = GateState.Opening;
    private float phaseTimer;
    private Vector3 openPosition;
    private bool hasUnlocked;

    void Start()
    {
        if (useConfiguredClosedPosition)
        {
            transform.position = closedPosition;
        }
        else
        {
            closedPosition = transform.position;
        }

        openPosition = closedPosition + Vector3.up * openHeightOffset;
        state = GateState.Opening;
        phaseTimer = 0f;
        hasUnlocked = IsUnlocked();
    }

    void Update()
    {
        if (!hasUnlocked)
        {
            transform.position = closedPosition;
            hasUnlocked = IsUnlocked();
            if (!hasUnlocked)
            {
                return;
            }

            phaseTimer = 0f;
            state = GateState.Opening;
        }

        if (stayOpenAfterUnlock)
        {
            MoveTowardOpenPosition();
            return;
        }

        if (phaseDuration <= 0.01f)
        {
            return;
        }

        phaseTimer += Time.deltaTime;
        float t = Mathf.Clamp01(phaseTimer / phaseDuration);
        float lerpT = useSmoothStep ? Mathf.SmoothStep(0f, 1f, t) : t;

        if (state == GateState.Opening)
        {
            transform.position = Vector3.Lerp(closedPosition, openPosition, lerpT);
        }
        else
        {
            transform.position = Vector3.Lerp(openPosition, closedPosition, lerpT);
        }

        if (phaseTimer >= phaseDuration)
        {
            phaseTimer = 0f;
            state = state == GateState.Opening ? GateState.Closing : GateState.Opening;
        }
    }

    private bool IsUnlocked()
    {
        bool tutorialReady = !requireTutorialComplete || TutorialManager.IsTutorialComplete;
        bool mapReady = !requireMapInteraction || MapInteractable.HasOpenedMap;
        return tutorialReady && mapReady;
    }

    private void MoveTowardOpenPosition()
    {
        if (phaseDuration <= 0.01f)
        {
            transform.position = openPosition;
            return;
        }

        phaseTimer += Time.deltaTime;
        float t = Mathf.Clamp01(phaseTimer / phaseDuration);
        float lerpT = useSmoothStep ? Mathf.SmoothStep(0f, 1f, t) : t;
        transform.position = Vector3.Lerp(closedPosition, openPosition, lerpT);
    }
}
