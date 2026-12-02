using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class Rotator : MonoBehaviour
{
    private Rigidbody body;

    private void Awake() => body = GetComponent<Rigidbody>();

    private void FixedUpdate()
    {
        Quaternion step = Quaternion.Euler(new Vector3(15f, 30f, 45f) * Time.fixedDeltaTime);
        body.MoveRotation(body.rotation * step);
    }
}
