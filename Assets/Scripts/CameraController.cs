using UnityEngine;

public sealed class CameraController : MonoBehaviour
{
    [SerializeField] private Transform player;
    private Vector3 offset;

    public void Configure(Transform target) => player = target;

    private void Start() => offset = transform.position - player.position;

    private void LateUpdate()
    {
        if (player != null)
            transform.position = player.position + offset;
    }
}
