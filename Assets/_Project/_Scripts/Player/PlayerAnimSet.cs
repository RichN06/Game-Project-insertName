using System.Collections.Generic;
using UnityEngine;

//PlayerAnimSet.cs
//a list of one character's animation clips. right click in the Project window >
//Create > Harmonic Edge > Player Anim Set, drag the clips in, then press the two buttons at the
//bottom of the Inspector (made by Editor/PlayerAnimSetEditor.cs):
//1. Fix Import Settings: makes every clip + the model Humanoid, loops idle/walk/run/fall, bakes root motion
//2. Build Animator Controller: makes "<name>_Animator.controller" next to this asset with every state wired up
[CreateAssetMenu(menuName = "Harmonic Edge/Player Anim Set", fileName = "NewPlayerAnimSet")]
public class PlayerAnimSet : ScriptableObject
{
    [Header("Model (the character FBX, optional)")]
    [SerializeField] private GameObject characterModel;

    [Header("Locomotion")]
    [SerializeField] private AnimationClip idle;
    [SerializeField] private AnimationClip walk;
    [SerializeField] private AnimationClip run;
    [Tooltip("Match PhysicsMotor's Walk Speed / Sprint Speed")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 10f;

    [Header("Air")]
    [SerializeField] private AnimationClip jump;
    [SerializeField] private AnimationClip fall;

    [Header("Combat")]
    [SerializeField] private AnimationClip dodge;
    [SerializeField] private AnimationClip[] attacks = new AnimationClip[3];    //combo order: Attack1, Attack2, ...
    [SerializeField] private AnimationClip skill;
    [SerializeField] private AnimationClip ultimate;
    [SerializeField] private AnimationClip hit;

    public GameObject CharacterModel => characterModel;
    public AnimationClip Idle => idle;
    public AnimationClip Walk => walk;
    public AnimationClip Run => run;
    public float WalkSpeed => walkSpeed;
    public float RunSpeed => runSpeed;
    public AnimationClip Jump => jump;
    public AnimationClip Fall => fall;
    public AnimationClip Dodge => dodge;
    public AnimationClip[] Attacks => attacks;
    public AnimationClip Skill => skill;
    public AnimationClip Ultimate => ultimate;
    public AnimationClip Hit => hit;

    //clips that should repeat forever
    public bool IsLooping(AnimationClip clip)
    {
        return clip != null && (clip == idle || clip == walk || clip == run || clip == fall);
    }

    public IEnumerable<AnimationClip> AllClips()
    {
        AnimationClip[] singles = { idle, walk, run, jump, fall, dodge, skill, ultimate, hit };
        foreach (AnimationClip c in singles) if (c != null) yield return c;
        if (attacks == null) yield break;
        foreach (AnimationClip c in attacks) if (c != null) yield return c;
    }
}
