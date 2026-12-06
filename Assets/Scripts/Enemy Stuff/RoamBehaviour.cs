using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class RoamBehaviour : MonoBehaviour
{
    public enum AIState { Wander, Chase }

    [Header("References")]
    public Transform player;
    public LayerMask obstacleLayer; // Set to your Walls/Obstacles layer in the Inspector

    [Header("Sight & Chase Settings")]
    public float sightRange = 6f;
    public float loseSightRange = 9f; // Slightly larger than sightRange so it doesn't flicker
    public float wanderSpeed = 2f;
    public float chaseSpeed = 4f;

    [Header("Wander Settings")]
    public float wanderRadius = 5f;
    public float waitTime = 2f;

    private NavMeshAgent agent;
    private AIState currentState = AIState.Wander;
    private float timer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        agent.updateUpAxis = false;
        agent.speed = wanderSpeed;

        // Automatically find the player by tag if not assigned in the Inspector
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        timer = waitTime;
    }

    void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        // State transitions
        if (currentState == AIState.Wander && distanceToPlayer <= sightRange && HasLineOfSight())
        {
            currentState = AIState.Chase;
            agent.speed = chaseSpeed;
        }
        else if (currentState == AIState.Chase && (distanceToPlayer > loseSightRange || !HasLineOfSight()))
        {
            currentState = AIState.Wander;
            agent.speed = wanderSpeed;
            timer = waitTime; // Immediately pick a new wander point when giving up
        }

        // Execute current state behavior
        if (currentState == AIState.Chase)
        {
            agent.SetDestination(player.position);
        }
        else
        {
            Wander();
        }
    }

    private bool HasLineOfSight()
    {
        Vector2 origin = transform.position;
        Vector2 direction = ((Vector2)player.position - origin).normalized;
        float distance = Vector2.Distance(origin, player.position);

        // Cast a ray toward the player; if it hits an obstacle first, view is blocked
        RaycastHit2D hit = Physics2D.Raycast(origin, direction, distance, obstacleLayer);
        return hit.collider == null;
    }

    private void Wander()
    {
        timer += Time.deltaTime;

        if (timer >= waitTime && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            Vector2 newPos = GetRandomNavMeshPoint(transform.position, wanderRadius);
            agent.SetDestination(newPos);
            timer = 0f;
        }
    }

    private Vector2 GetRandomNavMeshPoint(Vector2 origin, float radius)
    {
        Vector2 randomDirection = Random.insideUnitCircle * radius;
        Vector3 targetPoint = new Vector3(origin.x + randomDirection.x, origin.y + randomDirection.y, 0f);

        if (NavMesh.SamplePosition(targetPoint, out NavMeshHit hit, radius, NavMesh.AllAreas))
        {
            return new Vector2(hit.position.x, hit.position.y);
        }

        return origin;
    }

    // Draws sight circles in the Scene view for easy tuning
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, loseSightRange);
    }
}   