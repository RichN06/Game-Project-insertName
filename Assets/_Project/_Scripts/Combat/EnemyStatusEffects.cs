using UnityEngine;
using UnityEngine.AI;

//EnemyStatusEffects.cs
//Slow and Stagger for enemies. you don't add this by hand:
//CombatHelper / skills add it to an enemy automatically the first time it gets slowed or staggered
public class EnemyStatusEffects : MonoBehaviour
{
    private NavMeshAgent agent;
    private EnemyAI ai;
    private float baseSpeed;

    private float slowFactor = 1f;
    private float slowEndTime = 0f;
    private float staggerEndTime = 0f;

    //get the component on an enemy, adding it if it isn't there yet
    public static EnemyStatusEffects For(HealthSystem enemy)
    {
        if (enemy == null) return null;
        EnemyStatusEffects status = enemy.GetComponent<EnemyStatusEffects>();
        if (status == null) status = enemy.gameObject.AddComponent<EnemyStatusEffects>();
        return status;
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        ai = GetComponent<EnemyAI>();
        //EnemyAI already set agent.speed in its Start, so this is its normal chase speed
        if (agent != null) baseSpeed = agent.speed;
    }

    //factor 0.6 = moves at 60% speed
    public void Slow(float factor, float duration)
    {
        slowFactor = Mathf.Min(slowFactor, factor);
        slowEndTime = Mathf.Max(slowEndTime, Time.time + duration);
    }

    //can't move or attack for `duration` seconds
    public void Stagger(float duration)
    {
        staggerEndTime = Mathf.Max(staggerEndTime, Time.time + duration);
    }

    public bool IsStaggered => Time.time < staggerEndTime;

    private void Update()
    {
        bool slowed = Time.time < slowEndTime;
        if (!slowed) slowFactor = 1f;
        if (agent != null && baseSpeed > 0f) agent.speed = baseSpeed * slowFactor;

        //turning EnemyAI off stops it chasing and attacking; turning it back on resumes both
        bool staggered = IsStaggered;
        if (ai != null && ai.enabled == staggered) ai.enabled = !staggered;
        if (staggered && agent != null && agent.isOnNavMesh) agent.isStopped = true;
    }
}
