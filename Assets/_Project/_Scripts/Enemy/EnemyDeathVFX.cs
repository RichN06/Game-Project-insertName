using UnityEngine;

[RequireComponent(typeof(HealthSystem))]
public class EnemyDeathVFX : MonoBehaviour
{
    [Header("Death VFX Settings")]
    [SerializeField] private GameObject deathVFX;
    [SerializeField] private float vfxDuration = 3f;

    private HealthSystem healthSystem;

    private void Awake()
    {
        healthSystem = GetComponent<HealthSystem>();
    }

    private void OnEnable()
    {
        healthSystem.OnDeath += PlayDeathVFX;
    }

    private void OnDisable()
    {
        healthSystem.OnDeath -= PlayDeathVFX;
    }

    private void PlayDeathVFX()
    {
        if (deathVFX != null)
        {
            GameObject effect = Instantiate(
                deathVFX,
                transform.position,
                Quaternion.identity
            );

            Destroy(effect, vfxDuration);
        }
    }
}