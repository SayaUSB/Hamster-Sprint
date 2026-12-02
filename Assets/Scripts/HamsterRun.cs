using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class HamsterRun : MonoBehaviour
{
    private const string RecordKey = "HamsterSprint.TimeTrial.HighScore.v1";
    public const int StartingSeconds = 300;
    public const int BonusSeconds = 10;
    public const int CarrotsPerMap = 12;

    [SerializeField] private TMP_Text scoreText, mapText, timer, record, title, detail;
    [SerializeField] private GameObject result, bonus;
    [SerializeField] private Button retry, menu;
    [SerializeField] private EnemyMovement guard;
    [SerializeField] private PlayerController player;
    [SerializeField] private TrialArena arena;
    [SerializeField] private AudioSource audioFeedback;

    private double deadline;
    private double bonusUntil;
    private int displayedTenths = -1;
    private bool leaving;
    private static (int Map, int Score, double Seconds)? nextMap;

    public static int BestScore => Mathf.Max(0, PlayerPrefs.GetInt(RecordKey, 0));
    public int MapNumber { get; private set; }
    public int Score { get; private set; }
    public bool Finished { get; private set; }
    public double RemainingSeconds => Finished ? FrozenSeconds : System.Math.Max(0, deadline - Time.timeAsDouble);
    public double FrozenSeconds { get; private set; }

    public void Configure(TMP_Text score, TMP_Text map, TMP_Text clock, TMP_Text best, GameObject timeBonus,
        GameObject panel, TMP_Text heading, TMP_Text summary, Button retryButton, Button menuButton,
        EnemyMovement enemy, PlayerController controller, TrialArena field, AudioSource feedback)
    {
        scoreText = score;
        mapText = map;
        timer = clock;
        record = best;
        bonus = timeBonus;
        result = panel;
        title = heading;
        detail = summary;
        retry = retryButton;
        menu = menuButton;
        guard = enemy;
        player = controller;
        arena = field;
        audioFeedback = feedback;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetProgress() => nextMap = null;

    public static void StartRun()
    {
        nextMap = null;
        SceneManager.LoadScene("Roll-a-Ball");
    }
    public static string BestLabel() => $"BEST {BestScore}";

    private void Start()
    {
        var progress = nextMap ?? (Map: 1, Score: 0, Seconds: (double)StartingSeconds);
        nextMap = null;
        MapNumber = progress.Map;
        Score = progress.Score;
        deadline = Time.timeAsDouble + progress.Seconds;
        retry.onClick.AddListener(Retry);
        menu.onClick.AddListener(ReturnToMenu);
        UpdateScore();
        bonus.SetActive(false);
        record.text = BestLabel();
        ShowTime(RemainingSeconds);
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            ReturnToMenu();
            return;
        }

        if (Finished)
        {
            if (Keyboard.current?.rKey.wasPressedThisFrame == true)
                Retry();
            return;
        }

        double remaining = RemainingSeconds;
        if (remaining <= 0)
        {
            Finish(caught: false);
            return;
        }

        ShowTime(remaining);
        if (bonus.activeSelf && Time.timeAsDouble >= bonusUntil)
            bonus.SetActive(false);

    }

    public void Collect(TrialPickup pickup)
    {
        if (Finished || leaving || !pickup.gameObject.activeSelf)
            return;

        if (RemainingSeconds <= 0)
        {
            Finish(caught: false);
            return;
        }

        pickup.gameObject.SetActive(false);
        if (pickup.AddsTime)
        {
            deadline += BonusSeconds;
            bonusUntil = Time.timeAsDouble + 1.6;
            bonus.SetActive(true);
            ShowTime(RemainingSeconds);
            arena.TookClock();
            PlayFeedback(1.72f);
            return;
        }

        Score++;
        UpdateScore();
        if (Score % CarrotsPerMap == 0)
            AdvanceMap();
        else
            PlayFeedback(1.42f);
    }

    public void Caught() => Finish(caught: RemainingSeconds > 0);

    private void Finish(bool caught)
    {
        if (Finished || leaving)
            return;

        FrozenSeconds = RemainingSeconds;
        Finished = true;
        arena.StopSpawning();
        player.StopMovement();
        guard.StopMovement();
        bonus.SetActive(false);
        ShowTime(FrozenSeconds);

        bool newRecord = Score > BestScore;
        if (newRecord)
        {
            PlayerPrefs.SetInt(RecordKey, Score);
            PlayerPrefs.Save();
        }

        record.text = BestLabel();
        title.text = caught ? "Caught!" : "Time's up!";
        title.color = caught ? new Color32(255, 171, 171, 255) : new Color32(182, 249, 224, 255);
        detail.text = $"SCORE  {Score}\n{(newRecord ? "NEW BEST" : "BEST")}  {BestScore}";
        result.SetActive(true);
        retry.Select();
        PlayFeedback(newRecord ? 1.65f : .65f);
    }

    public void Retry()
    {
        if (leaving)
            return;

        leaving = true;
        StartRun();
    }

    public void ReturnToMenu()
    {
        if (leaving)
            return;

        leaving = true;
        nextMap = null;
        SceneManager.LoadScene("HamsterMenu");
    }

    private void AdvanceMap()
    {
        leaving = true;
        FrozenSeconds = RemainingSeconds;
        nextMap = (MapNumber + 1, Score, FrozenSeconds);
        arena.StopSpawning();
        player.StopMovement();
        guard.StopMovement();
        SceneManager.LoadScene("Roll-a-Ball");
    }

    private void UpdateScore()
    {
        int collectedHere = Score - (MapNumber - 1) * CarrotsPerMap;
        scoreText.text = Score.ToString();
        mapText.text = $"MAP {MapNumber}  /  {collectedHere}/{CarrotsPerMap}";
    }

    private void ShowTime(double seconds)
    {
        int tenths = (int)System.Math.Ceiling(seconds * 10.0);
        if (tenths == displayedTenths)
            return;

        displayedTenths = tenths;
        timer.text = $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
        timer.color = seconds <= 10 ? new Color32(255, 153, 153, 255) : Color.white;
    }

    private void PlayFeedback(float pitch)
    {
        audioFeedback.pitch = pitch;
        audioFeedback.PlayOneShot(audioFeedback.clip);
    }
}
