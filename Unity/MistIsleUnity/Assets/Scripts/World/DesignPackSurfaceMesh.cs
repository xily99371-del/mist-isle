using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Small static mesh batches for playfield paving, cliff faces and water surfaces.</summary>
    internal sealed class DesignPackSurfaceMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();
        internal bool IsEmpty => vertices.Count == 0;

        internal void Rect(Rect rect, Color color)
            => Quad(new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax), color);

        internal void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float startU = 0f, float endU = 1f,
            float startV = 0f, float endV = 1f)
        {
            int first = vertices.Count;
            Add(a, new Vector2(startU, startV), color);
            Add(b, new Vector2(endU, startV), color);
            Add(c, new Vector2(endU, endV), color);
            Add(d, new Vector2(startU, endV), color);
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
        }

        internal void Disc(Vector2 centre, Vector2 radii, Color color)
        {
            const int segments = 48;
            int first = vertices.Count;
            Add(centre, Vector2.one * .5f, color);
            for (int i = 0; i <= segments; ++i)
            {
                float angle = i * Mathf.PI * 2 / segments;
                var radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Add(centre + Vector2.Scale(radial, radii), (radial + Vector2.one) * .5f, color);
                if (i == 0) continue;
                triangles.Add(first); triangles.Add(first + i); triangles.Add(first + i + 1);
            }
        }

        internal Mesh Create(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private void Add(Vector2 point, Vector2 coordinate, Color color)
        {
            vertices.Add(point);
            colors.Add(color);
            uv.Add(coordinate);
        }
    }
}
