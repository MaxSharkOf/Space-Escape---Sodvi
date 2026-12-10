using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceEscape.Core
{
    public enum GameState
    {
        Playing,
        Paused,
        GameOver
    }

    /// <summary>
    /// Controla el estado global de la partida, pausas, reinicios y transiciones de escena.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const string TitleSceneName = "TitleScene";
        public const string GameplaySceneName = "GameplayScene";

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public bool IsPlaying => CurrentState == GameState.Playing;
        public bool IsPaused => CurrentState == GameState.Paused;
        public bool IsGameOver => CurrentState == GameState.GameOver;

        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            CurrentState = GameState.Playing;
        }

        private void Start()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.PausePressed += TogglePause;
            }
            AudioManager.Instance?.PlayRandomLevelMusic();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (InputReader.Instance != null)
            {
                InputReader.Instance.PausePressed -= TogglePause;
            }
            Time.timeScale = 1f;
        }

        public void TogglePause()
        {
            if (IsGameOver) return;

            if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        public void PauseGame()
        {
            if (IsGameOver || IsPaused) return;
            CurrentState = GameState.Paused;
            Time.timeScale = 0f;
            AudioManager.Instance?.SetFlightLoop(false);
            OnGameStateChanged?.Invoke(CurrentState);
        }

        public void ResumeGame()
        {
            if (!IsPaused) return;
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            OnGameStateChanged?.Invoke(CurrentState);
        }

        public void TriggerGameOver()
        {
            if (IsGameOver) return;
            CurrentState = GameState.GameOver;
            Time.timeScale = 0f;
            AudioManager.Instance?.SetFlightLoop(false);
            ScoreManager.Instance?.CommitHighScore();
            OnGameStateChanged?.Invoke(CurrentState);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameplaySceneName);
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(TitleSceneName);
        }

        public static void LoadGameplayScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameplaySceneName);
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
