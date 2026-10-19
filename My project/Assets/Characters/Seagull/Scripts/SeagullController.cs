using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public class SeagullController : MonoBehaviour
{
    private const string FlyParameter = "Fly";
    private const string ChipParameter = "Chip";

    [Header("Movement")]
    [SerializeField] private float horizontalSpeed = 4f;
    [SerializeField] private float flyImpulse = 4.5f;
    [SerializeField] private float maxRiseSpeed = 6f;
    [SerializeField] private float verticalDamping = 3f;

    [Header("Chip Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] chipSounds = new AudioClip[0];
    [SerializeField] [Range(0f, 1f)] private float chipVolume = 1f;

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody2D rb;

    private float horizontalInput;
    private bool flyHeld;
    private bool hasFlyParameter;
    private bool hasChipParameter;
    private int lastPlayedChipSoundIndex = -1;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (rb == null)
        {
            TryGetComponent(out rb);
        }

        if (rb == null)
        {
            Debug.LogWarning("SeagullController needs a Rigidbody2D on the same GameObject.", this);
        }

        EnsureAudioSource();
        CacheAnimatorParameters();
    }

    private void Update()
    {
        horizontalInput = ReadHorizontalInput();
        flyHeld = IsFlyHeld();

        if (WasChipPressed() && animator != null && hasChipParameter)
        {
            TriggerChip();
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        Vector2 velocity = rb.linearVelocity;
        velocity.x = horizontalInput * horizontalSpeed;

        if (flyHeld)
        {
            velocity.y = Mathf.Clamp(Mathf.Max(velocity.y, flyImpulse), 0f, maxRiseSpeed);
        }
        else
        {
            velocity.y = Mathf.MoveTowards(velocity.y, 0f, verticalDamping * Time.fixedDeltaTime);
        }

        rb.linearVelocity = velocity;
        UpdateFlyAnimation(velocity);
    }

    private void OnValidate()
    {
        horizontalSpeed = Mathf.Max(0f, horizontalSpeed);
        flyImpulse = Mathf.Max(0f, flyImpulse);
        maxRiseSpeed = Mathf.Max(0f, maxRiseSpeed);
        verticalDamping = Mathf.Max(0f, verticalDamping);
        chipVolume = Mathf.Clamp01(chipVolume);
    }

    private void CacheAnimatorParameters()
    {
        hasFlyParameter = false;
        hasChipParameter = false;

        if (animator == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == FlyParameter)
            {
                hasFlyParameter = true;
            }
            else if (parameter.name == ChipParameter)
            {
                hasChipParameter = true;
            }
        }
    }

    private void UpdateFlyAnimation(Vector2 velocity)
    {
        if (animator == null || !hasFlyParameter)
        {
            return;
        }

        animator.SetBool(FlyParameter, flyHeld);
    }

    private void EnsureAudioSource()
    {
        if (audioSource == null)
        {
            TryGetComponent(out audioSource);
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    private void TriggerChip()
    {
        animator.ResetTrigger(ChipParameter);
        animator.SetTrigger(ChipParameter);
        PlayRandomChipSound();
    }

    private void PlayRandomChipSound()
    {
        if (audioSource == null || chipSounds == null || chipSounds.Length == 0)
        {
            return;
        }

        AudioClip clip = GetRandomChipSound();

        if (clip == null)
        {
            return;
        }

        audioSource.PlayOneShot(clip, chipVolume);
    }

    private AudioClip GetRandomChipSound()
    {
        if (chipSounds == null || chipSounds.Length == 0)
        {
            return null;
        }

        int maxAttempts = Mathf.Max(chipSounds.Length * 2, 1);

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            int clipIndex = Random.Range(0, chipSounds.Length);
            AudioClip clip = chipSounds[clipIndex];

            if (clip == null)
            {
                continue;
            }

            if (chipSounds.Length > 1 && clipIndex == lastPlayedChipSoundIndex)
            {
                continue;
            }

            lastPlayedChipSoundIndex = clipIndex;
            return clip;
        }

        for (int i = 0; i < chipSounds.Length; i++)
        {
            if (chipSounds[i] == null)
            {
                continue;
            }

            lastPlayedChipSoundIndex = i;
            return chipSounds[i];
        }

        return null;
    }

    private static float ReadHorizontalInput()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            float input = 0f;

            if (Keyboard.current.leftArrowKey.isPressed)
            {
                input -= 1f;
            }

            if (Keyboard.current.rightArrowKey.isPressed)
            {
                input += 1f;
            }

            if (!Mathf.Approximately(input, 0f))
            {
                return input;
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        float fallbackInput = 0f;

        if (Input.GetKey(KeyCode.LeftArrow))
        {
            fallbackInput -= 1f;
        }

        if (Input.GetKey(KeyCode.RightArrow))
        {
            fallbackInput += 1f;
        }

        return fallbackInput;
#else
        return 0f;
#endif
    }

    private static bool IsFlyHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current?.upArrowKey.isPressed == true)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.UpArrow);
#else
        return false;
#endif
    }

    private static bool WasChipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Space);
#else
        return false;
#endif
    }
}
