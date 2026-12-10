using UnityEngine;
using UnityEngine.UI;
using SpaceEscape.Core;

namespace SpaceEscape.UI
{
    /// <summary>
    /// Pantalla de Game Over con distancia alcanzada, récord y botones de reinicio / menú principal.
    /// </summary>
    public class GameOverController : MonoBehaviour
    {
        [SerializeField] private GameObject gameOverRoot;
        [SerializeField] private Text finalDistanceText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Text[] optionLabels;

        [SerializeField] private Color normalColor = new Color(0.961f, 0.941f, 0.910f, 1f);
        [SerializeField] private Color selectedColor = new Color(0.976f, 0.631f, 0.106f, 1f);

        private int _selectedIndex;

        private void Start()
        {
            if (gameOverRoot != null) gameOverRoot.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }

            if (InputReader.Instance != null)
            {
                InputReader.Instance.MenuNavigateVertical += HandleNavigate;
                InputReader.Instance.MenuSubmitPressed += HandleSubmit;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }

            if (InputReader.Instance != null)
            {
                InputReader.Instance.MenuNavigateVertical -= HandleNavigate;
                InputReader.Instance.MenuSubmitPressed -= HandleSubmit;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool show = state == GameState.GameOver;
            if (gameOverRoot != null) gameOverRoot.SetActive(show);

            if (show)
            {
                _selectedIndex = 0;
                if (ScoreManager.Instance != null)
                {
                    if (finalDistanceText != null)
                        finalDistanceText.text = $"DISTANCIA: {ScoreManager.Instance.DistanceMeters} m";
                    if (highScoreText != null)
                        highScoreText.text = $"RÉCORD: {ScoreManager.Instance.HighScore} m";
                }
                UpdateVisuals();
            }
        }

        private void HandleNavigate(int dir)
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsGameOver) return;
            if (optionLabels == null || optionLabels.Length == 0) return;

            _selectedIndex = (_selectedIndex + dir + optionLabels.Length) % optionLabels.Length;
            UpdateVisuals();
        }

        private void HandleSubmit()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsGameOver) return;

            if (_selectedIndex == 0)
            {
                OnRetryClicked();
            }
            else
            {
                OnTitleClicked();
            }
        }

        private void UpdateVisuals()
        {
            if (optionLabels == null) return;
            for (int i = 0; i < optionLabels.Length; i++)
            {
                if (optionLabels[i] != null)
                    optionLabels[i].color = (i == _selectedIndex) ? selectedColor : normalColor;
            }
        }

        public void OnRetryClicked()
        {
            GameManager.Instance?.RestartGame();
        }

        public void OnTitleClicked()
        {
            GameManager.Instance?.ReturnToTitle();
        }

        public void ConfigureUI(GameObject root, Text finalDist, Text bestText, Text[] labels)
        {
            gameOverRoot = root;
            finalDistanceText = finalDist;
            highScoreText = bestText;
            optionLabels = labels;
        }
    }
}
