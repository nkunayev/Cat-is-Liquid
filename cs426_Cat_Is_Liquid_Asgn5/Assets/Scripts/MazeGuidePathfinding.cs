using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

[Serializable]
public class PathfinderObjective
{
    public enum CompletionCheck
    {
        Auto,
        InteractablePin,
        PuzzleRewardUnlock,
        DoorPinSlot,
        WatchedObjectInactive,
        Manual
    }

    [Header("Objective")]
    [Tooltip("Optional label shown in debug logs, such as Quiz Room Entrance or Maze Pin.")]
    [SerializeField] private string displayName;
    [Tooltip("Where the Pathfinder should guide the player. This should be on or near the NavMesh, such as the room entrance or vent exit, not necessarily the pin object itself.")]
    [FormerlySerializedAs("target")]
    [SerializeField] private Transform guideTarget;

    [Header("Completion")]
    [Tooltip("Auto uses Related Pin first, then Related Reward Unlock, then Watched Object, then Manual Complete.")]
    [SerializeField] private CompletionCheck completionCheck = CompletionCheck.Auto;
    [Tooltip("The pin that marks this objective complete after the player collects it. This can be on a table even when Guide Target is the room entrance.")]
    [SerializeField] private InteractablePin relatedPin;
    [Tooltip("Optional completion source for objectives that finish when a reward block unlocks.")]
    [SerializeField] private PuzzleRewardUnlock relatedRewardUnlock;
    [Tooltip("Optional completion source for runtime-created pins. The objective completes when this door has collected Door Pin Slot Index.")]
    [SerializeField] private DoorController relatedDoor;
    [Tooltip("Door pin slot index to watch when Completion Check is Door Pin Slot. 0 = first digit, 1 = second, etc.")]
    [SerializeField] private int doorPinSlotIndex = -1;
    [Tooltip("Optional completion source. Considered complete when this object becomes inactive.")]
    [SerializeField] private GameObject watchedObject;
    [Tooltip("Optional manual checkbox for testing or unusual objectives.")]
    [SerializeField] private bool manualComplete;

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrEmpty(displayName))
            {
                return displayName;
            }

            return guideTarget != null ? guideTarget.name : "Unnamed Objective";
        }
    }

    public Transform Target => guideTarget;
    public bool HasTarget => guideTarget != null;

    public bool IsComplete()
    {
        switch (completionCheck)
        {
            case CompletionCheck.InteractablePin:
                return relatedPin != null && relatedPin.IsCollected;
            case CompletionCheck.PuzzleRewardUnlock:
                return relatedRewardUnlock != null && relatedRewardUnlock.IsUnlocked;
            case CompletionCheck.DoorPinSlot:
                return relatedDoor != null && relatedDoor.IsPinSlotCollected(doorPinSlotIndex);
            case CompletionCheck.WatchedObjectInactive:
                return watchedObject != null && !watchedObject.activeInHierarchy;
            case CompletionCheck.Manual:
                return manualComplete;
            case CompletionCheck.Auto:
            default:
                if (relatedPin != null)
                {
                    return relatedPin.IsCollected;
                }

                if (relatedRewardUnlock != null)
                {
                    return relatedRewardUnlock.IsUnlocked;
                }

                if (relatedDoor != null && doorPinSlotIndex >= 0)
                {
                    return relatedDoor.IsPinSlotCollected(doorPinSlotIndex);
                }

                if (watchedObject != null)
                {
                    return !watchedObject.activeInHierarchy;
                }

                return manualComplete;
        }
    }

    public bool HasCompletionReference()
    {
        switch (completionCheck)
        {
            case CompletionCheck.InteractablePin:
                return relatedPin != null;
            case CompletionCheck.PuzzleRewardUnlock:
                return relatedRewardUnlock != null;
            case CompletionCheck.DoorPinSlot:
                return relatedDoor != null && doorPinSlotIndex >= 0;
            case CompletionCheck.WatchedObjectInactive:
                return watchedObject != null;
            case CompletionCheck.Manual:
                return true;
            case CompletionCheck.Auto:
            default:
                return relatedPin != null || relatedRewardUnlock != null || (relatedDoor != null && doorPinSlotIndex >= 0) || watchedObject != null;
        }
    }
}

[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public class MazeGuidePathfinding : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform finalExitTarget;
    [SerializeField] private DoorController finalExitDoor;
    [SerializeField] private List<PathfinderObjective> objectives = new List<PathfinderObjective>();

    [Header("Guide Movement")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private bool warpGuideToPlayerOnStart = true;
    [SerializeField] private bool requireCompletePath = true;
    [SerializeField] private float refreshInterval = 0.25f;
    [SerializeField] private float destinationRefreshDistance = 0.35f;
    [SerializeField] private float sampleRadius = 2f;
    [SerializeField] private float maxSnapDistanceFromTarget = 3f;
    [SerializeField] private float navMeshRecoveryInterval = 0.75f;
    [SerializeField] private bool guideToExitWhenDoorHasAllPins = true;

    [Header("Activation")]
    [SerializeField] private bool startActiveOnPlay = false;
    [SerializeField] private bool activateWithKey = true;
    [SerializeField] private KeyCode activationKey = KeyCode.Q;
    [SerializeField] private bool allowDeactivateWithKey = false;
    [SerializeField] private bool warpGuideToPlayerOnActivation = true;
    [SerializeField] private bool requirePlayerInActivationRange = false;
    [SerializeField] private Transform activationPoint;
    [SerializeField] private float activationRange = 4f;
    [SerializeField] private bool recallGuideWithActivationKey = true;
    [SerializeField] private bool requirePlayerInsideMazeArea = true;
    [SerializeField] private Collider[] mazeActivationAreas;
    [SerializeField] private float mazeAreaPadding = 1.5f;

    [Header("Optional Visual")]
    [SerializeField] private Transform visualToPointAtTarget;
    [SerializeField] private bool rotateVisualTowardTarget = true;
    [SerializeField] private float visualTurnSpeed = 12f;
    [SerializeField] private Renderer[] guideRenderers;
    [SerializeField] private Light[] guideLights;

    [Header("Optional Trail")]
    [SerializeField] private TrailRenderer trailRenderer;
    [SerializeField] private bool emitTrailOnlyWhileActive = true;
    [SerializeField] private bool clearTrailOnActivate = true;
    [SerializeField] private bool clearTrailWhenTargetChanges = false;

    [Header("Debug")]
    [SerializeField] private bool logDebug = true;

    [Header("Runtime Debug - Read Only")]
    [SerializeField] private string currentTargetName = "";
    [SerializeField] private bool allObjectivesComplete;
    [SerializeField] private bool agentIsOnNavMesh;
    [SerializeField] private bool agentHasPath;
    [SerializeField] private NavMeshPathStatus pathStatus;
    [SerializeField] private float remainingDistance;
    [SerializeField] private bool playerInsideMazeArea;
    [SerializeField] private string lastStatus = "";

    private readonly HashSet<string> warningsShown = new HashSet<string>();
    private Transform currentTarget;
    private Vector3 lastRequestedDestination;
    private float refreshTimer;
    private float recoveryTimer;
    private bool guideActive;

    void Awake()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (trailRenderer == null)
        {
            trailRenderer = GetComponent<TrailRenderer>();
        }
    }

    void Start()
    {
        ValidateSetup();

        SetGuideActive(startActiveOnPlay, false);

        if (!guideActive)
        {
            return;
        }

        if (warpGuideToPlayerOnStart && player != null && agent != null)
        {
            TryWarpGuideNear(player.position);
        }

        RefreshTarget(true);
    }

    void Update()
    {
        HandleActivationInput();
        UpdateRuntimeDebug();

        if (!guideActive)
        {
            return;
        }

        RecoverAgentIfNeeded();
        RotateVisualTowardCurrentTarget();

        refreshTimer += Time.deltaTime;
        if (refreshTimer < Mathf.Max(0.02f, refreshInterval))
        {
            return;
        }

        refreshTimer = 0f;
        RefreshTarget(false);
    }

    public void RefreshTargetNow()
    {
        RefreshTarget(true);
    }

    public void ActivateGuide()
    {
        SetGuideActive(true, true);
    }

    public void DeactivateGuide()
    {
        SetGuideActive(false, true);
    }

    void HandleActivationInput()
    {
        if (!activateWithKey || !Input.GetKeyDown(activationKey))
        {
            return;
        }

        if (!CanActivateFromCurrentPlayerPosition())
        {
            UpdateStatus("Pathfinder can only be called from inside the maze.");
            return;
        }

        if (!guideActive)
        {
            SetGuideActive(true, true);
            return;
        }

        if (recallGuideWithActivationKey)
        {
            RecallGuideToPlayer();
            return;
        }

        if (allowDeactivateWithKey)
        {
            SetGuideActive(false, true);
        }
    }

    bool CanActivateFromCurrentPlayerPosition()
    {
        if (requirePlayerInsideMazeArea && !IsPlayerInsideMazeArea())
        {
            return false;
        }

        if (!requirePlayerInActivationRange)
        {
            return true;
        }

        if (player == null)
        {
            WarnOnce("activation-missing-player", "Cannot use activation range because Player is not assigned.");
            return false;
        }

        Transform rangeCenter = activationPoint != null ? activationPoint : transform;
        return Vector3.Distance(player.position, rangeCenter.position) <= Mathf.Max(0f, activationRange);
    }

    bool IsPlayerInsideMazeArea()
    {
        if (!requirePlayerInsideMazeArea)
        {
            return true;
        }

        if (player == null)
        {
            WarnOnce("maze-area-missing-player", "Cannot check maze-only Pathfinder activation because Player is not assigned.");
            return false;
        }

        if (mazeActivationAreas == null || mazeActivationAreas.Length == 0)
        {
            WarnOnce("maze-area-missing-colliders", "Pathfinder maze-only activation is enabled, but no Maze Activation Areas are assigned.");
            return false;
        }

        Vector3 playerPosition = player.position;
        float padding = Mathf.Max(0f, mazeAreaPadding);

        for (int i = 0; i < mazeActivationAreas.Length; i++)
        {
            Collider area = mazeActivationAreas[i];
            if (area == null)
            {
                continue;
            }

            Bounds bounds = area.bounds;
            bounds.Expand(padding * 2f);
            if (playerPosition.x >= bounds.min.x &&
                playerPosition.x <= bounds.max.x &&
                playerPosition.z >= bounds.min.z &&
                playerPosition.z <= bounds.max.z)
            {
                return true;
            }
        }

        return false;
    }

    void SetGuideActive(bool active, bool activatedByPlayer)
    {
        if (guideActive == active && activatedByPlayer)
        {
            return;
        }

        guideActive = active;
        SetGuideVisuals(active);

        if (!active)
        {
            StopAgent("Pathfinder inactive. Press " + activationKey + " to activate.");
            if (trailRenderer != null && emitTrailOnlyWhileActive)
            {
                trailRenderer.emitting = false;
            }
            return;
        }

        ValidateTrailSetup();

        if (warpGuideToPlayerOnActivation && player != null)
        {
            TryWarpGuideNear(player.position);
        }

        if (trailRenderer != null)
        {
            trailRenderer.enabled = true;

            if (clearTrailOnActivate)
            {
                trailRenderer.Clear();
            }

            if (emitTrailOnlyWhileActive)
            {
                trailRenderer.emitting = true;
            }
        }

        RefreshTarget(true);
        UpdateStatus("Pathfinder activated.");
    }

    void RecallGuideToPlayer()
    {
        ValidateTrailSetup();

        if (warpGuideToPlayerOnActivation && player != null)
        {
            TryWarpGuideNear(player.position);
        }

        if (trailRenderer != null)
        {
            trailRenderer.enabled = true;

            if (clearTrailOnActivate)
            {
                trailRenderer.Clear();
            }

            if (emitTrailOnlyWhileActive)
            {
                trailRenderer.emitting = true;
            }
        }

        RefreshTarget(true);
        UpdateStatus("Pathfinder recalled.");
    }

    void SetGuideVisuals(bool visible)
    {
        if (guideRenderers != null)
        {
            for (int i = 0; i < guideRenderers.Length; i++)
            {
                if (guideRenderers[i] != null)
                {
                    guideRenderers[i].enabled = visible;
                }
            }
        }

        if (guideLights != null)
        {
            for (int i = 0; i < guideLights.Length; i++)
            {
                if (guideLights[i] != null)
                {
                    guideLights[i].enabled = visible;
                }
            }
        }
    }

    void ValidateTrailSetup()
    {
        if (trailRenderer == null)
        {
            WarnOnce("missing-trail", "Trail Renderer is not assigned. Add a TrailRenderer to the Pathfinder object and drag it into the Trail Renderer field if you want a visible trail.");
            return;
        }

        if (trailRenderer.sharedMaterial == null)
        {
            WarnOnce("trail-missing-material", "Trail Renderer has no material assigned, so the trail may be invisible.");
        }

        if (trailRenderer.time <= 0f)
        {
            WarnOnce("trail-zero-time", "Trail Renderer Time is 0. Increase it to keep the trail visible.");
        }

        if (trailRenderer.startWidth <= 0f && trailRenderer.endWidth <= 0f)
        {
            WarnOnce("trail-zero-width", "Trail Renderer Start Width and End Width are both 0. Increase at least one width.");
        }
    }

    void RefreshTarget(bool forceDestinationUpdate)
    {
        ValidateSetup();

        Transform nextTarget = ChooseNextTarget(out string targetName, out bool usingExit);
        if (nextTarget == null)
        {
            StopAgent("No usable pathfinder target is assigned.");
            return;
        }

        allObjectivesComplete = usingExit;

        bool targetChanged = currentTarget != nextTarget;
        if (targetChanged && trailRenderer != null && clearTrailWhenTargetChanges)
        {
            trailRenderer.Clear();
        }

        currentTarget = nextTarget;
        currentTargetName = targetName;

        if (targetChanged || forceDestinationUpdate || Vector3.Distance(lastRequestedDestination, currentTarget.position) >= destinationRefreshDistance)
        {
            SetGuideDestination(currentTarget.position, currentTargetName);
        }
    }

    Transform ChooseNextTarget(out string targetName, out bool usingExit)
    {
        targetName = "";
        usingExit = false;

        if (guideToExitWhenDoorHasAllPins && finalExitDoor != null && finalExitDoor.HasRequiredPins)
        {
            usingExit = true;
            targetName = finalExitTarget != null ? "Final Exit: " + finalExitTarget.name : "Final Exit";
            return finalExitTarget;
        }

        Transform distanceOrigin = player != null ? player : transform;
        PathfinderObjective nearestObjective = null;
        float nearestDistanceSqr = float.PositiveInfinity;

        if (objectives != null)
        {
            for (int i = 0; i < objectives.Count; i++)
            {
                PathfinderObjective objective = objectives[i];
                if (objective == null)
                {
                    WarnOnce("null-objective-" + i, $"Objective slot {i} is empty.");
                    continue;
                }

                if (!objective.HasTarget)
                {
                    WarnOnce("missing-target-" + i, $"Objective '{objective.DisplayName}' is missing its Target Transform.");
                    continue;
                }

                if (!objective.HasCompletionReference())
                {
                    WarnOnce("missing-completion-" + i, $"Objective '{objective.DisplayName}' has no completion reference. It will stay incomplete until one is assigned or Manual is used.");
                }

                if (objective.IsComplete())
                {
                    continue;
                }

                float distanceSqr = (objective.Target.position - distanceOrigin.position).sqrMagnitude;
                if (distanceSqr < nearestDistanceSqr)
                {
                    nearestDistanceSqr = distanceSqr;
                    nearestObjective = objective;
                }
            }
        }

        if (nearestObjective != null)
        {
            targetName = nearestObjective.DisplayName;
            return nearestObjective.Target;
        }

        usingExit = true;
        targetName = finalExitTarget != null ? "Final Exit: " + finalExitTarget.name : "Final Exit";
        return finalExitTarget;
    }

    bool SetGuideDestination(Vector3 requestedDestination, string targetName)
    {
        if (agent == null)
        {
            WarnOnce("missing-agent", "Pathfinder needs a NavMeshAgent component.");
            return false;
        }

        if (!agent.enabled)
        {
            WarnOnce("disabled-agent", "Pathfinder NavMeshAgent is disabled.");
            return false;
        }

        if (!agent.isOnNavMesh && !TryWarpGuideNear(transform.position))
        {
            WarnOnce("agent-off-navmesh", "Pathfinder agent is not on a NavMesh and could not be recovered nearby.");
            return false;
        }

        if (!TrySampleNavMeshPosition(requestedDestination, out Vector3 sampledDestination))
        {
            WarnOnce("target-off-navmesh-" + targetName, $"Pathfinder guide target '{targetName}' is not close enough to the NavMesh. For pins on tables or shelves, set this objective's Guide Target to the room entrance, vent exit, or a floor marker near the pin, then keep Related Pin assigned to the actual pin.");
            return false;
        }

        if (requireCompletePath)
        {
            NavMeshPath path = new NavMeshPath();
            bool hasCalculatedPath = agent.CalculatePath(sampledDestination, path);
            if (!hasCalculatedPath || path.status != NavMeshPathStatus.PathComplete)
            {
                WarnOnce("incomplete-path-" + targetName, $"Pathfinder cannot find a complete NavMesh path to '{targetName}' (status: {path.status}). Check the maze NavMesh, vent width, obstacles, and target placement.");
                return false;
            }
        }

        agent.isStopped = false;
        agent.ResetPath();
        bool destinationSet = agent.SetDestination(sampledDestination);
        lastRequestedDestination = requestedDestination;

        if (destinationSet)
        {
            UpdateStatus("Guiding to " + targetName);
        }
        else
        {
            WarnOnce("set-destination-failed-" + targetName, "NavMeshAgent.SetDestination failed for '" + targetName + "'.");
        }

        return destinationSet;
    }

    bool TrySampleNavMeshPosition(Vector3 source, out Vector3 sampled)
    {
        if (NavMesh.SamplePosition(source, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas))
        {
            if (Vector3.Distance(source, hit.position) <= maxSnapDistanceFromTarget)
            {
                sampled = hit.position;
                return true;
            }
        }

        sampled = source;
        return false;
    }

    bool TryWarpGuideNear(Vector3 position)
    {
        if (agent == null || !agent.enabled)
        {
            return false;
        }

        if (!TrySampleNavMeshPosition(position, out Vector3 sampledPosition))
        {
            return false;
        }

        return agent.Warp(sampledPosition);
    }

    void RecoverAgentIfNeeded()
    {
        if (agent == null || !agent.enabled || agent.isOnNavMesh)
        {
            recoveryTimer = 0f;
            return;
        }

        recoveryTimer += Time.deltaTime;
        if (recoveryTimer < navMeshRecoveryInterval)
        {
            return;
        }

        recoveryTimer = 0f;

        if (TryWarpGuideNear(transform.position))
        {
            RefreshTarget(true);
            UpdateStatus("Recovered guide to nearby NavMesh.");
            return;
        }

        if (player != null && TryWarpGuideNear(player.position))
        {
            RefreshTarget(true);
            UpdateStatus("Recovered guide to NavMesh near player.");
        }
    }

    void RotateVisualTowardCurrentTarget()
    {
        if (!rotateVisualTowardTarget || visualToPointAtTarget == null || currentTarget == null)
        {
            return;
        }

        Vector3 direction = currentTarget.position - visualToPointAtTarget.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        visualToPointAtTarget.rotation = Quaternion.Slerp(
            visualToPointAtTarget.rotation,
            targetRotation,
            Time.deltaTime * Mathf.Max(0.01f, visualTurnSpeed)
        );
    }

    void StopAgent(string reason)
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        UpdateStatus(reason);
    }

    void ValidateSetup()
    {
        if (player == null)
        {
            WarnOnce("missing-player", "Pathfinder Player field is empty. Nearest objective will be measured from the Pathfinder object until Player is assigned.");
        }

        if (objectives == null || objectives.Count == 0)
        {
            WarnOnce("missing-objectives", "Pathfinder Objectives list is empty. Add the four pin objectives in the Inspector.");
        }

        if (finalExitTarget == null)
        {
            WarnOnce("missing-exit", "Pathfinder Final Exit Target is empty. It will have nowhere to guide after all pins are collected.");
        }

        if (guideToExitWhenDoorHasAllPins && finalExitDoor == null)
        {
            WarnOnce("missing-final-door", "Final Exit Door is empty. Assign the DoorController so the Pathfinder can switch to the exit as soon as all required pins are collected.");
        }
    }

    void UpdateRuntimeDebug()
    {
        if (agent == null)
        {
            agentIsOnNavMesh = false;
            agentHasPath = false;
            pathStatus = NavMeshPathStatus.PathInvalid;
            remainingDistance = -1f;
            return;
        }

        agentIsOnNavMesh = agent.isOnNavMesh;
        agentHasPath = agent.hasPath;
        pathStatus = agent.isOnNavMesh ? agent.pathStatus : NavMeshPathStatus.PathInvalid;
        remainingDistance = agent.isOnNavMesh ? agent.remainingDistance : -1f;
        playerInsideMazeArea = IsPlayerInsideMazeArea();
    }

    void UpdateStatus(string message)
    {
        lastStatus = message;
        if (logDebug)
        {
            Debug.Log("[MazeGuidePathfinding] " + message, this);
        }
    }

    void WarnOnce(string key, string message)
    {
        if (warningsShown.Add(key))
        {
            Debug.LogWarning("[MazeGuidePathfinding] " + message, this);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (objectives != null)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < objectives.Count; i++)
            {
                if (objectives[i] != null && objectives[i].Target != null)
                {
                    Gizmos.DrawWireSphere(objectives[i].Target.position, 0.35f);
                }
            }
        }

        if (finalExitTarget != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(finalExitTarget.position, Vector3.one * 0.6f);
        }

        if (currentTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, currentTarget.position);
        }
    }
}
