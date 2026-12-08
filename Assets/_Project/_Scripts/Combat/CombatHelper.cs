using System.Collections.Generic;
using UnityEngine;

//CombatHelper.cs
//shared damage code for the player's normal attacks, skills, ults and fields
//- finds enemies in a sphere or along a line
//- applies crits, elemental reactions (using ElementReactions from Element.cs) and status effects
//- tells the UI about every hit (damage numbers, reaction popups, element icons above enemies)
//"static" = no object needed, call it from anywhere: CombatHelper.Hit(...)
public static class CombatHelper
{
    public const float CritChance = 0.15f;
    public const float CritMultiplier = 1.5f;
    public const float ReactionMultiplier = 1.5f;

    //element currently sitting on each enemy (key = the enemy's HealthSystem)
    private static readonly Dictionary<HealthSystem, Element> appliedElements = new Dictionary<HealthSystem, Element>();

    //wipe leftovers between play sessions (same reason as UIEvents.ResetAll)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => appliedElements.Clear();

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

    //one hit on one enemy. returns the final damage dealt (after crit + reaction)
    public static float Hit(HealthSystem target, float damage, Element element, Vector3 attackerPosition)
    {
        if (target == null) return 0f;
        Vector3 popupPosition = target.transform.position + Vector3.up * 2f;
        ElementalStatusController elemCtrl = target.GetComponent<ElementalStatusController>();
        bool handledByScopedController = elemCtrl != null && ScopedElementalRules.IsScopedElement(element);

        if (handledByScopedController)
        {
            ElementalReactionResult elemRes = elemCtrl.ApplyElementalHit(element, damage, attackerAtk: damage);
            damage = elemRes.finalHitDamage;

            if (elemRes.reaction != Reaction.None)
            {
                UIEvents.RaiseReactionTriggered(popupPosition, elemRes.reaction);
            }

            UIEvents.RaiseEnemyElementChanged(target.transform, elemCtrl.CurrentAuraElement);
            EnemyStatusEffects status = EnemyStatusEffects.For(target);

            if (status != null)
            {
                if (elemCtrl.IsFrozen()) status.Stagger(2f);
                foreach (var active in elemCtrl.ActiveStatuses)
                {
                    if (active.moveSpeedSlowPercent > 0f)
                    {
                        float factor = Mathf.Clamp01(1f - active.moveSpeedSlowPercent / 100f);
                        status.Slow(factor, Mathf.Max(0.25f, active.remainingDuration));
                    }
                }
            }
        }
        else
        {
            //fallback for non-scoped elements or targets without ElementalStatusController
            Reaction reaction = TryReact(target, element);
            if (reaction != Reaction.None)
            {
                damage *= ReactionMultiplier;
                UIEvents.RaiseReactionTriggered(popupPosition, reaction);
                ApplyReactionEffect(target, reaction);
            }
        }

        bool isCrit = Random.value < CritChance;
        if (isCrit) damage *= CritMultiplier;

        Vector3 hitDirection = target.transform.position - attackerPosition;
        hitDirection.y = 0f;

        //apply stun buildup and modify damage if the target has a stun meter
        EnemyStunMeter stunMeter = target.GetComponent<EnemyStunMeter>();
        if (stunMeter != null && stunMeter.HasStunMeter)
        {
            float baseStunImpact = element == Element.Physical ? 10f : 14f;
            stunMeter.ApplyStunBuildup(baseStunImpact, stunabilityBonusPercent: 0f);
            damage = stunMeter.ModifyIncomingDamage(damage);
        }
        target.TakeDamage(damage, hitDirection.normalized);

        UIEvents.RaiseDamageDealt(popupPosition, damage, element, isCrit);
        return damage;
    }

    //hit every enemy in a list; returns how many were hit (used for energy gain)
    public static int HitAll(List<HealthSystem> targets, float damage, Element element, Vector3 attackerPosition)
    {
        int count = 0;
        foreach (HealthSystem target in targets)
        {
            if (target == null) continue;
            Hit(target, damage, element, attackerPosition);
            count++;
        }
        return count;
    }

    //---------- elements ----------

    private static Reaction TryReact(HealthSystem target, Element incoming)
    {
        //physical hits don't apply or trigger elements
        if (incoming == Element.None || incoming == Element.Physical) return Reaction.None;

        //the HealthSystem itself is the key (GetInstanceID is an error in Unity 6.6)
        HealthSystem id = target;
        if (appliedElements.TryGetValue(id, out Element existing) && existing != incoming)
        {
            Reaction reaction = ElementReactions.GetReaction(existing, incoming);
            if (reaction != Reaction.None)
            {
                //a reaction uses up the element that was sitting on the enemy
                appliedElements.Remove(id);
                UIEvents.RaiseEnemyElementChanged(target.transform, Element.None);
                return reaction;
            }
        }

        appliedElements[id] = incoming;
        UIEvents.RaiseEnemyElementChanged(target.transform, incoming);
        return Reaction.None;
    }

    //a few reactions get a gameplay effect on top of the bonus damage
    private static void ApplyReactionEffect(HealthSystem target, Reaction reaction)
    {
        EnemyStatusEffects status = EnemyStatusEffects.For(target);
        if (status == null) return;

        switch (reaction)
        {
            case Reaction.Freeze:
            case Reaction.Petrify:
                status.Stagger(2f);         //frozen / petrified in place
                break;
            case Reaction.Superconduct:
            case Reaction.Frostbite:
            case Reaction.Mire:
                status.Slow(0.5f, 3f);      //half speed for 3 seconds
                break;
        }
    }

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