using System;
using System.Collections.Generic;
using UnityEngine;

//PlayerCombat.cs
//normal attack combos (left click), hit reactions, and buffs for one playable character
//REPLACES AttackHandler on player characters (keep AttackHandler on enemies, EnemyAI uses it)
//
//how the combo works:
//click -> step 1 plays, damage lands after hitDelay, movement is locked for `duration`
//click again any time after the hit lands -> step 2 queues up and plays when step 1 ends
//stop clicking -> combo resets after comboResetTime
//
//timing is done with timers instead of animation events, so any attack clip works without editing it
[RequireComponent(typeof(PhysicsMotor))]
public class PlayerCombat : MonoBehaviour
{
    [Serializable]
    public class AttackStep
    {
        public float damage = 20f;
        [Tooltip("Seconds after the swing starts when the damage lands")]
        public float hitDelay = 0.2f;
        [Tooltip("Seconds the character is locked in this swing")]
        public float duration = 0.5f;
        [Tooltip("Melee: how far in front the hit sphere reaches. Ranged: arrow distance")]
        public float range = 2.2f;
        [Tooltip("Melee: size of the hit sphere. Ranged: thickness of the arrow line")]
        public float radius = 1.3f;
        [Tooltip("Small forward step during the swing (meters per second)")]
        public float lunge = 3f;
        [Tooltip("Tick for bows: fires a line instead of a melee sphere")]
        public bool ranged = false;
    }

    [Header("Combo (one entry per swing)")]
    [SerializeField]
    private AttackStep[] combo = new AttackStep[]
    {
        new AttackStep { damage = 18f, hitDelay = 0.18f, duration = 0.45f },
        new AttackStep { damage = 22f, hitDelay = 0.20f, duration = 0.50f },
        new AttackStep { damage = 35f, hitDelay = 0.30f, duration = 0.75f, radius = 1.8f, lunge = 5f },
    };
    [SerializeField] private float comboResetTime = 0.6f;   //seconds after a swing ends before the combo restarts at 1

    [Header("Targeting")]
    [SerializeField] private LayerMask targetLayers = ~0;   //set to your Enemy layer once it exists
    [SerializeField] private float autoAimRange = 6f;       //snaps to face the nearest enemy when attacking

    [Header("Element")]
    //normal attacks are Physical; Ember's Overdrive turns them Heat through a buff
    [SerializeField] private Element normalAttackElement = Element.Physical;

    [Header("Getting hit")]
    [SerializeField] private float hitStunTime = 0.35f;

    [Header("VFX (optional)")]
    [SerializeField] private GameObject slashVFX;           //spawned where a melee swing lands
    [SerializeField] private GameObject arrowVFX;           //flies along ranged attacks

    //animator state names (built by the Player Anim Set "Build Animator" button)
    private const string AttackStatePrefix = "Attack";
    private const string HitState = "Hit";
    private const string LocomotionState = "Locomotion";

    private PhysicsMotor motor;
    private PlayerInputBridge input;
    private Rigidbody body;
    private Animator animator;
    private HealthSystem health;
    private CharacterAbilities abilities;

    private int attackStateCount = 0;
    private int currentStep = -1;       //-1 = not attacking
    private float stepStartTime;
    private bool stepHitDone;
    private bool attackQueued;
    private int lastFinishedStep = -1;
    private float lastFinishedTime = -10f;

    private float actionEndTime = 0f;   //skills / ults / hit stun lock until this time
    private bool actionBlocksDodge;
    private float lastHealth = -1f;

    private class Buff
    {
        public float damageMultiplier;
        public float speedMultiplier;
        public Element infusion;
        public float endTime;
    }
    private readonly Dictionary<string, Buff> buffs = new Dictionary<string, Buff>();

    //---------- public info for CharacterAbilities / AbilityField ----------

    public bool IsAttacking => currentStep >= 0;
    public bool IsInAction => Time.time < actionEndTime;
    public bool IsBusy => IsAttacking || IsInAction;
    public LayerMask TargetLayers => targetLayers;
    public Rigidbody Body => body;
    public PhysicsMotor Motor => motor;

    public float DamageMultiplier
    {
        get
        {
            float m = 1f;
            foreach (Buff b in buffs.Values) if (Time.time < b.endTime) m *= b.damageMultiplier;
            return m;
        }
    }

    //---------- setup ----------

    private void Awake()
    {
        motor = GetComponent<PhysicsMotor>();
        input = GetComponent<PlayerInputBridge>();
        body = GetComponent<Rigidbody>();
        health = GetComponent<HealthSystem>();
        RefreshAnimator();
    }

    //finds the Animator + CharacterAbilities of whichever character model is active right now
    //works both when every character has its own root (old scenes) and when one PlayerRoot
    //swaps model children (Prototype). called automatically after a swap, see Update
    public void RefreshAnimator()
    {
        animator = GetComponentInChildren<Animator>();     //skips disabled (swapped out) models
        abilities = GetComponentInChildren<CharacterAbilities>();
        attackStateCount = 0;

        if (animator != null)
        {
            //the Rigidbody moves the character, not the animation
            animator.applyRootMotion = false;
            //count how many Attack1, Attack2, ... states the controller has
            while (HasState(AttackStatePrefix + (attackStateCount + 1))) attackStateCount++;
        }
    }

    private void OnEnable()
    {
        if (input != null)
        {
            input.OnAttackTriggered += HandleAttackInput;
            input.OnDodgeTriggered += HandleDodgeInput;
        }
        if (health != null) health.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        if (input != null)
        {
            input.OnAttackTriggered -= HandleAttackInput;
            input.OnDodgeTriggered -= HandleDodgeInput;
        }
        if (health != null) health.OnHealthChanged -= HandleHealthChanged;

        //swapped out mid-swing: reset so we come back clean
        currentStep = -1;
        attackQueued = false;
        actionEndTime = 0f;
    }

    //---------- input ----------

    private void HandleAttackInput()
    {
        if (PauseMenu.IsPaused || Time.timeScale == 0f) return;  //clicking pause menu buttons shouldn't swing
        if (IsInAction || combo.Length == 0) return;

        if (IsAttacking)
        {
            //buffer the next swing once the current one has landed
            if (stepHitDone) attackQueued = true;
            return;
        }

        //continue the combo if we clicked again soon after the last swing ended
        int next = 0;
        if (Time.time - lastFinishedTime <= comboResetTime && lastFinishedStep + 1 < combo.Length)
        {
            next = lastFinishedStep + 1;
        }
        StartStep(next);
    }

    private void HandleDodgeInput()
    {
        //dodging cancels a normal attack (not a skill; PhysicsMotor.DodgeBlocked stops that)
        if (IsAttacking && !actionBlocksDodge) EndCombo();
    }

    //---------- combo ----------

    private void StartStep(int index)
    {
        currentStep = index;
        stepStartTime = Time.time;
        stepHitDone = false;
        attackQueued = false;

        FaceNearestEnemy(autoAimRange);
        motor.MovementLocked = true;

        AttackStep step = combo[index];
        Vector3 v = transform.forward * step.lunge;
        body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);

        //if there are fewer clips than steps, loop through the ones we have
        if (attackStateCount > 0) Play(AttackStatePrefix + (index % attackStateCount + 1), 0.05f);
    }

    private void Update()
    {
        //the active model was swapped out: grab the new one's Animator
        if (animator == null || !animator.isActiveAndEnabled) RefreshAnimator();

        //keep the motor's lock and speed in sync with what we're doing
        motor.MovementLocked = IsBusy;
        motor.DodgeBlocked = IsInAction && actionBlocksDodge;
        motor.SpeedMultiplier = GetSpeedMultiplier();

        if (!IsAttacking) return;

        AttackStep step = combo[currentStep];
        float elapsed = Time.time - stepStartTime;

        if (!stepHitDone && elapsed >= step.hitDelay)
        {
            stepHitDone = true;
            //stop the lunge so we don't slide through the enemy
            body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
            DoStepHit(step);
        }

        if (elapsed >= step.duration)
        {
            if (attackQueued && currentStep + 1 < combo.Length) StartStep(currentStep + 1);
            else EndCombo();
        }
    }

    private void DoStepHit(AttackStep step)
    {
        Element element = GetInfusion() ?? normalAttackElement;
        float damage = step.damage * DamageMultiplier;
        List<HealthSystem> targets;

        if (step.ranged)
        {
            Vector3 origin = transform.position + Vector3.up * 1.3f;
            targets = CombatHelper.FindInLine(origin, transform.forward, step.range, step.radius, targetLayers);
            VFXMover.Launch(arrowVFX, origin, origin + transform.forward * step.range, 0.2f);
        }
        else
        {
            Vector3 center = transform.position + transform.forward * (step.range * 0.6f) + Vector3.up;
            targets = CombatHelper.FindInSphere(center, step.radius, targetLayers);
            CombatHelper.SpawnVFX(slashVFX, center, transform.rotation, 1f);
        }

        int hits = CombatHelper.HitAll(targets, damage, element, transform.position);
        if (hits > 0 && abilities != null) abilities.OnNormalAttackHit(hits);
    }

    private void EndCombo()
    {
        if (currentStep >= 0)
        {
            lastFinishedStep = currentStep;
            lastFinishedTime = Time.time;
        }
        currentStep = -1;
        attackQueued = false;
        if (!IsInAction) Play(LocomotionState, 0.15f);
    }

    //---------- used by CharacterAbilities ----------

    //lock the character into a skill / ult animation for lockTime seconds
    public void BeginAction(string stateName, float lockTime, bool blockDodge = true)
    {
        currentStep = -1;
        attackQueued = false;
        actionEndTime = Time.time + lockTime;
        actionBlocksDodge = blockDodge;
        motor.MovementLocked = true;
        body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
        Play(stateName, 0.05f);
        CancelInvoke(nameof(ReturnToLocomotion));
        Invoke(nameof(ReturnToLocomotion), lockTime);
    }

    public void FaceNearestEnemy(float range)
    {
        HealthSystem target = CombatHelper.FindNearest(transform.position, range, targetLayers);
        Vector3 dir;
        if (target != null) dir = target.transform.position - transform.position;
        else if (motor.MoveDirection != Vector3.zero) dir = motor.MoveDirection;  //no enemy: attack where WASD points
        else return;

        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = look;
        body.rotation = look;
    }

    //id lets the same buff refresh instead of stacking ("Overdrive", "Field")
    public void ApplyBuff(string id, float damageMultiplier, float speedMultiplier, Element infusion, float duration)
    {
        buffs[id] = new Buff
        {
            damageMultiplier = damageMultiplier,
            speedMultiplier = speedMultiplier,
            infusion = infusion,
            endTime = Time.time + duration
        };
    }

    //---------- getting hit ----------

    private void HandleHealthChanged(float current, float max)
    {
        bool tookDamage = lastHealth >= 0f ? current < lastHealth : current < max;
        lastHealth = current;
        if (!tookDamage || current <= 0f) return;

        //skills and ults have super armor; normal attacks get interrupted
        if (IsInAction) return;
        currentStep = -1;
        attackQueued = false;
        actionEndTime = Time.time + hitStunTime;
        actionBlocksDodge = false;
        Play(HitState, 0.05f);
        CancelInvoke(nameof(ReturnToLocomotion));
        Invoke(nameof(ReturnToLocomotion), hitStunTime);
    }

    //---------- helpers ----------

    private void ReturnToLocomotion()
    {
        if (!IsAttacking) Play(LocomotionState, 0.15f);
    }

    private Element? GetInfusion()
    {
        foreach (Buff b in buffs.Values)
        {
            if (Time.time < b.endTime && b.infusion != Element.None) return b.infusion;
        }
        return null;
    }

    private float GetSpeedMultiplier()
    {
        float m = 1f;
        foreach (Buff b in buffs.Values) if (Time.time < b.endTime) m *= b.speedMultiplier;
        return m;
    }

    private void Play(string stateName, float fade)
    {
        //skip quietly if this character has no clip for that state yet
        if (animator != null && HasState(stateName)) animator.CrossFadeInFixedTime(stateName, fade, 0);
    }

    private bool HasState(string stateName)
    {
        return animator != null && animator.runtimeAnimatorController != null
               && animator.HasState(0, Animator.StringToHash(stateName));
    }

    private void OnDrawGizmosSelected()
    {
        if (combo == null || combo.Length == 0) return;
        AttackStep step = combo[0];
        Gizmos.color = Color.red;
        if (step.ranged) Gizmos.DrawLine(transform.position + Vector3.up * 1.3f, transform.position + Vector3.up * 1.3f + transform.forward * step.range);
        else Gizmos.DrawWireSphere(transform.position + transform.forward * (step.range * 0.6f) + Vector3.up, step.radius);
    }
}