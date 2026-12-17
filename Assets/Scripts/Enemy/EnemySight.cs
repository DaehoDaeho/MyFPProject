using UnityEngine;

public class EnemySight : MonoBehaviour
{
    [SerializeField, Range(1.0f, 180.0f)] private float viewAngle = 90.0f;
    [SerializeField] private LayerMask wallLayers;

    public bool CanDetectPlayer(Vector3 point, float range)
    {
        float distance = Vector3.Distance(transform.position, point);
        if(distance > range)
        {
            return false;
        }

        Vector3 direction = point - transform.position;
        direction.y = 0.0f;
        if(direction.sqrMagnitude == 0.0f)
        {
            return false;
        }

        float angle = Vector3.Angle(transform.forward, direction);
        if(angle > viewAngle * 0.5f)
        {
            return false;
        }

        Vector3 start = transform.position + Vector3.up;
        Vector3 end = point + Vector3.up;

        bool blocked = Physics.Linecast(start, end, wallLayers, QueryTriggerInteraction.Ignore);

        return !blocked;
    }
}
