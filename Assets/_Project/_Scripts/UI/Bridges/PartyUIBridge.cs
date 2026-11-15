using UnityEngine;

//PartyUIBridge.cs
//connects the REAL game to the HUD without editing anyone else's scripts
//put it on the same object as CharacterSwapManager and fill both arrays in the SAME order
//as CharacterSwapManager's Team Characters list
//
//what it does:
//- sends the party to the HUD at the start (RaisePartySet)
//- notices when CharacterSwapManager swaps characters and tells the HUD (RaiseActiveCharacterChanged)
//- forwards every party member's HealthSystem changes to the HUD (RaiseCharacterHealthChanged)
//- calls RaiseGameOver(false) when the party wipes
//
//once Rich adds UIEvents calls directly inside CharacterSwapManager, this script can be deleted
public class PartyUIBridge : MonoBehaviour
{
    [Header("Same order as CharacterSwapManager")]
    [SerializeField] private GameObject[] teamCharacters = new GameObject[4];
    [SerializeField] private CharacterUIData[] partyData = new CharacterUIData[4];

    [Header("Swap")]
    //CharacterSwapManager has no swap cooldown yet, so this stays 0 (no overlay)
    //set it to 1 once the 1.0s cooldown from the doc is added there
    [SerializeField] private float swapCooldown = 0f;

    [Header("Losing")]
    //right now CharacterSwapManager can't swap after the on-field character dies
    //(its input lives on the dead, disabled character), so the run is over at that point
    //turn this off once swapping out of a death works, then only a full party wipe loses
    [SerializeField] private bool loseWhenActiveDies = true;

    private HealthSystem[] healthSystems;
    private System.Action<float, float>[] healthHandlers;   //kept so we can unsubscribe later
    private System.Action[] deathHandlers;
    private bool[] isDead;
    private int activeSlot = -1;
    private bool gameOverSent = false;

    private void Start()
    {
        int count = teamCharacters.Length;
        healthSystems = new HealthSystem[count];
        healthHandlers = new System.Action<float, float>[count];
        deathHandlers = new System.Action[count];
        isDead = new bool[count];

        UIEvents.RaisePartySet(partyData);

        for (int i = 0; i < count; i++)
        {
            if (teamCharacters[i] == null) continue;
            healthSystems[i] = teamCharacters[i].GetComponent<HealthSystem>();
            if (healthSystems[i] == null) continue;

            //each lambda remembers its own slot number
            int slot = i;
            healthHandlers[i] = (current, max) => UIEvents.RaiseCharacterHealthChanged(slot, current, max);
            deathHandlers[i] = () => HandleDeath(slot);
            healthSystems[i].OnHealthChanged += healthHandlers[i];
            healthSystems[i].OnDeath += deathHandlers[i];
        }

        DetectActiveCharacter();
    }

    private void OnDestroy()
    {
        if (healthSystems == null) return;
        for (int i = 0; i < healthSystems.Length; i++)
        {
            if (healthSystems[i] == null) continue;
            healthSystems[i].OnHealthChanged -= healthHandlers[i];
            healthSystems[i].OnDeath -= deathHandlers[i];
        }
    }

    private void Update()
    {
        DetectActiveCharacter();
    }

    //CharacterSwapManager turns every character off except the one on the field,
    //so whichever one is active IS the on-field character
    private void DetectActiveCharacter()
    {
        for (int i = 0; i < teamCharacters.Length; i++)
        {
            if (teamCharacters[i] == null || !teamCharacters[i].activeSelf) continue;
            if (i == activeSlot) return;

            int previous = activeSlot;
            activeSlot = i;
            UIEvents.RaiseActiveCharacterChanged(activeSlot, previous);
            //no cooldown on the very first set
            if (previous >= 0 && swapCooldown > 0f) UIEvents.RaiseSwapCooldownStarted(swapCooldown);
            return;
        }
    }

    private void HandleDeath(int slot)
    {
        isDead[slot] = true;
        if (gameOverSent) return;

        bool everyoneDead = true;
        for (int i = 0; i < teamCharacters.Length; i++)
        {
            if (teamCharacters[i] != null && !isDead[i]) everyoneDead = false;
        }

        if (everyoneDead || (loseWhenActiveDies && slot == activeSlot))
        {
            gameOverSent = true;
            UIEvents.RaiseGameOver(false);
        }
    }
}
