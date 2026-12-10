using UnityEngine;

namespace SpaceEscape.Player
{
    /// <summary>
    /// Sincroniza el Animator de Roober Goober con el estado físico y gestiona el parpadeo de invulnerabilidad.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int HashIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashVelocityY = Animator.StringToHash("VelocityY");
        private static readonly int HashIsGliding = Animator.StringToHash("IsGliding");
        private static readonly int HashIsCrouching = Animator.StringToHash("IsCrouching");

        private Animator _animator;
        private SpriteRenderer _spriteRenderer;
        private PlayerController _controller;
        private PlayerHealth _health;

        [SerializeField] private float blinkFrequency = 18f;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<PlayerHealth>();
        }

        private void Update()
        {
            if (_animator != null && _controller != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetBool(HashIsGrounded, _controller.IsGrounded);
                _animator.SetFloat(HashVelocityY, _controller.VelocityY);
                _animator.SetBool(HashIsGliding, _controller.IsGliding);
                _animator.SetBool(HashIsCrouching, _controller.IsCrouching);
            }

            if (_health != null && _spriteRenderer != null)
            {
                if (_health.IsInvulnerable && !_health.IsDead)
                {
                    float alpha = Mathf.Sin(Time.time * blinkFrequency) > 0f ? 1f : 0.35f;
                    Color c = _spriteRenderer.color;
                    c.a = alpha;
                    _spriteRenderer.color = c;
                }
                else if (_spriteRenderer.color.a < 0.99f)
                {
                    Color c = _spriteRenderer.color;
                    c.a = 1f;
                    _spriteRenderer.color = c;
                }
            }
        }
    }
}
