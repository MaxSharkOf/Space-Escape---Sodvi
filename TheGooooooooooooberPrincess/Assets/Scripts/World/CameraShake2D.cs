using UnityEngine;

namespace SpaceEscape.World
{
    /// <summary>
    /// Efecto ligero de sacudida de cámara 2D (screen shake) para impactos y colisiones.
    /// </summary>
    public class CameraShake2D : MonoBehaviour
    {
        public static CameraShake2D Instance { get; private set; }

        private Vector3 _basePosition;
        private float _shakeTimer;
        private float _shakeMagnitude;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _basePosition = transform.localPosition;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Shake(float duration, float magnitude)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
        }

        private void LateUpdate()
        {
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                Vector2 offset = Random.insideUnitCircle * _shakeMagnitude;
                transform.localPosition = _basePosition + new Vector3(offset.x, offset.y, 0f);
                if (_shakeTimer <= 0f)
                {
                    transform.localPosition = _basePosition;
                    _shakeMagnitude = 0f;
                }
            }
        }
    }
}
