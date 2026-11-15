using UnityEngine;

//AbilityHUD.cs
//tracks Skill and Ultimate cooldowns for ALL 4 party members, then draws the active one
//cooldowns keep ticking while a character is off-field, so swapping back shows the real time left
//
//charges: each charge recharges one at a time using the skill's cooldown
//(Ember's Thread 1 gives Cinder Step 2 charges, so this matters)
public class AbilityHUD : MonoBehaviour
{
    [SerializeField] private ElementVisuals elementVisuals;
    [SerializeField] private AbilitySlotUI skillSlot;       //E
    [SerializeField] private AbilitySlotUI ultimateSlot;    //Q

    private const int MaxSlots = 4;

    private CharacterUIData[] party;
    private int activeSlot = -1;

    //per character state, index = party slot
    private readonly int[] skillCharges = new int[MaxSlots];
    private readonly int[] skillMaxCharges = new int[MaxSlots];
    private readonly float[] skillCooldown = new float[MaxSlots];    //length of one recharge
    private readonly float[] skillRechargeEnd = new float[MaxSlots]; //Time.time the next charge comes back, 0 = not recharging

    private readonly float[] ultCooldown = new float[MaxSlots];
    private readonly float[] ultReadyTime = new float[MaxSlots];
    private readonly float[] energy = new float[MaxSlots];
    private readonly float[] energyMax = new float[MaxSlots];

    private void OnEnable()
    {
        UIEvents.OnPartySet += HandlePartySet;
        UIEvents.OnActiveCharacterChanged += HandleActiveChanged;
        UIEvents.OnSkillUsed += HandleSkillUsed;
        UIEvents.OnUltimateUsed += HandleUltimateUsed;
        UIEvents.OnEnergyChanged += HandleEnergy;
    }

    private void OnDisable()
    {
        UIEvents.OnPartySet -= HandlePartySet;
        UIEvents.OnActiveCharacterChanged -= HandleActiveChanged;
        UIEvents.OnSkillUsed -= HandleSkillUsed;
        UIEvents.OnUltimateUsed -= HandleUltimateUsed;
        UIEvents.OnEnergyChanged -= HandleEnergy;
    }

    private void Update()
    {
        float now = Time.time;

        //recharge skill charges for every character, on-field or not
        for (int i = 0; i < MaxSlots; i++)
        {
            if (skillRechargeEnd[i] <= 0f || now < skillRechargeEnd[i]) continue;

            skillCharges[i] = Mathf.Min(skillCharges[i] + 1, skillMaxCharges[i]);
            //still missing charges: start recharging the next one
            skillRechargeEnd[i] = skillCharges[i] < skillMaxCharges[i] ? now + skillCooldown[i] : 0f;
        }

        Draw(now);
    }

    //---------- handlers ----------

    private void HandlePartySet(CharacterUIData[] newParty)
    {
        party = newParty;
        for (int i = 0; i < MaxSlots; i++)
        {
            CharacterUIData data = GetData(i);
            skillMaxCharges[i] = data != null ? Mathf.Max(1, data.SkillCharges) : 1;
            skillCharges[i] = skillMaxCharges[i];
            skillCooldown[i] = data != null ? data.SkillCooldown : 0f;
            skillRechargeEnd[i] = 0f;

            ultCooldown[i] = data != null ? data.UltimateCooldown : 0f;
            ultReadyTime[i] = 0f;
            energy[i] = 0f;
            energyMax[i] = data != null && data.UltimateEnergyCost > 0f ? data.UltimateEnergyCost : 1f;
        }
        SetupIcons();
    }

    private void HandleActiveChanged(int newSlot, int previousSlot)
    {
        activeSlot = newSlot;
        SetupIcons();
    }

    private void HandleSkillUsed(int slot, float cooldown, int chargesLeft)
    {
        if (!IsValid(slot)) return;

        skillCooldown[slot] = cooldown;
        skillCharges[slot] = Mathf.Clamp(chargesLeft, 0, skillMaxCharges[slot]);

        //only start a new timer if one isn't already running for an earlier charge
        if (skillRechargeEnd[slot] <= 0f && skillCharges[slot] < skillMaxCharges[slot])
        {
            skillRechargeEnd[slot] = Time.time + cooldown;
        }
    }

    private void HandleUltimateUsed(int slot, float cooldown)
    {
        if (!IsValid(slot)) return;
        ultCooldown[slot] = cooldown;
        ultReadyTime[slot] = Time.time + cooldown;
    }

    private void HandleEnergy(int slot, float current, float max)
    {
        if (!IsValid(slot)) return;
        energy[slot] = current;
        energyMax[slot] = max > 0f ? max : 1f;
    }

    //---------- drawing ----------

    private void SetupIcons()
    {
        CharacterUIData data = GetData(activeSlot);
        if (data == null) return;

        Color color = data.GetElementColor(elementVisuals);
        if (skillSlot != null) skillSlot.Setup(data.SkillIcon, color, "E");
        if (ultimateSlot != null) ultimateSlot.Setup(data.UltimateIcon, color, "Q");
    }

    private void Draw(float now)
    {
        if (!IsValid(activeSlot)) return;
        int s = activeSlot;

        if (skillSlot != null)
        {
            float remaining = skillRechargeEnd[s] > 0f ? skillRechargeEnd[s] - now : 0f;
            skillSlot.ShowSkill(remaining, skillCooldown[s], skillCharges[s], skillMaxCharges[s]);
        }

        if (ultimateSlot != null)
        {
            float remaining = Mathf.Max(0f, ultReadyTime[s] - now);
            ultimateSlot.ShowUltimate(remaining, ultCooldown[s], Mathf.Clamp01(energy[s] / energyMax[s]));
        }
    }

    private CharacterUIData GetData(int slot)
    {
        if (party == null || slot < 0 || slot >= party.Length) return null;
        return party[slot];
    }

    private bool IsValid(int slot)
    {
        return slot >= 0 && slot < MaxSlots;
    }
}
