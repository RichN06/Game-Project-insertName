using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

//PlayerAnimSetEditor.cs
//adds two buttons to the bottom of a Player Anim Set's Inspector
//lives in an "Editor" folder, so Unity leaves it out of the built game automatically
//
//the controller it builds:
//  parameters: Speed (float), IsGrounded (bool), JumpTrigger, DodgeTrigger (triggers)
//  Locomotion  = blend tree on Speed: idle (0) -> walk (walkSpeed) -> run (runSpeed)   [default state]
//  Jump / Fall = Any State -> Jump on JumpTrigger, Jump -> Fall, Locomotion <-> Fall on IsGrounded
//  Dodge       = Any State -> Dodge on DodgeTrigger, back to Locomotion when done
//  Attack1..N, Skill, Ultimate, Hit = played from code (PlayerCombat), each returns to Locomotion when done
[CustomEditor(typeof(PlayerAnimSet))]
public class PlayerAnimSetEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        PlayerAnimSet set = (PlayerAnimSet)target;

        GUILayout.Space(12);
        EditorGUILayout.HelpBox("Step 1 makes every clip and the model Humanoid and sets looping. Step 2 builds the Animator Controller next to this asset. Run step 1 again any time you add new clips.", MessageType.Info);

        if (GUILayout.Button("1. Fix Import Settings (Humanoid + Loop)", GUILayout.Height(30))) FixImportSettings(set);
        if (GUILayout.Button("2. Build Animator Controller", GUILayout.Height(30))) BuildController(set);
    }

    //---------- step 1 ----------

    private static void FixImportSettings(PlayerAnimSet set)
    {
        int changedFiles = 0;

        //the character model itself
        if (set.CharacterModel != null && MakeHumanoid(AssetDatabase.GetAssetPath(set.CharacterModel), null, set)) changedFiles++;

        //every animation file (group by file so each FBX only reimports once)
        HashSet<string> paths = new HashSet<string>();
        foreach (AnimationClip clip in set.AllClips()) paths.Add(AssetDatabase.GetAssetPath(clip));
        foreach (string path in paths)
        {
            if (MakeHumanoid(path, ClipsInFile(set, path), set)) changedFiles++;
        }

        Debug.Log($"[PlayerAnimSet] Import settings fixed on {changedFiles} file(s). Now press 'Build Animator Controller'.");
    }

    private static List<AnimationClip> ClipsInFile(PlayerAnimSet set, string path)
    {
        List<AnimationClip> list = new List<AnimationClip>();
        foreach (AnimationClip c in set.AllClips()) if (AssetDatabase.GetAssetPath(c) == path) list.Add(c);
        return list;
    }

    private static bool MakeHumanoid(string path, List<AnimationClip> clipsInFile, PlayerAnimSet set)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return false;     //a .anim file, nothing to fix

        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }

        if (clipsInFile != null && clipsInFile.Count > 0)
        {
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;

            foreach (ModelImporterClipAnimation c in clips)
            {
                bool loop = false;
                foreach (AnimationClip used in clipsInFile)
                {
                    //Mixamo files only hold one clip, so a file with one clip always matches
                    if (clips.Length == 1 || used.name == c.name) loop |= set.IsLooping(used);
                }
                c.loopTime = loop;
                //bake root motion into the pose: the Rigidbody moves the character, the clip only animates
                c.lockRootRotation = true;
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = clips;
        }

        importer.SaveAndReimport();
        return true;
    }

    //---------- step 2 ----------

    private static void BuildController(PlayerAnimSet set)
    {
        string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(set)).Replace('\\', '/');
        string path = $"{folder}/{set.name}_Animator.controller";

        //rebuild in place if it already exists, so Animators that use it keep their reference
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        else ClearController(controller);

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("JumpTrigger", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("DodgeTrigger", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        //Locomotion blend tree
        AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        if (set.Idle != null) tree.AddChild(set.Idle, 0f);
        if (set.Walk != null) tree.AddChild(set.Walk, set.WalkSpeed);
        if (set.Run != null) tree.AddChild(set.Run, set.RunSpeed);
        sm.defaultState = locomotion;

        //air
        AnimatorState fall = AddState(sm, "Fall", set.Fall, new Vector3(500, 0, 0));
        if (fall != null)
        {
            AnimatorStateTransition toFall = locomotion.AddTransition(fall);
            Setup(toFall, false, 0f, 0.15f);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");

            AnimatorStateTransition land = fall.AddTransition(locomotion);
            Setup(land, false, 0f, 0.1f);
            land.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        }

        AnimatorState jump = AddState(sm, "Jump", set.Jump, new Vector3(500, -80, 0));
        if (jump != null)
        {
            AnimatorStateTransition anyToJump = sm.AddAnyStateTransition(jump);
            Setup(anyToJump, false, 0f, 0.05f);
            anyToJump.canTransitionToSelf = false;
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "JumpTrigger");

            //after the jump clip: keep falling if still in the air, otherwise land
            AnimatorStateTransition jumpEnd = jump.AddTransition(fall != null ? fall : locomotion);
            Setup(jumpEnd, true, 0.85f, 0.15f);
        }

        //dodge
        AnimatorState dodge = AddState(sm, "Dodge", set.Dodge, new Vector3(500, 80, 0));
        if (dodge != null)
        {
            AnimatorStateTransition anyToDodge = sm.AddAnyStateTransition(dodge);
            Setup(anyToDodge, false, 0f, 0.05f);
            anyToDodge.canTransitionToSelf = false;
            anyToDodge.AddCondition(AnimatorConditionMode.If, 0f, "DodgeTrigger");
            ReturnToLocomotion(dodge, locomotion);
        }

        //code-driven states (no incoming transitions; PlayerCombat crossfades into them)
        int attackCount = 0;
        if (set.Attacks != null)
        {
            foreach (AnimationClip clip in set.Attacks)
            {
                if (clip == null) continue;
                attackCount++;
                AnimatorState s = AddState(sm, "Attack" + attackCount, clip, new Vector3(250 + attackCount * 30, 200 + attackCount * 60, 0));
                ReturnToLocomotion(s, locomotion);
            }
        }
        ReturnToLocomotion(AddState(sm, "Skill", set.Skill, new Vector3(-50, 200, 0)), locomotion);
        ReturnToLocomotion(AddState(sm, "Ultimate", set.Ultimate, new Vector3(-50, 260, 0)), locomotion);
        ReturnToLocomotion(AddState(sm, "Hit", set.Hit, new Vector3(-50, 320, 0)), locomotion);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        EditorGUIUtility.PingObject(controller);
        Debug.Log($"[PlayerAnimSet] Built {path} with {attackCount} attack(s). Drag it into the Animator on the character model.");
    }

    //---------- helpers ----------

    private static void ClearController(AnimatorController controller)
    {
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        foreach (AnimatorStateTransition t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
        foreach (ChildAnimatorState child in sm.states) sm.RemoveState(child.state);
    }

    private static AnimatorState AddState(AnimatorStateMachine sm, string name, Motion clip, Vector3 position)
    {
        if (clip == null) return null;  //no clip = no state; PlayerCombat skips missing states quietly
        AnimatorState state = sm.AddState(name, position);
        state.motion = clip;
        return state;
    }

    private static void ReturnToLocomotion(AnimatorState state, AnimatorState locomotion)
    {
        if (state == null) return;
        Setup(state.AddTransition(locomotion), true, 0.9f, 0.15f);
    }

    private static void Setup(AnimatorStateTransition t, bool hasExitTime, float exitTime, float duration)
    {
        t.hasExitTime = hasExitTime;
        t.exitTime = exitTime;
        t.hasFixedDuration = true;
        t.duration = duration;
    }
}
