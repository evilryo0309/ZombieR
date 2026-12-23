using System.Collections.Generic;
using Kit;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieR
{
    /// <summary>
    /// Builds one mesh out of flat faces, so the game needs no model files. Every face takes the ink, the glow and the
    /// limb that are set when it is added.
    /// </summary>
    public sealed class Model
    {
        private readonly List<Vector3> corners = new List<Vector3>(), normals = new List<Vector3>(), pivots = new List<Vector3>();
        private readonly List<Color32> inks = new List<Color32>();
        private readonly List<Vector4> traits = new List<Vector4>();
        private readonly List<int> triangles = new List<int>();
        private Color32 ink;

        /// <summary>1 for something that gives light and shows its own color in the dark.</summary>
        public float Glow { get; set; }
        /// <summary>1 for something so far away that the fog leaves it alone, such as the moon.</summary>
        public float Clear { get; set; }
        /// <summary>Which limb of <see cref="Limbs"/> moves the next faces, and the joint it turns round.</summary>
        public int Limb { get; private set; }
        public Vector3 Joint { get; private set; }
        /// <summary>Where the next faces go.</summary>
        public Matrix4x4 Place { get; set; } = Matrix4x4.identity;

        public Model Use(Ink next, float glow = 0f)
        {
            ink = new Color32(next.R, next.G, next.B, 255);
            Glow = glow;
            return this;
        }

        public Model Move(int limb, Vector3 joint)
        {
            Limb = limb;
            Joint = joint;
            return this;
        }

        /// <summary>A flat face. Its first corner must see every other corner.</summary>
        public void Face(params Vector3[] around)
        {
            var first = corners.Count;
            var normal = Place.MultiplyVector(Upright(around)).normalized;
            foreach (var corner in around)
            {
                corners.Add(Place.MultiplyPoint3x4(corner));
                normals.Add(normal);
                inks.Add(ink);
                traits.Add(new Vector4(Limb, Glow, Clear, 0f));
                pivots.Add(Joint);
            }
            for (var i = 2; i < around.Length; i++)
            {
                triangles.Add(first);
                triangles.Add(first + i - 1);
                triangles.Add(first + i);
            }
        }

        // Two corners can be the same point, at the tip of a cone, so no single corner gives the way a face looks.
        private static Vector3 Upright(Vector3[] around)
        {
            var sum = Vector3.zero;
            for (var i = 2; i < around.Length; i++) sum += Vector3.Cross(around[i - 1] - around[0], around[i] - around[0]);
            // Unity makes a very short vector zero.
            return sum / Mathf.Max(sum.magnitude, 1e-12f);
        }

        /// <param name="top">Size of the top as a share of the bottom.</param>
        public void Box(Vector3 middle, Vector3 size, float top = 1f)
        {
            float x = size.x / 2f, y = size.y / 2f, z = size.z / 2f;
            Vector3 At(float a, float b, float c) => middle + new Vector3(a * x * (b > 0f ? top : 1f), b * y, c * z * (b > 0f ? top : 1f));
            Face(At(-1, -1, -1), At(-1, 1, -1), At(1, 1, -1), At(1, -1, -1));
            Face(At(1, -1, 1), At(1, 1, 1), At(-1, 1, 1), At(-1, -1, 1));
            Face(At(-1, -1, 1), At(-1, 1, 1), At(-1, 1, -1), At(-1, -1, -1));
            Face(At(1, -1, -1), At(1, 1, -1), At(1, 1, 1), At(1, -1, 1));
            Face(At(-1, 1, -1), At(-1, 1, 1), At(1, 1, 1), At(1, 1, -1));
            Face(At(-1, -1, 1), At(-1, -1, -1), At(1, -1, -1), At(1, -1, 1));
        }

        /// <summary>A round post between two points, closed at both ends.</summary>
        public void Tube(Vector3 from, Vector3 to, float fromRadius, float toRadius, int sides)
        {
            var along = Quaternion.FromToRotation(Vector3.up, to - from);
            Vector3 Rim(Vector3 middle, float radius, int side)
            {
                var angle = side * Mathf.PI * 2f / sides;
                return middle + along * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }
            var bottom = new Vector3[sides];
            var top = new Vector3[sides];
            for (var i = 0; i < sides; i++)
            {
                Face(Rim(from, fromRadius, i), Rim(to, toRadius, i), Rim(to, toRadius, i + 1), Rim(from, fromRadius, i + 1));
                top[i] = Rim(to, toRadius, -i);
                bottom[i] = Rim(from, fromRadius, i);
            }
            if (toRadius > 0.02f) Face(top);
            if (fromRadius > 0.02f) Face(bottom);
        }

        /// <summary>A flat ring, or a part of one, that lies in the x and y of <see cref="Place"/>. Angles go clockwise from the top.</summary>
        public void Ring(float inner, float outer, float from = 0f, float to = Mathf.PI * 2f, int sides = 48, float z = 0f)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt(sides * (to - from) / (Mathf.PI * 2f)));
            for (var i = 0; i < steps; i++)
            {
                Vector3 a = Round(Mathf.Lerp(from, to, i / (float)steps), z), b = Round(Mathf.Lerp(from, to, (i + 1f) / steps), z);
                if (inner <= 0f) Face(new Vector3(0f, 0f, z), Reach(a, outer), Reach(b, outer));
                else Face(Reach(a, inner), Reach(a, outer), Reach(b, outer), Reach(b, inner));
            }
        }

        public void Disc(float radius, float z = 0f, int sides = 24) => Ring(0f, radius, 0f, Mathf.PI * 2f, sides, z);

        /// <summary>One short line across a ring.</summary>
        public void TickMark(float angle, float from, float to, float width, float z = 0f)
        {
            Vector3 way = Round(angle, 0f), side = new Vector3(way.y, -way.x, 0f) * (width / 2f), lift = new Vector3(0f, 0f, z);
            Face(way * from - side + lift, way * to - side + lift, way * to + side + lift, way * from + side + lift);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetColors(inks);
            mesh.SetUVs(0, traits);
            mesh.SetUVs(1, pivots);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Vector3 Round(float angle, float z) => new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), z);

        private static Vector3 Reach(Vector3 way, float far) => new Vector3(way.x * far, way.y * far, way.z);
    }
}
