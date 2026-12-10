using UnityEngine;
using System;
using UnityEngine.UI;

public class HealthSystem : MonoBehaviour, IDamageable
{
    [Header("Health Core Settings")]
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;

    [Header("Game Over (Player)")] // [ADDED]
    [SerializeField] private ProgressionMenuToggle progressionMenuToggle; // [ADDED]

    // Fires when health changes, useful later for UI health bars
    public event Action<float, float> OnHealthChanged; // Passes (currentHealth, maxHealth)
    public event Action OnDeath;    // Broadcasts when entity dies

    private Animator animator;
    private CharacterStatsBridge statsBridge; // [ADDED] Connects Curios + Nexus Tree stats
    private float invulnerableUntil = 0f; // [ADDED] Tracks temporary invulnerability (e.g., Last Stand)

    private bool isDead = false;

    public float CurrentHealth => currentHealth; // [ADDED]
    public float MaxHealth => maxHealth;         // [ADDED]

    // [ADDED] Cache CharacterStatsBridge if present on this object
    private void Awake()
    {
        statsBridge = GetComponent<CharacterStatsBridge>();

        if (progressionMenuToggle == null) // [ADDED]
        {
            progressionMenuToggle = FindFirstObjectByType<ProgressionMenuToggle>(); // [ADDED]
        }
    }

    private void Start()
    {
        RefreshMaxHealth(fillToFull: true); // [MODIFIED] Applies Vitality + Curio HP on start
        animator = GetComponentInChildren<Animator>(); // [MODIFIED] Child-safe animator lookup
    }

    // [ADDED] Out-of-combat Field Medic healing tick
    private void Update()
    {
        if (isDead || statsBridge == null) return;

        float healAmount = statsBridge.TickFieldMedicHealing(Time.deltaTime, currentHealth, maxHealth);
        if (healAmount > 0f)
        {
            Heal(healAmount);
        }
    }

    // [ADDED] Recalculates maxHealth from CharacterStatsBridge and notifies listeners
    public void RefreshMaxHealth(bool fillToFull = false)
    {
        if (statsBridge != null)
        {
            maxHealth = statsBridge.GetFinalMaxHp();
        }

        if (fillToFull)
        {
            currentHealth = maxHealth;
        }
        else
        {
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // [ADDED] Healing helper used by Field Medic and Lifesteal
    public void Heal(float amount)
    {
        if (isDead || amount <= 0f) return;
        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    // [ADDED] Grants temporary invulnerability
    public void GrantInvulnerability(float duration)
    {
        if (duration <= 0f) return;
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);
    }

    // MANDATORY IMPLEMENTATION: Enforced by the IDamageable interface contract!
    public void TakeDamage(float amount, Vector3 hitDirection)
    {
        if (isDead) return;
        if (Time.time < invulnerableUntil) return; // [ADDED] Ignore damage during invulnerability window

        currentHealth -= amount;

        // [ADDED] Last Stand check before death
        if (currentHealth <= 0f && statsBridge != null && statsBridge.TryTriggerLastStand(out float invulnDuration))
        {
            currentHealth = 1f;
            GrantInvulnerability(invulnDuration);
            Debug.Log($"{gameObject.name} triggered Last Stand at 1 HP!");
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            return;
        }

        // Clamp health so it never falls below 0
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        Debug.Log($"{gameObject.name} took {amount} damage! Current HP: {currentHealth}/{maxHealth}");
        
        // Invoke events so UI components or particle effects can listen in
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log($"{gameObject.name} has DIED!");
        OnDeath?.Invoke();

        if (animator != null && HasAnimatorParameter(animator, "Die")) // [UPDATED]
        {
            animator.SetTrigger("Die");
        }

        // Architectural safety checks depending on WHO died
        if (gameObject.CompareTag("Player"))
        {
            if (progressionMenuToggle == null) // [ADDED]
            {
                progressionMenuToggle = FindFirstObjectByType<ProgressionMenuToggle>(); // [ADDED]
            }

            if (progressionMenuToggle != null) // [ADDED]
            {
                progressionMenuToggle.ShowGameOver(); // [ADDED]
            }

            // Only disable this object if it is not PlayerRoot (so camera/listeners/managers stay active)
            if (GetComponent<CharacterSwapManager>() == null) // [ADDED]
            {
                gameObject.SetActive(false); // [UPDATED]
            }
        }
        else
        {
            // Handle enemy death: Destroy the object instantly or trigger corpse fading
            Destroy(gameObject, 0.1f);
        }
    }

    private static bool HasAnimatorParameter(Animator anim, string paramName) // [ADDED]
    {
        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.name == paramName) return true;
        }
        return false;
    }
}