using UnityEngine;

//WeaponSocket.cs
//puts a weapon model in the character's hand at runtime (sword, bow, lance, dagger)
//add it to the character root, drag in a weapon prefab, press Play, then tweak the offsets
//while playing until it sits right. COPY the values (right-click the component > Copy Component)
//before stopping Play, then Paste Component Values afterwards, or they reset
//needs the model rig set to Humanoid
public class WeaponSocket : MonoBehaviour
{
    [SerializeField] private GameObject weaponPrefab;
    [SerializeField] private HumanBodyBones bone = HumanBodyBones.RightHand;   //LeftHand for Cehlya's bow
    [SerializeField] private Vector3 positionOffset = Vector3.zero;
    [SerializeField] private Vector3 rotationOffset = Vector3.zero;
    [SerializeField] private float scale = 1f;
    [SerializeField] private bool liveTweak = true;     //re-applies the offsets every frame so you can tune in Play mode

    private Transform weapon;

    private void Start()
    {
        Animator animator = GetComponentInChildren<Animator>();
        if (weaponPrefab == null) return;
        if (animator == null || !animator.isHuman)
        {
            Debug.LogWarning($"{name}: WeaponSocket needs a Humanoid Animator on the model", this);
            return;
        }

        Transform hand = animator.GetBoneTransform(bone);
        if (hand == null) return;

        weapon = Instantiate(weaponPrefab, hand).transform;
        //weapon colliders would bump into our own capsule and push the player around
        foreach (Collider c in weapon.GetComponentsInChildren<Collider>()) c.enabled = false;
        Apply();
    }

    private void LateUpdate()
    {
        if (liveTweak && weapon != null) Apply();
    }

    private void Apply()
    {
        weapon.localPosition = positionOffset;
        weapon.localRotation = Quaternion.Euler(rotationOffset);
        //Mixamo bones are often scaled by 100, so undo the hand's scale to keep the weapon its real size
        Vector3 parentScale = weapon.parent.lossyScale;
        weapon.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, scale / parentScale.z);
    }
}
