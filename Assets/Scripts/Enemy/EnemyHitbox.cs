using Unity.Cinemachine;
using UnityEngine;

public class EnemyHitbox : MonoBehaviour
{
    [SerializeField, Min(0.0f)] private float damageMultiplier = 1.0f;

    public int CalculateDamage(int baseDamage)
    {
        return Mathf.RoundToInt(baseDamage * damageMultiplier);
    }
}
