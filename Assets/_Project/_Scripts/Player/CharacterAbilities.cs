using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

//CharacterAbilities.cs
//Skill (E) and Ultimate (Q) for one playable character, plus their energy
//pick the character's kit in the Inspector; cooldowns, charges and energy cost come from their CharacterUIData
//goes on the character itself: the player root (old scenes) OR each model child under PlayerRoot (Prototype)
//
//simplified versions of the design doc kits (fits the deadline, keeps the feel):
//Ember  E Cinder Step: dash forward, Heat damage to everything in the path
//       Q Inferno Overdrive: big Heat blast in front, then 8s of Heat-infused attacks with +20% damage
//Cehlya E Quick Precision: piercing Cold arrow in a line, slows everything it hits
//       Q Glacial Domain: blizzard field for 9s, Cold damage + slow every 1.5s
//Zurina E Splitting Tide: lance thrust, Water damage + stagger
//       Q Torrential Execution: leap and slam, big Water AoE + long stagger
//Blitz  E Kinetic Surge: Electric dash strike; every enemy hit charges the WHOLE party's energy
//       Q Unstable Overcharge: Electric field for 12s, damage every second, on-field character inside gets +25% damage and +15% speed
public class CharacterAbilities : MonoBehaviour
{
    public enum Kit { Ember, Cehlya, Zurina, Blitz }

    [Header("Who is this")]
    [SerializeField] private Kit kit = Kit.Ember;
    [SerializeField] private CharacterUIData data;          //cooldowns, charges, energy cost, element
    [SerializeField] private int partySlot = 0;             //same index as CharacterSwapManager's list (0-3)

    [Header("Damage")]
    [SerializeField] private float skillDamage = 60f;
    [SerializeField] private float ultimateDamage = 150f;

    [Header("Energy")]
    [SerializeField] private float energyPerNormalHit = 3f;
    [SerializeField] private float energyPerSkill = 15f;
    [SerializeField] private float blitzPartyEnergyPerHit = 4f; //Blitz's battery role

    [Header("VFX (optional, drag effect prefabs here)")]
    [SerializeField] private GameObject skillVFX;           //dash trail, thrust, cast flash
    [SerializeField] private GameObject ultimateVFX;        //big blast / slam
    [SerializeField] private GameObject projectileVFX;      //Cehlya's arrow
    [SerializeField] private GameObject fieldVFX;           //Glacial Domain / Overcharge zone
    [SerializeField] private GameObject buffVFX;            //Ember's Overdrive aura (follows her)

    //every character in the scene, so Blitz can charge the rest of the party
    private static readonly List<CharacterAbilities> all = new List<CharacterAbilities>();

    private PlayerCombat combat;
    private InputAction skillAction;
    private InputAction ultimateAction;

    private float energy = 0f;
    private int skillCharges;
    private float skillRechargeEnd = 0f;    //Time.time the next charge comes back
    private float ultimateReadyTime = 0f;

    //---------- values (CharacterUIData first, kit defaults if it's missing) ----------

    private Element KitElement => data != null && data.Element != Element.None ? data.Element : DefaultElement();
    private float SkillCooldown => data != null && data.SkillCooldown > 0f ? data.SkillCooldown : DefaultSkillCooldown();
    private int MaxSkillCharges => data != null ? Mathf.Max(1, data.SkillCharges) : 1;
    private float UltimateCost => data != null && data.UltimateEnergyCost > 0f ? data.UltimateEnergyCost : (kit == Kit.Zurina || kit == Kit.Blitz ? 70f : 60f);
    private float UltimateCooldown => data != null && data.UltimateCooldown > 0f ? data.UltimateCooldown : (kit == Kit.Zurina || kit == Kit.Blitz ? 18f : 15f);

    //---------- setup ----------

    private void Awake()
    {
        combat = GetComponentInParent<PlayerCombat>();   //on this object or the PlayerRoot above it
        skillCharges = MaxSkillCharges;
        all.Add(this);

        //E and Q are made in code so nobody has to rewire the Player Input events on all 4 characters
        skillAction = new InputAction("Skill", InputActionType.Button, "<Keyboard>/e");
        ultimateAction = new InputAction("Ultimate", InputActionType.Button, "<Keyboard>/q");
    }

    private void OnDestroy()
    {
        all.Remove(this);
        skillAction?.Dispose();
        ultimateAction?.Dispose();
    }

    private void OnEnable()
    {
        skillAction.performed += OnSkillPressed;
        ultimateAction.performed += OnUltimatePressed;
        skillAction.Enable();
        ultimateAction.Enable();
        //sync the HUD whenever this character comes on field
        UIEvents.RaiseEnergyChanged(partySlot, energy, UltimateCost);
    }

    private void OnDisable()
    {
        skillAction.performed -= OnSkillPressed;
        ultimateAction.performed -= OnUltimatePressed;
        skillAction.Disable();
        ultimateAction.Disable();
    }

    //---------- energy ----------

    public void AddEnergy(float amount)
    {
        energy = Mathf.Min(UltimateCost, energy + amount);
        UIEvents.RaiseEnergyChanged(partySlot, energy, UltimateCost);
    }

    public static void AddEnergyToParty(float amount)
    {
        foreach (CharacterAbilities c in all) c.AddEnergy(amount);
    }

    //PlayerCombat calls this when a normal attack connects
    public void OnNormalAttackHit(int enemiesHit)
    {
        AddEnergy(energyPerNormalHit * enemiesHit);
    }

    //---------- input ----------

    private void OnSkillPressed(InputAction.CallbackContext ctx)
    {
        if (PauseMenu.IsPaused || Time.timeScale == 0f || combat.IsInAction) return;

        RefreshCharges();
        if (skillCharges <= 0) return;

        skillCharges--;
        //start recharging if nothing is recharging yet
        if (skillRechargeEnd <= Time.time) skillRechargeEnd = Time.time + SkillCooldown;
        UIEvents.RaiseSkillUsed(partySlot, SkillCooldown, skillCharges);
        AddEnergy(energyPerSkill);

        switch (kit)
        {
            case Kit.Ember: StartCoroutine(DashStrike(5f, 0.22f, Element.Heat, false)); break;
            case Kit.Cehlya: StartCoroutine(PiercingArrow()); break;
            case Kit.Zurina: StartCoroutine(LanceThrust()); break;
            case Kit.Blitz: StartCoroutine(DashStrike(6f, 0.2f, Element.Electric, true)); break;
        }
    }

    private void OnUltimatePressed(InputAction.CallbackContext ctx)
    {
        if (PauseMenu.IsPaused || Time.timeScale == 0f || combat.IsInAction) return;
        if (energy < UltimateCost || Time.time < ultimateReadyTime) return;

        energy = 0f;
        ultimateReadyTime = Time.time + UltimateCooldown;
        UIEvents.RaiseUltimateUsed(partySlot, UltimateCooldown);
        UIEvents.RaiseEnergyChanged(partySlot, 0f, UltimateCost);

        switch (kit)
        {
            case Kit.Ember: StartCoroutine(InfernoOverdrive()); break;
            case Kit.Cehlya: StartCoroutine(GlacialDomain()); break;
            case Kit.Zurina: StartCoroutine(TorrentialExecution()); break;
            case Kit.Blitz: StartCoroutine(UnstableOvercharge()); break;
        }
    }

    //charges come back one at a time, even while this character was swapped out
    private void RefreshCharges()
    {
        while (skillCharges < MaxSkillCharges && skillRechargeEnd > 0f && Time.time >= skillRechargeEnd)
        {
            skillCharges++;
            skillRechargeEnd = skillCharges < MaxSkillCharges ? skillRechargeEnd + SkillCooldown : 0f;
        }
    }

    //the object that actually moves (PlayerRoot or this character)
    private Transform Root => combat != null ? combat.transform : transform;

    //---------- skills ----------

    //Ember / Blitz E: dash forward and hit everything along the way
    private IEnumerator DashStrike(float distance, float dashTime, Element element, bool chargesParty)
    {
        combat.FaceNearestEnemy(10f);
        combat.BeginAction("Skill", dashTime + 0.3f);

        Vector3 start = Root.position + Vector3.up;
        Vector3 dir = Root.forward;
        List<HealthSystem> targets = CombatHelper.FindInLine(start, dir, distance, 1.2f, combat.TargetLayers);
        CombatHelper.SpawnVFX(skillVFX, Root.position, Root.rotation, 1.5f, Root);

        Rigidbody body = combat.Body;
        Vector3 v = dir * (distance / dashTime);
        body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);

        yield return new WaitForSeconds(dashTime * 0.5f);
        int hits = CombatHelper.HitAll(targets, skillDamage * combat.DamageMultiplier, element, start);
        if (chargesParty && hits > 0) AddEnergyToParty(blitzPartyEnergyPerHit * hits);

        yield return new WaitForSeconds(dashTime * 0.5f);
        body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);
    }

    //Cehlya E: big piercing arrow that slows
    private IEnumerator PiercingArrow()
    {
        combat.FaceNearestEnemy(20f);
        combat.BeginAction("Skill", 0.55f);
        yield return new WaitForSeconds(0.25f);    //draw the bow

        Vector3 origin = Root.position + Vector3.up * 1.3f;
        float length = 20f;
        List<HealthSystem> targets = CombatHelper.FindInLine(origin, Root.forward, length, 0.7f, combat.TargetLayers);
        VFXMover.Launch(projectileVFX, origin, origin + Root.forward * length, 0.25f);

        CombatHelper.HitAll(targets, skillDamage * combat.DamageMultiplier, KitElement, origin);
        foreach (HealthSystem t in targets) EnemyStatusEffects.For(t)?.Slow(0.6f, 3f);
    }

    //Zurina E: lance thrust with heavy stagger
    private IEnumerator LanceThrust()
    {
        combat.FaceNearestEnemy(6f);
        combat.BeginAction("Skill", 0.5f);
        Rigidbody body = combat.Body;
        Vector3 v = Root.forward * 6f;
        body.linearVelocity = new Vector3(v.x, body.linearVelocity.y, v.z);

        yield return new WaitForSeconds(0.2f);
        body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 0f);

        Vector3 origin = Root.position + Vector3.up;
        List<HealthSystem> targets = CombatHelper.FindInLine(origin, Root.forward, 4f, 1f, combat.TargetLayers);
        CombatHelper.SpawnVFX(skillVFX, origin + Root.forward * 2f, Root.rotation, 1.5f);
        CombatHelper.HitAll(targets, skillDamage * combat.DamageMultiplier, KitElement, origin);
        foreach (HealthSystem t in targets) EnemyStatusEffects.For(t)?.Stagger(1.2f);
    }

    //---------- ultimates ----------

    //Ember Q: fire blast in front, then Overdrive (Heat attacks, +20% damage) for 8s
    private IEnumerator InfernoOverdrive()
    {
        combat.FaceNearestEnemy(8f);
        combat.BeginAction("Ultimate", 1.0f);
        yield return new WaitForSeconds(0.45f);

        Vector3 center = Root.position + Root.forward * 2.5f + Vector3.up * 0.5f;
        CombatHelper.SpawnVFX(ultimateVFX, center, Root.rotation, 2f);
        var targets = CombatHelper.FindInSphere(center, 4f, combat.TargetLayers);
        CombatHelper.HitAll(targets, ultimateDamage * combat.DamageMultiplier, Element.Heat, Root.position);

        combat.ApplyBuff("Overdrive", 1.2f, 1f, Element.Heat, 8f);
        CombatHelper.SpawnVFX(buffVFX, Root.position, Root.rotation, 8f, Root);
    }

    //Cehlya Q: blizzard field on the nearest enemy (or in front of her)
    private IEnumerator GlacialDomain()
    {
        combat.FaceNearestEnemy(15f);
        combat.BeginAction("Ultimate", 0.8f);
        yield return new WaitForSeconds(0.4f);

        HealthSystem target = CombatHelper.FindNearest(Root.position, 15f, combat.TargetLayers);
        Vector3 spot = target != null ? target.transform.position : Root.position + Root.forward * 6f;
        spot.y = Root.position.y - 1f;     //on the ground under the capsule's center

        //first tick hits harder, like the cast landing
        CombatHelper.HitAll(CombatHelper.FindInSphere(spot, 5f, combat.TargetLayers), ultimateDamage * 0.5f * combat.DamageMultiplier, Element.Cold, spot);
        AbilityField.Spawn(spot, 5f, 9f, 1.5f, 30f * combat.DamageMultiplier, Element.Cold, combat.TargetLayers, this, fieldVFX)
                    .WithSlow(0.6f);
    }

    //Zurina Q: leap up, slam down, huge stagger
    private IEnumerator TorrentialExecution()
    {
        combat.BeginAction("Ultimate", 1.2f);
        Rigidbody body = combat.Body;
        body.linearVelocity = new Vector3(0f, 7f, 0f);
        yield return new WaitForSeconds(0.45f);

        body.linearVelocity = new Vector3(0f, -14f, 0f);
        float timeout = Time.time + 0.6f;
        while (!combat.Motor.IsGrounded && Time.time < timeout) yield return null;

        Vector3 center = Root.position;
        CombatHelper.SpawnVFX(ultimateVFX, center, Quaternion.identity, 2f);
        var targets = CombatHelper.FindInSphere(center, 5f, combat.TargetLayers);
        CombatHelper.HitAll(targets, ultimateDamage * combat.DamageMultiplier, KitElement, center);
        foreach (HealthSystem t in targets) EnemyStatusEffects.For(t)?.Stagger(2.5f);
    }

    //Blitz Q: Electric field around him that also buffs whoever is on field inside it
    private IEnumerator UnstableOvercharge()
    {
        combat.BeginAction("Ultimate", 0.8f);
        yield return new WaitForSeconds(0.35f);

        Vector3 spot = Root.position;
        spot.y -= 1f;
        CombatHelper.SpawnVFX(ultimateVFX, spot, Quaternion.identity, 2f);
        AbilityField.Spawn(spot, 6f, 12f, 1f, 20f * combat.DamageMultiplier, Element.Electric, combat.TargetLayers, this, fieldVFX)
                    .WithPlayerBuff(1.25f, 1.15f);
    }

    //---------- defaults if no CharacterUIData is assigned ----------

    private Element DefaultElement()
    {
        switch (kit)
        {
            case Kit.Cehlya: return Element.Cold;
            case Kit.Zurina: return Element.Water;
            case Kit.Blitz: return Element.Electric;
            default: return Element.Heat;
        }
    }

    private float DefaultSkillCooldown()
    {
        switch (kit)
        {
            case Kit.Cehlya: return 8f;
            case Kit.Zurina: return 5f;
            case Kit.Blitz: return 15f;
            default: return 12f;
        }
    }
}