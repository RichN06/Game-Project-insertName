/*
 * Script: CounterCombatController.cs
 * Purpose: Modular combat defense & counterattack coordinator covering Perfect
 *          Dodge, timed Parry / Regular Block / Missed hit fallback, Counterattack
 *          openings, and Foresight cues (Yellow, Red, Blue) + slow-mo/debuff hooks.
 * Dependencies: System, UnityEngine, Element.cs, EnemyStunMeter.cs,
 *               EnemyStatusEffects.cs
 */

using System;
using UnityEngine;

public enum EnemyTelegraphCue
{
    None,
    YellowFlash, // Heavy parriable attack (high stun buildup / potential instant break)
    RedFlash,    // Unparryable attack (must evade; can still Perfect Dodge)
    BlueFlash    // Foresight Vulnerability window (delayed/channeling strike)
}

public enum DefenseOutcome
{
    None,
    PerfectDodge,
    ParrySuccess,
    RegularBlock,
    MissedHit
}

public class CounterCombatController : MonoBehaviour
{
    [Header("Timing Windows (Seconds)")]
    [SerializeField] private float perfectDodgeWindow = 0.22f;
    [SerializeField] private float parryWindow = 0.20f;
    [SerializeField] private float counterattackWindowDuration = 1.6f;
    [SerializeField] private float foresightWindow = 0.35f;

    [Header("Block & Parry Tuning")]
    [SerializeField] private float regularBlockDamageMultiplier = 0.35f;
    [SerializeField] private float parryBaseStunBuildup = 32f;
    [SerializeField] private float yellowFlashParryStunMultiplier = 1.75f;
    [SerializeField] private float nonBossParryStaggerDuration = 0.65f;
    [SerializeField] private float counterattackDamageMultiplier = 1.6f;

    [Header("Foresight Slow-Mo")]
    [SerializeField] private bool enableForesightSlowMo = true;
    [Range(0.1f, 1f)] [SerializeField] private float foresightTimeScale = 0.35f;
    [SerializeField] private float foresightSlowRealDuration = 0.75f;

    private float _perfectDodgeTimer;
    private float _parryTimer;
    private float _counterattackTimer;
    private float _foresightTimer;
    private float _slowMoRealTimer;
    private bool _isSlowMoActive;
    private float _savedTimeScale = 1f;

    private EnemyTelegraphCue _activeEnemyCue = EnemyTelegraphCue.None;
    private Transform _currentThreatSource;
    private Vector3 _currentThreatDirection;

    public bool HasPerfectDodgeWindow => _perfectDodgeTimer > 0f;
    public bool HasParryWindow => _parryTimer > 0f;
    public bool CanCounterattack => _counterattackTimer > 0f;
    public bool HasForesightWindow => _foresightTimer > 0f;
    public EnemyTelegraphCue ActiveEnemyCue => _activeEnemyCue;

    public event Action OnPerfectDodge;
    public event Action<Transform> OnParrySuccess;
    public event Action OnRegularBlock;
    public event Action<Transform, Vector3> OnMissedHit;
    public event Action<bool> OnCounterattackWindowChanged;
    public event Action<Transform, Vector3, EnemyTelegraphCue> OnForesightTriggered;
    public event Action<Transform> OnForesightVulnerabilityApplied;

    private void Update()
    {
        float dt = Time.deltaTime;
        float unscaledDt = Time.unscaledDeltaTime;

        if (_perfectDodgeTimer > 0f)
            _perfectDodgeTimer = Mathf.Max(0f, _perfectDodgeTimer - dt);

        if (_parryTimer > 0f)
            _parryTimer = Mathf.Max(0f, _parryTimer - dt);

        if (_counterattackTimer > 0f)
        {
            _counterattackTimer = Mathf.Max(0f, _counterattackTimer - dt);
            if (_counterattackTimer == 0f)
            {
                OnCounterattackWindowChanged?.Invoke(false);
            }
        }

        if (_foresightTimer > 0f)
            _foresightTimer = Mathf.Max(0f, _foresightTimer - dt);

        if (_isSlowMoActive)
        {
            _slowMoRealTimer -= unscaledDt;
            if (_slowMoRealTimer <= 0f)
            {
                RestoreTimeScale();
            }
        }
    }

    private void OnDisable()
    {
        RestoreTimeScale();
    }

    /// <summary>
    /// Call when an enemy enters a wind-up / telegraph state.
    /// </summary>
    public void SetEnemyTelegraph(Transform attacker, Vector3 attackDirection, EnemyTelegraphCue cue)
    {
        _currentThreatSource = attacker;
        _currentThreatDirection = attackDirection.sqrMagnitude > 0.0001f ? attackDirection.normalized : transform.forward;
        _activeEnemyCue = cue;

        // Open responsive timing windows on telegraph
        _perfectDodgeTimer = Mathf.Max(_perfectDodgeTimer, perfectDodgeWindow);
        _parryTimer = Mathf.Max(_parryTimer, parryWindow);
        _foresightTimer = Mathf.Max(_foresightTimer, foresightWindow);
    }

    public void ClearEnemyTelegraph()
    {
        _activeEnemyCue = EnemyTelegraphCue.None;
    }

    /// <summary>
    /// Call when the player taps Dodge/Dash. Returns true if a Perfect Dodge triggers.
    /// </summary>
    public bool TryTriggerDodge()
    {
        if (HasPerfectDodgeWindow || _activeEnemyCue != EnemyTelegraphCue.None)
        {
            _perfectDodgeTimer = 0f;
            _activeEnemyCue = EnemyTelegraphCue.None;
            OpenCounterattackWindow();
            OnPerfectDodge?.Invoke();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Call when the player taps Block/Parry before taking an attack.
    /// Evaluates Parry vs. Regular Block vs. Missed hit using stamina and active cue.
    /// </summary>
    public DefenseOutcome ResolveIncomingAttack(
        float incomingDamage,
        Transform attacker,
        Vector3 hitDirection,
        bool hasEnoughStaminaForBlock,
        Action<float> consumeBlockStamina,
        float blockStaminaCost,
        out float finalDamageToTake)
    {
        finalDamageToTake = incomingDamage;
        bool canParryCue = _activeEnemyCue != EnemyTelegraphCue.RedFlash;

        if (HasParryWindow && hasEnoughStaminaForBlock && canParryCue)
        {
            _parryTimer = 0f;
            _activeEnemyCue = EnemyTelegraphCue.None;
            finalDamageToTake = 0f;

            ApplyParryStunAndStagger(attacker);
            OpenCounterattackWindow();
            OnParrySuccess?.Invoke(attacker);
            return DefenseOutcome.ParrySuccess;
        }

        if (hasEnoughStaminaForBlock)
        {
            consumeBlockStamina?.Invoke(blockStaminaCost);
            finalDamageToTake = Mathf.Max(0f, incomingDamage * regularBlockDamageMultiplier);
            OnRegularBlock?.Invoke();
            return DefenseOutcome.RegularBlock;
        }

        Vector3 dir = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : -transform.forward;
        OnMissedHit?.Invoke(attacker, dir);
        return DefenseOutcome.MissedHit;
    }

    /// <summary>
    /// Call when executing a Normal Attack or Skill as a Foresight action.
    /// Slows time, exposes trajectory data, and can inflict Foresight Vulnerability.
    /// </summary>
    public bool TryExecuteForesight(bool interruptThreat = false)
    {
        bool isBlueOrTimed = _activeEnemyCue == EnemyTelegraphCue.BlueFlash || HasForesightWindow;
        if (!isBlueOrTimed) return false;

        _foresightTimer = 0f;

        if (enableForesightSlowMo && !_isSlowMoActive)
        {
            _savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            Time.timeScale = foresightTimeScale;
            _slowMoRealTimer = foresightSlowRealDuration;
            _isSlowMoActive = true;
        }

        OnForesightTriggered?.Invoke(_currentThreatSource, _currentThreatDirection, _activeEnemyCue);

        if (interruptThreat && _currentThreatSource != null)
        {
            EnemyStatusEffects status = _currentThreatSource.GetComponent<EnemyStatusEffects>();
            if (status != null)
            {
                status.Stagger(0.8f);
            }
            _activeEnemyCue = EnemyTelegraphCue.None;
            OnForesightVulnerabilityApplied?.Invoke(_currentThreatSource);
        }

        return true;
    }

    /// <summary>
    /// Multiplies outgoing damage if fired during an active Counterattack window, then consumes it.
    /// </summary>
    public float ConsumeCounterattackDamage(float baseDamage)
    {
        if (!CanCounterattack) return baseDamage;

        _counterattackTimer = 0f;
        OnCounterattackWindowChanged?.Invoke(false);
        return baseDamage * counterattackDamageMultiplier;
    }

    private void OpenCounterattackWindow()
    {
        _counterattackTimer = counterattackWindowDuration;
        OnCounterattackWindowChanged?.Invoke(true);
    }

    private void ApplyParryStunAndStagger(Transform attacker)
    {
        if (attacker == null) return;

        EnemyStunMeter stunMeter = attacker.GetComponent<EnemyStunMeter>();
        if (stunMeter != null && stunMeter.HasStunMeter)
        {
            float mult = _activeEnemyCue == EnemyTelegraphCue.YellowFlash ? yellowFlashParryStunMultiplier : 1f;
            stunMeter.ApplyStunBuildup(parryBaseStunBuildup * mult, stunabilityBonusPercent: 0f);
        }

        EnemyStatusEffects status = attacker.GetComponent<EnemyStatusEffects>();
        if (status != null && (stunMeter == null || stunMeter.StunNormalized < 1f))
        {
            status.Stagger(nonBossParryStaggerDuration);
        }
    }

    private void RestoreTimeScale()
    {
        if (!_isSlowMoActive) return;
        Time.timeScale = _savedTimeScale;
        _isSlowMoActive = false;
        _slowMoRealTimer = 0f;
    }
}