using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 8f;
    public float jumpForce = 12f;
    public float dashSpeed = 20f;
    public float dashDuration = 0.2f;
    public float dashStaminaCost = 15f;

    [Header("Ground & Slope Check")]
    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.8f, 0.25f);
    public LayerMask groundLayer;
    public float coyoteTime = 0.12f;
    private float coyoteTimer;

    [Header("Movement Inputs")]
    public InputAction moveAction, jumpAction, dashAction;

    private Rigidbody2D rb;
    private bool canDoubleJump, isDashing;
    private PlayerStats playerStats;

    private bool IsGrounded => Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);
    private Vector2 MoveInput => moveAction.ReadValue<Vector2>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerStats = GetComponent<PlayerStats>();
    }

    private void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
        dashAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();
        dashAction.Disable();
    }

    private void Update()
    {
        if (PauseMenu.GameIsPaused || isDashing) return;

        // 1. ตรวจจับพื้นและ Coyote Time
        if (IsGrounded)
        {
            coyoteTimer = coyoteTime;
            if (rb.linearVelocity.y <= 0.1f) canDoubleJump = true;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        // 2. ระบบกระโดด + Double Jump
        if (jumpAction.WasPressedThisFrame() && (coyoteTimer > 0f || canDoubleJump))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

            if (coyoteTimer > 0f)
                coyoteTimer = 0f;
            else
                canDoubleJump = false;
        }

        // 3. ระบบ Dash
        if (dashAction.WasPressedThisFrame() && playerStats.TryUseStamina(dashStaminaCost))
        {
            StartCoroutine(DashRoutine());
        }

        // 4. หันซ้าย-ขวา
        if (MoveInput.x != 0)
            transform.localScale = new Vector3(Mathf.Sign(MoveInput.x), 1f, 1f);
    }

    private void FixedUpdate()
    {
        if (!isDashing) rb.linearVelocity = new Vector2(MoveInput.x * moveSpeed, rb.linearVelocity.y);
    }

    private IEnumerator DashRoutine()
    {
        isDashing = true;
        float ogGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(Mathf.Sign(transform.localScale.x) * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = ogGravity;
        isDashing = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}