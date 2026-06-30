using UnityEngine;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

public class ElectricityPuzzleSceneBuilder : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private DoorController exitDoor;

    [Header("Build")]
    [SerializeField] private bool useThisTransformAsPuzzleAnchor = true;
    [Tooltip("Which access-code slot the electricity reward pin should activate. 0 = first, 1 = second, 2 = third, 3 = fourth.")]
    [SerializeField] private int rewardPinSlotIndex = 1;

    [ContextMenu("Build Electricity Puzzle Into Scene")]
    public void BuildElectricityPuzzleIntoScene()
    {
        Vector3 position = useThisTransformAsPuzzleAnchor ? transform.position : Vector3.zero;
        Quaternion rotation = useThisTransformAsPuzzleAnchor ? transform.rotation : Quaternion.identity;
        GameObject puzzle = ElectricityPuzzleRuntimeSetup.CreatePuzzleAt(position, rotation, exitDoor, rewardPinSlotIndex);

#if UNITY_EDITOR
        if (puzzle != null && !Application.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}
