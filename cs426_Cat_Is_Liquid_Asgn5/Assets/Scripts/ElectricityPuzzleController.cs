using UnityEngine;
using System.Collections;

[DisallowMultipleComponent]
public class ElectricityPuzzleController : MonoBehaviour
{
    [Header("Conductive Pairs")]
    public ConductivePair[] pairs;

    [Header("Reward")]
    public PuzzleRewardUnlock rewardUnlock;

    [Header("Wrong Route Reset")]
    public float resetFeedbackDuration = 0.75f;
    public Renderer[] resetIndicatorRenderers;
    public Light[] resetIndicatorLights;
    public Color resetFlashColor = Color.red;

    private bool puzzleSolved;
    private bool resetFeedbackActive;
    private Coroutine resetFeedbackRoutine;

    public bool PuzzleSolved => puzzleSolved;

    void Awake()
    {
        if (pairs == null || pairs.Length == 0)
        {
            pairs = GetComponentsInChildren<ConductivePair>(true);
        }

        if (pairs != null)
        {
            for (int i = 0; i < pairs.Length; i++)
            {
                if (pairs[i] != null)
                {
                    pairs[i].SetPuzzleController(this);
                }
            }
        }

        if (rewardUnlock == null)
        {
            rewardUnlock = GetComponentInChildren<PuzzleRewardUnlock>(true);
        }
    }

    void Start()
    {
        if (pairs == null || pairs.Length != 2)
        {
            Debug.LogWarning("Electricity puzzle expects exactly 2 conductive pairs.", this);
        }

        EvaluateSolvedState();
    }

    public void NotifyPairPowered(ConductivePair pair)
    {
        if (puzzleSolved || pair == null)
        {
            return;
        }

        EvaluateSolvedState();
    }

    public void NotifyWrongRouteActivated(ConductivePair wrongRoute)
    {
        if (puzzleSolved || resetFeedbackActive)
        {
            return;
        }

        ResetPoweredRoutes();

        if (wrongRoute != null)
        {
            wrongRoute.ShowFailVisual();
        }

        if (resetFeedbackRoutine != null)
        {
            StopCoroutine(resetFeedbackRoutine);
        }

        resetFeedbackRoutine = StartCoroutine(PlayResetFeedback(wrongRoute));
        Debug.Log("Wrong electricity route activated. Puzzle progress reset.", this);
    }

    void ResetPoweredRoutes()
    {
        if (pairs == null)
        {
            return;
        }

        for (int i = 0; i < pairs.Length; i++)
        {
            if (pairs[i] != null)
            {
                pairs[i].ResetPower();
            }
        }
    }

    void EvaluateSolvedState()
    {
        if (puzzleSolved || pairs == null || pairs.Length == 0)
        {
            return;
        }

        for (int i = 0; i < pairs.Length; i++)
        {
            if (pairs[i] == null || !pairs[i].IsPowered)
            {
                return;
            }
        }

        puzzleSolved = true;

        if (rewardUnlock != null)
        {
            rewardUnlock.Unlock();
        }

        Debug.Log("Electricity puzzle solved.", this);
    }

    IEnumerator PlayResetFeedback(ConductivePair wrongRoute)
    {
        resetFeedbackActive = true;

        SetResetIndicators(true);
        yield return new WaitForSeconds(Mathf.Max(0.05f, resetFeedbackDuration));
        SetResetIndicators(false);

        if (wrongRoute != null)
        {
            wrongRoute.ResetPower();
        }

        resetFeedbackActive = false;
        resetFeedbackRoutine = null;
    }

    void SetResetIndicators(bool active)
    {
        if (resetIndicatorRenderers != null)
        {
            for (int i = 0; i < resetIndicatorRenderers.Length; i++)
            {
                if (resetIndicatorRenderers[i] != null)
                {
                    resetIndicatorRenderers[i].material.color = active ? resetFlashColor : Color.black;
                }
            }
        }

        if (resetIndicatorLights != null)
        {
            for (int i = 0; i < resetIndicatorLights.Length; i++)
            {
                if (resetIndicatorLights[i] != null)
                {
                    resetIndicatorLights[i].enabled = active;
                    resetIndicatorLights[i].color = resetFlashColor;
                    resetIndicatorLights[i].intensity = active ? 2.5f : 0f;
                }
            }
        }
    }
}
