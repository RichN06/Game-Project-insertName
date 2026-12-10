using System.Collections.Generic;
using UnityEngine;

//CombatHelper.cs
//shared damage code for the player's normal attacks, skills, ults and fields
//- finds enemies in a sphere or along a line
//- applies crits and stun meter buildup/vulnerability // [UPDATED]
//- tells the UI about every hit (damage numbers) // [UPDATED]
//"static" = no object needed, call it from anywhere: CombatHelper.Hit(...)
public static class CombatHelper
{
    public const float CritChance = 0.15f;
    public const float CritMultiplier = 1.5f;
    public const float ReactionMultiplier = 1.5f;

    // [REMOVED] appliedElements dictionary and ResetStatics()

    // [ADDED] Resolves CharacterStatsBridge from attacker, parent, or active Player tag
    private static CharacterStatsBridge FindStatsBridge(GameObject attacker)
    {
        if (attacker != null)
        {
            CharacterStatsBridge direct = attacker.GetComponent<CharacterStatsBridge>();
            if (direct != null) return direct;

            CharacterStatsBridge inParent = attacker.GetComponentInParent<CharacterStatsBridge>();
            if (inParent != null) return inParent;
        }

        GameObject player = GameObject.FindWithTag("Player");
        return player != null ? player.GetComponentInChildren<CharacterStatsBridge>() : null;
    }

    //---------- finding targets ----------

    //every enemy with a HealthSystem inside a sphere (each enemy only once, never the player)
    public static List<HealthSystem> FindInSphere(Vector3 center, float radius, LayerMask layers)
    {
        List<HealthSystem> found = new List<HealthSystem>();
        foreach (Collider col in Physics.OverlapSphere(center, radius, layers))
        {
            AddTarget(found, col);
        }
        return found;
    }

    //every enemy along a straight line (piercing arrows, lance thrusts, dashes)
    public static List<HealthSystem> FindInLine(Vector3 origin, Vector3 direction, float length, float radius, LayerMask layers)
    {
        List<HealthSystem> found = new List<HealthSystem>();
        foreach (RaycastHit hit in Physics.SphereCastAll(origin, radius, direction.normalized, length, layers))
        {
            AddTarget(found, hit.collider);
        }
        //SphereCastAll misses anything already overlapping the start point, so check there too
        foreach (Collider col in Physics.OverlapSphere(origin, radius, layers))
        {
            AddTarget(found, col);
        }
        return found;
    }

    //closest enemy within range, or null
    public static HealthSystem FindNearest(Vector3 position, float range, LayerMask layers)
    {
        HealthSystem best = null;
        float bestDistance = float.MaxValue;
        foreach (HealthSystem target in FindInSphere(position, range, layers))
        {
            float d = (target.transform.position - position).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = target;
            }
        }
        return best;
    }

    private static void AddTarget(List<HealthSystem> list, Collider col)
    {
        HealthSystem target = col.GetComponentInParent<HealthSystem>();
        if (target == null || list.Contains(target)) return;
        if (target.CompareTag("Player")) return;   //no hitting yourself or your party
        list.Add(target);
    }

    //---------- dealing damage ----------

    //one hit on one enemy. returns the final damage dealt (after crit) // [UPDATED]
    // [MODIFIED] Optional attacker parameter enables Curios + Nexus Tree stat queries
    public static float Hit(HealthSystem target, float damage, Element element, Vector3 attackerPosition, GameObject attacker = null)
    {
        if (target == null) return 0f;

        CharacterStatsBridge bridge = FindStatsBridge(attacker); // [ADDED]
        bridge?.NotifyCombatAction(); // [ADDED] Resets out-of-combat timer for Field Medic

        // [MODIFIED] Use bridge stats when present, preserving original constants as fallbacks
        float critChance = bridge != null ? bridge.GetCritChance01() : CritChance;
        float critMultiplier = bridge != null ? bridge.GetCritDamageMultiplier() : CritMultiplier;
        float stunMultiplier = bridge != null ? bridge.GetStunDamageMultiplier() : 1f;

        Vector3 popupPosition = target.transform.position + Vector3.up * 2f;
        // [REMOVED] ElementalStatusController, ScopedElementalRules, and ElementalReactionResult logic

        bool isCrit = Random.value < critChance; // [MODIFIED]
        if (isCrit) damage *= critMultiplier; // [MODIFIED]

        Vector3 hitDirection = target.transform.position - attackerPosition;
        hitDirection.y = 0f;

        //apply stun buildup and modify damage if the target has a stun meter
        EnemyStunMeter stunMeter = target.GetComponent<EnemyStunMeter>();
        if (stunMeter != null && stunMeter.HasStunMeter)
        {
            float baseStunImpact = element == Element.Physical ? 10f : 14f;
            stunMeter.ApplyStunBuildup(baseStunImpact * stunMultiplier, stunabilityBonusPercent: 0f); // [MODIFIED]
            damage = stunMeter.ModifyIncomingDamage(damage);
        }
        target.TakeDamage(damage, hitDirection.normalized);

        // [ADDED] Apply Lifesteal back to player health when dealing positive damage
        if (bridge != null && damage > 0f)
        {
            float lifestealRatio = bridge.GetLifestealRatio();
            if (lifestealRatio > 0f)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                HealthSystem playerHealth = playerObj != null ? playerObj.GetComponentInChildren<HealthSystem>() : null;
                if (playerHealth != null)
                {
                    playerHealth.Heal(damage * lifestealRatio);
                }
            }
        }

        UIEvents.RaiseDamageDealt(popupPosition, damage, element, isCrit);
        return damage;
    }

    //hit every enemy in a list; returns how many were hit (used for energy gain)
    // [MODIFIED] Optional attacker parameter forwards to CombatHelper.Hit
    public static int HitAll(List<HealthSystem> targets, float damage, Element element, Vector3 attackerPosition, GameObject attacker = null)
    {
        int count = 0;
        foreach (HealthSystem target in targets)
        {
            if (target == null) continue;
            Hit(target, damage, element, attackerPosition, attacker); // [MODIFIED]
            count++;
        }
        return count;
    }

    // [REMOVED] TryReact and ApplyReactionEffect

    //---------- VFX ----------

    //spawn an optional effect prefab and clean it up after `lifetime` seconds
    public static GameObject SpawnVFX(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime, Transform parent = null)
    {
        if (prefab == null) return null;
        GameObject vfx = Object.Instantiate(prefab, position, rotation, parent);
        Object.Destroy(vfx, lifetime);
        return vfx;
    }
}