using UnityEngine;
using UnityEngine.UI;
using SpaceEscape.Core;

namespace SpaceEscape.UI
{
    /// <summary>
    /// Controla la pantalla de título (TitleScene): Jugar, Controles y Salir.
    /// Soporta ratón, teclado (WASD/Flechas + Enter/J/Space) y Gamepad.
    /// </summary>
    public class TitleMenuController : MonoBehaviour
    {
        [Header("Botones Principales")]
        [SerializeField] private Text[] optionLabels;
        [SerializeField] private GameObject controlsOverlay;

        [Header("Paleta Caléndula de Medianoche")]
        [SerializeField] private Color normalColor = new Color(0.961f, 0.941f, 0.910f, 1f);     // #F5F0E8
        [SerializeField] private Color selectedColor = new Color(0.976f, 0.631f, 0.106f, 1f);   // #F9A11B

        private int _selectedIndex;
        private bool _showingControls;

        private void Start()
        {
            Time.timeScale = 1f;
            if (controlsOverlay != null) controlsOverlay.SetActive(false);

            AudioManager.Instance?.PlayTitleMusic();
            UpdateSelectionVisuals();

            if (InputReader.Instance != null)
            {
                InputReader.Instance.MenuNavigateVertical += HandleNavigate;
                InputReader.Instance.MenuSubmitPressed += HandleSubmit;
                InputReader.Instance.MenuCancelPressed += HandleCancel;
            }
        }

        private void OnDestroy()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.MenuNavigateVertical -= HandleNavigate;
                InputReader.Instance.MenuSubmitPressed -= HandleSubmit;
                InputReader.Instance.MenuCancelPressed -= HandleCancel;
            }
        }

        private void HandleNavigate(int dir)
        {
            if (_showingControls || optionLabels == null || optionLabels.Length == 0) return;

            _selectedIndex = (_selectedIndex + dir + optionLabels.Length) % optionLabels.Length;
            UpdateSelectionVisuals();
        }

        private void HandleSubmit()
        {
            if (_showingControls)
            {
                CloseControls();
                return;
            }

            switch (_selectedIndex)
            {
                case 0: OnPlayClicked(); break;
                case 1: OnControlsClicked(); break;
                case 2: OnQuitClicked(); break;
            }
        }

        private void HandleCancel()
        {
            if (_showingControls) CloseControls();
        }

        private void UpdateSelectionVisuals()
        {
            if (optionLabels == null) return;
            for (int i = 0; i < optionLabels.Length; i++)
            {
                if (optionLabels[i] == null) continue;
                optionLabels[i].color = (i == _selectedIndex) ? selectedColor : normalColor;
            }
        }

        public void OnPlayClicked()
        {
            GameManager.LoadGameplayScene();
        }

        public void OnControlsClicked()
        {
            _showingControls = true;
            if (controlsOverlay != null) controlsOverlay.SetActive(true);
        }

        public void CloseControls()
        {
            _showingControls = false;
            if (controlsOverlay != null) controlsOverlay.SetActive(false);
        }

        public void OnQuitClicked()
        {
            GameManager.QuitGame();
        }

        public void ConfigureUI(Text[] labels, GameObject controlsPanel)
        {
            optionLabels = labels;
            controlsOverlay = controlsPanel;
        }
    }
}
