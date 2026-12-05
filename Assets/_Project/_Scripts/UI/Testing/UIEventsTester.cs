using UnityEngine;
using UnityEngine.InputSystem;

//UIEventsTester.cs
//fires FAKE UIEvents from the keyboard so the UI can be tested without real combat
//use it in an empty test scene only (its number keys overlap the real swap keys)
//
//party:   1-4 swap | E skill | Q ult | H hit (you take + deal damage) | J heal | Space dash (stamina)
//enemy:   G build stun | S stun break | T attack tell | R random reaction | P parry callout | K real hit on fake enemy HP
//arena:   F foresight on/off | N next wave | B boss | V win | L lose
public class UIEventsTester : MonoBehaviour
{
    [Header("Fake Party (drag 4 CharacterUIData assets here)")]
    [SerializeField] private CharacterUIData[] party = new CharacterUIData[4];

    [Header("Fake Enemy / Boss (optional)")]
    //an enemy in the test scene with HealthSystem + an EnemyStatusUI bar; empty = events target this object
    [SerializeField] private Transform fakeEnemy;
    //a second object with HealthSystem for the boss bar; empty = B does nothing
    [SerializeField] private Transform fakeBoss;
    [SerializeField] private string fakeBossName = "Null Warden";

    [Header("Fake Values")]
    [SerializeField] private float maxHealth = 1000f;
    [SerializeField] private float damagePerHit = 120f;
    [SerializeField] private float swapCooldown = 1.0f;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float dashStaminaCost = 10f;     //from the Evasion page
    [SerializeField] private float staminaRegenPerSecond = 30f;
    [SerializeField] private float staminaRegenDelay = 1f;    //from the Evasion page
    [SerializeField] private float maxStun = 100f;
    [SerializeField] private int totalWaves = 3;

    private int activeSlot = 0;
    private float[] health;
    private float[] energy;
    private float nextSwapTime = 0f;

    private float stamina;
    private float staminaRegenTimer = 0f;
    private float stun = 0f;
    private int wave = 0;
    private bool foresight = false;

    //the enemy the fake enemy events point at
    private Transform Enemy => fakeEnemy != null ? fakeEnemy : transform;

    private void Start()
    {
        //fill every slot to full so the UI starts in a sensible state
        health = new float[party.Length];
        energy = new float[party.Length];
        for (int i = 0; i < party.Length; i++)
        {
            health[i] = maxHealth;
            energy[i] = 0f;
        }
        stamina = maxStamina;

        UIEvents.RaisePartySet(party);
        UIEvents.RaiseActiveCharacterChanged(activeSlot, -1);
        for (int i = 0; i < party.Length; i++)
        {
            UIEvents.RaiseCharacterHealthChanged(i, health[i], maxHealth);
            UIEvents.RaiseEnergyChanged(i, energy[i], GetUltCost(i));
        }
        UIEvents.RaiseStaminaChanged(stamina, maxStamina);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;     //no keyboard connected

        //party
        if (kb.digit1Key.wasPressedThisFrame) TrySwap(0);
        if (kb.digit2Key.wasPressedThisFrame) TrySwap(1);
        if (kb.digit3Key.wasPressedThisFrame) TrySwap(2);
        if (kb.digit4Key.wasPressedThisFrame) TrySwap(3);
        if (kb.eKey.wasPressedThisFrame) FakeSkill();
        if (kb.qKey.wasPressedThisFrame) FakeUltimate();
        if (kb.hKey.wasPressedThisFrame) FakeHit();
        if (kb.jKey.wasPressedThisFrame) FakeHeal();
        if (kb.spaceKey.wasPressedThisFrame) FakeDash();

        //enemy
        if (kb.gKey.wasPressedThisFrame) FakeStunBuild();
        if (kb.sKey.wasPressedThisFrame) FakeStunBreak();
        if (kb.tKey.wasPressedThisFrame) UIEvents.RaiseAttackTell(Enemy, (AttackTell)Random.Range(0, 3));
        if (kb.rKey.wasPressedThisFrame) FakeReaction();
        if (kb.pKey.wasPressedThisFrame) UIEvents.RaiseCombatCallout(EnemyHead(), "Parry");
        if (kb.kKey.wasPressedThisFrame) FakeRealHit();

        //arena
        if (kb.fKey.wasPressedThisFrame) ToggleForesight();
        if (kb.nKey.wasPressedThisFrame) FakeNextWave();
        if (kb.bKey.wasPressedThisFrame && fakeBoss != null) UIEvents.RaiseBossSpawned(fakeBossName, fakeBoss);
        if (kb.vKey.wasPressedThisFrame) UIEvents.RaiseGameOver(true);
        if (kb.lKey.wasPressedThisFrame) UIEvents.RaiseGameOver(false);

        RegenStamina();
    }

    //---------- party ----------

    private void TrySwap(int slot)
    {
        if (slot >= party.Length || slot == activeSlot || party[slot] == null) return;
        if (Time.time < nextSwapTime) return;   //still on swap cooldown

        int previous = activeSlot;
        activeSlot = slot;
        nextSwapTime = Time.time + swapCooldown;

        UIEvents.RaiseActiveCharacterChanged(activeSlot, previous);
        UIEvents.RaiseSwapCooldownStarted(swapCooldown);
    }

    private void FakeSkill()
    {
        CharacterUIData data = party[activeSlot];
        if (data == null) return;

        UIEvents.RaiseSkillUsed(activeSlot, data.SkillCooldown, data.SkillCharges - 1);

        //skills generate a bit of energy, like the real game will
        AddEnergy(activeSlot, 15f);
    }

    private void FakeUltimate()
    {
        CharacterUIData data = party[activeSlot];
        if (data == null) return;
        if (energy[activeSlot] < GetUltCost(activeSlot))
        {
            Debug.Log("Not enough energy for ultimate (press E to build some)");
            return;
        }

        energy[activeSlot] = 0f;
        UIEvents.RaiseUltimateUsed(activeSlot, data.UltimateCooldown);
        UIEvents.RaiseEnergyChanged(activeSlot, 0f, GetUltCost(activeSlot));
    }

    private void FakeHit()
    {
        //the active character takes a hit AND deals a hit, so both kinds of event fire
        health[activeSlot] = Mathf.Max(0f, health[activeSlot] - damagePerHit);
        UIEvents.RaiseCharacterHealthChanged(activeSlot, health[activeSlot], maxHealth);

        Element element = party[activeSlot] != null ? party[activeSlot].Element : Element.Physical;
        bool isCrit = Random.value < 0.3f;
        UIEvents.RaiseDamageDealt(EnemyHead(), isCrit ? damagePerHit * 2f : damagePerHit, element, isCrit);
        UIEvents.RaiseEnemyElementChanged(Enemy, element);
    }

    private void FakeHeal()
    {
        health[activeSlot] = Mathf.Min(maxHealth, health[activeSlot] + damagePerHit * 2f);
        UIEvents.RaiseCharacterHealthChanged(activeSlot, health[activeSlot], maxHealth);
    }

    private void FakeDash()
    {
        if (stamina < dashStaminaCost)
        {
            Debug.Log("Not enough stamina to dash");
            return;
        }
        stamina -= dashStaminaCost;
        staminaRegenTimer = staminaRegenDelay;
        UIEvents.RaiseStaminaChanged(stamina, maxStamina);

        //1 in 3 dashes counts as a perfect dodge so the callout gets tested too
        if (Random.value < 0.33f) UIEvents.RaiseCombatCallout(EnemyHead(), "Perfect Dodge");
    }

    private void RegenStamina()
    {
        if (stamina >= maxStamina) return;
        if (staminaRegenTimer > 0f)
        {
            staminaRegenTimer -= Time.deltaTime;
            return;
        }
        stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSecond * Time.deltaTime);
        UIEvents.RaiseStaminaChanged(stamina, maxStamina);
    }

    //---------- enemy ----------

    private void FakeStunBuild()
    {
        stun = Mathf.Min(maxStun, stun + 25f);
        UIEvents.RaiseStunChanged(Enemy, stun, maxStun);
        if (stun >= maxStun) FakeStunBreak();
    }

    private void FakeStunBreak()
    {
        UIEvents.RaiseStunBreak(Enemy);
        stun = 0f;
    }

    private void FakeReaction()
    {
        //pick two random base elements and ask the real table what they make
        Element a = (Element)Random.Range((int)Element.Heat, (int)Element.Herbage + 1);
        Element b = (Element)Random.Range((int)Element.Heat, (int)Element.Herbage + 1);
        Reaction reaction = ElementReactions.GetReaction(a, b);

        if (reaction == Reaction.None)
        {
            Debug.Log($"{a} + {b} = no reaction (press R again)");
            return;
        }
        UIEvents.RaiseReactionTriggered(EnemyHead(), reaction);
    }

    //damages the fake enemy's real HealthSystem so its EnemyStatusUI bar moves
    private void FakeRealHit()
    {
        if (fakeEnemy == null) return;
        IDamageable target = fakeEnemy.GetComponent<IDamageable>();
        if (target != null) target.TakeDamage(damagePerHit, Vector3.forward);
    }

    //---------- arena ----------

    private void ToggleForesight()
    {
        foresight = !foresight;
        Time.timeScale = foresight ? 0.3f : 1f;
        UIEvents.RaiseForesightChanged(foresight);
    }

    private void FakeNextWave()
    {
        wave = Mathf.Min(wave + 1, totalWaves);
        UIEvents.RaiseWaveStarted(wave, totalWaves);
        UIEvents.RaiseEnemiesRemainingChanged(Random.Range(4, 12));
    }

    //---------- helpers ----------

    private void AddEnergy(int slot, float amount)
    {
        energy[slot] = Mathf.Min(energy[slot] + amount, GetUltCost(slot));
        UIEvents.RaiseEnergyChanged(slot, energy[slot], GetUltCost(slot));
    }

    private float GetUltCost(int slot)
    {
        CharacterUIData data = party[slot];
        return data != null && data.UltimateEnergyCost > 0f ? data.UltimateEnergyCost : 60f;
    }

    //popups spawn a bit above the enemy instead of at its feet
    private Vector3 EnemyHead()
    {
        return Enemy != null ? Enemy.position + Vector3.up * 2f : transform.position;
    }
}
