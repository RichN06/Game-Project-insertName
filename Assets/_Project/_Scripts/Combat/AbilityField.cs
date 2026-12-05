using UnityEngine;

//AbilityField.cs
//a zone on the ground that lasts a few seconds and does something every "tick":
//damages + slows enemies inside it, and/or buffs the on-field character standing in it
//used by Cehlya's Glacial Domain and Blitz's Unstable Overcharge. created from code with AbilityField.Spawn(...)
public class AbilityField : MonoBehaviour
{
    private float radius;
    private float duration;
    private float tickInterval;
    private float damage;
    private Element element;
    private LayerMask targetLayers;
    private float slowFactor = 1f;      //1 = no slow
    private float buffDamageMultiplier = 1f;
    private float buffSpeedMultiplier = 1f;
    private CharacterAbilities owner;   //gets energy when the field hits something

    private float endTime;
    private float nextTickTime;

    public static AbilityField Spawn(Vector3 position, float radius, float duration, float tickInterval,
                                     float damage, Element element, LayerMask targetLayers,
                                     CharacterAbilities owner, GameObject vfxPrefab)
    {
        GameObject go = new GameObject($"{element} Field");
        go.transform.position = position;

        AbilityField field = go.AddComponent<AbilityField>();
        field.radius = radius;
        field.duration = duration;
        field.tickInterval = Mathf.Max(0.1f, tickInterval);
        field.damage = damage;
        field.element = element;
        field.targetLayers = targetLayers;
        field.owner = owner;
        field.endTime = Time.time + duration;
        field.nextTickTime = Time.time;     //first tick right away

        //the effect is a child of the field so it disappears with it
        CombatHelper.SpawnVFX(vfxPrefab, position, Quaternion.identity, duration + 0.5f, go.transform);
        return field;
    }

    //optional extras, chained after Spawn: AbilityField.Spawn(...).WithSlow(0.6f)
    public AbilityField WithSlow(float factor)
    {
        slowFactor = factor;
        return this;
    }

    public AbilityField WithPlayerBuff(float damageMultiplier, float speedMultiplier)
    {
        buffDamageMultiplier = damageMultiplier;
        buffSpeedMultiplier = speedMultiplier;
        return this;
    }

    private void Update()
    {
        if (Time.time >= endTime)
        {
            Destroy(gameObject);
            return;
        }
        if (Time.time < nextTickTime) return;
        nextTickTime = Time.time + tickInterval;

        //damage + slow every enemy inside
        if (damage > 0f)
        {
            var targets = CombatHelper.FindInSphere(transform.position, radius, targetLayers);
            int hits = CombatHelper.HitAll(targets, damage, element, transform.position);
            if (slowFactor < 1f)
            {
                foreach (HealthSystem t in targets) EnemyStatusEffects.For(t)?.Slow(slowFactor, tickInterval + 0.5f);
            }
            if (owner != null && hits > 0) owner.AddEnergy(1f);
        }

        //buff whichever character is on the field right now, if they're standing inside
        if (buffDamageMultiplier != 1f || buffSpeedMultiplier != 1f)
        {
            GameObject active = GameObject.FindWithTag("Player");
            if (active == null) return;

            Vector3 offset = active.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > radius) return;

            PlayerCombat combat = active.GetComponent<PlayerCombat>();
            if (combat != null) combat.ApplyBuff("Field", buffDamageMultiplier, buffSpeedMultiplier, Element.None, tickInterval + 0.2f);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.7f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
