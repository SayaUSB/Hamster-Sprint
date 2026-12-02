using UnityEngine;

public sealed class HamsterAvatar : MonoBehaviour
{
    [SerializeField] private Rigidbody ball;

    public void Configure(Rigidbody target) => ball = target;

    private void LateUpdate()
    {
        if (ball == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = ball.transform.position;
        Vector3 facing = ball.linearVelocity;
        facing.y = 0;
        if (facing.sqrMagnitude > .16f)
        {
            Quaternion rotation = Quaternion.LookRotation(facing);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, 420f * Time.deltaTime);
        }
    }
}
