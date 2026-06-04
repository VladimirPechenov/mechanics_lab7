using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    public CaptureZone[] zones;
    public float targetRefreshInterval = 2f;
    public float playerZonePriority = 100f;
    public float neutralZonePriority = 60f;
    public float distancePenalty = 0.25f;
    public float randomPriorityJitter = 4f;

    private NavMeshAgent agent;
    private CaptureZone currentTarget;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        InvokeRepeating(nameof(UpdateTarget), 0f, targetRefreshInterval);
    }

    private void UpdateTarget()
    {
        CaptureZone bestZone = null;
        float bestScore = float.NegativeInfinity;

        foreach (CaptureZone zone in zones)
        {
            if (zone == null)
            {
                continue;
            }

            float score = GetBasePriority(zone);
            if (score <= 0f)
            {
                continue;
            }

            float distance = Vector3.Distance(transform.position, zone.transform.position);
            score -= distance * distancePenalty;
            score += Random.Range(0f, randomPriorityJitter);

            if (score > bestScore)
            {
                bestScore = score;
                bestZone = zone;
            }
        }

        if (bestZone != null && bestZone != currentTarget)
        {
            currentTarget = bestZone;
            agent.SetDestination(currentTarget.transform.position);
        }
    }

    private float GetBasePriority(CaptureZone zone)
    {
        return zone.currentOwner switch
        {
            CaptureZone.Owner.Player => playerZonePriority,
            CaptureZone.Owner.Neutral => neutralZonePriority,
            _ => 0f
        };
    }
}
