using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RewardLight : MaskableGraphic
    {
        public bool sparkle;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            int count = sparkle ? 4 : 16;
            for (int i = 0; i < count; i++)
            {
                float angle = 2 * Mathf.PI * i / count;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 normal = new Vector2(-dir.y, dir.x);
                float radius = r.width * .5f;
                float spread = radius * (sparkle ? .16f : .11f);
                int n = mesh.currentVertCount;
                Color clear = new Color(color.r, color.g, color.b, 0);
                mesh.AddVert(r.center, color, Vector2.zero);
                Vector2 side = r.center + dir * (sparkle ? spread : radius);
                mesh.AddVert(side + normal * spread, sparkle ? color : clear, Vector2.zero);
                mesh.AddVert(r.center + dir * radius, sparkle ? color : clear, Vector2.zero);
                mesh.AddVert(side - normal * spread, sparkle ? color : clear, Vector2.zero);
                mesh.AddTriangle(n, n+1, n+2);
                mesh.AddTriangle(n, n+2, n+3);
            }
        }
    }
}
