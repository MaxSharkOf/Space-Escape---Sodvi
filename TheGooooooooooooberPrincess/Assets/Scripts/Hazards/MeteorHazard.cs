using UnityEngine;
using SpaceEscape.Core;
using SpaceEscape.Player;

namespace SpaceEscape.Hazards
{
    /// <summary>
    /// Objeto/meteoro que cruza la pantalla dañando a Roober Goober al impacto.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class MeteorHazard : MonoBehaviour
    {
        [SerializeField] private float damage = 30f;
        [SerializeField] private float speed = 9f;
        [SerializeField] private float spinSpeed = 240f;
        [SerializeField] private float despawnX = -14f;

        private bool _launched;

        public void Launch(float customSpeed)
        {
            speed = customSpeed;
            _launched = true;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (!_launched) _launched = true;

            transform.Translate(Vector3.left * (speed * Time.deltaTime), Space.World);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

            if (transform.position.x < despawnX)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                health.TakeDamage(damage);
                Destroy(gameObject);
            }
        }
    }
}
