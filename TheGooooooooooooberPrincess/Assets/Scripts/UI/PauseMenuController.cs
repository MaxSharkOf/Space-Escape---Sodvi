using UnityEngine;
using UnityEngine.UI;
using SpaceEscape.Core;

namespace SpaceEscape.UI
{
    /// <summary>
    /// Menú de Pausa usando los 5 sprites pixel-art de Menú Pausa:
    /// 0 = Continuar, 1 = Reiniciar, 2 = Controles, 3 = Salir, 4 = Pantalla de Controles.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private Image menuDisplayImage;
        [SerializeField] private Sprite[] pauseOptionSprites; // Menú Pausa1..4
        [SerializeField] private Sprite controlsSprite;       // Menú Pausa5

        private int _selectedIndex;
        private bool _showingControls;

        private void Start()
        {
            if (pauseRoot != null) pauseRoot.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }

            if (InputReader.Instance != null)
            {
                InputReader.Instance.MenuNavigateVertical += HandleNavigate;
                InputReader.Instance.MenuSubmitPressed += HandleSubmit;
                InputReader.Instance.MenuCancelPressed += HandleCancel;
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
                InputReader.Instance.MenuCancelPressed -= HandleCancel;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool show = state == GameState.Paused;
            if (pauseRoot != null) pauseRoot.SetActive(show);

            if (show)
            {
                _selectedIndex = 0;
                _showingControls = false;
                RefreshSprite();
            }
        }

        private void HandleNavigate(int dir)
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused) return;
            if (_showingControls) return;

            _selectedIndex = (_selectedIndex + dir + 4) % 4;
            RefreshSprite();
        }

        private void HandleSubmit()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused) return;

            if (_showingControls)
            {
                _showingControls = false;
                RefreshSprite();
                return;
            }

            switch (_selectedIndex)
            {
                case 0: GameManager.Instance.ResumeGame(); break;
                case 1: GameManager.Instance.RestartGame(); break;
                case 2:
                    _showingControls = true;
                    RefreshSprite();
                    break;
                case 3: GameManager.Instance.ReturnToTitle(); break;
            }
        }

        public void SelectOption(int index)
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused || _showingControls) return;
            _selectedIndex = Mathf.Clamp(index, 0, 3);
            RefreshSprite();
        }

        public void ClickOption(int index)
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused) return;
            if (_showingControls)
            {
                _showingControls = false;
                RefreshSprite();
                return;
            }

            _selectedIndex = Mathf.Clamp(index, 0, 3);
            RefreshSprite();
            HandleSubmit();
        }

        public void CloseControlsPanel()
        {
            if (!_showingControls) return;
            _showingControls = false;
            RefreshSprite();
        }

        public void OnContinueClicked() => ClickOption(0);
        public void OnRestartClicked() => ClickOption(1);
        public void OnControlsClicked() => ClickOption(2);
        public void OnExitClicked() => ClickOption(3);

        private void HandleCancel()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused) return;

            if (_showingControls)
            {
                _showingControls = false;
                RefreshSprite();
            }
        }

        private void RefreshSprite()
        {
            if (menuDisplayImage == null) return;

            if (_showingControls && controlsSprite != null)
            {
                menuDisplayImage.sprite = controlsSprite;
                return;
            }

            if (pauseOptionSprites != null && _selectedIndex < pauseOptionSprites.Length && pauseOptionSprites[_selectedIndex] != null)
            {
                menuDisplayImage.sprite = pauseOptionSprites[_selectedIndex];
            }
        }

        public void ConfigureUI(GameObject root, Image display, Sprite[] options, Sprite controls)
        {
            pauseRoot = root;
            menuDisplayImage = display;
            pauseOptionSprites = options;
            controlsSprite = controls;
        }
    }
}
