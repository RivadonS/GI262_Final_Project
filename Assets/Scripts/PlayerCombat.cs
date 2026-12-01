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

    [Header("Combat Inputs")]
    public InputAction attackAction;

    // 💡 จุดต่อยอดสำหรับ Skill System ในขั้นถัดไป (เช่น SkillTree / ปุ่มกดสกิล 1, 2)

    private PlayerStats playerStats;

    private void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
    }

    private void OnEnable() => attackAction.Enable();
    private void OnDisable() => attackAction.Disable();

    private void Update()
    {
        if (PauseMenu.GameIsPaused) return;

        attackTimer -= Time.deltaTime;

        bool isClickingUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (attackAction.WasPressedThisFrame() && attackTimer <= 0f && !isClickingUI)
        {
            Attack();
        }
    }

    private void Attack()
    {
        attackTimer = attackCooldown;
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayer);

        foreach (Collider2D enemyCollider in hitEnemies)
        {
            Enemy enemyScript = enemyCollider.GetComponent<Enemy>();
            if (enemyScript != null)
            {
                enemyScript.TakeDamage(playerStats.GetAttackDamage());
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRange);
        }
    }
}