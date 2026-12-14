using UnityEngine;
using UnityEngine.AI;

public class EnemyChase : MonoBehaviour
{
    [SerializeField] private PlayerHealth player;
    [SerializeField] private float pathInterval = 0.25f;
    [SerializeField] NavMeshAgent agent;

    [SerializeField] private EnemyMeleeAttack meleeAttack;

    private float nextPathTime;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerHealth>();
    }

    // Update is called once per frame
    void Update()
    {
        // 이동 영역에 연결할 수 없으면 빠져나간다.
        if(agent.isOnNavMesh == false)
        {
            return;
        }

        if(player != null && player.IsDead == true)
        {
            agent.ResetPath();
            agent.isStopped = true;
            return;
        }

        if(meleeAttack.CanReachPlayer(player) == true)
        {
            agent.ResetPath();
            agent.isStopped = true;

            meleeAttack.TryAttack(player);
            return;
        }

        if(agent.isStopped == true)
        {
            agent.isStopped = false;
            nextPathTime = Time.time;
        }

        if(agent.pathPending || Time.time < nextPathTime)
        {
            return;
        }

        nextPathTime = Time.time + pathInterval;

        Vector3 goal = player.transform.position;
        agent.SetDestination(goal);
    }
}
