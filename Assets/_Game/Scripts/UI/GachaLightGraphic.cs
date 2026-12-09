using UnityEngine;
using UnityEngine.UI;

namespace Houkimajo.UI
{
    /// <summary>Quầng sáng và tia phép dùng chung cho phong ấn và thẻ vật phẩm.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GachaLightGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 32;
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
            var transparent = new Color(color.r, color.g, color.b, 0f);
            var glow = new Color(color.r, color.g, color.b, color.a * 0.38f);

            mesh.AddVert(Vector2.zero, glow, Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                mesh.AddVert(Direction(i * 360f / segments) * radius, transparent, Vector2.zero);
                if (i > 0) mesh.AddTriangle(0, i, i + 1);
            }

            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                int start = mesh.currentVertCount;
                mesh.AddVert(Direction(angle) * radius * 0.23f, glow, Vector2.zero);
                mesh.AddVert(Direction(angle - 2.4f) * radius * 0.56f, color, Vector2.zero);
                mesh.AddVert(Direction(angle) * radius * (i % 3 == 0 ? 1f : 0.79f), transparent, Vector2.zero);
                mesh.AddVert(Direction(angle + 2.4f) * radius * 0.56f, color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }

        private static Vector2 Direction(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
