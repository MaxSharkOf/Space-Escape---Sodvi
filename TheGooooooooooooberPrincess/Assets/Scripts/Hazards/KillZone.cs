using UnityEngine;
using SpaceEscape.Player;

namespace SpaceEscape.Hazards
{
    /// <summary>
    /// Zona de baja instantánea (abismos o borde izquierdo de cámara cuando un muro empuja al jugador).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class KillZone : MonoBehaviour
    {
        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                health.InstantKill();
            }
        }
    }
}
