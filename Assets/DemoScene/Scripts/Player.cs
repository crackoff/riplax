using Riplax;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class Player : MonoBehaviour, IPlayerContext2D
{
    public float moveSpeed = 5f;
    public float jumpForce = 3f;
    public float groundCheckDistance = 0f;
    public LayerMask groundLayer;

    private int _hp = 3;

    [Header("Input")]
    public InputActionReference move;
    public InputActionReference jump;

    private Rigidbody2D _rb;
    private Collider2D _collider;
    private Animator _anim;
    private SpriteRenderer _sr;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        _anim = GetComponent<Animator>();
        _sr = GetComponent<SpriteRenderer>();
    }
    
    private void OnEnable() { move.action.Enable(); jump.action.Enable(); }
    private void OnDisable() { move.action.Disable(); jump.action.Disable(); }

    private void Update()
    {
        var input = move.action.ReadValue<Vector2>();
        _rb.linearVelocity = new Vector2(input.x * moveSpeed, _rb.linearVelocity.y);

        if (_rb.linearVelocity.x != 0) _sr.flipX = _rb.linearVelocity.x < 0;
        
        if (jump.action.triggered && IsGrounded())
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
            _anim.SetTrigger("jump");
        }

        _anim.SetBool("run", Mathf.Abs(_rb.linearVelocity.x) > 0.1f);
    }
    
    private bool IsGrounded()
    {
        var bounds = _collider.bounds;
        var origin = new Vector2(bounds.center.x, bounds.min.y);
        return Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, groundLayer);
    }

    public bool IsDead() => _hp <= 0;

    public Vector3 GetCenter() => _collider.bounds.center;
}