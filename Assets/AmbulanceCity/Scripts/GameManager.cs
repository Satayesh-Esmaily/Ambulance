using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Intro, Playing, Paused, LevelComplete, GameOver, Victory }

public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    [Header("Level Settings")]
    public int level = 1;
    public float timeLimit = 150;
    public float vitalDrain = 0.8f;
    public float sirenRecharge = 12;

    public GameState State { get; private set; }
    public float TimeLeft { get; private set; }
    public float SirenEnergy { get; private set; }
    public bool SirenOn { get; private set; }
    public Patient Carried { get; private set; }
    public int Saved { get; private set; }
    public int Total { get; private set; }
    public int Score { get; private set; }
    public string Message { get; private set; }
    public string FailReason { get; private set; }
    float messageTime;

    public readonly List<Patient> Waiting = new List<Patient>();
    public CarController Player;
    public Hospital Hospital;

    void Awake()
    {
        I = this;
        Time.timeScale = 1;
        TimeLeft = timeLimit;
        SirenEnergy = 100;
        State = GameState.Intro;
    }

    void Start()
    {
        Waiting.AddRange(FindObjectsOfType<Patient>());
        Total = Waiting.Count;
    }

    public void Say(string text) { Message = text; messageTime = 3; }

    public void BeginPlay() { if (State == GameState.Intro) State = GameState.Playing; }

    void Update()
    {
        if (GameInput.Restart && State != GameState.Intro) Restart();
        if (GameInput.Pause) TogglePause();
        if (GameInput.Confirm && State == GameState.LevelComplete) NextLevel();
        if (State != GameState.Playing) { SirenOn = false; return; }

        TimeLeft -= Time.deltaTime;
        if (messageTime > 0 && (messageTime -= Time.deltaTime) <= 0) Message = "";


        SirenOn = GameInput.Siren && SirenEnergy > 0;
        SirenEnergy = Mathf.Clamp(SirenEnergy + (SirenOn ? -25f : sirenRecharge) * Time.deltaTime, 0, 100);

        if (Carried != null) Carried.vital -= vitalDrain * Carried.SeverityFactor * Time.deltaTime;
        foreach (var p in Waiting) p.vital -= vitalDrain * p.SeverityFactor * 0.35f * Time.deltaTime;

        if (TimeLeft <= 0) Fail("Time is up");
        else if (Carried != null && Carried.vital <= 0) Fail("The patient in the ambulance was lost");
        else if (Waiting.Exists(p => p.vital <= 0)) Fail("A waiting patient was lost");
    }

    public bool PickUp(Patient p)
    {
        if (State != GameState.Playing || Carried != null) return false;
        Carried = p;
        Waiting.Remove(p);
        p.gameObject.SetActive(false);
        Say("Patient on board. Go to the hospital!");
        return true;
    }

    public void Deliver()
    {
        if (State != GameState.Playing || Carried == null) return;
        Saved++;
        Score += 100 + Mathf.RoundToInt(Carried.vital) * 3;
        Carried = null;
        Say("Great job! Patient saved");
        if (Saved < Total) return;
        Score += Mathf.RoundToInt(TimeLeft) * 5;
        State = level >= 3 ? GameState.Victory : GameState.LevelComplete;
    }

    public void Crash(float impact)
    {
        if (State != GameState.Playing || impact < 3) return;
        if (Carried != null) { Carried.vital -= impact * 1.2f; Say("Careful! Crashes hurt the patient"); }
    }

    void Fail(string reason) { FailReason = reason; State = GameState.GameOver; }

    public void TogglePause()
    {
        if (State == GameState.Playing) { State = GameState.Paused; Time.timeScale = 0; }
        else if (State == GameState.Paused) { State = GameState.Playing; Time.timeScale = 1; }
    }

    public void Restart() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
    public void NextLevel() { SceneManager.LoadScene("Level" + (level + 1)); }
    public void PlayAgain() { SceneManager.LoadScene("Level1"); }
}
