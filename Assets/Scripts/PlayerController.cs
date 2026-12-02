using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(PlayerInput))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private float force = 10f;
    [SerializeField] private int targetCount = 12;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private GameObject enemy;
    [SerializeField] private HamsterRun run;
    [SerializeField] private float enemyCatchDistance = 1.3f;

    private Rigidbody body;
    private InputAction moveAction;
    private EnemyMovement guard;
    private int count;
    private bool finished;

    public void Configure(TMP_Text countLabel, TMP_Text resultLabel, GameObject enemyObject, int pickupCount)
    {
        countText = countLabel;
        resultText = resultLabel;
        enemy = enemyObject;
        targetCount = pickupCount;
    }

    public void SetRun(HamsterRun activeRun) => run = activeRun;

    private void Start()
    {
        body = GetComponent<Rigidbody>();
        guard = enemy.GetComponent<EnemyMovement>();
        moveAction = GetComponent<PlayerInput>().actions.FindAction("Player/Move", true);
        resultText.gameObject.SetActive(false);
        UpdateScore();
    }

    private void FixedUpdate()
    {
        if (finished)
            return;

        // Check the agent position as well as trigger contact so a stopped agent can still catch the ball.
        if (enemy != null && (enemy.transform.position - body.position).sqrMagnitude <= enemyCatchDistance * enemyCatchDistance
            && guard.HasClearSight(body.position))
        {
            if (run != null)
                run.Caught();
            else
                Lose();
            return;
        }

        Vector2 movement = moveAction.ReadValue<Vector2>();
        body.AddForce(new Vector3(movement.x, 0f, movement.y) * force);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (finished)
            return;

        if (other.CompareTag("Enemy"))
        {
            if (run != null)
                run.Caught();
            else
                Lose();
            return;
        }

        if (run != null)
        {
            if (other.TryGetComponent<TrialPickup>(out var pickup))
                run.Collect(pickup);
            return;
        }

        if (!other.CompareTag("PickUp") || !other.gameObject.activeSelf)
            return;

        other.gameObject.SetActive(false);
        count++;
        UpdateScore();
        if (count == targetCount)
        {
            Finish(true);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Destroy(enemy);
        }
    }

    public void StopMovement()
    {
        finished = true;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.Sleep();
    }

    private void UpdateScore()
    {
        if (run == null)
            countText.text = $"Count: {count} / {targetCount}";
    }

    private void Lose()
    {
        Finish(false);
        Destroy(gameObject);
    }

    private void Finish(bool won)
    {
        finished = true;
        resultText.text = won ? "You Win!" : "You Lose!";
        resultText.gameObject.SetActive(true);
    }
}
