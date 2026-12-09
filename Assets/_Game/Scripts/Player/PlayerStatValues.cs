using Houkimajo.Progression;
using UnityEngine;

namespace Houkimajo.Player
{
    /// <summary>Bản chụp số liệu dùng cho gameplay và phép so sánh khi thử đồ.</summary>
    public struct PlayerStatValues
    {
        private float maxHP;
        private float moveSpeed;
        private float bulletDamage;
        private float baseBulletDamage;

        public int MaxHP => Mathf.Max(1, Mathf.RoundToInt(maxHP));
        public float MaxMP { get; private set; }
        public float Armor { get; private set; }
        public float ManaRegen { get; private set; }
        public float MagicResistance { get; private set; }
        public float FireRatePercent { get; private set; }
        public float SkillDamagePercent { get; private set; }
        public float CooldownReductionPercent { get; private set; }
        public float MoveSpeedPercent { get; private set; }
        public float GrazeRadiusPercent { get; private set; }
        public float UltChargeGainPercent { get; private set; }
        public float MagnetRadiusPercent { get; private set; }
        public float BulletDamagePercent { get; private set; }
        public float MoveSpeed => Mathf.Max(0f, moveSpeed * (1f + MoveSpeedPercent));
        public int BulletDamage => ScaleBulletDamage(bulletDamage);

        public PlayerStatValues(float maxHP, float maxMP, float manaRegen, float moveSpeed, float bulletDamage)
            : this()
        {
            this.maxHP = maxHP;
            MaxMP = maxMP;
            ManaRegen = manaRegen;
            this.moveSpeed = moveSpeed;
            this.bulletDamage = bulletDamage;
            baseBulletDamage = bulletDamage;
        }

        public PlayerStatValues WithModifier(StatKind stat, float amount)
        {
            var values = this;
            switch (stat)
            {
                case StatKind.MaxHP: values.maxHP += amount; break;
                case StatKind.MaxMP: values.MaxMP += amount; break;
                case StatKind.Armor: values.Armor += amount; break;
                case StatKind.ManaRegen: values.ManaRegen += amount; break;
                case StatKind.MagicResistance: values.MagicResistance += amount; break;
                case StatKind.FireRatePercent: values.FireRatePercent += amount; break;
                case StatKind.SkillDamagePercent: values.SkillDamagePercent += amount; break;
                case StatKind.CooldownReductionPercent: values.CooldownReductionPercent += amount; break;
                case StatKind.MoveSpeedPercent: values.MoveSpeedPercent += amount; break;
                case StatKind.GrazeRadiusPercent: values.GrazeRadiusPercent += amount; break;
                case StatKind.UltChargeGainPercent: values.UltChargeGainPercent += amount; break;
                case StatKind.MagnetRadiusPercent: values.MagnetRadiusPercent += amount; break;
                case StatKind.BulletDamage: values.bulletDamage += amount; break;
                case StatKind.BulletDamagePercent: values.BulletDamagePercent += amount; break;
            }
            return values;
        }

        public int BulletDamageForBase(float profileDamage)
        {
            return ScaleBulletDamage(profileDamage + bulletDamage - baseBulletDamage);
        }

        private int ScaleBulletDamage(float damage)
        {
            return Mathf.Max(1, Mathf.RoundToInt(damage * (1f + BulletDamagePercent)));
        }
    }
}
