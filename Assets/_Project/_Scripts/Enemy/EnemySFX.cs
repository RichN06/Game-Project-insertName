using UnityEngine;

[RequireComponent(typeof(HealthSystem))]
[RequireComponent(typeof(AudioSource))]
public class EnemySFX : MonoBehaviour
{
    [Header("Sound Effects")]
    [SerializeField] private AudioClip attackSFX;
    [SerializeField] private AudioClip deathSFX;

    [Header("Volume Settings")]
    [SerializeField] private float attackVolume = 1f;
    [SerializeField] private float deathVolume = 1f;

    private AudioSource audioSource;
    private HealthSystem healthSystem;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        healthSystem = GetComponent<HealthSystem>();
    }

    private void OnEnable()
    {
        healthSystem.OnDeath += PlayDeathSFX;
    }

    private void OnDisable()
    {
        healthSystem.OnDeath -= PlayDeathSFX;
    }

    public void PlayAttackSFX()
    {
        if (attackSFX != null)
        {
            audioSource.PlayOneShot(attackSFX, attackVolume);
        }
    }

    public void PlayDeathSFX()
    {
        if (deathSFX != null)
        {
            AudioSource.PlayClipAtPoint(
                deathSFX,
                transform.position,
                deathVolume
            );
        }
    }
}