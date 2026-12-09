using System;

namespace Houkimajo.Progression
{
    /// <summary>Giá trị phần trăm dùng số thập phân, ví dụ 0.03 là 3%.</summary>
    [Serializable]
    public struct StatModifier
    {
        public StatKind stat;
        public float value;
    }
}
