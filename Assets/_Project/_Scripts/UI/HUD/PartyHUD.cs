using UnityEngine;

//PartyHUD.cs
//listens to the party events and drives the 4 PartySlotUI cards
//put this on the parent object that holds the party cards
public class PartyHUD : MonoBehaviour
{
    [SerializeField] private ElementVisuals elementVisuals;
    [SerializeField] private PartySlotUI[] slots = new PartySlotUI[4];   //in order: slot 1 at the top

    private int activeSlot = -1;
    private float swapCooldownTotal = 0f;
    private float swapCooldownLeft = 0f;

    private void OnEnable()
    {
        UIEvents.OnPartySet += HandlePartySet;
        UIEvents.OnActiveCharacterChanged += HandleActiveChanged;
        UIEvents.OnSwapCooldownStarted += HandleSwapCooldown;
        UIEvents.OnCharacterHealthChanged += HandleHealth;
        UIEvents.OnEnergyChanged += HandleEnergy;
    }

    private void OnDisable()
    {
        UIEvents.OnPartySet -= HandlePartySet;
        UIEvents.OnActiveCharacterChanged -= HandleActiveChanged;
        UIEvents.OnSwapCooldownStarted -= HandleSwapCooldown;
        UIEvents.OnCharacterHealthChanged -= HandleHealth;
        UIEvents.OnEnergyChanged -= HandleEnergy;
    }

    private void Update()
    {
        if (swapCooldownLeft <= 0f) return;

        swapCooldownLeft -= Time.deltaTime;
        float normalized = Mathf.Clamp01(swapCooldownLeft / swapCooldownTotal);
        foreach (PartySlotUI slot in slots)
        {
            if (slot != null) slot.SetSwapCooldown(normalized);
        }
    }

    //---------- handlers ----------

    private void HandlePartySet(CharacterUIData[] party)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            CharacterUIData data = party != null && i < party.Length ? party[i] : null;
            slots[i].Setup(data, i, elementVisuals);
        }
        RefreshActive();
    }

    private void HandleActiveChanged(int newSlot, int previousSlot)
    {
        activeSlot = newSlot;
        RefreshActive();
    }

    private void HandleSwapCooldown(float duration)
    {
        swapCooldownTotal = Mathf.Max(0.01f, duration);
        swapCooldownLeft = duration;
    }

    private void HandleHealth(int slot, float current, float max)
    {
        if (IsValid(slot)) slots[slot].SetHealth(current, max);
    }

    private void HandleEnergy(int slot, float current, float max)
    {
        if (IsValid(slot)) slots[slot].SetEnergy(current, max);
    }

    //---------- helpers ----------

    private void RefreshActive()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null) slots[i].SetActive(i == activeSlot);
        }
    }

    private bool IsValid(int slot)
    {
        return slot >= 0 && slot < slots.Length && slots[slot] != null;
    }
}
