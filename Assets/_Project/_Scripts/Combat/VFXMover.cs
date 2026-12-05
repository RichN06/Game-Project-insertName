using UnityEngine;

//VFXMover.cs
//moves a spawned effect (arrow, projectile) in a straight line, then destroys it
//added from code by CharacterAbilities / PlayerCombat; you never add this by hand
public class VFXMover : MonoBehaviour
{
    private Vector3 start;
    private Vector3 end;
    private float travelTime;
    private float t;

    public static void Launch(GameObject prefab, Vector3 from, Vector3 to, float travelTime)
    {
        if (prefab == null) return;
        Vector3 dir = to - from;
        Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir) : Quaternion.identity;
        GameObject go = Instantiate(prefab, from, rot);
        VFXMover mover = go.AddComponent<VFXMover>();
        mover.start = from;
        mover.end = to;
        mover.travelTime = Mathf.Max(0.01f, travelTime);
    }

    private void Update()
    {
        t += Time.deltaTime / travelTime;
        transform.position = Vector3.Lerp(start, end, t);
        //linger a moment at the end so the trail fades out instead of popping
        if (t >= 1f) Destroy(gameObject, 0.3f);
    }
}
