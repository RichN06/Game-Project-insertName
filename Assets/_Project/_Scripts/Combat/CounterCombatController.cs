using System;
using UnityEngine;

public class CounterCombatController : MonoBehaviour
{
    [Header("Timing Windows (Seconds)")]
    [SerializeField] private float perfectDodgeWindow = 0.25f;
    [SerializeField] private float counterattackWindowDuration = 1.6f;

    [Header("Counterattack Tuning")]
    [SerializeField] private float counterattackDamageMultiplier = 1.6f;

    private float _dodgeWindowTimer;
    private float _counterattackTimer;

    public bool HasDodgeWindow => _dodgeWindowTimer > 0f;
    public bool CanCounterattack => _counterattackTimer > 0f;

    public event Action OnDodgeCounterReady;
    public event Action<bool> OnCounterattackWindowChanged;

    private void Update()
    {
        float dt = Time.deltaTime;

        if (_dodgeWindowTimer > 0f)
            _dodgeWindowTimer = Mathf.Max(0f, _dodgeWindowTimer - dt);

        if (_counterattackTimer > 0f)
        {
            _counterattackTimer = Mathf.Max(0f, _counterattackTimer - dt);
            if (_counterattackTimer == 0f)
                OnCounterattackWindowChanged?.Invoke(false);
        }
    }

    // Call when player dodges/dashes
    public void TriggerDodge()
    {
        _dodgeWindowTimer = 0f;
        _counterattackTimer = counterattackWindowDuration;
        OnDodgeCounterReady?.Invoke();
        OnCounterattackWindowChanged?.Invoke(true);
    }

    public float ConsumeCounterattackDamage(float baseDamage)
    {
        if (!CanCounterattack) return baseDamage;

        _counterattackTimer = 0f;
        OnCounterattackWindowChanged?.Invoke(false);
        return baseDamage * counterattackDamageMultiplier;
    }
}