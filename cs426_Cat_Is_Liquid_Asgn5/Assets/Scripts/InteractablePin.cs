using UnityEngine;

public class InteractablePin : MonoBehaviour
{
    public DoorController door;
    
    [Tooltip("Which slot does this pin reveal? (0 = first, 1 = second, 2 = third, 3 = fourth)")]
    public int slotIndex; 

    public Color offColor = Color.red;
    public Color onColor = Color.green;
    public AudioClip activationSfx;
    [Range(0f, 1f)] public float activationSfxVolume = 0.75f;

    private bool isActivated;
    private Renderer objectRenderer;
    private AudioSource activationAudioSource;

    public bool IsCollected => isActivated;
    public bool IsCompleted => isActivated;

    void Start()
    {
        objectRenderer = GetComponent<Renderer>();
        activationAudioSource = GetComponent<AudioSource>();

        if (activationAudioSource == null)
        {
            activationAudioSource = gameObject.AddComponent<AudioSource>();
        }

        activationAudioSource.playOnAwake = false;
        activationAudioSource.loop = false;
        activationAudioSource.spatialBlend = 0f;

        if (objectRenderer != null)
        {
            objectRenderer.material.color = offColor;
        }
    }

    public void ActivatePin()
    {
        if (isActivated) return;

        isActivated = true;

        if (activationSfx != null && activationAudioSource != null)
        {
            activationAudioSource.PlayOneShot(activationSfx, activationSfxVolume);
        }

        if (objectRenderer != null)
        {
            objectRenderer.material.color = onColor;
        }

        if (door != null)
        {
            //Send the specific slot index to the door controller
            door.PinActivatedAtSlot(slotIndex);
        }
    }
}
