using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class PuzzleRewardUnlock : MonoBehaviour
{
    [Header("Container")]
    public Transform movingPart;
    public Vector3 openLocalOffset = new Vector3(0f, 2.2f, 0f);
    public float openDuration = 0.8f;
    public Collider[] blockingColliders;

    [Header("Reward")]
    public GameObject rewardPin;
    public bool hideRewardUntilUnlocked = true;

    [Header("Visuals")]
    public Renderer[] lockRenderers;
    public Color lockedColor = new Color(0.45f, 0.1f, 0.1f, 1f);
    public Color unlockedColor = new Color(0.1f, 0.65f, 0.25f, 1f);

    private Vector3 closedLocalPosition;
    private bool unlocked;
    private Coroutine openRoutine;

    public bool IsUnlocked => unlocked;

    void Awake()
    {
        if (movingPart == null)
        {
            movingPart = transform;
        }

        closedLocalPosition = movingPart.localPosition;

        if (rewardPin != null && hideRewardUntilUnlocked)
        {
            rewardPin.SetActive(false);
        }

        ApplyLockVisuals(false);
    }

    public void Unlock()
    {
        if (unlocked)
        {
            return;
        }

        unlocked = true;
        ApplyLockVisuals(true);

        if (blockingColliders != null)
        {
            for (int i = 0; i < blockingColliders.Length; i++)
            {
                if (blockingColliders[i] != null)
                {
                    blockingColliders[i].enabled = false;
                }
            }
        }

        if (rewardPin != null)
        {
            rewardPin.SetActive(true);
        }

        if (movingPart != null)
        {
            if (openRoutine != null)
            {
                StopCoroutine(openRoutine);
            }

            openRoutine = StartCoroutine(OpenMovingPart());
        }
    }

    public void RefreshLockedState()
    {
        if (movingPart == null)
        {
            movingPart = transform;
        }

        closedLocalPosition = movingPart.localPosition;

        if (rewardPin != null && hideRewardUntilUnlocked && !unlocked)
        {
            rewardPin.SetActive(false);
        }

        ApplyLockVisuals(unlocked);
    }

    IEnumerator OpenMovingPart()
    {
        Vector3 start = movingPart.localPosition;
        Vector3 end = closedLocalPosition + openLocalOffset;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, openDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            movingPart.localPosition = Vector3.Lerp(start, end, t);
            yield return null;
        }

        movingPart.localPosition = end;
        openRoutine = null;
    }

    void ApplyLockVisuals(bool isUnlocked)
    {
        Color targetColor = isUnlocked ? unlockedColor : lockedColor;

        if (lockRenderers == null)
        {
            return;
        }

        for (int i = 0; i < lockRenderers.Length; i++)
        {
            if (lockRenderers[i] != null)
            {
                lockRenderers[i].material.color = targetColor;
            }
        }
    }
}
