using System;
using UnityEngine;

namespace SpaceEscape.Core
{
    /// <summary>
    /// Lleva el conteo de distancia recorrida (en metros) y persiste el récord en PlayerPrefs.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        private const string HighScoreKey = "SpaceEscape_HighScore";

        [SerializeField] private float metersPerWorldUnit = 1.5f;

        private float _distanceMeters;
        private int _highScore;

        public int DistanceMeters => Mathf.FloorToInt(_distanceMeters);
        public int HighScore => Mathf.Max(_highScore, DistanceMeters);
        public bool IsNewRecord => DistanceMeters > _highScore;

        public event Action<int, int> OnScoreUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float speed = DifficultyScaler.Instance != null
                ? DifficultyScaler.Instance.CurrentScrollSpeed
                : 5.5f;

            _distanceMeters += speed * metersPerWorldUnit * Time.deltaTime;
            OnScoreUpdated?.Invoke(DistanceMeters, HighScore);
        }

        public void CommitHighScore()
        {
            int current = DistanceMeters;
            if (current > _highScore)
            {
                _highScore = current;
                PlayerPrefs.SetInt(HighScoreKey, _highScore);
                PlayerPrefs.Save();
            }
        }
    }
}
