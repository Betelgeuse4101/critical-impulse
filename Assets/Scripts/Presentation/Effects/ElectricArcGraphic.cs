using UnityEngine;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    public sealed class ElectricArcGraphic : MaskableGraphic
    {
        private const int SegmentCount = 16;
        private const float Jitter = 18f;
        private const float GlowWidth = 6f;
        private const float CoreWidth = 1.5f;

        private readonly Vector2[] points = new Vector2[SegmentCount + 1];
        private readonly System.Random flicker = new System.Random();

        public void Draw(Vector2 start, Vector2 end, Color tint)
        {
            Vector2 direction = end - start;
            Vector2 normal = Vector2.Perpendicular(direction).normalized;
            float jitter = Mathf.Min(Jitter, direction.magnitude * 0.1f);
            points[0] = start;
            points[SegmentCount] = end;
            for (int i = 1; i < SegmentCount; i++)
            {
                float offset = ((float)flicker.NextDouble() * 2f - 1f) * jitter;
                points[i] = Vector2.Lerp(start, end, (float)i / SegmentCount) +
                    normal * offset;
            }
            color = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Color glow = color;
            glow.a *= 0.45f;
            for (int i = 0; i < SegmentCount; i++)
                AddSegment(mesh, points[i], points[i + 1], GlowWidth, glow);
            for (int i = 0; i < SegmentCount; i++)
                AddSegment(mesh, points[i], points[i + 1], CoreWidth,
                Color.white);
        }

        private static void AddSegment(VertexHelper mesh, Vector2 from,
            Vector2 to, float width, Color tint)
        {
            Vector2 offset = Vector2.Perpendicular(to - from).normalized * width
                * 0.5f;
            int first = mesh.currentVertCount;
            mesh.AddVert(from - offset, tint, Vector2.zero);
            mesh.AddVert(from + offset, tint, Vector2.zero);
            mesh.AddVert(to + offset, tint, Vector2.zero);
            mesh.AddVert(to - offset, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
