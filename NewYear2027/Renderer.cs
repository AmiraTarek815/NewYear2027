using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Tao.OpenGl;

namespace NewYear2027
{
    class Renderer
    {
        Shader _shader;
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly Random _rng = new Random(2027);

        // 1. Background City & Ground
        Mesh _ground, _stars, _unitRect;
        readonly List<(float x, float y, float w, float h, Vec4 color)> _buildings = new List<(float, float, float, float, Vec4)>();
        readonly List<(float x, float y)> _windows = new List<(float, float)>();

        // 2. Central Landmark Clock Tower & Clock
        Mesh _towerBody, _towerTop, _towerRoof, _towerBorder;
        Mesh _clockFace, _clockOuterRing, _clockInnerRing, _clockTicks;
        Mesh _hourHand, _minuteHand, _clockPin;
        Mesh _digitalBox, _text1158, _text1159, _text0000;
        Mesh _happyNewYearBanner, _text2027;

        // 3. Christmas Tree (3 Triangles + Star)
        Mesh _treeTrunk, _treeTriangle, _treeStar;

        // 4. Controllable Hot-Air Balloon (Smooth Mouse & Keyboard Movement)
        Mesh _balloonDome, _balloonStripe, _balloonBasket, _balloonRopes;
        float _balloonX = -4.6f, _balloonY = 1.5f;
        bool _keyLeft, _keyRight, _keyUp, _keyDown;

        // 5. Fireworks (Start automatically ONLY at 12:00 / 00:00)
        Mesh _rocketPoint, _burstLines, _burstPoints;
        readonly List<Firework> _fireworks = new List<Firework>();

        // 6. Confetti (Falling Colored Squares)
        readonly List<(float x, float y, float speed, float angle, Vec4 color)> _confetti = new List<(float, float, float, float, Vec4)>();

        // Animation & Time State
        float _simMinutes = 58.0f; // Starts at 11:58 -> 11:59 -> 00:00
        float _timeSpeed = 0.08f;
        float _time = 0f;
        float _spawnTimer = 0f;

        class Firework
        {
            public float X, Y, TargetY;
            public Vec4 Color;
            public bool Exploded;
            public float Age;
        }

        Mesh Add(Mesh m) { _meshes.Add(m); return m; }

        public void Initialize()
        {
            string projectPath = Directory.GetParent(Environment.CurrentDirectory).Parent.FullName;
            _shader = new Shader(
                projectPath + "\\Shaders\\SimpleVertexShader.vertexshader",
                projectPath + "\\Shaders\\SimpleFragmentShader.fragmentshader");

            Gl.glClearColor(0.04f, 0.05f, 0.14f, 1f);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glEnable(Gl.GL_LINE_SMOOTH);

            BuildScene();
        }

        void BuildScene()
        {
            _unitRect = Add(Shapes.CreateRect(1f, 1f, Vec4.One));
            _ground = Add(Shapes.CreateRect(20f, 1.2f, new Vec4(0.03f, 0.04f, 0.09f, 1f)));

            // Sky Stars (Points)
            var starVerts = new List<float>();
            for (int i = 0; i < 90; i++)
                starVerts.AddRange(new[] { (float)(_rng.NextDouble() * 16 - 8), (float)(_rng.NextDouble() * 4.5 - 0.2), 1f, 1f, 1f, 0.8f });
            _stars = Add(Shapes.CreateMesh(starVerts.ToArray(), Gl.GL_POINTS));

            // City in Background (Rectangles + Yellow Windows)
            float[] bX = { -7.0f, -5.6f, -4.3f, -3.0f, -1.8f, 1.8f, 3.0f, 4.3f, 7.1f };
            float[] bW = { 1.1f, 1.2f, 1.0f, 1.2f, 0.9f, 0.9f, 1.1f, 1.2f, 1.1f };
            float[] bH = { 2.6f, 3.6f, 2.2f, 3.2f, 2.4f, 2.5f, 3.4f, 2.8f, 2.3f };

            for (int i = 0; i < bX.Length; i++)
            {
                float yCenter = -3.9f + bH[i] / 2f;
                _buildings.Add((bX[i], yCenter, bW[i], bH[i], new Vec4(0.08f, 0.11f, 0.22f, 1f)));

                int rows = (int)(bH[i] / 0.45f);
                for (int r = 1; r < rows; r++)
                    for (int c = -1; c <= 1; c += 2)
                        _windows.Add((bX[i] + c * (bW[i] * 0.22f), -3.9f + r * 0.42f));
            }

            // Central Landmark Tower & Big Ornate Clock
            Vec4 gold = new Vec4(1.0f, 0.84f, 0.22f, 1f);
            Vec4 cyan = new Vec4(0.2f, 0.95f, 1.0f, 1f);

            _towerBody = Add(Shapes.CreateRect(1.8f, 4.4f, new Vec4(0.07f, 0.10f, 0.20f, 1f)));
            _towerTop = Add(Shapes.CreateRect(1.3f, 0.8f, new Vec4(0.09f, 0.13f, 0.26f, 1f)));
            _towerRoof = Add(Shapes.CreateTriangle(1.4f, 1.1f, new Vec4(0.09f, 0.13f, 0.26f, 1f), cyan));
            _towerBorder = Add(Shapes.CreateMesh(new[]
            {
                -0.9f, -3.9f, gold.X, gold.Y, gold.Z, 1f,
                 0.9f, -3.9f, gold.X, gold.Y, gold.Z, 1f,
                 0.9f,  0.5f, cyan.X, cyan.Y, cyan.Z, 1f,
                -0.9f,  0.5f, cyan.X, cyan.Y, cyan.Z, 1f
            }, Gl.GL_LINE_LOOP));

            _clockFace = Add(Shapes.CreateCircle(0.72f, 48, new Vec4(0.16f, 0.13f, 0.06f, 1f), new Vec4(0.36f, 0.27f, 0.08f, 1f)));
            _clockOuterRing = Add(Shapes.CreateCircle(0.75f, 60, Vec4.One, gold, outline: true));
            _clockInnerRing = Add(Shapes.CreateCircle(0.65f, 60, Vec4.One, new Vec4(1f, 0.94f, 0.6f, 0.85f), outline: true));
            _clockTicks = Add(Shapes.CreateMesh(BuildClockTicks(0.53f, 0.63f, gold), Gl.GL_LINES));
            _hourHand = Add(Shapes.CreateLine(0f, 0f, 0f, 0.36f, cyan));
            _minuteHand = Add(Shapes.CreateLine(0f, 0f, 0f, 0.54f, gold));
            _clockPin = Add(Shapes.CreateCircle(0.05f, 20, gold, gold));

            // Digital Counter ("11:58" -> "11:59" -> "00:00") & Top "HAPPY NEW YEAR" Banner
            _digitalBox = Add(Shapes.CreateRect(1.35f, 0.45f, new Vec4(0.03f, 0.05f, 0.11f, 1f)));
            _text1158 = Add(Shapes.CreateText("11:58", 0.16f, 0.26f, 0.25f, cyan));
            _text1159 = Add(Shapes.CreateText("11:59", 0.16f, 0.26f, 0.25f, cyan));
            _text0000 = Add(Shapes.CreateText("00:00", 0.16f, 0.26f, 0.25f, gold));
            _happyNewYearBanner = Add(Shapes.CreateText("HAPPY NEW YEAR", 0.22f, 0.34f, 0.34f, gold));
            _text2027 = Add(Shapes.CreateText("2027", 0.18f, 0.28f, 0.28f, cyan));

            // Christmas Tree (3 Stacked Triangles + Star)
            _treeTrunk = Add(Shapes.CreateRect(0.28f, 0.5f, new Vec4(0.42f, 0.25f, 0.10f, 1f)));
            _treeTriangle = Add(Shapes.CreateTriangle(1.6f, 1.1f, new Vec4(0.05f, 0.42f, 0.18f, 1f), new Vec4(0.18f, 0.78f, 0.35f, 1f)));
            _treeStar = Add(Shapes.CreateStar(0.22f, 0.09f, gold));

            // Controllable Hot-Air Balloon (Exact Ellipse Dome + Center Stripe + Basket + Ropes)
            _balloonDome = Add(Shapes.CreateEllipse(0.48f, 0.62f, 36, new Vec4(1.0f, 0.45f, 0.20f, 1f), new Vec4(0.95f, 0.18f, 0.45f, 1f)));
            _balloonStripe = Add(Shapes.CreateEllipse(0.24f, 0.62f, 36, gold, new Vec4(1.0f, 0.75f, 0.15f, 1f)));
            _balloonBasket = Add(Shapes.CreateRect(0.28f, 0.20f, new Vec4(0.50f, 0.30f, 0.12f, 1f)));
            _balloonRopes = Add(Shapes.CreateMesh(new[]
            {
                -0.18f, -0.55f, 0.9f, 0.85f, 0.7f, 1f, -0.11f, -0.75f, 0.9f, 0.85f, 0.7f, 1f,
                 0.18f, -0.55f, 0.9f, 0.85f, 0.7f, 1f,  0.11f, -0.75f, 0.9f, 0.85f, 0.7f, 1f
            }, Gl.GL_LINES));

            // Fireworks (1 Rocket Point -> 28 Lines & Points)
            _rocketPoint = Add(Shapes.CreateMesh(new[] { 0f, 0f, 1f, 1f, 0.8f, 1f }, Gl.GL_POINTS));

            var rayVerts = new List<float>();
            var ptVerts = new List<float>();
            for (int i = 0; i < 28; i++)
            {
                float a = (float)(2.0 * Math.PI * i / 28.0);
                float r = (i % 2 == 0) ? 1.25f : 0.85f;
                rayVerts.AddRange(new[] { 0.05f * (float)Math.Cos(a), 0.05f * (float)Math.Sin(a), 1f, 1f, 1f, 1f });
                rayVerts.AddRange(new[] { r * (float)Math.Cos(a), r * (float)Math.Sin(a), 1f, 1f, 1f, 0.2f });
                ptVerts.AddRange(new[] { r * (float)Math.Cos(a), r * (float)Math.Sin(a), 1f, 1f, 1f, 1f });
            }
            _burstLines = Add(Shapes.CreateMesh(rayVerts.ToArray(), Gl.GL_LINES));
            _burstPoints = Add(Shapes.CreateMesh(ptVerts.ToArray(), Gl.GL_POINTS));

            // Confetti (45 Falling Squares with Random Colors)
            Vec4[] confettiColors = { gold, cyan, new Vec4(1f, 0.25f, 0.65f, 1f), new Vec4(0.3f, 1f, 0.55f, 1f) };
            for (int i = 0; i < 45; i++)
            {
                _confetti.Add((
                    (float)(_rng.NextDouble() * 15 - 7.5),
                    (float)(_rng.NextDouble() * 8 - 3.5),
                    0.7f + (float)_rng.NextDouble() * 0.9f,
                    (float)(_rng.NextDouble() * Math.PI),
                    confettiColors[_rng.Next(confettiColors.Length)]
                ));
            }
        }

        static float[] BuildClockTicks(float rIn, float rOut, Vec4 c)
        {
            var v = new List<float>();
            for (int i = 0; i < 12; i++)
            {
                float a = (float)(2.0 * Math.PI * i / 12.0);
                float inner = (i % 3 == 0) ? rIn * 0.85f : rIn;
                v.AddRange(new[] { inner * (float)Math.Cos(a), inner * (float)Math.Sin(a), c.X, c.Y, c.Z, c.W,
                                   rOut  * (float)Math.Cos(a), rOut  * (float)Math.Sin(a), c.X, c.Y, c.Z, c.W });
            }
            return v.ToArray();
        }

        void LaunchRocket(float targetX, float targetY)
        {
            Vec4[] colors = { new Vec4(1f, 0.85f, 0.2f, 1f), new Vec4(0.2f, 0.95f, 1f, 1f), new Vec4(1f, 0.25f, 0.65f, 1f), new Vec4(0.3f, 1f, 0.55f, 1f) };
            _fireworks.Add(new Firework
            {
                X = targetX,
                Y = -3.5f,
                TargetY = targetY,
                Color = colors[_rng.Next(colors.Length)],
                Exploded = false,
                Age = 0f
            });
        }

        // Direct smooth 1:1 mouse movement for the balloon (zero bouncing)
        public void MoveBalloonToMouse(float glX, float glY)
        {
            int[] vp = new int[4];
            Gl.glGetIntegerv(Gl.GL_VIEWPORT, vp);
            float aspect = vp[2] / (float)Math.Max(1, vp[3]);

            _balloonX = Math.Max(-7.0f, Math.Min(7.0f, glX * (4.5f * aspect)));
            _balloonY = Math.Max(-0.8f, Math.Min(3.2f, glY * 4.5f));
        }

        public void LaunchFirework(float glX, float glY)
        {
            int[] vp = new int[4];
            Gl.glGetIntegerv(Gl.GL_VIEWPORT, vp);
            float aspect = vp[2] / (float)Math.Max(1, vp[3]);
            LaunchRocket(glX * (4.5f * aspect), Math.Max(0.5f, glY * 4.5f));
        }

        public void SetKey(Keys key, bool isDown)
        {
            if (key == Keys.Left || key == Keys.A) _keyLeft = isDown;
            if (key == Keys.Right || key == Keys.D) _keyRight = isDown;
            if (key == Keys.Up || key == Keys.W) _keyUp = isDown;
            if (key == Keys.Down || key == Keys.S) _keyDown = isDown;

            if (isDown && key == Keys.Space)
                LaunchRocket((float)(_rng.NextDouble() * 10 - 5), (float)(_rng.NextDouble() * 2.0 + 1.0));
            if (isDown && key == Keys.R)
                _simMinutes = 58.0f;
        }

        public void Update(float dt)
        {
            _time += dt;

            // Smooth keyboard movement for the balloon (Arrows or WASD)
            float balloonSpeed = 2.4f;
            if (_keyLeft) _balloonX = Math.Max(-7.0f, _balloonX - balloonSpeed * dt);
            if (_keyRight) _balloonX = Math.Min(7.0f, _balloonX + balloonSpeed * dt);
            if (_keyUp) _balloonY = Math.Min(3.2f, _balloonY + balloonSpeed * dt);
            if (_keyDown) _balloonY = Math.Max(-0.8f, _balloonY - balloonSpeed * dt);

            // Advance Clock: 11:58 -> 11:59 -> 00:00 (60.0)
            float prevMin = _simMinutes;
            _simMinutes = Math.Min(60.0f, _simMinutes + _timeSpeed * dt);

            // Auto-burst fireworks ONLY when clock reaches 12:00 (00:00)
            if (prevMin < 60.0f && _simMinutes >= 60.0f)
            {
                for (int i = -2; i <= 2; i++)
                    LaunchRocket(i * 1.8f, 2.0f + Math.Abs(i) * 0.25f);
            }

            if (_simMinutes >= 60.0f)
            {
                _spawnTimer += dt;
                if (_spawnTimer >= 0.55f)
                {
                    _spawnTimer = 0f;
                    LaunchRocket((float)(_rng.NextDouble() * 11 - 5.5), (float)(_rng.NextDouble() * 2.0 + 1.0));
                }
            }

            // Update Fireworks
            for (int i = _fireworks.Count - 1; i >= 0; i--)
            {
                var fw = _fireworks[i];
                if (!fw.Exploded)
                {
                    fw.Y += 5.2f * dt;
                    if (fw.Y >= fw.TargetY) fw.Exploded = true;
                }
                else
                {
                    fw.Age += dt;
                    if (fw.Age > 1.5f) _fireworks.RemoveAt(i);
                }
            }

            // Update Confetti
            for (int i = 0; i < _confetti.Count; i++)
            {
                var c = _confetti[i];
                c.y -= c.speed * dt;
                c.angle += 2.0f * dt;
                if (c.y < -3.9f) c.y = 4.5f;
                _confetti[i] = c;
            }
        }

        public void Draw()
        {
            int[] vp = new int[4];
            Gl.glGetIntegerv(Gl.GL_VIEWPORT, vp);
            float aspect = vp[2] / (float)Math.Max(1, vp[3]);

            Gl.glClear(Gl.GL_COLOR_BUFFER_BIT);
            _shader.UseShader();
            _shader.SetMatrix("uProjection", CreateOrtho(-4.5f * aspect, 4.5f * aspect, -4.5f, 4.5f));

            // 1. Stars & Ground
            Gl.glPointSize(2.2f);
            Draw(_stars, Identity(), Vec4.One);
            Draw(_ground, CreateModel(0f, -4.2f), Vec4.One);

            // 2. Background City Buildings & Glowing Windows
            foreach (var b in _buildings)
                Draw(_unitRect, CreateModel(b.x, b.y, 0f, b.w, b.h), b.color);

            foreach (var w in _windows)
                Draw(_unitRect, CreateModel(w.x, w.y, 0f, 0.14f, 0.18f), new Vec4(1f, 0.88f, 0.35f, 0.9f));

            // 3. Fireworks
            Gl.glPointSize(5.0f);
            Gl.glLineWidth(2.2f);
            foreach (var fw in _fireworks)
            {
                if (!fw.Exploded)
                {
                    Draw(_rocketPoint, CreateModel(fw.X, fw.Y), fw.Color);
                }
                else
                {
                    float scale = 0.25f + fw.Age * 0.75f;
                    float alpha = Math.Max(0f, 1f - fw.Age / 1.5f);
                    Vec4 col = new Vec4(fw.Color.X, fw.Color.Y, fw.Color.Z, alpha);
                    var model = CreateModel(fw.X, fw.Y, fw.Age * 0.4f, scale, scale);
                    Draw(_burstLines, model, col);
                    Draw(_burstPoints, model, col);
                }
            }

            // 4. Central Landmark Clock Tower
            Draw(_towerBody, CreateModel(0f, -1.7f), Vec4.One);
            Draw(_towerTop, CreateModel(0f, 0.9f), Vec4.One);
            Draw(_towerRoof, CreateModel(0f, 1.3f), Vec4.One);
            Draw(_towerBorder, Identity(), Vec4.One);

            // Huge Golden Clock + Rotating Hands
            float clockY = -0.35f;
            Draw(_clockFace, CreateModel(0f, clockY), Vec4.One);
            Draw(_clockOuterRing, CreateModel(0f, clockY), Vec4.One);
            Draw(_clockInnerRing, CreateModel(0f, clockY), Vec4.One);
            Draw(_clockTicks, CreateModel(0f, clockY), Vec4.One);

            float minutesRemaining = 60.0f - _simMinutes;
            float minAngle = (minutesRemaining / 60f) * (float)(2.0 * Math.PI);
            float hourAngle = (minutesRemaining / 720f) * (float)(2.0 * Math.PI);

            Gl.glLineWidth(4.2f);
            Draw(_hourHand, CreateModel(0f, clockY, hourAngle), Vec4.One);
            Gl.glLineWidth(3.0f);
            Draw(_minuteHand, CreateModel(0f, clockY, minAngle), Vec4.One);
            Draw(_clockPin, CreateModel(0f, clockY), Vec4.One);

            // Digital Counter (11:58 -> 11:59 -> 00:00)
            Draw(_digitalBox, CreateModel(0f, -1.55f), Vec4.One);
            Gl.glLineWidth(2.6f);
            Mesh currentCounter = (_simMinutes < 59.0f) ? _text1158 : (_simMinutes < 60.0f ? _text1159 : _text0000);
            Draw(currentCounter, CreateModel(0f, -1.55f), Vec4.One);

            // Top "HAPPY NEW YEAR" (animated pulse) & "2027" (static) Banner
            Gl.glLineWidth(3.2f);
            float pulse = 1f + 0.04f * (float)Math.Sin(_time * 4f);
            Draw(_happyNewYearBanner, CreateModel(0f, 3.85f, 0f, pulse, pulse), Vec4.One);
            Gl.glLineWidth(2.6f);
            Draw(_text2027, CreateModel(0f, 3.30f), Vec4.One);

            // 5. Christmas Tree on the Right
            float treeX = 5.65f;
            Draw(_treeTrunk, CreateModel(treeX, -3.65f), Vec4.One);
            Draw(_treeTriangle, CreateModel(treeX, -3.40f, 0f, 1.15f, 1.05f), Vec4.One);
            Draw(_treeTriangle, CreateModel(treeX, -2.55f, 0f, 0.90f, 0.95f), Vec4.One);
            Draw(_treeTriangle, CreateModel(treeX, -1.75f, 0f, 0.65f, 0.85f), Vec4.One);
            Draw(_treeStar, CreateModel(treeX, -0.75f, _time * 1.2f, pulse, pulse), Vec4.One);

            // 6. Controllable Hot-Air Balloon (Smooth, steady, zero bouncing)
            Gl.glLineWidth(2.0f);
            Draw(_balloonDome, CreateModel(_balloonX, _balloonY), Vec4.One);
            Draw(_balloonStripe, CreateModel(_balloonX, _balloonY), Vec4.One);
            Draw(_balloonRopes, CreateModel(_balloonX, _balloonY), Vec4.One);
            Draw(_balloonBasket, CreateModel(_balloonX, _balloonY - 0.84f), Vec4.One);

            // 7. Falling Confetti
            foreach (var c in _confetti)
                Draw(_unitRect, CreateModel(c.x, c.y, c.angle, 0.09f, 0.09f), c.color);
        }

        static float[] Identity() => new float[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

        static float[] CreateModel(float tx, float ty, float rot = 0f, float sx = 1f, float sy = 1f)
        {
            float c = (float)Math.Cos(rot), s = (float)Math.Sin(rot);
            return new float[] { sx * c, sx * s, 0, 0, -sy * s, sy * c, 0, 0, 0, 0, 1, 0, tx, ty, 0, 1 };
        }

        static float[] CreateOrtho(float l, float r, float b, float t)
        {
            return new float[] {
                2f / (r - l), 0, 0, 0,
                0, 2f / (t - b), 0, 0,
                0, 0, -1f, 0,
                -(r + l) / (r - l), -(t + b) / (t - b), 0, 1f
            };
        }

        void Draw(Mesh mesh, float[] model, Vec4 tint)
        {
            _shader.SetMatrix("uModel", model);
            _shader.SetVector4("uTint", tint.X, tint.Y, tint.Z, tint.W);

            Gl.glBindBuffer(Gl.GL_ARRAY_BUFFER, mesh.Vbo);
            int stride = 6 * sizeof(float);
            Gl.glEnableVertexAttribArray(0);
            Gl.glVertexAttribPointer(0, 2, Gl.GL_FLOAT, Gl.GL_FALSE, stride, IntPtr.Zero);
            Gl.glEnableVertexAttribArray(1);
            Gl.glVertexAttribPointer(1, 4, Gl.GL_FLOAT, Gl.GL_FALSE, stride, (IntPtr)(2 * sizeof(float)));

            Gl.glDrawArrays(mesh.Type, 0, mesh.VertexCount);
            Gl.glDisableVertexAttribArray(0);
            Gl.glDisableVertexAttribArray(1);
        }

        public void CleanUp()
        {
            foreach (var m in _meshes)
            {
                uint[] ids = { m.Vbo };
                Gl.glDeleteBuffers(1, ids);
            }
            _shader.DestroyShader();
        }
    }
}