using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ElectricityPuzzleRuntimeSetup
{
    private const string TargetSceneName = "Cat is Liquid";
    private const string PuzzleRootName = "ElectricityPuzzle";
    private static readonly bool AutoCreateAtRuntime = false;
    private const string PrimaryRoomAnchorName = "ElectricityRoom";
    private static readonly Vector3 MazeConnectedFallbackOrigin = new Vector3(-67.5f, 1.88f, 32f);
    private static readonly string[] RoomAnchorNames =
    {
        "ElectricityRoomSpawn",
        "Electricity Room Spawn",
        "ElectricityPuzzleRoom",
        "Electricity Puzzle Room",
        "ElectricityRoom",
        "Electricity Room",
        "ElectricalRoom",
        "Electrical Room",
        "PowerRoom",
        "Power Room"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize()
    {
        if (!AutoCreateAtRuntime)
        {
            return;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreatePuzzle(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryCreatePuzzle(scene);
    }

    static void TryCreatePuzzle(Scene scene)
    {
        if (!scene.IsValid() || scene.name != TargetSceneName || GameObject.Find(PuzzleRootName) != null)
        {
            return;
        }

        DoorController exitDoor = Object.FindFirstObjectByType<DoorController>();

        ResolvePuzzlePose(out Vector3 puzzleOrigin, out Quaternion puzzleRotation);
        CreatePuzzleAt(puzzleOrigin, puzzleRotation * Quaternion.Euler(0f, -180f, 0f), exitDoor);
    }

    public static GameObject CreatePuzzleAt(Vector3 puzzleOrigin, Quaternion puzzleRotation, DoorController exitDoor, int rewardPinSlotIndex = -1)
    {
        if (GameObject.Find(PuzzleRootName) != null)
        {
            Debug.LogWarning($"Electricity puzzle root '{PuzzleRootName}' already exists. Delete or rename it before building another copy.");
            return null;
        }

        GameObject root = new GameObject(PuzzleRootName);
        root.transform.SetPositionAndRotation(puzzleOrigin, puzzleRotation);

        ElectricityPuzzleController controller = root.AddComponent<ElectricityPuzzleController>();

        CreatePuzzlePlatform(root.transform);

        ConductivePair pairA = CreateConductivePair(
            root.transform,
            "Pair A Required",
            "Triangle",
            new Color(0.08f, 0.82f, 0.9f, 1f),
            true,
            new[]
            {
                new Vector3(-17.8f, 0.08f, -12.8f),
                new Vector3(-14.1f, 0.08f, -12.8f),
                new Vector3(-14.1f, 0.08f, 3.2f),
                new Vector3(-8.2f, 0.08f, 3.2f),
                new Vector3(-8.2f, 0.08f, -6.9f),
                new Vector3(-1.6f, 0.08f, -6.9f),
                new Vector3(-1.6f, 0.08f, 8.9f),
                new Vector3(6.6f, 0.08f, 8.9f),
                new Vector3(6.6f, 0.08f, 13.2f),
                new Vector3(17.8f, 0.08f, 13.2f),
                new Vector3(17.8f, 0.08f, 10.8f)
            }
        );

        ConductivePair pairB = CreateConductivePair(
            root.transform,
            "Pair B Required",
            "Square",
            new Color(1f, 0.72f, 0.16f, 1f),
            true,
            new[]
            {
                new Vector3(-17.8f, 0.1f, 11.4f),
                new Vector3(-19.2f, 0.1f, 11.4f),
                new Vector3(-19.2f, 0.1f, 15f),
                new Vector3(-2.4f, 0.1f, 15f),
                new Vector3(-2.4f, 0.1f, 14.8f),
                new Vector3(10.8f, 0.1f, 14.8f),
                new Vector3(10.8f, 0.1f, 15.1f),
                new Vector3(19.2f, 0.1f, 15.1f),
                new Vector3(19.2f, 0.1f, -13.4f),
                new Vector3(17.8f, 0.1f, -13.4f)
            }
        );

        ConductivePair decoyA = CreateConductivePair(
            root.transform,
            "Decoy A Reset",
            "Diamond",
            new Color(0.2f, 0.76f, 0.48f, 1f),
            false,
            new[]
            {
                new Vector3(-17.8f, 0.12f, -4.4f),
                new Vector3(-19.4f, 0.12f, -4.4f),
                new Vector3(-19.4f, 0.12f, -14.6f),
                new Vector3(-10.2f, 0.12f, -14.6f),
                new Vector3(-10.2f, 0.12f, -11f)
            }
        );

        ConductivePair decoyB = CreateConductivePair(
            root.transform,
            "Decoy B Reset",
            "Circle",
            new Color(0.62f, 0.42f, 1f, 1f),
            false,
            new[]
            {
                new Vector3(20.8f, 0.14f, 6.8f),
                new Vector3(20.8f, 0.14f, -7.4f),
                new Vector3(20.1f, 0.14f, -7.4f)
            }
        );

        ConductivePair decoyC = CreateConductivePair(
            root.transform,
            "Decoy C Reset",
            "Triangle",
            new Color(0.05f, 0.45f, 0.5f, 1f),
            false,
            new[]
            {
                new Vector3(-6.4f, 0.16f, -15.1f),
                new Vector3(5.8f, 0.16f, -15.1f),
                new Vector3(5.8f, 0.16f, -12.1f),
                new Vector3(13.2f, 0.16f, -12.1f)
            }
        );

        ConductivePair decoyD = CreateConductivePair(
            root.transform,
            "Decoy D Reset",
            "Square",
            new Color(0.56f, 0.38f, 0.1f, 1f),
            false,
            new[]
            {
                new Vector3(-15.8f, 0.18f, 8f),
                new Vector3(-12.4f, 0.18f, 8f),
                new Vector3(-12.4f, 0.18f, -0.9f),
                new Vector3(-9.4f, 0.18f, -0.9f)
            }
        );

        ConductivePair decoyE = CreateConductivePair(
            root.transform,
            "Decoy E Reset",
            "Diamond",
            new Color(0.18f, 0.52f, 0.26f, 1f),
            false,
            new[]
            {
                new Vector3(13.4f, 0.2f, 8f),
                new Vector3(16.3f, 0.2f, 8f),
                new Vector3(16.3f, 0.2f, 0.4f),
                new Vector3(18.9f, 0.2f, 0.4f)
            }
        );

        decoyA.SetPuzzleController(controller);
        decoyB.SetPuzzleController(controller);
        decoyC.SetPuzzleController(controller);
        decoyD.SetPuzzleController(controller);
        decoyE.SetPuzzleController(controller);

        CreateDecorativeDeadEnds(root.transform);
        ConfigureResetIndicators(root.transform, controller);

        PuzzleRewardUnlock reward = CreateRewardContainer(root.transform, exitDoor, rewardPinSlotIndex);
        controller.pairs = new[] { pairA, pairB };
        controller.rewardUnlock = reward;
        pairA.SetPuzzleController(controller);
        pairB.SetPuzzleController(controller);
        return root;
    }

    static void ResolvePuzzlePose(out Vector3 position, out Quaternion rotation)
    {
        Transform roomAnchor = FindRoomAnchor();

        if (roomAnchor != null)
        {
            position = roomAnchor.position;
            rotation = roomAnchor.rotation;
            return;
        }

        position = MazeConnectedFallbackOrigin;
        rotation = Quaternion.identity;
    }

    static Transform FindRoomAnchor()
    {
        GameObject primaryAnchor = GameObject.Find(PrimaryRoomAnchorName);

        if (primaryAnchor != null)
        {
            return primaryAnchor.transform;
        }

        for (int i = 0; i < RoomAnchorNames.Length; i++)
        {
            GameObject anchorObject = GameObject.Find(RoomAnchorNames[i]);

            if (anchorObject != null)
            {
                return anchorObject.transform;
            }
        }

        GameObject[] rootObjects = SceneManager.GetActiveScene().GetRootGameObjects();

        for (int i = 0; i < rootObjects.Length; i++)
        {
            Transform match = FindElectricityRoomInChildren(rootObjects[i].transform);

            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    static Transform FindElectricityRoomInChildren(Transform root)
    {
        if (root == null)
        {
            return null;
        }

        string normalizedName = root.name.Replace(" ", string.Empty).ToLowerInvariant();
        bool looksLikeElectricityRoom = normalizedName.Contains("room")
            && (normalizedName.Contains("electric") || normalizedName.Contains("electrical") || normalizedName.Contains("power"));

        if (looksLikeElectricityRoom)
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform match = FindElectricityRoomInChildren(root.GetChild(i));

            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    static void CreatePuzzlePlatform(Transform parent)
    {
        GameObject platform = CreateCube(
            "ElectricityPuzzle_Platform",
            parent,
            new Vector3(0f, -0.28f, 0.4f),
            new Vector3(43f, 0.55f, 32f),
            new Color(0.22f, 0.22f, 0.24f, 1f),
            true
        );

        platform.layer = LayerMask.NameToLayer("Default");

        CreateCube("ElectricityPuzzle_Back_Wall", parent, new Vector3(0f, 0.75f, 16.5f), new Vector3(43f, 1.5f, 0.25f), new Color(0.18f, 0.18f, 0.2f, 1f), true);
        CreateCube("ElectricityPuzzle_Left_Wall", parent, new Vector3(-21.4f, 0.75f, 0.4f), new Vector3(0.25f, 1.5f, 32f), new Color(0.18f, 0.18f, 0.2f, 1f), true);
        CreateCube("ElectricityPuzzle_Right_Wall", parent, new Vector3(21.4f, 0.75f, 0.4f), new Vector3(0.25f, 1.5f, 32f), new Color(0.18f, 0.18f, 0.2f, 1f), true);
        CreateCube("ElectricityPuzzle_Front_Low_Wall_Left", parent, new Vector3(-13.4f, 0.45f, -15.65f), new Vector3(13.8f, 0.9f, 0.25f), new Color(0.18f, 0.18f, 0.2f, 1f), true);
        CreateCube("ElectricityPuzzle_Front_Low_Wall_Right", parent, new Vector3(13.4f, 0.45f, -15.65f), new Vector3(13.8f, 0.9f, 0.25f), new Color(0.18f, 0.18f, 0.2f, 1f), true);
        CreateClueBoard(parent);
    }

    static ConductivePair CreateConductivePair(Transform parent, string label, string markerShape, Color pairColor, bool countsTowardSolution, Vector3[] pathPoints)
    {
        GameObject pairRoot = new GameObject("Conductive_" + label.Replace(" ", string.Empty));
        pairRoot.transform.SetParent(parent, false);
        pairRoot.transform.localPosition = Vector3.zero;

        const float channelWidth = 0.7f;
        const float triggerWidth = 1.35f;
        const float triggerHeight = 1.7f;

        Renderer terminalLeft = CreateTerminal(pairRoot.transform, label + "_Terminal_1", pathPoints[0] + Vector3.up * 0.22f, pairColor);
        Renderer terminalRight = CreateTerminal(pairRoot.transform, label + "_Terminal_2", pathPoints[pathPoints.Length - 1] + Vector3.up * 0.22f, pairColor);

        CreatePairMarker(pairRoot.transform, label + "_Marker_1", pathPoints[0] + Vector3.up * 0.58f, markerShape, pairColor);
        CreatePairMarker(pairRoot.transform, label + "_Marker_2", pathPoints[pathPoints.Length - 1] + Vector3.up * 0.58f, markerShape, pairColor);

        List<Renderer> indicators = new List<Renderer>
        {
            terminalLeft,
            terminalRight
        };

        GameObject triggerObject = new GameObject(label + "_Bridge_Trigger");
        triggerObject.transform.SetParent(pairRoot.transform, false);
        triggerObject.transform.localPosition = Vector3.zero;

        Rigidbody triggerBody = triggerObject.AddComponent<Rigidbody>();
        triggerBody.isKinematic = true;
        triggerBody.useGravity = false;

        List<Collider> triggerZones = new List<Collider>();

        for (int i = 0; i < pathPoints.Length - 1; i++)
        {
            Renderer segmentRenderer = CreateTrailSegment(
                pairRoot.transform,
                $"{label}_Conductive_Segment_{i + 1}",
                pathPoints[i],
                pathPoints[i + 1],
                channelWidth,
                pairColor * 0.52f,
                false
            );

            indicators.Add(segmentRenderer);

            BoxCollider trigger = CreateTriggerSegment(
                triggerObject.transform,
                $"{label}_Trigger_Segment_{i + 1}",
                pathPoints[i],
                pathPoints[i + 1],
                triggerWidth,
                triggerHeight
            );

            triggerZones.Add(trigger);
        }

        Light leftLight = CreateIndicatorLight(pairRoot.transform, label + "_Light_1", pathPoints[0] + new Vector3(0f, 1.25f, 0f), pairColor);
        Light rightLight = CreateIndicatorLight(pairRoot.transform, label + "_Light_2", pathPoints[pathPoints.Length - 1] + new Vector3(0f, 1.25f, 0f), pairColor);

        ConductivePair pair = triggerObject.AddComponent<ConductivePair>();
        pair.pairName = label;
        pair.countsTowardSolution = countsTowardSolution;
        pair.triggerZones = triggerZones.ToArray();
        pair.indicatorRenderers = indicators.ToArray();
        pair.indicatorLights = new[] { leftLight, rightLight };
        pair.inactiveColor = new Color(pairColor.r * 0.28f, pairColor.g * 0.28f, pairColor.b * 0.28f, 1f);
        pair.activeColor = pairColor;
        pair.inactiveLightIntensity = 0.15f;
        pair.activeLightIntensity = 2.25f;
        pair.RefreshVisuals();
        return pair;
    }

    static void CreateDecorativeDeadEnds(Transform parent)
    {
        GameObject fakeRoot = new GameObject("Decorative_DeadEnd_Conductive_Trails");
        fakeRoot.transform.SetParent(parent, false);

        Color fakeBlue = new Color(0.04f, 0.36f, 0.42f, 1f);
        Color fakeYellow = new Color(0.46f, 0.32f, 0.08f, 1f);
        Color fakeNeutral = new Color(0.27f, 0.27f, 0.3f, 1f);

        CreateFakeTrail(
            fakeRoot.transform,
            "DeadEnd_Triangle_Lookalike",
            new[]
            {
                new Vector3(-17.8f, 0.17f, -12.8f),
                new Vector3(-19.3f, 0.17f, -10.9f),
                new Vector3(-19.3f, 0.17f, 9.4f),
                new Vector3(-15.6f, 0.17f, 9.4f)
            },
            fakeBlue
        );

        CreateFakeTrail(
            fakeRoot.transform,
            "DeadEnd_Square_Lookalike",
            new[]
            {
                new Vector3(17.8f, 0.18f, -13.4f),
                new Vector3(19.2f, 0.18f, -11.6f),
                new Vector3(19.2f, 0.18f, 7.6f),
                new Vector3(14.7f, 0.18f, 7.6f)
            },
            fakeYellow
        );

        CreateFakeTrail(
            fakeRoot.transform,
            "DeadEnd_Dark_Center_Crossing",
            new[]
            {
                new Vector3(-13.2f, 0.19f, -9.6f),
                new Vector3(13.6f, 0.19f, -9.6f),
                new Vector3(13.6f, 0.19f, -1.1f),
                new Vector3(16.2f, 0.19f, -1.1f)
            },
            fakeNeutral
        );

        CreateFakeTrail(
            fakeRoot.transform,
            "DeadEnd_Left_Dummy_Node",
            new[]
            {
                new Vector3(-9.6f, 0.2f, 14.4f),
                new Vector3(-3.4f, 0.2f, 14.4f),
                new Vector3(-3.4f, 0.2f, 10.4f),
                new Vector3(4.8f, 0.2f, 10.4f)
            },
            fakeYellow
        );

        CreateDummyNode(fakeRoot.transform, "DeadEnd_Blue_Node", new Vector3(-15.6f, 0.32f, 9.4f), fakeBlue);
        CreateDummyNode(fakeRoot.transform, "DeadEnd_Neutral_Node", new Vector3(16.2f, 0.34f, -1.1f), fakeNeutral);
        CreateDummyNode(fakeRoot.transform, "DeadEnd_Yellow_Node", new Vector3(4.8f, 0.35f, 10.4f), fakeYellow);
    }

    static void CreateFakeTrail(Transform parent, string name, Vector3[] points, Color color)
    {
        GameObject trailRoot = new GameObject(name);
        trailRoot.transform.SetParent(parent, false);

        for (int i = 0; i < points.Length - 1; i++)
        {
            CreateTrailSegment(
                trailRoot.transform,
                $"{name}_Segment_{i + 1}",
                points[i],
                points[i + 1],
                0.48f,
                color,
                false
            );
        }
    }

    static Renderer CreateTrailSegment(Transform parent, string name, Vector3 start, Vector3 end, float width, Color color, bool keepCollider)
    {
        Vector3 delta = end - start;
        float length = Mathf.Max(0.01f, delta.magnitude);
        Vector3 direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.right;

        GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
        segment.name = name;
        segment.transform.SetParent(parent, false);
        segment.transform.localPosition = (start + end) * 0.5f;
        segment.transform.localRotation = Quaternion.FromToRotation(Vector3.right, direction);
        segment.transform.localScale = new Vector3(length, 0.08f, width);

        Renderer renderer = segment.GetComponent<Renderer>();
        renderer.material = CreateMaterial(color);

        if (!keepCollider)
        {
            Object.Destroy(segment.GetComponent<Collider>());
        }

        return renderer;
    }

    static BoxCollider CreateTriggerSegment(Transform parent, string name, Vector3 start, Vector3 end, float width, float height)
    {
        Vector3 startFlat = new Vector3(start.x, 0f, start.z);
        Vector3 endFlat = new Vector3(end.x, 0f, end.z);
        Vector3 delta = endFlat - startFlat;
        float length = Mathf.Max(0.01f, delta.magnitude);
        Vector3 direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.right;

        GameObject triggerObject = new GameObject(name);
        triggerObject.transform.SetParent(parent, false);
        triggerObject.transform.localPosition = (startFlat + endFlat) * 0.5f;
        triggerObject.transform.localRotation = Quaternion.FromToRotation(Vector3.right, direction);

        BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(length, height, width);
        trigger.center = new Vector3(0f, height * 0.5f, 0f);
        return trigger;
    }

    static void CreatePairMarker(Transform parent, string name, Vector3 localPosition, string markerShape, Color color)
    {
        GameObject markerRoot = new GameObject(name);
        markerRoot.transform.SetParent(parent, false);
        markerRoot.transform.localPosition = localPosition;

        if (markerShape == "Triangle")
        {
            CreateTriangleMarker(markerRoot.transform, color);
            return;
        }

        if (markerShape == "Circle")
        {
            CreateCircleMarker(markerRoot.transform, color);
            return;
        }

        GameObject square = CreateCube(
            name + "_Square",
            markerRoot.transform,
            Vector3.zero,
            new Vector3(0.62f, 0.08f, 0.62f),
            color,
            false
        );

        if (markerShape == "Diamond")
        {
            square.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }
    }

    static void CreateTriangleMarker(Transform parent, Color color)
    {
        Vector3 top = new Vector3(0f, 0f, 0.38f);
        Vector3 left = new Vector3(-0.36f, 0f, -0.28f);
        Vector3 right = new Vector3(0.36f, 0f, -0.28f);

        CreateTrailSegment(parent, "Triangle_Marker_A", top, left, 0.08f, color, false);
        CreateTrailSegment(parent, "Triangle_Marker_B", left, right, 0.08f, color, false);
        CreateTrailSegment(parent, "Triangle_Marker_C", right, top, 0.08f, color, false);
    }

    static void CreateCircleMarker(Transform parent, Color color)
    {
        const int segments = 8;
        const float radius = 0.36f;
        Vector3 previous = new Vector3(radius, 0f, 0f);

        for (int i = 1; i <= segments; i++)
        {
            float angle = (Mathf.PI * 2f * i) / segments;
            Vector3 next = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            CreateTrailSegment(parent, $"Circle_Marker_{i}", previous, next, 0.07f, color, false);
            previous = next;
        }
    }

    static void CreateDummyNode(Transform parent, string name, Vector3 localPosition, Color color)
    {
        GameObject node = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        node.name = name;
        node.transform.SetParent(parent, false);
        node.transform.localPosition = localPosition;
        node.transform.localScale = new Vector3(0.42f, 0.12f, 0.42f);

        Renderer renderer = node.GetComponent<Renderer>();
        renderer.material = CreateMaterial(color);

        Object.Destroy(node.GetComponent<Collider>());
    }

    static void ConfigureResetIndicators(Transform parent, ElectricityPuzzleController controller)
    {
        GameObject indicatorRoot = new GameObject("Electricity_Reset_Indicators");
        indicatorRoot.transform.SetParent(parent, false);

        Renderer leftRenderer = CreateCube(
            "Reset_Indicator_Left",
            indicatorRoot.transform,
            new Vector3(-5.2f, 0.12f, -14.45f),
            new Vector3(3.4f, 0.08f, 0.35f),
            Color.black,
            false
        ).GetComponent<Renderer>();

        Renderer rightRenderer = CreateCube(
            "Reset_Indicator_Right",
            indicatorRoot.transform,
            new Vector3(5.2f, 0.12f, -14.45f),
            new Vector3(3.4f, 0.08f, 0.35f),
            Color.black,
            false
        ).GetComponent<Renderer>();

        Light failLight = CreateIndicatorLight(indicatorRoot.transform, "Reset_Fail_Light", new Vector3(0f, 2.4f, -14.3f), Color.red);
        failLight.enabled = false;
        failLight.intensity = 0f;
        failLight.range = 10f;

        controller.resetIndicatorRenderers = new[] { leftRenderer, rightRenderer };
        controller.resetIndicatorLights = new[] { failLight };
        controller.resetFeedbackDuration = 0.75f;
    }

    static void CreateClueBoard(Transform parent)
    {
        GameObject boardRoot = new GameObject("ElectricityPuzzle_Clue_Board");
        boardRoot.transform.SetParent(parent, false);
        boardRoot.transform.localPosition = new Vector3(0f, 1.15f, -15.2f);

        CreateCube(
            "ElectricityPuzzle_Clue_Board_Back",
            boardRoot.transform,
            Vector3.zero,
            new Vector3(3.8f, 1.05f, 0.18f),
            new Color(0.08f, 0.09f, 0.11f, 1f),
            false
        );

        Color dimMetal = new Color(0.24f, 0.28f, 0.3f, 1f);
        CreateBoardLine(boardRoot.transform, "Clue_Top_Rail", new Vector2(-1.55f, 0.34f), new Vector2(1.55f, 0.34f), 0.05f, dimMetal);
        CreateBoardLine(boardRoot.transform, "Clue_Bottom_Rail", new Vector2(-1.55f, -0.34f), new Vector2(1.55f, -0.34f), 0.05f, dimMetal);
        CreateBoardTriangle(boardRoot.transform, new Vector2(-0.8f, 0f), 0.34f, new Color(0.08f, 0.82f, 0.9f, 1f));
        CreateBoardSquare(boardRoot.transform, new Vector2(0.8f, 0f), 0.31f, new Color(1f, 0.72f, 0.16f, 1f));
        CreateBoardLine(boardRoot.transform, "Clue_Center_Link", new Vector2(-0.34f, 0f), new Vector2(0.34f, 0f), 0.06f, new Color(0.82f, 0.95f, 0.92f, 1f));
    }

    static void CreateBoardTriangle(Transform parent, Vector2 center, float size, Color color)
    {
        Vector2 top = center + new Vector2(0f, size);
        Vector2 left = center + new Vector2(-size * 0.9f, -size * 0.65f);
        Vector2 right = center + new Vector2(size * 0.9f, -size * 0.65f);

        CreateBoardLine(parent, "Clue_Triangle_A", top, left, 0.06f, color);
        CreateBoardLine(parent, "Clue_Triangle_B", left, right, 0.06f, color);
        CreateBoardLine(parent, "Clue_Triangle_C", right, top, 0.06f, color);
    }

    static void CreateBoardSquare(Transform parent, Vector2 center, float size, Color color)
    {
        Vector2 topLeft = center + new Vector2(-size, size);
        Vector2 topRight = center + new Vector2(size, size);
        Vector2 bottomRight = center + new Vector2(size, -size);
        Vector2 bottomLeft = center + new Vector2(-size, -size);

        CreateBoardLine(parent, "Clue_Square_A", topLeft, topRight, 0.06f, color);
        CreateBoardLine(parent, "Clue_Square_B", topRight, bottomRight, 0.06f, color);
        CreateBoardLine(parent, "Clue_Square_C", bottomRight, bottomLeft, 0.06f, color);
        CreateBoardLine(parent, "Clue_Square_D", bottomLeft, topLeft, 0.06f, color);
    }

    static void CreateBoardLine(Transform parent, string name, Vector2 start, Vector2 end, float width, Color color)
    {
        Vector2 delta = end - start;
        float length = Mathf.Max(0.01f, delta.magnitude);
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = name;
        line.transform.SetParent(parent, false);
        line.transform.localPosition = new Vector3((start.x + end.x) * 0.5f, (start.y + end.y) * 0.5f, -0.12f);
        line.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        line.transform.localScale = new Vector3(length, width, 0.08f);

        Renderer renderer = line.GetComponent<Renderer>();
        renderer.material = CreateMaterial(color);
        Object.Destroy(line.GetComponent<Collider>());
    }

    static Renderer CreateTerminal(Transform parent, string name, Vector3 localPosition, Color color)
    {
        GameObject terminal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        terminal.name = name;
        terminal.transform.SetParent(parent, false);
        terminal.transform.localPosition = localPosition;
        terminal.transform.localScale = new Vector3(0.8f, 0.28f, 0.8f);

        Renderer renderer = terminal.GetComponent<Renderer>();
        renderer.material = CreateMaterial(color);
        return renderer;
    }

    static Light CreateIndicatorLight(Transform parent, string name, Vector3 localPosition, Color color)
    {
        GameObject lightObject = new GameObject(name);
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.localPosition = localPosition;

        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 4f;
        light.color = color;
        light.intensity = 0.15f;
        return light;
    }

    static PuzzleRewardUnlock CreateRewardContainer(Transform parent, DoorController exitDoor, int rewardPinSlotIndex)
    {
        GameObject containerRoot = new GameObject("ElectricityRewardContainer");
        containerRoot.transform.SetParent(parent, false);
        containerRoot.transform.localPosition = new Vector3(0f, 0f, 13.35f);

        CreateCube("Reward_Back", containerRoot.transform, new Vector3(0f, 0.9f, 0.75f), new Vector3(4.2f, 1.8f, 0.22f), new Color(0.28f, 0.28f, 0.3f, 1f), true);
        CreateCube("Reward_Left", containerRoot.transform, new Vector3(-2f, 0.9f, 0f), new Vector3(0.22f, 1.8f, 1.55f), new Color(0.28f, 0.28f, 0.3f, 1f), true);
        CreateCube("Reward_Right", containerRoot.transform, new Vector3(2f, 0.9f, 0f), new Vector3(0.22f, 1.8f, 1.55f), new Color(0.28f, 0.28f, 0.3f, 1f), true);
        CreateCube("Reward_Top", containerRoot.transform, new Vector3(0f, 1.82f, 0f), new Vector3(4.2f, 0.18f, 1.55f), new Color(0.28f, 0.28f, 0.3f, 1f), true);

        GameObject barrier = CreateCube(
            "Reward_Lock_Barrier",
            containerRoot.transform,
            new Vector3(0f, 0.9f, -0.75f),
            new Vector3(4.2f, 1.8f, 0.22f),
            new Color(0.45f, 0.1f, 0.1f, 1f),
            true
        );

        GameObject pin = CreatePin(containerRoot.transform, exitDoor, rewardPinSlotIndex);

        PuzzleRewardUnlock unlock = containerRoot.AddComponent<PuzzleRewardUnlock>();
        unlock.movingPart = barrier.transform;
        unlock.openLocalOffset = new Vector3(0f, 2.5f, 0f);
        unlock.openDuration = 1.1f;
        unlock.blockingColliders = barrier.GetComponents<Collider>();
        unlock.rewardPin = pin;
        unlock.hideRewardUntilUnlocked = true;
        unlock.lockRenderers = new[] { barrier.GetComponent<Renderer>() };
        unlock.RefreshLockedState();
        return unlock;
    }

    static GameObject CreatePin(Transform parent, DoorController exitDoor, int rewardPinSlotIndex)
    {
        InteractablePin templatePin = FindPinTemplate();
        GameObject pin = templatePin != null
            ? Object.Instantiate(templatePin.gameObject)
            : GameObject.CreatePrimitive(PrimitiveType.Cube);

        pin.name = "ElectricityReward_Pin";
        pin.transform.SetParent(parent, false);
        pin.transform.localPosition = new Vector3(0f, 0.75f, 0.05f);
        pin.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
        pin.transform.localScale = templatePin != null ? Vector3.one * 0.75f : new Vector3(0.55f, 0.55f, 0.55f);

        Renderer renderer = pin.GetComponent<Renderer>();
        if (renderer != null && templatePin == null)
        {
            renderer.material = CreateMaterial(Color.red);
        }

        bool hasSolidCollider = false;
        bool hasTriggerCollider = false;
        BoxCollider[] boxColliders = pin.GetComponents<BoxCollider>();

        for (int i = 0; i < boxColliders.Length; i++)
        {
            if (boxColliders[i].isTrigger)
            {
                hasTriggerCollider = true;
            }
            else
            {
                hasSolidCollider = true;
            }
        }

        if (!hasSolidCollider)
        {
            BoxCollider solidCollider = pin.AddComponent<BoxCollider>();
            solidCollider.isTrigger = false;
        }

        if (!hasTriggerCollider)
        {
            BoxCollider triggerCollider = pin.AddComponent<BoxCollider>();
            triggerCollider.isTrigger = true;
            triggerCollider.size = new Vector3(2f, 2f, 2f);
        }

        InteractablePin interactablePin = pin.GetComponent<InteractablePin>();
        if (interactablePin == null)
        {
            interactablePin = pin.AddComponent<InteractablePin>();
        }

        interactablePin.door = exitDoor;
        if (rewardPinSlotIndex >= 0)
        {
            interactablePin.slotIndex = rewardPinSlotIndex;
        }

        interactablePin.offColor = Color.red;
        interactablePin.onColor = Color.green;
        ConfigureRewardPinGlow(pin);
        pin.SetActive(true);
        return pin;
    }

    static void ConfigureRewardPinGlow(GameObject pin)
    {
        if (pin == null)
        {
            return;
        }

        InteractableGlowPulse glowPulse = pin.GetComponent<InteractableGlowPulse>();
        if (glowPulse == null)
        {
            glowPulse = pin.AddComponent<InteractableGlowPulse>();
        }

        glowPulse.targetRenderers = null;
        glowPulse.includeChildRenderers = true;
        glowPulse.glowColor = new Color(0.24f, 0.9f, 1.35f, 1f);
        glowPulse.minEmission = 0.8f;
        glowPulse.maxEmission = 1.85f;
        glowPulse.pulseSpeed = 1.1f;
        glowPulse.pulse = true;
        glowPulse.tintGlowFromSurface = true;
        glowPulse.surfaceColorInfluence = 0.78f;
        glowPulse.surfaceBrightnessBoost = 1.45f;
        glowPulse.useAccentLight = true;
        glowPulse.accentLightLocalOffset = new Vector3(0f, 0.4f, 0f);
        glowPulse.accentLightMinIntensity = 0.32f;
        glowPulse.accentLightMaxIntensity = 0.7f;
        glowPulse.accentLightRange = 3.1f;
        glowPulse.RefreshSetup();
    }

    static InteractablePin FindPinTemplate()
    {
        InteractablePin[] pins = Object.FindObjectsByType<InteractablePin>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < pins.Length; i++)
        {
            if (pins[i] != null && pins[i].gameObject.name != "ElectricityReward_Pin")
            {
                return pins[i];
            }
        }

        return null;
    }

    static GameObject CreateCube(string name, Transform parent, Vector3 localPosition, Vector3 localScale, Color color, bool keepCollider)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPosition;
        cube.transform.localScale = localScale;

        Renderer renderer = cube.GetComponent<Renderer>();
        renderer.material = CreateMaterial(color);

        if (!keepCollider)
        {
            Object.Destroy(cube.GetComponent<Collider>());
        }

        return cube;
    }

    static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}
