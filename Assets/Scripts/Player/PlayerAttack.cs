using UnityEngine;
using UnityEngine.InputSystem;

namespace OniWake
{
    // Resolve a lethal hit before EnemyChase applies contact damage in LateUpdate.
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float range = 2f;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField, Min(0f)] private float cooldown = 0.5f;

        private InputAction attack;
        private EnemyHealth enemy;
        private float readyAt;

        private void Start()
        {
            attack = InputSystem.actions.FindAction("Player/Attack", true);
            attack.Enable();
            // Arena has a single enemy for this prototype.
            enemy = FindAnyObjectByType<EnemyHealth>();
        }

        private void LateUpdate()
        {
            if (!attack.WasPressedThisFrame() || Time.time < readyAt ||
                enemy == null || !enemy.isActiveAndEnabled)
                return;

            readyAt = Time.time + cooldown;
            Vector2 offset = enemy.transform.position - transform.position;
            if (offset.sqrMagnitude <= range * range)
                enemy.TakeDamage(damage);
        }
    }
}
