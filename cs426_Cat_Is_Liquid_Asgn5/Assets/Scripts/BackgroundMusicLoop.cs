using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class BackgroundMusicLoop : MonoBehaviour
{
    [Header("Music")]
    public AudioClip musicClip;
    [Range(0f, 1f)] public float volume = 0.35f;
    public bool playOnStart = true;
    public bool persistAcrossScenes = false;

    private AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f; // 2D music
        audioSource.volume = volume;

        if (musicClip != null)
        {
            audioSource.clip = musicClip;
        }

        if (persistAcrossScenes)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    void Start()
    {
        if (!playOnStart || audioSource == null || audioSource.clip == null)
        {
            return;
        }

        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    void OnValidate()
    {
        AudioSource existing = GetComponent<AudioSource>();
        if (existing != null)
        {
            existing.loop = true;
            existing.playOnAwake = false;
            existing.spatialBlend = 0f;
            existing.volume = volume;
            if (musicClip != null)
            {
                existing.clip = musicClip;
            }
        }
    }
}

