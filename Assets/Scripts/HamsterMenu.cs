using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class HamsterMenu : MonoBehaviour
{
    [SerializeField] private Button trial, quit;
    [SerializeField] private TMP_Text record;
    [SerializeField] private AudioSource audioFeedback;
    private bool leaving;

    public void Configure(Button trialButton, Button quitButton, TMP_Text best, AudioSource feedback)
    {
        trial = trialButton;
        quit = quitButton;
        record = best;
        audioFeedback = feedback;
    }

    private void Start()
    {
        record.text = HamsterRun.BestLabel();
        trial.onClick.AddListener(Begin);
        quit.onClick.AddListener(Application.Quit);
        trial.Select();
    }

    private void Begin()
    {
        if (leaving)
            return;

        leaving = true;
        audioFeedback.Play();
        StartCoroutine(LoadRun());
    }

    private static IEnumerator LoadRun()
    {
        yield return new WaitForSecondsRealtime(.1f);
        HamsterRun.StartRun();
    }
}
