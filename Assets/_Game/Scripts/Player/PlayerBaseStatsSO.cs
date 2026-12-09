using UnityEngine;

namespace Houkimajo.Player
{
    /// <summary>Chỉ số gốc được dùng chung khi vào trận và khi xem trước trang bị.</summary>
    [CreateAssetMenu(fileName = "PlayerBaseStats", menuName = "Houkimajo/Player Base Stats")]
    public class PlayerBaseStatsSO : ScriptableObject
    {
        [SerializeField, Min(1f)] private float maxHP = 100f;
        [SerializeField, Min(1f)] private float maxMP = 100f;
        [SerializeField, Min(0f), Tooltip("MP hồi mỗi giây.")] private float manaRegen = 5f;
        [SerializeField, Min(0f), Tooltip("Tốc độ bay thường, đơn vị world mỗi giây.")] private float moveSpeed = 6f;
        [SerializeField, Min(1f)] private float bulletDamage = 10f;

        public PlayerStatValues CreateValues()
        {
            return new PlayerStatValues(maxHP, maxMP, manaRegen, moveSpeed, bulletDamage);
        }
    }
}
