/*
 * Script: ElementalStatusController.cs
 * Purpose: Manages elemental auras, standalone element effects (Heat DoT/DEF shred,
 *          Cold Slow, Water primer, Electric DoT/Stun chance), and the 6 scoped
 *          reactions (Melt, Vaporize, Blast, Freeze, Superconduct, Shock-Chain)
 *          using the shared Element and Reaction types from Element.cs.
 * Dependencies: System, System.Collections.Generic, UnityEngine, Element.cs
 */

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ElementalTunables
{
    [Header("Aura & Standalone Properties")]
    public float auraDuration = 8f;
    public float dotTickInterval = 1f;
    public float heatDefShredPerStack = 5f;
    public int heatMaxStacks = 4; // Up to 20% DEF shred cap
    public float coldSlowPercent = 20f;
    [Range(0f, 100f)] public float electricExtraStunChance = 25f;
    public float electricExtraStunAmount = 8f;

    [Header("Reaction Tunables (WIP)")]
    public float meltDamageMultiplier = 1.2f;
    public float meltDefStripDuration = 4f;
    public float meltMinorSlowPercent = 10f;

    public float vaporizeDamageMultiplier = 1.5f;
    public float vaporizeMistDuration = 5f;

    public float blastExplosionScale = 0.8f; // 80% of hit damage as AoE explosion
    public float blastStunBuildup = 25f;
    public float blastStunabilityBonus = 10f;
    public float blastStunVulnBonus = 20f;
    public float blastBuffDuration = 8f;

    public float freezeDuration = 3f;
    public float freezeBonusDmgTakenPercent = 50f;
    public float freezePostThawSlowDuration = 3f;
    public float freezePostThawSlowPercent = 20f;

    public float superconductDuration = 8f;
    public float superconductSlowPercent = 25f;
    public float superconductStunabilityBonus = 20f;

    public float shockChainDuration = 6f;
    public float shockChainStunPerTick = 5f;
}

[Serializable]
public class ActiveElementAura
{
    public Element element = Element.None;
    public float remainingDuration;
    public float tickTimer;
    public int stacks = 1;
    public float sourceAtk;
    public float sourceEm;
}

[Serializable]
public class ActiveStatusEffect
{
    public string effectId;
    public float remainingDuration;
    public float tickTimer;

    public float defShredPercent;
    public float moveSpeedSlowPercent;
    public float incomingDmgBonusPercent;
    public float stunabilityBonusPercent;
    public float stunVulnBonusPercent;
    public float elemResShredPercent;
    public bool isFrozen;
    public bool isStunned;

    public float dotDamagePerTick;
    public float stunBuildupPerTick;
    public Element dotElement = Element.None;
}

public struct ElementalReactionResult
{
    public Reaction reaction;
    public Element triggerElement;
    public Element existingAura;
    public float finalHitDamage;
    public float bonusStunBuildup;
    public bool spawnedAoeZone;
    public string summary;
}

public static class ScopedElementalRules
{
    public static bool IsScopedElement(Element element)
    {
        return element == Element.Heat ||
               element == Element.Cold ||
               element == Element.Water ||
               element == Element.Electric;
    }

    public static Reaction GetScopedReaction(Element existingAura, Element incomingElement)
    {
        if (!IsScopedElement(existingAura) || !IsScopedElement(incomingElement) || existingAura == incomingElement)
            return Reaction.None;

        Reaction reaction = ElementReactions.GetReaction(existingAura, incomingElement);
        switch (reaction)
        {
            case Reaction.Melt:
            case Reaction.Vaporize:
            case Reaction.Blast:
            case Reaction.Freeze:
            case Reaction.Superconduct:
            case Reaction.ShockChain:
                return reaction;
            default:
                return Reaction.None;
        }
    }
}

public class ElementalStatusController : MonoBehaviour
{
    [SerializeField] private ElementalTunables tunables = new ElementalTunables();
    [SerializeField] private ActiveElementAura currentAura = new ActiveElementAura();
    [SerializeField] private List<ActiveStatusEffect> activeStatuses = new List<ActiveStatusEffect>();

    private float _pendingStunBuildup;

    public event Action<ElementalReactionResult> OnReactionTriggered;
    public event Action<float, Element> OnDotDamageTick;

    public Element CurrentAuraElement => currentAura.element;
    public IReadOnlyList<ActiveStatusEffect> ActiveStatuses => activeStatuses;

    private void Update()
    {
        TickStatuses(Time.deltaTime);
    }

    public float ConsumePendingStunBuildup()
    {
        float val = _pendingStunBuildup;
        _pendingStunBuildup = 0f;
        return val;
    }

    public ElementalReactionResult ApplyElementalHit(
        Element incomingElement,
        float rawHitDamage,
        float attackerAtk,
        float attackerEm = 0f,
        float extraReactionDmgPercent = 0f,
        bool hasReactionResShredSet = false)
    {
        var result = new ElementalReactionResult
        {
            reaction = Reaction.None,
            triggerElement = incomingElement,
            existingAura = currentAura.element,
            finalHitDamage = rawHitDamage
        };

        if (!ScopedElementalRules.IsScopedElement(incomingElement))
            return result;

        float frozenBonus = GetTotalIncomingDmgBonusPercent();
        if (frozenBonus > 0f)
        {
            result.finalHitDamage *= (1f + frozenBonus / 100f);
        }

        Reaction reaction = ScopedElementalRules.GetScopedReaction(currentAura.element, incomingElement);

        if (reaction != Reaction.None)
        {
            result.reaction = reaction;
            ResolveReaction(reaction, rawHitDamage, attackerAtk, attackerEm, extraReactionDmgPercent, hasReactionResShredSet, ref result);

            currentAura.element = Element.None;
            currentAura.remainingDuration = 0f;
            currentAura.stacks = 0;

            OnReactionTriggered?.Invoke(result);
            return result;
        }

        ApplyStandaloneAura(incomingElement, attackerAtk, attackerEm);
        result.summary = $"Applied {incomingElement} aura (Stacks: {currentAura.stacks}). Hit DMG: {result.finalHitDamage:0.#}";
        return result;
    }

    private void ApplyStandaloneAura(Element element, float attackerAtk, float attackerEm)
    {
        if (currentAura.element == element)
        {
            currentAura.remainingDuration = tunables.auraDuration;
            currentAura.stacks = Mathf.Min(tunables.heatMaxStacks, currentAura.stacks + 1);
        }
        else
        {
            currentAura.element = element;
            currentAura.remainingDuration = tunables.auraDuration;
            currentAura.tickTimer = tunables.dotTickInterval;
            currentAura.stacks = 1;
            currentAura.sourceAtk = attackerAtk;
            currentAura.sourceEm = attackerEm;
        }

        switch (element)
        {
            case Element.Heat:
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Aura_Heat_Shred",
                    remainingDuration = tunables.auraDuration,
                    tickTimer = tunables.dotTickInterval,
                    defShredPercent = tunables.heatDefShredPerStack * currentAura.stacks,
                    dotDamagePerTick = attackerAtk * 0.25f,
                    dotElement = Element.Heat
                });
                break;

            case Element.Cold:
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Aura_Cold_Slow",
                    remainingDuration = tunables.auraDuration,
                    moveSpeedSlowPercent = tunables.coldSlowPercent
                });
                break;

            case Element.Water:
                break;

            case Element.Electric:
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Aura_Electric_DoT",
                    remainingDuration = tunables.auraDuration,
                    tickTimer = tunables.dotTickInterval,
                    dotDamagePerTick = attackerAtk * 0.22f,
                    dotElement = Element.Electric
                });

                if (UnityEngine.Random.Range(0f, 100f) < tunables.electricExtraStunChance)
                {
                    _pendingStunBuildup += tunables.electricExtraStunAmount;
                }
                break;
        }
    }

    private void ResolveReaction(
        Reaction reaction,
        float rawHitDamage,
        float attackerAtk,
        float attackerEm,
        float extraReactionDmgPercent,
        bool hasReactionResShredSet,
        ref ElementalReactionResult result)
    {
        float emScale = 1f + (attackerEm / (attackerEm + 200f)) + (extraReactionDmgPercent / 100f);
        float resShred = hasReactionResShredSet ? 20f : 0f;

        switch (reaction)
        {
            case Reaction.Melt:
                result.finalHitDamage = rawHitDamage * tunables.meltDamageMultiplier * emScale;
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Reaction_Melt",
                    remainingDuration = tunables.meltDefStripDuration,
                    defShredPercent = 100f,
                    moveSpeedSlowPercent = tunables.meltMinorSlowPercent,
                    elemResShredPercent = resShred
                });
                result.summary = $"MELT! {result.finalHitDamage:0.#} DMG | 100% DEF Strip + Minor Slow ({tunables.meltDefStripDuration}s)";
                break;

            case Reaction.Vaporize:
                result.finalHitDamage = rawHitDamage * tunables.vaporizeDamageMultiplier * emScale;
                result.spawnedAoeZone = true;
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Reaction_Vaporize_Mist",
                    remainingDuration = tunables.vaporizeMistDuration,
                    incomingDmgBonusPercent = (tunables.vaporizeDamageMultiplier - 1f) * 100f,
                    elemResShredPercent = resShred
                });
                result.summary = $"VAPORIZE! {result.finalHitDamage:0.#} DMG | Spawned AoE Mist ({tunables.vaporizeMistDuration}s)";
                break;

            case Reaction.Blast:
                float explosionDmg = rawHitDamage * tunables.blastExplosionScale * emScale;
                result.finalHitDamage += explosionDmg;
                result.bonusStunBuildup = tunables.blastStunBuildup;
                _pendingStunBuildup += tunables.blastStunBuildup;
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Reaction_Blast",
                    remainingDuration = tunables.blastBuffDuration,
                    stunabilityBonusPercent = tunables.blastStunabilityBonus,
                    stunVulnBonusPercent = tunables.blastStunVulnBonus,
                    elemResShredPercent = resShred,
                    isStunned = true
                });
                result.summary = $"BLAST! +{explosionDmg:0.#} AoE DMG | Brief Stun +10% Stunability, +20% Stunned Vuln";
                break;

            case Reaction.Freeze:
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Reaction_Freeze",
                    remainingDuration = tunables.freezeDuration,
                    incomingDmgBonusPercent = tunables.freezeBonusDmgTakenPercent,
                    elemResShredPercent = resShred,
                    isFrozen = true
                });
                result.summary = $"FREEZE! Target frozen for {tunables.freezeDuration}s (+{tunables.freezeBonusDmgTakenPercent}% DMG taken, post-thaw Slow queued)";
                break;

            case Reaction.Superconduct:
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Reaction_Superconduct",
                    remainingDuration = tunables.superconductDuration,
                    moveSpeedSlowPercent = tunables.superconductSlowPercent,
                    stunabilityBonusPercent = tunables.superconductStunabilityBonus,
                    elemResShredPercent = resShred
                });
                result.summary = $"SUPERCONDUCT! Slowed ({tunables.superconductSlowPercent}%) & +{tunables.superconductStunabilityBonus}% Stunability ({tunables.superconductDuration}s)";
                break;

            case Reaction.ShockChain:
                float chainDot = attackerAtk * 0.30f * emScale;
                UpsertStatus(new ActiveStatusEffect
                {
                    effectId = "Reaction_ShockChain",
                    remainingDuration = tunables.shockChainDuration,
                    tickTimer = tunables.dotTickInterval,
                    dotDamagePerTick = chainDot,
                    stunBuildupPerTick = tunables.shockChainStunPerTick,
                    elemResShredPercent = resShred,
                    dotElement = Element.Electric
                });
                result.summary = $"SHOCK-CHAIN! Chain AoE DoT ({chainDot:0.#}/tick) + Stun buildup ({tunables.shockChainDuration}s)";
                break;
        }
    }

    public void TickStatuses(float deltaTime)
    {
        if (currentAura.element != Element.None)
        {
            currentAura.remainingDuration -= deltaTime;
            if (currentAura.remainingDuration <= 0f)
            {
                currentAura.element = Element.None;
                currentAura.stacks = 0;
            }
        }

        for (int i = activeStatuses.Count - 1; i >= 0; i--)
        {
            ActiveStatusEffect status = activeStatuses[i];
            status.remainingDuration -= deltaTime;

            if (status.dotDamagePerTick > 0f || status.stunBuildupPerTick > 0f)
            {
                status.tickTimer -= deltaTime;
                if (status.tickTimer <= 0f)
                {
                    status.tickTimer += tunables.dotTickInterval;
                    if (status.dotDamagePerTick > 0f)
                        OnDotDamageTick?.Invoke(status.dotDamagePerTick, status.dotElement);
                    if (status.stunBuildupPerTick > 0f)
                        _pendingStunBuildup += status.stunBuildupPerTick;
                }
            }

            if (status.remainingDuration <= 0f)
            {
                bool wasFreeze = status.isFrozen;
                activeStatuses.RemoveAt(i);

                if (wasFreeze)
                {
                    UpsertStatus(new ActiveStatusEffect
                    {
                        effectId = "Reaction_Freeze_PostSlow",
                        remainingDuration = tunables.freezePostThawSlowDuration,
                        moveSpeedSlowPercent = tunables.freezePostThawSlowPercent
                    });
                }
            }
        }
    }

    private void UpsertStatus(ActiveStatusEffect incoming)
    {
        for (int i = 0; i < activeStatuses.Count; i++)
        {
            if (activeStatuses[i].effectId == incoming.effectId)
            {
                activeStatuses[i] = incoming;
                return;
            }
        }
        activeStatuses.Add(incoming);
    }

    public float GetTotalDefShredPercent()
    {
        float maxShred = 0f;
        for (int i = 0; i < activeStatuses.Count; i++)
            maxShred = Mathf.Max(maxShred, activeStatuses[i].defShredPercent);
        return Mathf.Clamp(maxShred, 0f, 100f);
    }

    public float GetTotalIncomingDmgBonusPercent()
    {
        float sum = 0f;
        for (int i = 0; i < activeStatuses.Count; i++)
            sum += activeStatuses[i].incomingDmgBonusPercent;
        return sum;
    }

    public float GetBonusStunabilityPercent()
    {
        float sum = 0f;
        for (int i = 0; i < activeStatuses.Count; i++)
            sum += activeStatuses[i].stunabilityBonusPercent;
        return sum;
    }

    public float GetBonusStunVulnPercent()
    {
        float sum = 0f;
        for (int i = 0; i < activeStatuses.Count; i++)
            sum += activeStatuses[i].stunVulnBonusPercent;
        return sum;
    }

    public bool IsFrozen()
    {
        for (int i = 0; i < activeStatuses.Count; i++)
            if (activeStatuses[i].isFrozen) return true;
        return false;
    }
}