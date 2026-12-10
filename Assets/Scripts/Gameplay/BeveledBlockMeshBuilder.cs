using System.Collections.Generic;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Generates and updates a 96-vertex chamfered beveled cuboid Mesh in-place with zero runtime allocations
    /// and keeps BoxCollider dimensions synchronized at unit transform scale.
    /// </summary>
    public static class BeveledBlockMeshBuilder
    {
        private const int VertexCount = 96;
        private const int TriIndexCount = 132; // (6 + 12) quads * 6 indices + 8 corner tris * 3 = 18*6 + 24 = 132

        private static readonly int[] SharedTriangles = BuildTriangles();
        private static readonly Vector2[] SharedUVs = BuildUVs();

        public static void ApplyTo(
            MeshFilter meshFilter,
            BoxCollider boxCollider,
            float width,
            float height,
            float depth,
            float bevel,
            ref Mesh reusableMesh,
            Vector3[] vertexBuffer)
        {
            if (meshFilter != null)
            {
                if (reusableMesh == null)
                {
                    reusableMesh = new Mesh
                    {
                        name = "ProceduralBeveledBlock"
                    };
                    reusableMesh.MarkDynamic();
                }

                UpdateMesh(reusableMesh, width, height, depth, bevel, vertexBuffer);
                meshFilter.sharedMesh = reusableMesh;
            }

            if (boxCollider != null)
            {
                boxCollider.center = Vector3.zero;
                boxCollider.size = new Vector3(
                    Mathf.Max(0.01f, width),
                    Mathf.Max(0.01f, height),
                    Mathf.Max(0.01f, depth));
            }
        }

        public static Vector3[] CreateVertexBuffer() => new Vector3[VertexCount];

        public static void UpdateMesh(Mesh mesh, float width, float height, float depth, float bevel, Vector3[] verts)
        {
            if (verts == null || verts.Length != VertexCount)
            {
                verts = new Vector3[VertexCount];
            }

            float w = Mathf.Max(0.01f, width);
            float h = Mathf.Max(0.01f, height);
            float d = Mathf.Max(0.01f, depth);

            float hx = w * 0.5f;
            float hy = h * 0.5f;
            float hz = d * 0.5f;

            float b = Mathf.Min(bevel, hx * 0.35f, hy * 0.35f, hz * 0.35f);
            b = Mathf.Max(0.001f, b);

            float ix = hx - b;
            float iy = hy - b;
            float iz = hz - b;

            int k = 0;

            // 6 Main inner faces
            // +Y Top
            WriteQuad(verts, ref k, new Vector3(-ix, hy, -iz), new Vector3(-ix, hy, iz), new Vector3(ix, hy, iz), new Vector3(ix, hy, -iz));
            // -Y Bottom
            WriteQuad(verts, ref k, new Vector3(-ix, -hy, iz), new Vector3(-ix, -hy, -iz), new Vector3(ix, -hy, -iz), new Vector3(ix, -hy, iz));
            // +Z Front
            WriteQuad(verts, ref k, new Vector3(-ix, -iy, hz), new Vector3(ix, -iy, hz), new Vector3(ix, iy, hz), new Vector3(-ix, iy, hz));
            // -Z Back
            WriteQuad(verts, ref k, new Vector3(ix, -iy, -hz), new Vector3(-ix, -iy, -hz), new Vector3(-ix, iy, -hz), new Vector3(ix, iy, -hz));
            // +X Right
            WriteQuad(verts, ref k, new Vector3(hx, -iy, iz), new Vector3(hx, -iy, -iz), new Vector3(hx, iy, -iz), new Vector3(hx, iy, iz));
            // -X Left
            WriteQuad(verts, ref k, new Vector3(-hx, -iy, -iz), new Vector3(-hx, -iy, iz), new Vector3(-hx, iy, iz), new Vector3(-hx, iy, -iz));

            // Top 4 bevel edges
            WriteQuad(verts, ref k, new Vector3(-ix, hy, iz), new Vector3(-ix, iy, hz), new Vector3(ix, iy, hz), new Vector3(ix, hy, iz));
            WriteQuad(verts, ref k, new Vector3(ix, hy, -iz), new Vector3(ix, iy, -hz), new Vector3(-ix, iy, -hz), new Vector3(-ix, hy, -iz));
            WriteQuad(verts, ref k, new Vector3(ix, hy, iz), new Vector3(hx, iy, iz), new Vector3(hx, iy, -iz), new Vector3(ix, hy, -iz));
            WriteQuad(verts, ref k, new Vector3(-ix, hy, -iz), new Vector3(-hx, iy, -iz), new Vector3(-hx, iy, iz), new Vector3(-ix, hy, iz));

            // Bottom 4 bevel edges
            WriteQuad(verts, ref k, new Vector3(-ix, -iy, hz), new Vector3(-ix, -hy, iz), new Vector3(ix, -hy, iz), new Vector3(ix, -iy, hz));
            WriteQuad(verts, ref k, new Vector3(ix, -iy, -hz), new Vector3(ix, -hy, -iz), new Vector3(-ix, -hy, -iz), new Vector3(-ix, -iy, -hz));
            WriteQuad(verts, ref k, new Vector3(hx, -iy, iz), new Vector3(ix, -hy, iz), new Vector3(ix, -hy, -iz), new Vector3(hx, -iy, -iz));
            WriteQuad(verts, ref k, new Vector3(-hx, -iy, -iz), new Vector3(-ix, -hy, -iz), new Vector3(-ix, -hy, iz), new Vector3(-hx, -iy, iz));

            // Vertical 4 bevel edges
            WriteQuad(verts, ref k, new Vector3(ix, -iy, hz), new Vector3(hx, -iy, iz), new Vector3(hx, iy, iz), new Vector3(ix, iy, hz));
            WriteQuad(verts, ref k, new Vector3(-hx, -iy, iz), new Vector3(-ix, -iy, hz), new Vector3(-ix, iy, hz), new Vector3(-hx, iy, iz));
            WriteQuad(verts, ref k, new Vector3(hx, -iy, -iz), new Vector3(ix, -iy, -hz), new Vector3(ix, iy, -hz), new Vector3(hx, iy, -iz));
            WriteQuad(verts, ref k, new Vector3(-ix, -iy, -hz), new Vector3(-hx, -iy, -iz), new Vector3(-hx, iy, -iz), new Vector3(-ix, iy, -hz));

            // 8 corner bevel triangles
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 pTop = new Vector3(sx * ix, sy * hy, sz * iz);
                        Vector3 pX = new Vector3(sx * hx, sy * iy, sz * iz);
                        Vector3 pZ = new Vector3(sx * ix, sy * iy, sz * hz);
                        if (sx * sy * sz > 0)
                        {
                            WriteTri(verts, ref k, pTop, pZ, pX);
                        }
                        else
                        {
                            WriteTri(verts, ref k, pTop, pX, pZ);
                        }
                    }
                }
            }

            bool firstInit = mesh.vertexCount != VertexCount;
            mesh.SetVertices(verts);
            if (firstInit)
            {
                mesh.SetUVs(0, SharedUVs);
                mesh.SetTriangles(SharedTriangles, 0, false);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static void WriteQuad(Vector3[] verts, ref int index, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            verts[index++] = p0;
            verts[index++] = p1;
            verts[index++] = p2;
            verts[index++] = p3;
        }

        private static void WriteTri(Vector3[] verts, ref int index, Vector3 p0, Vector3 p1, Vector3 p2)
        {
            verts[index++] = p0;
            verts[index++] = p1;
            verts[index++] = p2;
        }

        private static int[] BuildTriangles()
        {
            var tris = new List<int>(TriIndexCount);
            for (int q = 0; q < 18; q++)
            {
                int v = q * 4;
                tris.Add(v);
                tris.Add(v + 1);
                tris.Add(v + 2);
                tris.Add(v);
                tris.Add(v + 2);
                tris.Add(v + 3);
            }

            for (int c = 0; c < 8; c++)
            {
                int v = 72 + c * 3;
                tris.Add(v);
                tris.Add(v + 1);
                tris.Add(v + 2);
            }

            return tris.ToArray();
        }

        private static Vector2[] BuildUVs()
        {
            var uvs = new Vector2[VertexCount];
            int k = 0;

            // Inner 6 faces map inside [0.09..0.91] so T_Block_EdgeGlow keeps face centers clean
            const float i0 = 0.09f;
            const float i1 = 0.91f;
            for (int f = 0; f < 6; f++)
            {
                uvs[k++] = new Vector2(i0, i0);
                uvs[k++] = new Vector2(i1, i0);
                uvs[k++] = new Vector2(i1, i1);
                uvs[k++] = new Vector2(i0, i1);
            }

            // 12 bevel quads map near the bright [0.01..0.04] border of T_Block_EdgeGlow
            const float e0 = 0.01f;
            const float e1 = 0.04f;
            for (int e = 0; e < 12; e++)
            {
                uvs[k++] = new Vector2(e0, e0);
                uvs[k++] = new Vector2(e1, e0);
                uvs[k++] = new Vector2(e1, e1);
                uvs[k++] = new Vector2(e0, e1);
            }

            // 8 corner bevel triangles
            for (int c = 0; c < 8; c++)
            {
                uvs[k++] = new Vector2(0.01f, 0.01f);
                uvs[k++] = new Vector2(0.04f, 0.01f);
                uvs[k++] = new Vector2(0.025f, 0.04f);
            }

            return uvs;
        }
    }
}
