using System;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-100)]
public sealed class TrialArena : MonoBehaviour
{
    [SerializeField] private NavMeshSurface surface;
    [SerializeField] private Transform obstacles, boxes, player, guard;
    [SerializeField] private TrialPickup carrotPrefab, clockPrefab;
    [SerializeField] private LayerMask blockers;

    private const float ClockCooldown = 16f;
    private static int previousSeed;
    private readonly TrialPickup[] carrots = new TrialPickup[HamsterRun.CarrotsPerMap];
    private NavMeshPath route;
    private Vector3[] summits;
    private int groundMask;
    private TrialPickup clock;
    private System.Random random;
    private NavMeshData generatedMesh;
    private float clockReadyAt;
    private float nextSpawnCheck;
    private bool stopped;

    public int Seed { get; private set; }

    public void Configure(NavMeshSurface nav, Transform staticObstacles, Transform movableBoxes,
        Transform playerTarget, Transform enemy, TrialPickup carrot, TrialPickup bonus, LayerMask occluders)
    {
        surface = nav;
        obstacles = staticObstacles;
        boxes = movableBoxes;
        player = playerTarget;
        guard = enemy;
        carrotPrefab = carrot;
        clockPrefab = bonus;
        blockers = occluders;
    }

    private void Start()
    {
        do { Seed = Guid.NewGuid().GetHashCode(); } while (Seed == previousSeed);
        previousSeed = Seed;
        random = new System.Random(Seed);
        route = new NavMeshPath();

        int quarterTurn = random.Next(4);
        var orientation = Quaternion.Euler(0f, quarterTurn * 90f, 0f);
        foreach (Transform obstacle in obstacles)
        {
            Vector3 offset = new Vector3(RandomRange(-.65f, .65f), 0f, RandomRange(-.65f, .65f));
            obstacle.SetPositionAndRotation(orientation * obstacle.position + offset, orientation * obstacle.rotation);
        }

        var boxSites = new[]
        {
            new Vector3(-6.5f, .47f, -1f), new Vector3(-6.5f, .47f, 1f),
            new Vector3(6.5f, .47f, 1f), new Vector3(6.5f, .47f, -1f),
            new Vector3(-2.1f, .47f, -6f), new Vector3(2.1f, .47f, 6f)
        };
        int boxIndex = 0;
        foreach (Transform box in boxes)
        {
            int selected = random.Next(boxIndex, boxSites.Length);
            (boxSites[boxIndex], boxSites[selected]) = (boxSites[selected], boxSites[boxIndex]);
            box.SetPositionAndRotation(boxSites[boxIndex++], Quaternion.Euler(0f, RandomRange(0f, 90f), 0f));
        }

        groundMask = 1 << surface.gameObject.layer;
        CreateTerrain();
        Physics.SyncTransforms();
        var originalMesh = surface.navMeshData;
        surface.layerMask = blockers.value | groundMask;
        surface.BuildNavMesh();
        if (surface.navMeshData != originalMesh)
            generatedMesh = surface.navMeshData;

        for (int i = 0; i < carrots.Length; i++)
        {
            carrots[i] = CreatePickup(carrotPrefab, $"Carrot {i + 1:00}");
            Vector3? summit = i < summits.Length ? summits[i] : null;
            if (!Spawn(carrots[i], summit))
                Debug.LogError($"Could not place {carrots[i].name} on the generated map.", this);
        }

        clock = CreatePickup(clockPrefab, "Time Bonus");
        Spawn(clock);
    }

    private void Update()
    {
        if (stopped || Time.time < nextSpawnCheck)
            return;

        nextSpawnCheck = Time.time + .18f;
        if (!clock.gameObject.activeSelf && Time.time >= clockReadyAt)
            Spawn(clock);
    }

    public void TookClock() => clockReadyAt = Time.time + ClockCooldown;

    public void StopSpawning() => stopped = true;

    private TrialPickup CreatePickup(TrialPickup prefab, string name)
    {
        var item = Instantiate(prefab, transform);
        item.name = name;
        item.gameObject.SetActive(false);
        return item;
    }

    private void CreateTerrain()
    {
        var slope = surface.GetComponent<Renderer>().sharedMaterial;
        var top = obstacles.GetChild(0).GetComponent<Renderer>().sharedMaterial;
        var corners = new[]
        {
            new Vector3(-5.45f, 0, -4.35f), new Vector3(5.45f, 0, -4.35f),
            new Vector3(5.45f, 0, 4.35f), new Vector3(-5.45f, 0, 4.35f)
        };

        summits = new Vector3[random.Next(2, 4)];
        int[] profiles = { 8, 16, 10 };
        int profile = random.Next(profiles.Length);
        for (int i = 0; i < summits.Length; i++)
        {
            int selected = random.Next(i, corners.Length);
            (corners[i], corners[selected]) = (corners[selected], corners[i]);
            summits[i] = TrialTerrain.Add(transform, surface.gameObject.layer, corners[i],
                RandomRange(.72f, 1.23f), RandomRange(2.7f, 3.05f), profiles[(i + profile) % profiles.Length],
                RandomRange(0f, 1.3f), RandomRange(.86f, 1.04f), slope, top);
        }
    }

    private bool Spawn(TrialPickup item, Vector3? preferred = null)
    {
        if (preferred is Vector3 summit && TryPlace(item, summit, 1.36f))
            return true;

        for (int attempt = 0; attempt < 160; attempt++)
        {
            var candidate = new Vector3(RandomRange(-8.25f, 8.25f), 0f, RandomRange(-8.25f, 8.25f));
            if (TryPlace(item, candidate, 1.36f))
                return true;
        }

        for (int z = -8; z <= 8; z++)
        for (int x = -8; x <= 8; x++)
        {
            if (TryPlace(item, new Vector3(x, 0, z), .9f))
                return true;
        }

        return false;
    }

    private bool TryPlace(TrialPickup item, Vector3 candidate, float spacing)
    {
        if (!Physics.Raycast(candidate + Vector3.up * 3.5f, Vector3.down, out var floor, 6f, groundMask) ||
            floor.normal.y < .91f ||
            !NavMesh.SamplePosition(floor.point, out var hit, .35f, NavMesh.AllAreas))
            return false;

        Vector3 position = floor.point + Vector3.up * .52f;
        if (!IsAvailable(position, spacing) ||
            !NavMesh.CalculatePath(Vector3.zero, hit.position, NavMesh.AllAreas, route) ||
            route.status != NavMeshPathStatus.PathComplete)
            return false;

        item.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, RandomRange(0f, 360f), 0f));
        item.gameObject.SetActive(true);
        return true;
    }

    private bool IsAvailable(Vector3 position, float spacing)
    {
        if (Vector3.SqrMagnitude(position - player.position) < 3.2f ||
            Vector3.SqrMagnitude(position - guard.position) < 4f ||
            Physics.CheckSphere(position, .74f, blockers, QueryTriggerInteraction.Ignore))
            return false;

        foreach (var carrot in carrots)
            if (IsTooClose(carrot, position, spacing))
                return false;
        return !IsTooClose(clock, position, spacing);
    }

    private static bool IsTooClose(TrialPickup item, Vector3 position, float spacing) =>
        item != null && item.gameObject.activeSelf && Vector3.SqrMagnitude(item.transform.position - position) < spacing * spacing;

    private float RandomRange(float minimum, float maximum) => minimum + (float)random.NextDouble() * (maximum - minimum);

    private void OnDestroy()
    {
        if (generatedMesh != null)
            Destroy(generatedMesh);
    }
}
