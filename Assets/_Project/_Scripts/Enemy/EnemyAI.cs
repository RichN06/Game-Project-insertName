using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("Movement Tweaks")]
    [SerializeField] private float chaseSpeed = 3.5f;
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float attackRange = 1.5f;

    [Header("Movement Tweaks")]
    [SerializeField] private float attackCooldown = 1.5f;
    private float nextAttackTime = 0f;

    private NavMeshAgent agent;
    private Transform activeTarget;
    private float targetScanCooldown = 0.2f;
    private float nextScanTime = 0f;

    private Animator animator;

    private AttackHandler attackHandler;

    void Start()
    {
        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        attackHandler = GetComponent<AttackHandler>();
        agent.speed = chaseSpeed;
        agent.stoppingDistance = attackRange;

        FindActivePlayerTarget();
    }

    void Update()
    {
        if (!agent.isOnNavMesh) return;

// Stop moving if there is no active player
        if (activeTarget == null)
        {
            agent.isStopped = true;
            animator.SetFloat("Speed", 0f);
            return;
        }

// Calculate horizontal distance to the player
        Vector3 difference = activeTarget.position - transform.position;
        difference.y = 0f;

        float distanceToTarget = difference.magnitude;

// Player is outside detection range
        if (distanceToTarget > detectionRange)
        {
            agent.isStopped = true;
            animator.SetFloat("Speed", 0f);
        }

// Player is within attack range
        else if (distanceToTarget <= attackRange)
        {
            agent.isStopped = true;
            animator.SetFloat("Speed", 0f);

            // Face the player before attacking
            if (difference.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(difference);
            }

            // Check attack cooldown
            if (Time.time >= nextAttackTime)
            {
                ExecuteEnemyAttack();
            }
        }

// Player is within detection range
        else
        {
            agent.isStopped = false;
            agent.SetDestination(activeTarget.position);

            animator.SetFloat("Speed", 1f);
        }
    }

    private void FindActivePlayerTarget()
    {
        // Because your Team Swap Manager turns off inactive player objects,
        // we can find the active player instantly by filtering for the matching Tag name!
        GameObject activePlayer = GameObject.FindWithTag("Player");

        if (activePlayer != null)
        {
            activeTarget = activePlayer.transform;
        }
    }

    private void ExecuteEnemyAttack()
    {
        // Lock in the next allowed attack timestamp
        nextAttackTime = Time.time + attackCooldown;

        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }

        // Force the enemy's forward physics box to actively sweep for the player
        if (attackHandler != null)
        {
            attackHandler.ExecuteForwardHitboxCheck();
        }

        // This is a great anchor point for Section C to execute enemy damage frames later!
        Debug.Log("Enemy is actively attacking the player!");
    }
}
