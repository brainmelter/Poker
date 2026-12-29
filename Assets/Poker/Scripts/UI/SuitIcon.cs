using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VelvetAce
{
    /// <summary>
    /// Draws a crisp vector club, diamond, heart or spade directly into the UGUI mesh.
    /// Suit indices match <see cref="VelvetAce.Suit"/>: 0 clubs, 1 diamonds, 2 hearts, 3 spades.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SuitIcon : MaskableGraphic
    {
        [SerializeField] private int _suit;

        public int Suit
        {
            get => _suit;
            set
            {
                _suit = value;
                SetVerticesDirty();
            }
        }

        public void Configure(int suit, Color tint)
        {
            _suit = suit;
            color = tint;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float size = Mathf.Min(r.width, r.height);
            if (size <= 0.01f) return;

            Color32 c = color;
            switch (_suit)
            {
                case 1:
                    BuildDiamond(vh, size, c);
                    break;
                case 2:
                    BuildHeart(vh, size, c);
                    break;
                case 3:
                    BuildSpade(vh, size, c);
                    break;
                default:
                    BuildClub(vh, size, c);
                    break;
            }
        }

        private static void BuildDiamond(VertexHelper vh, float size, Color32 c)
        {
            Vector2 p0 = new Vector2(0f, 0.5f) * size;
            Vector2 p1 = new Vector2(0.37f, 0f) * size;
            Vector2 p2 = new Vector2(0f, -0.5f) * size;
            Vector2 p3 = new Vector2(-0.37f, 0f) * size;
            AddTri(vh, p0, p1, p2, c);
            AddTri(vh, p0, p2, p3, c);
        }

        private static void BuildHeart(VertexHelper vh, float size, Color32 c)
        {
            const int steps = 44;
            var pts = new List<Vector2>(steps);
            float sx = size * 0.029f;
            float sy = size * 0.027f;
            for (int i = 0; i < steps; i++)
            {
                float t = (i / (float)steps) * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                pts.Add(new Vector2(x * sx, (y + 2.5f) * sy));
            }

            AddFan(vh, new Vector2(0f, size * 0.035f), pts, c);
        }

        private static void BuildSpade(VertexHelper vh, float size, Color32 c)
        {
            const int steps = 44;
            var pts = new List<Vector2>(steps);
            float sx = size * 0.0265f;
            float sy = size * 0.0295f;
            for (int i = 0; i < steps; i++)
            {
                float t = (i / (float)steps) * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                pts.Add(new Vector2(x * sx, (-y - 1f) * sy));
            }

            AddFan(vh, new Vector2(0f, size * 0.02f), pts, c);

            // Flared stem.
            float w = size;
            Vector2 a = new Vector2(-0.045f, -0.18f) * w;
            Vector2 b = new Vector2(0.045f, -0.18f) * w;
            Vector2 d = new Vector2(0.205f, -0.47f) * w;
            Vector2 e = new Vector2(-0.205f, -0.47f) * w;
            AddQuad(vh, a, b, d, e, c);
        }

        private static void BuildClub(VertexHelper vh, float size, Color32 c)
        {
            float w = size;
            AddCircle(vh, new Vector2(0f, 0.20f) * w, 0.235f * w, 22, c);
            AddCircle(vh, new Vector2(-0.215f, -0.075f) * w, 0.235f * w, 22, c);
            AddCircle(vh, new Vector2(0.215f, -0.075f) * w, 0.235f * w, 22, c);

            // Stem connecting the three lobes to a flared base.
            Vector2 a = new Vector2(-0.065f, -0.17f) * w;
            Vector2 b = new Vector2(0.065f, -0.17f) * w;
            Vector2 d = new Vector2(0.195f, -0.47f) * w;
            Vector2 e = new Vector2(-0.195f, -0.47f) * w;
            AddQuad(vh, a, b, d, e, c);
        }

        private static void AddFan(VertexHelper vh, Vector2 center, List<Vector2> rim, Color32 c)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int i = 0; i < rim.Count; i++)
            {
                vh.AddVert(rim[i], c, Vector2.zero);
            }

            for (int i = 0; i < rim.Count; i++)
            {
                int a = start + 1 + i;
                int b = start + 1 + (i + 1) % rim.Count;
                vh.AddTriangle(start, a, b);
            }
        }

        private static void AddCircle(VertexHelper vh, Vector2 center, float radius, int segments, Color32 c)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float ang = (i / (float)segments) * Mathf.PI * 2f;
                vh.AddVert(center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius, c, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
            }
        }

        private static void AddTri(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color32 col)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero);
            vh.AddVert(b, col, Vector2.zero);
            vh.AddVert(c, col, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }

        private static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 col)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero);
            vh.AddVert(b, col, Vector2.zero);
            vh.AddVert(c, col, Vector2.zero);
            vh.AddVert(d, col, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
