using UnityEngine;

// Movimiento del jugador en el scroll lateral: aceleración, salto con altura variable,
// coyote time, jump buffer, giro del sprite y rebote en las flores trampolín.
// Basado en el PlayerController2D de clase.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    private const float MinMoveInput = 0.01f;

    [Header("Movimiento horizontal")]
    [SerializeField, Min(0f)]
    [Tooltip("Velocidad máxima en unidades por segundo (1 unidad = 1 tile de 16 px).")]
    private float _maxSpeed = 7f;

    [SerializeField, Min(0f)]
    private float _acceleration = 60f;

    [SerializeField, Min(0f)]
    private float _deceleration = 80f;

    [SerializeField, Range(0f, 1f)]
    [Tooltip("Fracción de la aceleración que se conserva en el aire.")]
    private float _airControl = 0.8f;

    [Header("Salto")]
    [SerializeField, Min(0f)]
    [Tooltip("Velocidad vertical al saltar. Con 15 sube unos 3 tiles.")]
    private float _jumpForce = 15f;

    [SerializeField, Range(0f, 1f)]
    [Tooltip("Al soltar el botón mientras sube, la velocidad se multiplica por este valor.")]
    private float _jumpCutMultiplier = 0.5f;

    [SerializeField, Min(0f)]
    [Tooltip("Segundos en los que aún se puede saltar tras dejar el suelo.")]
    private float _coyoteTime = 0.1f;

    [SerializeField, Min(0f)]
    [Tooltip("Segundos que se recuerda un salto pulsado justo antes de aterrizar.")]
    private float _jumpBufferTime = 0.1f;

    [Header("Gravedad")]
    [SerializeField, Min(0f)]
    private float _gravityScale = 4f;

    [SerializeField, Min(1f)]
    [Tooltip("La caída es más rápida que la subida: el salto se siente menos flotante.")]
    private float _fallGravityMultiplier = 1.6f;

    [SerializeField, Min(0f)]
    private float _maxFallSpeed = 22f;

    [Header("Detección de suelo")]
    [SerializeField]
    private Transform _groundCheck;

    [SerializeField, Min(0f)]
    private float _groundCheckRadius = 0.2f;

    [SerializeField]
    private LayerMask _groundLayer;

    private Rigidbody2D _rigidbody;
    private float _moveInput;
    private bool _isGrounded;
    private bool _isFacingRight = true;
    private bool _isBouncing;
    private bool _isJumping;
    private float _coyoteTimer;
    private float _jumpBufferTimer;

    public float VerticalSpeed => _rigidbody.linearVelocity.y;
    public float HorizontalSpeed => _rigidbody.linearVelocity.x;
    public bool IsGrounded => _isGrounded;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _rigidbody.gravityScale = _gravityScale;
        _rigidbody.freezeRotation = true;
    }

    private void Update()
    {
        ReadInput();
        CheckGround();
        UpdateTimers();
        TryJump();
        UpdateFacing();
    }

    private void FixedUpdate()
    {
        ApplyHorizontalMovement();
        ApplyBetterGravity();
    }

    // Lo llama una flor trampolín cuando el jugador cae sobre ella.
    public void Bounce(float bounceSpeed)
    {
        _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, bounceSpeed);
        _isBouncing = true;
        _isJumping = true;
        _coyoteTimer = 0f;
        _jumpBufferTimer = 0f;
    }

    // ---------- Entrada ----------
    // Usa el Input Manager clásico (Horizontal y Jump), como en clase.
    private void ReadInput()
    {
        _moveInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetButtonDown("Jump"))
        {
            _jumpBufferTimer = _jumpBufferTime;
        }

        // Salto de altura variable: solo se recorta mientras sube y no en un rebote.
        bool isRising = _rigidbody.linearVelocity.y > 0f;
        if (Input.GetButtonUp("Jump") && isRising && !_isBouncing)
        {
            _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x,
                                                    _rigidbody.linearVelocity.y * _jumpCutMultiplier);
        }
    }

    // ---------- Suelo y temporizadores ----------
    private void CheckGround()
    {
        bool isTouchingGround = Physics2D.OverlapCircle(_groundCheck.position, _groundCheckRadius, _groundLayer) != null;

        // Mientras sube por un salto o un rebote no cuenta como suelo (por ejemplo, al atravesar
        // el lomo del dragón desde abajo). Subir andando por una cuesta sí cuenta como suelo.
        _isGrounded = isTouchingGround && !_isJumping;
    }

    private void UpdateTimers()
    {
        if (_isGrounded)
        {
            _coyoteTimer = _coyoteTime;
        }
        else
        {
            _coyoteTimer -= Time.deltaTime;
        }

        _jumpBufferTimer -= Time.deltaTime;
    }

    // ---------- Salto ----------
    private void TryJump()
    {
        if (_jumpBufferTimer <= 0f || _coyoteTimer <= 0f)
        {
            return;
        }

        _rigidbody.gravityScale = _gravityScale;
        _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, _jumpForce);
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
        _isBouncing = false;
        _isJumping = true;
    }

    // ---------- Movimiento horizontal ----------
    private void ApplyHorizontalMovement()
    {
        float targetSpeed = _moveInput * _maxSpeed;
        float rate = Mathf.Abs(targetSpeed) > MinMoveInput ? _acceleration : _deceleration;

        if (!_isGrounded)
        {
            rate *= _airControl;
        }

        float newSpeedX = Mathf.MoveTowards(_rigidbody.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);
        _rigidbody.linearVelocity = new Vector2(newSpeedX, _rigidbody.linearVelocity.y);
    }

    // ---------- Gravedad ----------
    private void ApplyBetterGravity()
    {
        float verticalSpeed = _rigidbody.linearVelocity.y;

        if (verticalSpeed <= 0f)
        {
            _isBouncing = false;
            _isJumping = false;
        }

        // Quieto en el suelo: sin gravedad, para no resbalar por las cuestas (el material no tiene fricción).
        bool isIdleOnGround = _isGrounded && Mathf.Abs(_moveInput) < MinMoveInput && verticalSpeed <= 0f;
        if (isIdleOnGround)
        {
            _rigidbody.gravityScale = 0f;
            _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, 0f);
            return;
        }

        if (verticalSpeed < 0f)
        {
            _rigidbody.gravityScale = _gravityScale * _fallGravityMultiplier;
        }
        else
        {
            _rigidbody.gravityScale = _gravityScale;
        }

        if (verticalSpeed < -_maxFallSpeed)
        {
            _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, -_maxFallSpeed);
        }
    }

    // ---------- Orientación ----------
    private void UpdateFacing()
    {
        if (_moveInput > 0f && !_isFacingRight)
        {
            Flip();
        }
        else if (_moveInput < 0f && _isFacingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        _isFacingRight = !_isFacingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        if (_groundCheck == null)
        {
            return;
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(_groundCheck.position, _groundCheckRadius);
    }
}
