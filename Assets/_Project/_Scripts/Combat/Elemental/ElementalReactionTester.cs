/*
 * Script: ElementalReactionTester.cs
 * Purpose: Inspector and Play-mode test harness for verifying standalone
 *          elemental auras and all 6 scoped elemental reactions using Element
 *          and Reaction from Element.cs.
 * Dependencies: System.Text, UnityEngine, Element.cs, ElementalStatusController.cs
 */

using System.Text;
using UnityEngine;

[RequireComponent(typeof(ElementalStatusController))]
public class ElementalReactionTester : MonoBehaviour
{
    [Header("Test Hit Inputs (Heat, Cold, Water, Electric)")]
    [SerializeField] private Element primerElement = Element.Heat;
    [SerializeField] private Element triggerElement = Element.Cold;
    [SerializeField] private float sampleRawDamage = 500f;
    [SerializeField] private float sampleAttackerAtk = 1000f;
    [SerializeField] private float sampleAttackerEm = 120f;
    [SerializeField] private bool simulateReactionSetResShred = false;

    private ElementalStatusController _controller;

    private void Awake()
    {
        _controller = GetComponent<ElementalStatusController>();
    }

    [ContextMenu("1. Apply Primer Element")]
    public void ApplyPrimer()
    {
        var res = _controller.ApplyElementalHit(primerElement, sampleRawDamage, sampleAttackerAtk, sampleAttackerEm);
        Debug.Log($"[Primer] {res.summary} | Pending Stun: {_controller.ConsumePendingStunBuildup():0.#}");
    }

    [ContextMenu("2. Apply Trigger Element (Procs Reaction)")]
    public void ApplyTrigger()
    {
        var res = _controller.ApplyElementalHit(
            triggerElement,
            sampleRawDamage,
            sampleAttackerAtk,
            sampleAttackerEm,
            0f,
            simulateReactionSetResShred);

        Debug.Log($"[Trigger] {res.summary} | Pending Stun: {_controller.ConsumePendingStunBuildup():0.#}");
        LogTargetState();
    }

    [ContextMenu("3. Simulate +3.5 Seconds (Test Freeze -> Slow & Ticks)")]
    public void SimulateTimeStep()
    {
        _controller.TickStatuses(3.5f);
        Debug.Log($"[Time +3.5s] Drained Stun Buildup: {_controller.ConsumePendingStunBuildup():0.#}");
        LogTargetState();
    }

    private void LogTargetState()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"  Target Aura: {_controller.CurrentAuraElement} | Frozen: {_controller.IsFrozen()} | DEF Shred: {_controller.GetTotalDefShredPercent()}% | Stunability+: {_controller.GetBonusStunabilityPercent()}% | StunVuln+: {_controller.GetBonusStunVulnPercent()}%");
        foreach (var status in _controller.ActiveStatuses)
        {
            sb.AppendLine($"    • {status.effectId} ({status.remainingDuration:0.0}s left) | Slow: {status.moveSpeedSlowPercent}% | BonusDmgTaken: {status.incomingDmgBonusPercent}%");
        }
        Debug.Log(sb.ToString());
    }
}