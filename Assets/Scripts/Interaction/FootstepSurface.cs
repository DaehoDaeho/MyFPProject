using UnityEngine;

public class FootstepSurface : MonoBehaviour
{
    [SerializeField] private AudioClip[] clips;

    public AudioClip[] GetClips()
    {
        return clips;
    }
}
