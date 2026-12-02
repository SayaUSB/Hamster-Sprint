using System;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class HamsterSprintSmoke
{
    private const string ActiveKey = "HamsterSprintSmoke.Active";
    private const string RecordKey = "HamsterSprint.TimeTrial.HighScore.v1";
    private static double timeout;
    private static float nextStep;
    private static int stage;
    private static int firstSeed;
    private static string firstLayout;
    private static int collected;
    private static double beforeBonus;
    private static double beforeBonusAt;
    private static double beforeTransition;
    private static double frozen;
    private static NavMeshData firstMesh;
    private static TrialPickup clock;
    private static TrialPickup selectedCarrot;
    private static HamsterRun run;
    private static TrialArena arena;
    private static Rigidbody player;
    private static EnemyMovement guard;
    private static Keyboard keyboard;

    static HamsterSprintSmoke()
    {
        if (SessionState.GetBool(ActiveKey, false))
            Attach();
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/HamsterMenu.unity");
        SessionState.SetInt(ActiveKey + ".Best", PlayerPrefs.GetInt(RecordKey, -1));
        SessionState.SetBool(ActiveKey, true);
        Attach();
        EditorApplication.EnterPlaymode();
    }

    private static void Attach()
    {
        timeout = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= CheckLog;
        Application.logMessageReceived += CheckLog;
    }

    private static void CheckLog(string message, string stack, LogType type)
    {
        if (stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup", StringComparison.Ordinal))
            return;

        if (EditorApplication.isPlaying && type is LogType.Error or LogType.Exception or LogType.Assert)
            Stop(1, message + "\n" + stack);
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup < timeout, "test ran out of time");
            if (!EditorApplication.isPlaying || Time.time < nextStep || Time.time < .15f)
                return;

            switch (stage)
            {
                case 0:
                    Require(SceneManager.GetActiveScene().buildIndex == 0, "menu is the first scene");
                    Require(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Length == 2,
                        "only Time Trial and Quit are present");
                    PlayerPrefs.DeleteKey(RecordKey);
                    Press("Time Trial");
                    Next(.58f);
                    break;

                case 1:
                    InspectArena();
                    Require(run.RemainingSeconds is > 298 and <= 300, "starts with a five-minute countdown");
                    Require(run.MapNumber == 1 && run.Score == 0 && run.RemainingSeconds < 300, "score is zero and clock advances");
                    firstSeed = arena.Seed;
                    firstLayout = Layout();
                    firstMesh = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>().navMeshData;
                    var input = player.GetComponent<PlayerInput>();
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    if (!input.devices.Contains(keyboard))
                        InputUser.PerformPairingWithDevice(keyboard, input.user);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                    InputSystem.Update();
                    Next(.5f);
                    break;

                case 2:
                    Require(player.position.x > .2f, "keyboard still moves the ball");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update();
                    guard.StopMovement();
                    beforeBonus = run.RemainingSeconds;
                    beforeBonusAt = Time.timeAsDouble;
                    PlaceBall(clock.transform.position);
                    Next(.22f);
                    break;

                case 3:
                    double added = run.RemainingSeconds - beforeBonus + Time.timeAsDouble - beforeBonusAt;
                    Require(Math.Abs(added - 10) < .05, $"clock adds exactly 10 seconds (saw {added:F3})");
                    Require(run.Score == 0 && !clock.gameObject.activeSelf && Label("Time bonus").gameObject.activeInHierarchy,
                        "time bonus is consumed and shows +10s without changing score");
                    StartCarrot();
                    Next(.24f);
                    break;

                case 4:
                    collected++;
                    if (collected == HamsterRun.CarrotsPerMap)
                    {
                        InspectArena();
                        Require(run.MapNumber == 2 && arena.Seed != firstSeed && Layout() != firstLayout,
                            "carrot 12 automatically loads a new procedural map");
                        Require(run.RemainingSeconds > 0 && run.RemainingSeconds <= beforeTransition + .04 &&
                            run.RemainingSeconds >= beforeTransition - .85,
                            "automatic map change keeps the same countdown");
                        Require(Label("Mode").text == "MAP 2  /  0/12", "map progress starts at zero");
                        firstSeed = arena.Seed;
                        firstLayout = Layout();
                        firstMesh = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>().navMeshData;
                        guard.StopMovement();
                    }
                    Require(run.Score == collected && Label("Count Text").text == collected.ToString(),
                        "each carrot adds one point and updates score");
                    Require(Items().Count(item => !item.AddsTime) == HamsterRun.CarrotsPerMap - collected % HamsterRun.CarrotsPerMap,
                        "carrots remain consumed until the next map");
                    if (collected < 14)
                    {
                        if (collected == HamsterRun.CarrotsPerMap - 1)
                            beforeTransition = run.RemainingSeconds;
                        StartCarrot();
                        nextStep = Time.time + (collected == HamsterRun.CarrotsPerMap - 1 ? .52f : .24f);
                        return;
                    }

                    Require(!run.Finished, "scoring continues past 12 carrots");
                    Time.timeScale = 24f;
                    Next(16.4f);
                    break;

                case 5:
                    Require(clock.gameObject.activeSelf, "clock remains available in the second map");
                    Next((float)run.RemainingSeconds + .54f);
                    break;

                case 6:
                    Time.timeScale = 1f;
                    Require(run.Finished && Label("Result Title").text == "Time's up!" && Label("Timer").text == "00:00.0",
                        "expiration stops the run and displays zero");
                    Require(HamsterRun.BestScore == 14, "the finished round saves score 14");
                    frozen = run.RemainingSeconds;
                    Next(.2f);
                    break;

                case 7:
                    Require(run.RemainingSeconds == frozen && run.Score == 14, "finished score and timer stay frozen");
                    Press("Retry");
                    Next(.36f);
                    break;

                case 8:
                    InspectArena();
                    Require(arena.Seed != firstSeed && Layout() != firstLayout, "Retry regenerates obstacles and pickup positions");
                    Require(UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>().navMeshData != firstMesh,
                        "Retry rebuilds navigation for the new geometry");
                    Require(run.MapNumber == 1 && run.Score == 0 && run.RemainingSeconds is > 298 and <= 300 && HamsterRun.BestScore == 14,
                        "Retry resets score and timer, keeping the personal record");
                    PlaceBall(guard.transform.position + Vector3.up * .52f);
                    Next(.23f);
                    break;

                case 9:
                    Require(run.Finished && Label("Result Title").text == "Caught!" && HamsterRun.BestScore == 14,
                        "the guard ends the run and a lower score preserves the record");
                    Press("Menu");
                    Next(.33f);
                    break;

                case 10:
                    Require(SceneManager.GetActiveScene().name == "HamsterMenu" && Label("Personal best").text == "BEST 14",
                        "menu displays the stored score");
                    Stop(0, "five-minute countdown, procedural Retry, reachable pickups, +10s bonus, bonus respawn, automatic map transition with score and timer carry-over, timeout, capture and high score");
                    break;
            }
        }
        catch (Exception exception)
        {
            Stop(1, exception.ToString());
        }
    }

    private static void InspectArena()
    {
        run = UnityEngine.Object.FindFirstObjectByType<HamsterRun>();
        arena = UnityEngine.Object.FindFirstObjectByType<TrialArena>();
        player = GameObject.FindWithTag("Player").GetComponent<Rigidbody>();
        guard = UnityEngine.Object.FindFirstObjectByType<EnemyMovement>();
        Require(guard.GetComponent<NavMeshAgent>().isOnNavMesh, "guard is on the generated NavMesh");
        Require(UnityEngine.Object.FindObjectsByType<TrialTerrain>().Length >= 2, "procedural arena has raised platforms");

        var items = Items();
        Require(items.Length == 13 && items.Count(item => item.AddsTime) == 1, "12 carrots and one clock are spawned");
        clock = items.Single(item => item.AddsTime);
        var path = new NavMeshPath();
        foreach (var item in items)
        {
            Require(NavMesh.SamplePosition(item.transform.position, out var hit, .8f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(Vector3.zero, hit.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete, $"{item.name} is reachable from spawn");
        }
    }

    private static TrialPickup[] Items() => UnityEngine.Object.FindObjectsByType<TrialPickup>(FindObjectsSortMode.None);

    private static string Layout()
    {
        var staticObstacles = GameObject.Find("Static Obstacles").transform.Cast<Transform>();
        var poses = string.Join(";", staticObstacles.Select(x => x.position.ToString("F2")));
        return poses + "|" + clock.transform.position.ToString("F2");
    }

    private static void StartCarrot()
    {
        // Choose a different carrot when possible so every trigger is left before the next sample.
        var available = Items().Where(item => !item.AddsTime).ToArray();
        selectedCarrot = available.FirstOrDefault(item => item != selectedCarrot) ?? available.First();
        PlaceBall(selectedCarrot.transform.position);
    }

    private static void PlaceBall(Vector3 position)
    {
        player.linearVelocity = Vector3.zero;
        player.angularVelocity = Vector3.zero;
        player.position = position;
        player.WakeUp();
        Physics.SyncTransforms();
    }

    private static TMP_Text Label(string name) => UnityEngine.Object.FindObjectsByType<TMP_Text>(
        FindObjectsInactive.Include, FindObjectsSortMode.None).Single(label => label.name == name);

    private static void Press(string name) => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
        .Single(button => button.name == name).onClick.Invoke();

    private static void Next(float seconds)
    {
        stage++;
        nextStep = Time.time + seconds;
    }

    private static void Require(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException($"stage {stage}: {description}");
    }

    private static void Stop(int code, string description)
    {
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= CheckLog;
        SessionState.SetBool(ActiveKey, false);
        Time.timeScale = 1f;
        int saved = SessionState.GetInt(ActiveKey + ".Best", -1);
        if (saved < 0)
            PlayerPrefs.DeleteKey(RecordKey);
        else
            PlayerPrefs.SetInt(RecordKey, saved);
        PlayerPrefs.Save();
        Debug.Log($"HAMSTER_SPRINT_SMOKE_{(code == 0 ? "PASSED" : "FAILED")}: {description}");
        EditorApplication.Exit(code);
    }
}
