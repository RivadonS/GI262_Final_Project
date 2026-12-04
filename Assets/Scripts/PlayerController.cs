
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

    [Header("Ground Check")]
    public Transform groundCheck;
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.15f);
    public LayerMask groundLayer;
    public float coyoteTime = 0.12f;

    private float coyoteTimer;
    private bool isGrounded;

    [Header("Input Actions")]
    public InputAction moveAction;
    public InputAction jumpAction;
    public InputAction dashAction;

    [Header("Character Visual")]
    public Transform visual;
    public SpriteRenderer spriteRenderer;

    [Header("Animation")]
    public Animator animator;

    [Header("Attack Settings")]
    public float attackDuration = 0.5f;

    private Vector3 originalVisualScale;

    private Rigidbody2D rb;
    private PlayerStats playerStats;

    private bool canDoubleJump;
    private bool isDashing;
    private bool isAttacking;

    private float facingDirection = 1f;

    // Animator Hash
    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int IsGroundedHash =
        Animator.StringToHash("IsGrounded");

    private static readonly int YVelocityHash =
        Animator.StringToHash("YVelocity");

    private static readonly int JumpHash =
        Animator.StringToHash("Jump");

    private static readonly int IsAttackingHash =
        Animator.StringToHash("IsAttacking");


    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerStats = GetComponent<PlayerStats>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (visual == null && animator != null)
            visual = animator.transform;

        if (visual != null)
            originalVisualScale = visual.localScale;

        if (rb == null)
            Debug.LogError("Player Rigidbody2D not found!");

        if (animator == null)
            Debug.LogError("Animator not found!");

        if (groundCheck == null)
            Debug.LogError("GroundCheck is not assigned!");
    }


    private void OnEnable()
    {
        if (moveAction != null) moveAction.Enable();
        if (jumpAction != null) jumpAction.Enable();
        if (dashAction != null) dashAction.Enable();
    }


    private void OnDisable()
    {
        if (moveAction != null) moveAction.Disable();
        if (jumpAction != null) jumpAction.Disable();
        if (dashAction != null) dashAction.Disable();
    }


    private void Update()
    {
        if (PauseMenu.GameIsPaused)
            return;

        if (isDashing)
            return;

        CheckGround();

        // Coyote Time
        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
            canDoubleJump = true;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        // Jump
        if (jumpAction != null &&
            jumpAction.WasPressedThisFrame() &&
            !isAttacking)
        {
            HandleJump();
        }

        // Dash
        if (dashAction != null &&
            dashAction.WasPressedThisFrame() &&
            !isAttacking)
        {
            if (playerStats != null &&
                playerStats.TryUseStamina(dashStaminaCost))
            {
                StartCoroutine(DashRoutine());
                return;
            }
        }

        HandleFlip();
        UpdateAnimation();
    }


    private void CheckGround()
    {
        if (groundCheck == null)
        {
            isGrounded = false;
            return;
        }

        isGrounded = Physics2D.OverlapBox(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        ) != null;
    }


    private void HandleJump()
    {
        if (isGrounded || coyoteTimer > 0f)
        {
            PerformJump();
            coyoteTimer = 0f;
            return;
        }

        if (canDoubleJump)
        {
            PerformJump();
            canDoubleJump = false;
        }
    }


    private void PerformJump()
    {
        if (rb == null)
            return;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            jumpForce
        );

        isGrounded = false;

        if (animator != null)
        {
            animator.ResetTrigger(JumpHash);
            animator.SetTrigger(JumpHash);
        }
    }


    private void FixedUpdate()
    {
        if (rb == null || isDashing)
            return;

        if (isAttacking)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );

            return;
        }

        float inputX = moveAction != null
            ? moveAction.ReadValue<Vector2>().x
            : 0f;

        rb.linearVelocity = new Vector2(
            inputX * moveSpeed,
            rb.linearVelocity.y
        );
    }


    private void HandleFlip()
    {
        if (moveAction == null)
            return;

        float inputX = moveAction.ReadValue<Vector2>().x;

        if (inputX > 0)
        {
            facingDirection = 1f;

            if (spriteRenderer != null)
                spriteRenderer.flipX = false;
        }
        else if (inputX < 0)
        {
            facingDirection = -1f;

            if (spriteRenderer != null)
                spriteRenderer.flipX = true;
        }
    }


    private void UpdateAnimation()
    {
        if (animator == null || rb == null)
            return;

        float speed = isAttacking
            ? 0f
            : Mathf.Abs(rb.linearVelocity.x);

        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetFloat(YVelocityHash, rb.linearVelocity.y);
        animator.SetBool(IsAttackingHash, isAttacking);
    }


    // เรียกจาก PlayerCombat เท่านั้น
    public bool TryStartAttack()
    {
        if (isAttacking || isDashing)
            return false;

        if (PauseMenu.GameIsPaused || animator == null)
            return false;

        StartCoroutine(AttackRoutine());

        return true;
    }


    private IEnumerator AttackRoutine()
    {
        if (isAttacking)
            yield break;

        // ล็อกการโจมตี
        isAttacking = true;

        animator.SetBool(IsAttackingHash, true);

        Debug.Log("ATTACK START");

        // รอ Animation จบ
        yield return new WaitForSeconds(attackDuration);

        // ปลดล็อก
        animator.SetBool(IsAttackingHash, false);

        isAttacking = false;

        Debug.Log("ATTACK END");
    }


    private IEnumerator DashRoutine()
    {
        isDashing = true;

        float originalGravity = rb.gravityScale;

        rb.gravityScale = 0f;

        rb.linearVelocity = new Vector2(
            facingDirection * dashSpeed,
            0f
        );

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = originalGravity;

        isDashing = false;
    }


    private void LateUpdate()
    {
        if (visual != null)
            visual.localScale = originalVisualScale;
    }


    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;

            Gizmos.DrawWireCube(
                groundCheck.position,
                groundCheckSize
            );
        }
    }
}
