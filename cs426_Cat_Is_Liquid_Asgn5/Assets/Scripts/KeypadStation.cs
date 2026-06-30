using UnityEngine;
using NavKeypad; // This lets us talk to the downloaded asset!

public class KeypadStation : MonoBehaviour
{
    [Header("Cameras")]
    public Camera playerCamera; // The camera attached to your cat
    public Camera keypadCamera; // A new camera placed right in front of the 3D Keypad

    [Header("Setup")]
    public Keypad keypadScript;
    private bool isNear = false;
    public bool isInteracting = false;

    void Start()
    {
        // Make sure the keypad camera is off when the game starts
        if (keypadCamera != null) keypadCamera.gameObject.SetActive(false);

        // Automatically exit the keypad view if they guess the code right!
        if (keypadScript != null) keypadScript.OnAccessGranted.AddListener(ExitKeypad);
    }

    void Update()
    {
        // Listen for the Interact key
        if (isNear && Input.GetKeyDown(KeyCode.E))
        {
            if (!isInteracting) EnterKeypad();
            else ExitKeypad();
        }

        // If we are looking at the keypad, allow clicking on the 3D buttons
        if (isInteracting && Input.GetMouseButtonDown(0))
        {
            Ray ray = keypadCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                if (hit.collider.TryGetComponent(out KeypadButton btn))
                {
                    btn.PressButton();
                }
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) isNear = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isNear = false;
            if (isInteracting) ExitKeypad();
        }
    }

    void EnterKeypad()
    {
        isInteracting = true;
        playerCamera.gameObject.SetActive(false);
        keypadCamera.gameObject.SetActive(true);

        // Unlock the mouse so the player can click
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Optional: You can disable your player's movement script here!
    }

    public void ExitKeypad()
    {
        isInteracting = false;
        keypadCamera.gameObject.SetActive(false);
        playerCamera.gameObject.SetActive(true);

        // Hide the mouse again
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Optional: Re-enable player movement here!
    }
}
