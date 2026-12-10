using UnityEngine;
using SpaceEscape.Player;

namespace SpaceEscape.Hazards
{
    /// <summary>
    /// Barreras/rocas sólidas que bloquean el paso del jugador y causan daño al impactar.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ObstacleHazard : MonoBehaviour
    {
        [SerializeField] private float contactDamage = 25f;
        [SerializeField] private Vector2 knockbackForce = new Vector2(-3.5f, 2f);
        [SerializeField] private bool isSolidWall = true;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!isSolidWall) return;
            HandleHit(collision.collider);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isSolidWall) return;
            HandleHit(other);
        }

        private void HandleHit(Collider2D col)
        {
            PlayerHealth health = col.GetComponentInParent<PlayerHealth>();
            if (health == null) return;

            health.TakeDamage(contactDamage);

            PlayerController controller = col.GetComponentInParent<PlayerController>();
            if (controller != null && knockbackForce.sqrMagnitude > 0.01f)
            {
                controller.ApplyKnockback(knockbackForce);
            }
        }
    }
}
