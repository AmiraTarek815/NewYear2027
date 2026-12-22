using System;
using System.Collections.Generic;
using Tao.OpenGl;

namespace NewYear2027
{
    public struct Vec4
    {
        public float X, Y, Z, W;
        public Vec4(float x, float y, float z, float w = 1f) { X = x; Y = y; Z = z; W = w; }
        public static readonly Vec4 One = new Vec4(1f, 1f, 1f, 1f);
    }

    public class Mesh
    {
        public uint Vbo;
        public int VertexCount;
        public int Type;
    }

    static class Shapes
    {
        // Uploads interleaved (x, y, r, g, b, a) vertex data to a GPU VBO
        public static Mesh CreateMesh(float[] vertices, int type)
        {
            uint vbo = GPU.GenerateBuffer(vertices);
            return new Mesh { Vbo = vbo, VertexCount = vertices.Length / 6, Type = type };
        }

        // Rectangle built from 2 Triangles
        public static Mesh CreateRect(float width, float height, Vec4 color)
        {
            float hw = width / 2f, hh = height / 2f;
            return CreateMesh(new[]
            {
                -hw, -hh, color.X, color.Y, color.Z, color.W,
                 hw, -hh, color.X, color.Y, color.Z, color.W,
                 hw,  hh, color.X, color.Y, color.Z, color.W,

                -hw, -hh, color.X, color.Y, color.Z, color.W,
                 hw,  hh, color.X, color.Y, color.Z, color.W,
                -hw,  hh, color.X, color.Y, color.Z, color.W
            }, Gl.GL_TRIANGLES);
        }

        // Single Triangle with base-to-tip color gradient
        public static Mesh CreateTriangle(float width, float height, Vec4 cBase, Vec4 cTip)
        {
            float hw = width / 2f;
            return CreateMesh(new[]
            {
                -hw, 0f,     cBase.X, cBase.Y, cBase.Z, cBase.W,
                 hw, 0f,     cBase.X, cBase.Y, cBase.Z, cBase.W,
                 0f, height, cTip.X,  cTip.Y,  cTip.Z,  cTip.W
            }, Gl.GL_TRIANGLES);
        }

        // Circle (TriangleFan for filled, LineLoop for outline)
        public static Mesh CreateCircle(float radius, int segments, Vec4 cCenter, Vec4 cEdge, bool outline = false) =>
            CreateEllipse(radius, radius, segments, cCenter, cEdge, outline);

        // Ellipse (used for the Hot-Air Balloon dome and center stripe)
        public static Mesh CreateEllipse(float radiusX, float radiusY, int segments, Vec4 cCenter, Vec4 cEdge, bool outline = false)
        {
            var v = new List<float>();
            if (!outline)
                v.AddRange(new[] { 0f, 0f, cCenter.X, cCenter.Y, cCenter.Z, cCenter.W });

            int limit = outline ? segments : segments + 1;
            for (int i = 0; i < limit; i++)
            {
                float angle = (float)(2.0 * Math.PI * i / segments);
                v.AddRange(new[] { radiusX * (float)Math.Cos(angle), radiusY * (float)Math.Sin(angle), cEdge.X, cEdge.Y, cEdge.Z, cEdge.W });
            }
            return CreateMesh(v.ToArray(), outline ? Gl.GL_LINE_LOOP : Gl.GL_TRIANGLE_FAN);
        }

        // Line Segment
        public static Mesh CreateLine(float x1, float y1, float x2, float y2, Vec4 color) =>
            CreateMesh(new[] { x1, y1, color.X, color.Y, color.Z, color.W, x2, y2, color.X, color.Y, color.Z, color.W }, Gl.GL_LINES);

        // 5-Pointed Star (TriangleFan)
        public static Mesh CreateStar(float outerR, float innerR, Vec4 color)
        {
            var v = new List<float> { 0f, 0f, 1f, 1f, 0.8f, 1f };
            for (int i = 0; i <= 10; i++)
            {
                float r = (i % 2 == 0) ? outerR : innerR;
                float angle = (float)(Math.PI / 2.0 + i * 2.0 * Math.PI / 10.0);
                v.AddRange(new[] { r * (float)Math.Cos(angle), r * (float)Math.Sin(angle), color.X, color.Y, color.Z, color.W });
            }
            return CreateMesh(v.ToArray(), Gl.GL_TRIANGLE_FAN);
        }

        // Vector Stroke Text Renderer for "HAPPY NEW YEAR", "2027", and Digital Clock ("11:58", "11:59", "00:00")
        public static Mesh CreateText(string text, float charW, float charH, float spacing, Vec4 color)
        {
            var v = new List<float>();
            void Seg(float x1, float y1, float x2, float y2) =>
                v.AddRange(new[] { x1, y1, color.X, color.Y, color.Z, color.W, x2, y2, color.X, color.Y, color.Z, color.W });

            float startX = -((text.Length - 1) * spacing) / 2f;
            float hw = charW / 2f, hh = charH / 2f;

            for (int i = 0; i < text.Length; i++)
            {
                float cx = startX + i * spacing;
                char c = char.ToUpperInvariant(text[i]);

                switch (c)
                {
                    case ' ': break;
                    case ':':
                        Seg(cx, hh * 0.45f, cx, hh * 0.25f);
                        Seg(cx, -hh * 0.25f, cx, -hh * 0.45f);
                        break;
                    case 'H':
                        Seg(cx - hw, hh, cx - hw, -hh);
                        Seg(cx + hw, hh, cx + hw, -hh);
                        Seg(cx - hw, 0, cx + hw, 0);
                        break;
                    case 'A':
                        Seg(cx - hw, -hh, cx, hh);
                        Seg(cx, hh, cx + hw, -hh);
                        Seg(cx - hw * 0.55f, -hh * 0.15f, cx + hw * 0.55f, -hh * 0.15f);
                        break;
                    case 'P':
                        Seg(cx - hw, -hh, cx - hw, hh);
                        Seg(cx - hw, hh, cx + hw, hh);
                        Seg(cx + hw, hh, cx + hw, 0);
                        Seg(cx + hw, 0, cx - hw, 0);
                        break;
                    case 'Y':
                        Seg(cx - hw, hh, cx, 0);
                        Seg(cx + hw, hh, cx, 0);
                        Seg(cx, 0, cx, -hh);
                        break;
                    case 'N':
                        Seg(cx - hw, -hh, cx - hw, hh);
                        Seg(cx - hw, hh, cx + hw, -hh);
                        Seg(cx + hw, -hh, cx + hw, hh);
                        break;
                    case 'E':
                        Seg(cx - hw, hh, cx - hw, -hh);
                        Seg(cx - hw, hh, cx + hw, hh);
                        Seg(cx - hw, 0, cx + hw * 0.8f, 0);
                        Seg(cx - hw, -hh, cx + hw, -hh);
                        break;
                    case 'W':
                        Seg(cx - hw, hh, cx - hw * 0.5f, -hh);
                        Seg(cx - hw * 0.5f, -hh, cx, 0);
                        Seg(cx, 0, cx + hw * 0.5f, -hh);
                        Seg(cx + hw * 0.5f, -hh, cx + hw, hh);
                        break;
                    case 'R':
                        Seg(cx - hw, -hh, cx - hw, hh);
                        Seg(cx - hw, hh, cx + hw, hh);
                        Seg(cx + hw, hh, cx + hw, 0);
                        Seg(cx + hw, 0, cx - hw, 0);
                        Seg(cx, 0, cx + hw, -hh);
                        break;
                    case '0':
                        Seg(cx - hw, hh, cx + hw, hh); Seg(cx + hw, hh, cx + hw, -hh);
                        Seg(cx + hw, -hh, cx - hw, -hh); Seg(cx - hw, -hh, cx - hw, hh);
                        break;
                    case '1':
                        Seg(cx, hh, cx, -hh);
                        break;
                    case '2':
                        Seg(cx - hw, hh, cx + hw, hh); Seg(cx + hw, hh, cx + hw, 0);
                        Seg(cx + hw, 0, cx - hw, 0); Seg(cx - hw, 0, cx - hw, -hh);
                        Seg(cx - hw, -hh, cx + hw, -hh);
                        break;
                    case '5':
                        Seg(cx + hw, hh, cx - hw, hh); Seg(cx - hw, hh, cx - hw, 0);
                        Seg(cx - hw, 0, cx + hw, 0); Seg(cx + hw, 0, cx + hw, -hh);
                        Seg(cx + hw, -hh, cx - hw, -hh);
                        break;
                    case '7':
                        Seg(cx - hw, hh, cx + hw, hh); Seg(cx + hw, hh, cx - hw * 0.2f, -hh);
                        break;
                    case '8':
                        Seg(cx - hw, hh, cx + hw, hh); Seg(cx + hw, hh, cx + hw, -hh);
                        Seg(cx + hw, -hh, cx - hw, -hh); Seg(cx - hw, -hh, cx - hw, hh);
                        Seg(cx - hw, 0, cx + hw, 0);
                        break;
                    case '9':
                        Seg(cx - hw, hh, cx + hw, hh); Seg(cx + hw, hh, cx + hw, -hh);
                        Seg(cx + hw, -hh, cx - hw, -hh); Seg(cx - hw, hh, cx - hw, 0);
                        Seg(cx - hw, 0, cx + hw, 0);
                        break;
                }
            }
            return CreateMesh(v.ToArray(), Gl.GL_LINES);
        }
    }
}