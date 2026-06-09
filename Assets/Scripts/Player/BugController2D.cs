using UnityEngine;

namespace LittleBag.Player
{
    /// <summary>
    /// 2D-контроллер главного героя-жука: бег, прыжок, двойной прыжок ("взмах крылышками"),
    /// прилипание/карабкание по стеблям. Требует Rigidbody2D и BoxCollider2D на объекте.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class BugController2D : MonoBehaviour
    {
        [Header("Движение")]
        [Tooltip("Горизонтальная скорость бега, ед/сек")]
        public float moveSpeed = 6f;

        [Tooltip("Сила прыжка")]
        public float jumpForce = 12f;

        [Tooltip("Сколько прыжков подряд доступно (2 = двойной прыжок)")]
        public int maxJumps = 2;

        [Header("Проверка земли")]
        public Transform groundCheck;
        public float groundCheckRadius = 0.12f;
        public LayerMask groundLayer;

        [Header("Карабканье по стеблям")]
        public LayerMask climbableLayer;
        public float climbSpeed = 4f;

        private Rigidbody2D _rb;
        private int _jumpsLeft;
        private bool _isGrounded;
        private bool _isClimbing;
        private float _gravityScaleCached;
        private float _horizontal;
        private float _vertical;
        private SpriteRenderer _sprite;

        // --- Состояние для аниматора и других систем (только чтение) ---
        public Vector2 Velocity => _rb != null ? _rb.velocity : Vector2.zero;
        public bool IsGrounded => _isGrounded;
        public bool IsClimbing => _isClimbing;
        public bool FacingLeft => _sprite != null && _sprite.flipX;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sprite = GetComponentInChildren<SpriteRenderer>();
            _gravityScaleCached = _rb.gravityScale;
        }

        private void Update()
        {
            _horizontal = Input.GetAxisRaw("Horizontal");
            _vertical = Input.GetAxisRaw("Vertical");

            if (Input.GetButtonDown("Jump") && _jumpsLeft > 0 && !_isClimbing)
            {
                Jump();
            }

            FlipSprite();
        }

        private void FixedUpdate()
        {
            CheckGround();

            if (_isClimbing)
            {
                _rb.gravityScale = 0f;
                _rb.velocity = new Vector2(_horizontal * moveSpeed * 0.6f, _vertical * climbSpeed);
            }
            else
            {
                _rb.gravityScale = _gravityScaleCached;
                _rb.velocity = new Vector2(_horizontal * moveSpeed, _rb.velocity.y);
            }
        }

        private void Jump()
        {
            _rb.velocity = new Vector2(_rb.velocity.x, jumpForce);
            _jumpsLeft--;
        }

        private void CheckGround()
        {
            if (groundCheck == null) return;

            _isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
            if (_isGrounded && _rb.velocity.y <= 0.01f)
            {
                _jumpsLeft = maxJumps;
            }
        }

        private void FlipSprite()
        {
            if (_sprite == null) return;
            if (_horizontal > 0.01f) _sprite.flipX = false;
            else if (_horizontal < -0.01f) _sprite.flipX = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (((1 << other.gameObject.layer) & climbableLayer) != 0)
            {
                _isClimbing = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (((1 << other.gameObject.layer) & climbableLayer) != 0)
            {
                _isClimbing = false;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
