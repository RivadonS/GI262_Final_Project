
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class PlayerCombat : MonoBehaviour
{
    [Header("Melee Attack Settings")]
    public Transform attackPoint;
    public float attackRange = 0.8f;
    public LayerMask enemyLayer;
    public float attackCooldown = 0.5f;

    private float attackTimer = 0f;
    private bool isProcessingAttack = false;

    [Header("Combat Inputs")]
    public InputAction attackAction;

    private PlayerStats playerStats;
    private PlayerController playerController;


    private void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
        playerController = GetComponent<PlayerController>();

        if (playerController == null)
            Debug.LogError("PlayerController not found!");

        if (playerStats == null)
            Debug.LogError("PlayerStats not found!");

        if (attackPoint == null)
            Debug.LogError("AttackPoint is not assigned!");
    }


    private void OnEnable()
    {
        if (attackAction != null)
            attackAction.Enable();
    }


    private void OnDisable()
    {
        if (attackAction != null)
            attackAction.Disable();
    }


    private void Update()
    {
        if (PauseMenu.GameIsPaused)
            return;

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        bool isClickingUI =
            EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject();

        if (attackAction != null &&
            attackAction.WasPressedThisFrame() &&
            attackTimer <= 0f &&
            !isProcessingAttack &&
            !isClickingUI)
        {
            Attack();
        }
    }


    private void Attack()
    {
        if (isProcessingAttack)
            return;

        if (playerController == null || playerStats == null)
            return;

        // ขออนุญาตเริ่มโจมตี
        bool attackStarted = playerController.TryStartAttack();

        if (!attackStarted)
            return;

        // ล็อกทันที ป้องกันการเรียกซ้ำ
        isProcessingAttack = true;
        attackTimer = attackCooldown;

        Debug.Log("PLAYER ATTACK!");

        // ตรวจจับศัตรู
        if (attackPoint != null)
        {
            Collider2D[] hitEnemies =
                Physics2D.OverlapCircleAll(
                    attackPoint.position,
                    attackRange,
                    enemyLayer
                );

            foreach (Collider2D enemyCollider in hitEnemies)
            {
                Enemy enemyScript =
                    enemyCollider.GetComponent<Enemy>();

                if (enemyScript != null)
                {
                    enemyScript.TakeDamage(
                        playerStats.GetAttackDamage()
                    );

                    Debug.Log("ENEMY HIT!");
                }
            }
        }

        StartCoroutine(AttackLockRoutine());
    }


    private IEnumerator AttackLockRoutine()
    {
        yield return new WaitForSeconds(
            playerController.attackDuration
        );

        isProcessingAttack = false;
    }


    private void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                attackPoint.position,
                attackRange
            );
        }
    }
}
