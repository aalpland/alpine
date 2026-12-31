using UnityEngine;
using UnityEngine.SceneManagement;

namespace AlpineSki
{
    public enum GameState { Menu, Countdown, Playing, Paused, Finished }

    /// <summary>Oyun döngüsü: menü, geri sayım, süre, mesafe, bitiş ve yeniden başlatma.</summary>
    public class GameManager : MonoBehaviour
    {
        public SkiController skier;
        public ScoreSystem score;
        public GameState State { get; private set; }
        public float RaceTime { get; private set; }
        public float Distance { get; private set; }
        public float Countdown { get; private set; }
        public float BestTime => PlayerPrefs.GetFloat(Key, 0f);
        public bool Failed { get; private set; }
        public bool OutOfLives { get; private set; }
        public const int MaxLives = 3;
        public int Lives { get; private set; } = MaxLives;
        public bool HasNextLevel => !Failed && LevelDirector.Level < LevelDirector.MaxLevel;
        public bool CanStartFromInput { get; set; } = true;

        static bool skipMenu;
        string Key => "best_level_" + LevelDirector.Level;
        Rigidbody body;
        Vector3 lastPos;

        void OnEnable() { if (skier != null) skier.RockHit += LoseLife; }
        void OnDisable() { if (skier != null) skier.RockHit -= LoseLife; }

        void Start()
        {
            Time.timeScale = 1f;
            Lives = MaxLives;
            OutOfLives = false;
            body = skier.GetComponent<Rigidbody>();
            body.isKinematic = true;
            lastPos = skier.transform.position;
            State = GameState.Menu;
            if (skipMenu) { skipMenu = false; StartRace(); }
        }

        public void LoseLife()
        {
            if (State != GameState.Playing) return;
            Lives = Mathf.Max(0, Lives - 1);
            if (Lives <= 0) { OutOfLives = true; Fail(); }
        }

        public void StartRace()
        {
            if (State != GameState.Menu) return;
            Countdown = 3f;
            State = GameState.Countdown;
        }

        void Update()
        {
            if (State == GameState.Menu && CanStartFromInput && SkiInput.Confirm) StartRace();
            else if (State == GameState.Countdown && (Countdown -= Time.deltaTime) <= 0f)
            {
                State = GameState.Playing;
                body.isKinematic = false;
                body.linearVelocity = Vector3.forward * 3f;
                skier.ControlEnabled = true;
            }
            else if (State == GameState.Playing)
            {
                RaceTime += Time.deltaTime;
                Vector3 delta = skier.transform.position - lastPos;
                delta.y = 0f;
                Distance += delta.magnitude;
            }
            lastPos = skier.transform.position;

            if (SkiInput.Pause) TogglePause();
            if (SkiInput.Restart && State != GameState.Menu) Restart();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) { State = GameState.Paused; Time.timeScale = 0f; }
            else if (State == GameState.Paused) { State = GameState.Playing; Time.timeScale = 1f; }
        }

        public void Finish()
        {
            if (State != GameState.Playing) return;
            State = GameState.Finished;
            skier.ControlEnabled = false;
            skier.ForceBrake = true;
            if (BestTime <= 0f || RaceTime < BestTime) PlayerPrefs.SetFloat(Key, RaceTime);
            LevelDirector.Unlocked = Mathf.Max(LevelDirector.Unlocked, LevelDirector.Level + 1);
            PlayerPrefs.Save();
        }

        /// <summary>Süre dolunca veya can bitince seviye başarısız.</summary>
        public void Fail()
        {
            if (State != GameState.Playing) return;
            Failed = true;
            State = GameState.Finished;
            skier.ControlEnabled = false;
            skier.ForceBrake = true;
        }

        public void Restart() { skipMenu = true; Load(SceneManager.GetActiveScene().buildIndex); }
        public void MainMenu() { skipMenu = false; Load(SceneManager.GetActiveScene().buildIndex); }
        public void NextLevel() { if (HasNextLevel) { LevelDirector.Level++; Restart(); } }

        void Load(int index)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(index);
        }
    }
}
