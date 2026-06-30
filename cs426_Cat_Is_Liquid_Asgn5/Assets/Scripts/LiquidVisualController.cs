using UnityEngine;

[DisallowMultipleComponent]
public class LiquidVisualController : MonoBehaviour
{
    [Header("References")]
    public Transform wobbleTarget;
    public Transform splashSpawnPoint;
    public ParticleSystem transformSplashTemplate;
    public ParticleSystem liquidLoopParticles;
    public TrailRenderer moveTrail;
    public AudioSource liquidLoopAudio;
    public AudioSource oneShotAudioSource;

    [Header("Audio")]
    public AudioClip transformSfx;
    [Range(0f, 1f)] public float transformSfxVolume = 0.75f;
    public AudioClip blockedReformSfx;
    [Range(0f, 1f)] public float blockedReformSfxVolume = 0.75f;

    [Header("Visual Motion")]
    public float maxTrackedSpeed = 4f;
    public float trailMinSpeed = 0.35f;
    public float idlePulseSpeed = 2f;
    public float idlePulseAmount = 0.03f;
    public float moveFlattenAmount = 0.12f;
    public float moveWidthAmount = 0.16f;
    public float wobbleSmooth = 10f;

    private Vector3 baseScale = Vector3.one;
    private bool isLiquidActive;
    private float currentHorizontalSpeed;

    void Awake()
    {
        if (wobbleTarget == null)
        {
            wobbleTarget = transform;
        }

        baseScale = wobbleTarget.localScale;
        StopContinuousEffects();
    }

    void Update()
    {
        if (!isLiquidActive)
        {
            return;
        }

        UpdateTrail();
        UpdateWobble();
    }

    public void SetLiquidActive(bool active)
    {
        isLiquidActive = active;

        if (active)
        {
            currentHorizontalSpeed = 0f;
            StartContinuousEffects();
        }
        else
        {
            StopContinuousEffects();
        }
    }

    public void SetHorizontalSpeed(float speed)
    {
        currentHorizontalSpeed = Mathf.Max(0f, speed);
    }

    public void PlayTransformSplash()
    {
        SpawnParticleBurst(transformSplashTemplate);
        PlayOneShot(transformSfx, transformSfxVolume);
    }

    public void PlayBlockedReformFeedback()
    {
        PlayOneShot(blockedReformSfx, blockedReformSfxVolume);
    }

    void UpdateTrail()
    {
        if (moveTrail == null)
        {
            return;
        }

        moveTrail.emitting = currentHorizontalSpeed >= trailMinSpeed;
    }

    void UpdateWobble()
    {
        if (wobbleTarget == null)
        {
            return;
        }

        float speed01 = Mathf.Clamp01(currentHorizontalSpeed / Mathf.Max(0.01f, maxTrackedSpeed));
        float pulse = Mathf.Sin(Time.time * idlePulseSpeed) * idlePulseAmount;

        float widthScale = 1f + pulse + (speed01 * moveWidthAmount);
        float heightScale = 1f - (pulse * 0.5f) - (speed01 * moveFlattenAmount);

        Vector3 targetScale = new Vector3(
            baseScale.x * widthScale,
            baseScale.y * heightScale,
            baseScale.z * widthScale
        );

        wobbleTarget.localScale = Vector3.Lerp(
            wobbleTarget.localScale,
            targetScale,
            wobbleSmooth * Time.deltaTime
        );
    }

    void StartContinuousEffects()
    {
        if (liquidLoopParticles != null && !liquidLoopParticles.isPlaying)
        {
            liquidLoopParticles.Play();
        }

        if (liquidLoopAudio != null && liquidLoopAudio.clip != null && !liquidLoopAudio.isPlaying)
        {
            liquidLoopAudio.loop = true;
            liquidLoopAudio.Play();
        }
    }

    void StopContinuousEffects()
    {
        currentHorizontalSpeed = 0f;

        if (moveTrail != null)
        {
            moveTrail.emitting = false;
            moveTrail.Clear();
        }

        if (liquidLoopParticles != null)
        {
            liquidLoopParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (liquidLoopAudio != null && liquidLoopAudio.isPlaying)
        {
            liquidLoopAudio.Stop();
        }

        if (wobbleTarget != null)
        {
            wobbleTarget.localScale = baseScale;
        }
    }

    void SpawnParticleBurst(ParticleSystem template)
    {
        if (template == null)
        {
            return;
        }

        Transform spawn = splashSpawnPoint != null ? splashSpawnPoint : transform;
        ParticleSystem burst = Instantiate(template, spawn.position, spawn.rotation);

        ParticleSystem.MainModule main = burst.main;
        float maxLifetime = main.duration;

        if (main.startLifetime.mode == ParticleSystemCurveMode.TwoConstants)
        {
            maxLifetime += main.startLifetime.constantMax;
        }
        else
        {
            maxLifetime += main.startLifetime.constant;
        }

        Destroy(burst.gameObject, maxLifetime + 0.5f);
    }

    void PlayOneShot(AudioClip clip, float volume)
    {
        if (clip == null)
        {
            return;
        }

        AudioSource source = oneShotAudioSource != null ? oneShotAudioSource : liquidLoopAudio;

        if (source == null)
        {
            return;
        }

        source.PlayOneShot(clip, volume);
    }

    void OnDisable()
    {
        StopContinuousEffects();
    }
}
