using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed     = 7f;
    [SerializeField] private float acceleration  = 25f;
    [SerializeField] private float deceleration  = 30f;
    [SerializeField] private float airMultiplier = 0.6f;

    [Header("Jumping")]
    [SerializeField] private float jumpForce         = 14f;
    [SerializeField] private int   maxJumps          = 2;
    [SerializeField] private float coyoteTime        = 0.12f;
    [SerializeField] private float jumpBufferTime    = 0.15f;

    [Header("Feel Tweaks")]
    [SerializeField] private float fallGravityScale  = 3f;
    [SerializeField] private float lowJumpMultiplier = 2f;

    [Header("Ground Detection")]
    [SerializeField] private Transform  groundCheck;
    [SerializeField] private float      groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask  groundLayer;

    [Header("Joystick")]
    [SerializeField] private float stickDeadzone = 0.2f;

    [Header("Sprite")]
    [SerializeField] private bool   flipSpriteOnTurn = true;
    [SerializeField] private Sprite idleSprite;         

    //  Private 
    private Rigidbody2D    _rb;
    private SpriteRenderer _sr;
    private Animator       _animator;                   

    private Vector2 _moveInput;

    public bool Locked { get; set; }
    private float _currentVelX;

    private bool  _isGrounded;
    private int   _jumpsRemaining;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private bool  _jumpHeld;
    private float _defaultGravityScale;

    private static readonly int IsRunning = Animator.StringToHash("isRunning"); // ← NEW

    // Lifecycle 

    private void Awake()
    {
        _rb       = GetComponent<Rigidbody2D>();
        _sr       = GetComponent<SpriteRenderer>();
        _animator = GetComponent<Animator>();          

        _rb.freezeRotation   = true;
        _defaultGravityScale = _rb.gravityScale;
    }

    private void Update()
    {
        if (Locked) return;
        GatherInput();
        UpdateTimers();
        HandleJumpInput();
        UpdateAnimation();                               
    }

    private void FixedUpdate()
    {
        if (Locked) return;
        CheckGround();
        ApplyMovement();
        ApplyGravityFeel();
    }

    // Animation 

    private void UpdateAnimation()
    {
        bool isMoving = Mathf.Abs(_moveInput.x) > 0.01f;

        if (_animator != null)
        {
            _animator.SetBool(IsRunning, isMoving);

            // When transitioning to idle, snap the sprite back to the static one
            if (!isMoving && idleSprite != null)
                _sr.sprite = idleSprite;
        }
    }

    //  Input 

    private void GatherInput()
    {
        float horizontal = 0f;
        bool  jumpPressed = false;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)  horizontal -= 1f;

            if (keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.wKey.wasPressedThisFrame     ||
                keyboard.upArrowKey.wasPressedThisFrame)
                jumpPressed = true;

            if (keyboard.spaceKey.isPressed ||
                keyboard.wKey.isPressed     ||
                keyboard.upArrowKey.isPressed)
                _jumpHeld = true;
            else
                _jumpHeld = false;
        }

        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            float stickX = gamepad.leftStick.ReadValue().x;
            if (Mathf.Abs(stickX) < stickDeadzone) stickX = 0f;
            else stickX = Mathf.Sign(stickX) * ((Mathf.Abs(stickX) - stickDeadzone) / (1f - stickDeadzone));

            if (Mathf.Abs(stickX) < 0.01f)
            {
                float rightX = gamepad.rightStick.ReadValue().x;
                if (Mathf.Abs(rightX) < stickDeadzone) rightX = 0f;
                else rightX = Mathf.Sign(rightX) * ((Mathf.Abs(rightX) - stickDeadzone) / (1f - stickDeadzone));
                stickX = rightX;
            }

            if (gamepad.dpad.right.isPressed) stickX =  1f;
            if (gamepad.dpad.left.isPressed)  stickX = -1f;

            if (Mathf.Abs(stickX) > Mathf.Abs(horizontal)) horizontal = stickX;

            if (gamepad.buttonSouth.wasPressedThisFrame) jumpPressed = true;
            if (gamepad.buttonSouth.isPressed) _jumpHeld = true;
            else if (keyboard == null ||
                    (!keyboard.spaceKey.isPressed &&
                     !keyboard.wKey.isPressed     &&
                     !keyboard.upArrowKey.isPressed))
                _jumpHeld = gamepad.buttonSouth.isPressed;

            if (jumpPressed) BufferJump();
        }

        _moveInput = new Vector2(Mathf.Clamp(horizontal, -1f, 1f), 0f);
        if (jumpPressed) BufferJump();
    }

    //  Timers 

    private void UpdateTimers()
    {
        _coyoteTimer     -= Time.deltaTime;
        _jumpBufferTimer -= Time.deltaTime;
    }

    private void BufferJump() => _jumpBufferTimer = jumpBufferTime;

    //  Ground Check 

    private void CheckGround()
    {
        bool wasGrounded = _isGrounded;

        _isGrounded = groundCheck != null &&
                      Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        if (_isGrounded)
        {
            _jumpsRemaining = maxJumps;
            _coyoteTimer    = coyoteTime;
        }
        else if (wasGrounded)
        {
            if (_jumpsRemaining == maxJumps)
                _jumpsRemaining--;
        }
    }

    //  Jump Logic 

    private void HandleJumpInput()
    {
        bool canJump = _jumpsRemaining > 0 && (_isGrounded || _coyoteTimer > 0f || _jumpsRemaining < maxJumps);
        if (_jumpBufferTimer > 0f && canJump)
        {
            PerformJump();
            _jumpBufferTimer = 0f;
        }
    }

    private void PerformJump()
    {
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
        _jumpsRemaining--;
        _coyoteTimer = 0f;
    }

    // Movement 

    private void ApplyMovement()
    {
        float targetX   = _moveInput.x * moveSpeed;
        float accelRate = _moveInput.x != 0 ? acceleration : deceleration;
        if (!_isGrounded) accelRate *= airMultiplier;

        _currentVelX = Mathf.MoveTowards(_currentVelX, targetX, accelRate * Time.fixedDeltaTime);
        _rb.linearVelocity = new Vector2(_currentVelX, _rb.linearVelocity.y);

        HandleSpriteFlip();
    }

    // Gravity Feel

    private void ApplyGravityFeel()
    {
        if (_rb.linearVelocity.y < 0)
            _rb.gravityScale = fallGravityScale;
        else if (_rb.linearVelocity.y > 0 && !_jumpHeld)
            _rb.gravityScale = _defaultGravityScale * lowJumpMultiplier;
        else
            _rb.gravityScale = _defaultGravityScale;
    }

    // Sprite

    private void HandleSpriteFlip()
    {
        if (!flipSpriteOnTurn || _sr == null) return;
        if (_moveInput.x >  0.01f) _sr.flipX = false;
        if (_moveInput.x < -0.01f) _sr.flipX = true;
    }

    // Gizmos

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }

    // Public API

    public bool    IsGrounded    => _isGrounded;
    public bool    IsMoving      => Mathf.Abs(_moveInput.x) > 0.01f;
    public Vector2 MoveDirection => _moveInput.normalized;
}