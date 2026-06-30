using UnityEngine;
using UnityEngine.SceneManagement;

public static class EscapeToCreditsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        DoorController exitDoorController = Object.FindFirstObjectByType<DoorController>();
        PlayerMovement3D playerMovement = Object.FindFirstObjectByType<PlayerMovement3D>();
        if (exitDoorController == null && playerMovement == null)
        {
            return;
        }

        GameObject outsideGround = GameObject.Find("Outside_Ground");
        if (outsideGround == null)
        {
            outsideGround = FindOutsideGroundByPartialName(exitDoorController);
        }
        if (outsideGround == null)
        {
            outsideGround = CreateFallbackOutsideGround(exitDoorController, playerMovement);
        }
        if (outsideGround == null)
        {
            Debug.LogWarning("EscapeToCreditsBootstrap: Could not recover or create Outside_Ground.");
            return;
        }

        if (outsideGround.name != "Outside_Ground")
        {
            outsideGround.name = "Outside_Ground";
        }

        EscapeToCreditsTrigger trigger = outsideGround.GetComponent<EscapeToCreditsTrigger>();
        if (trigger == null)
        {
            trigger = outsideGround.AddComponent<EscapeToCreditsTrigger>();
        }

        if (trigger.exitDoorController == null && exitDoorController != null)
        {
            trigger.exitDoorController = exitDoorController;
        }

        trigger.enabled = true;
        Collider c = outsideGround.GetComponent<Collider>();
        EnsureUsableTriggerCollider(outsideGround, c);

        Debug.Log($"EscapeToCreditsBootstrap: Installed trigger on '{outsideGround.name}'.");
    }

    static GameObject FindOutsideGroundByPartialName(DoorController exitDoorController)
    {
        GameObject bestGround = null;
        float bestDistance = float.MaxValue;
        Vector3 reference = exitDoorController != null ? exitDoorController.transform.position : Vector3.zero;
        bool hasReference = exitDoorController != null;

        GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            GameObject go = all[i];
            if (go == null || !go.scene.isLoaded)
            {
                continue;
            }

            string n = go.name.ToLowerInvariant();
            if (n.Contains("outside_ground") || (n.Contains("outside") && n.Contains("ground")))
            {
                return go;
            }

            // Heuristic fallback: pick ground-like mesh closest to exit door.
            if (n == "ground" || n.Contains("ground_"))
            {
                if (!hasReference)
                {
                    if (bestGround == null)
                    {
                        bestGround = go;
                    }
                    continue;
                }

                float d = Vector3.Distance(go.transform.position, reference);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    bestGround = go;
                }
            }
        }

        return bestGround;
    }

    static GameObject CreateFallbackOutsideGround(DoorController exitDoorController, PlayerMovement3D playerMovement)
    {
        if (exitDoorController == null && playerMovement == null)
        {
            return null;
        }

        GameObject go = new GameObject("Outside_Ground");
        Vector3 p = exitDoorController != null ? exitDoorController.transform.position : playerMovement.transform.position;
        Vector3 f = exitDoorController != null ? exitDoorController.transform.forward : playerMovement.transform.forward;
        if (f.sqrMagnitude < 0.001f)
        {
            f = Vector3.forward;
        }

        // Place a trigger region slightly in front of the exit door.
        go.transform.position = p + (f.normalized * 3.2f);
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = new Vector3(7f, 3f, 7f);
        bc.center = new Vector3(0f, 1f, 0f);

        return go;
    }

    static void EnsureUsableTriggerCollider(GameObject target, Collider existing)
    {
        if (existing == null)
        {
            CreateOrReuseBoxTrigger(target);
            return;
        }

        MeshCollider mesh = existing as MeshCollider;
        if (mesh != null && !mesh.convex)
        {
            // Concave mesh colliders cannot be triggers.
            CreateOrReuseBoxTrigger(target);
            return;
        }

        existing.isTrigger = true;
    }

    static void CreateOrReuseBoxTrigger(GameObject target)
    {
        BoxCollider box = target.GetComponent<BoxCollider>();
        if (box == null)
        {
            box = target.AddComponent<BoxCollider>();
        }

        box.isTrigger = true;
        if (box.size == Vector3.zero)
        {
            box.size = new Vector3(8f, 3f, 8f);
            box.center = new Vector3(0f, 1f, 0f);
        }
    }
}
