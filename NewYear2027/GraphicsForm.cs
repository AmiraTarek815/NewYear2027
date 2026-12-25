using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Tao.OpenGl;

namespace NewYear2027
{
    public partial class GraphicsForm : Form
    {
        Renderer renderer = new Renderer();
        Stopwatch stopwatch = new Stopwatch();
        long lastTicks = 0;

        public GraphicsForm()
        {
            InitializeComponent();
            this.ClientSize = new Size(1280, 720);
            this.Text = "Happy New Year 2027 Celebration (CG-2026)";
            this.KeyPreview = true;

            simpleOpenGlControl1.InitializeContexts();
            renderer.Initialize();

            // Smooth mouse tracking for the balloon & click to launch fireworks
           
            simpleOpenGlControl1.MouseDown += SimpleOpenGlControl1_MouseDown;
            simpleOpenGlControl1.Resize += SimpleOpenGlControl1_Resize;
            this.KeyDown += GraphicsForm_KeyDown;
            this.KeyUp += GraphicsForm_KeyUp;
            simpleOpenGlControl1.KeyDown += GraphicsForm_KeyDown;
            simpleOpenGlControl1.KeyUp += GraphicsForm_KeyUp;

            // Ultra-smooth continuous render loop using Application.Idle
            stopwatch.Start();
            Application.Idle += Application_Idle;
        }

        private void Application_Idle(object sender, EventArgs e)
        {
            while (simpleOpenGlControl1 != null && !simpleOpenGlControl1.IsDisposed && IsApplicationIdle())
            {
                simpleOpenGlControl1.Invalidate();
            }
        }

        [DllImport("user32.dll")]
        private static extern bool PeekMessage(out NativeMessage lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeMessage
        {
            public IntPtr handle;
            public uint msg;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public Point p;
        }

        private bool IsApplicationIdle() => !PeekMessage(out _, IntPtr.Zero, 0, 0, 0);

        private void SimpleOpenGlControl1_Resize(object sender, EventArgs e)
        {
            simpleOpenGlControl1.MakeCurrent();
            Gl.glViewport(0, 0, simpleOpenGlControl1.Width, simpleOpenGlControl1.Height);
        }

        private void simpleOpenGlControl1_Paint(object sender, PaintEventArgs e)
        {
            long now = stopwatch.ElapsedTicks;
            float dt = (float)(now - lastTicks) / Stopwatch.Frequency;
            lastTicks = now;
            if (dt > 0.1f) dt = 0.016f;

            renderer.Update(dt);
            renderer.Draw();
        }

        

        private void SimpleOpenGlControl1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                float glX = (e.X / (float)Math.Max(1, simpleOpenGlControl1.Width)) * 2f - 1f;
                float glY = 1f - (e.Y / (float)Math.Max(1, simpleOpenGlControl1.Height)) * 2f;
                renderer.LaunchFirework(glX, glY);
            }
        }
        private void simpleOpenGlControl1_Load(object sender, EventArgs e)
        {
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down)
            {
                renderer.SetKey(keyData, true);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void GraphicsForm_KeyDown(object sender, KeyEventArgs e) => renderer.SetKey(e.KeyCode, true);
        private void GraphicsForm_KeyUp(object sender, KeyEventArgs e) => renderer.SetKey(e.KeyCode, false);

        private void GraphicsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Application.Idle -= Application_Idle;
            renderer.CleanUp();
        }
    }
}