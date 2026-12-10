using UnityEngine;
using UnityEngine.UI;

namespace SpaceEscape.UI
{
    /// <summary>
    /// Cicla un arreglo de sprites en un componente UI Image a FPS constantes (usado para el logo animado).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class UISpriteLoop : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 8f;

        private Image _image;
        private float _timer;
        private int _index;

        private void Awake()
        {
            _image = GetComponent<Image>();
            if (frames != null && frames.Length > 0 && _image != null)
            {
                _image.sprite = frames[0];
            }
        }

        private void Update()
        {
            if (_image == null || frames == null || frames.Length <= 1 || framesPerSecond <= 0f) return;

            _timer += Time.unscaledDeltaTime;
            float frameDuration = 1f / framesPerSecond;
            if (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                _index = (_index + 1) % frames.Length;
                _image.sprite = frames[_index];
            }
        }

        public void SetFrames(Sprite[] sprites, float fps = 8f)
        {
            frames = sprites;
            framesPerSecond = fps;
            _index = 0;
            if (_image == null) _image = GetComponent<Image>();
            if (_image != null && frames != null && frames.Length > 0)
            {
                _image.sprite = frames[0];
            }
        }
    }
}
