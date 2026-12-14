using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace DepthMapConverter;

internal sealed class MainForm : Form
{
    private readonly Button openButton = new() { Text = "Открыть карту", AutoSize = true };
    private readonly Button exportButton = new() { Text = "Экспорт VRML 2.0", AutoSize = true, Enabled = false };
    private readonly Label status = new() { AutoSize = true, Text = "Откройте файл DepthMap_2.dat" };
    private readonly Panel toolbar = new() { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8, 7, 8, 4) };
    private DepthMap? map;
    private IntPtr deviceContext;
    private IntPtr renderingContext;
    private bool glReady;
    private Point? dragStart;
    private double rotationX = 56;
    private double rotationY = -18;
    private double zoom = 1;
    private double depthMin;
    private double depthMax;
    private double depthCenter;

    public MainForm()
    {
        Text = "ЛР №3 — конвертация карты глубины";
        Width = 1100;
        Height = 800;
        MinimumSize = new Size(700, 500);
        BackColor = Color.FromArgb(28, 32, 39);
        DoubleBuffered = false;
        SetStyle(ControlStyles.Opaque, true);

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Color.FromArgb(239, 242, 246) };
        flow.Controls.Add(openButton);
        flow.Controls.Add(exportButton);
        flow.Controls.Add(status);
        status.Margin = new Padding(12, 8, 0, 0);
        toolbar.Controls.Add(flow);
        Controls.Add(toolbar);

        openButton.Click += (_, _) => OpenMap();
        exportButton.Click += (_, _) => ExportMap();
        MouseDown += (_, e) => { if (e.Y > toolbar.Height && e.Button == MouseButtons.Left) dragStart = e.Location; };
        MouseMove += (_, e) =>
        {
            if (dragStart is not Point start || e.Button != MouseButtons.Left) return;
            rotationY += (e.X - start.X) * 0.55;
            rotationX += (e.Y - start.Y) * 0.55;
            dragStart = e.Location;
            Invalidate();
        };
        MouseUp += (_, _) => dragStart = null;
        MouseWheel += (_, e) => { zoom = Math.Clamp(zoom * (e.Delta > 0 ? 1.1 : 0.9), 0.35, 4.0); Invalidate(); };
        Shown += (_, _) => InitializeOpenGl();
        FormClosed += (_, _) => ReleaseOpenGl();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!glReady || deviceContext == IntPtr.Zero) return;
        var viewHeight = Math.Max(1, ClientSize.Height - toolbar.Height);
        NativeGl.glViewport(0, 0, ClientSize.Width, viewHeight);
        NativeGl.glClear(NativeGl.ColorBufferBit | NativeGl.DepthBufferBit);
        NativeGl.glMatrixMode(NativeGl.Projection);
        NativeGl.glLoadIdentity();
        var aspect = Math.Max(0.1, ClientSize.Width / (double)viewHeight);
        const double near = 0.1;
        const double top = 0.0414;
        NativeGl.glFrustum(-top * aspect, top * aspect, -top, top, near, 100);
        NativeGl.glMatrixMode(NativeGl.Modelview);
        NativeGl.glLoadIdentity();
        NativeGl.glTranslated(0, 0, -3.1 / zoom);
        NativeGl.glRotated(rotationX, 1, 0, 0);
        NativeGl.glRotated(rotationY, 0, 1, 0);
        NativeGl.glLightfv(NativeGl.Light0, NativeGl.Position, new float[] { -0.4f, 1.0f, 0.8f, 0.0f });
        if (map is not null) DrawMap(map);
        NativeGl.SwapBuffers(deviceContext);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (glReady) Invalidate();
    }

    private void OpenMap()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Выберите карту глубин варианта 2",
            Filter = "Файлы карт глубин (*.dat)|*.dat|Все файлы (*.*)|*.*",
            FileName = "DepthMap_2.dat"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            map = DepthMap.Load(dialog.FileName);
            var valid = map.Values.Where(v => v != 0).ToArray();
            if (valid.Length == 0) throw new InvalidDataException("В карте нет ненулевых значений глубины.");
            depthMin = valid.Min();
            depthMax = valid.Max();
            depthCenter = valid.Average();
            exportButton.Enabled = true;
            status.Text = $"Загружено: {map.Height} × {map.Width}, точек объекта: {valid.Length:N0}";
            Invalidate();
        }
        catch (Exception ex)
        {
            map = null;
            exportButton.Enabled = false;
            MessageBox.Show(this, ex.Message, "Не удалось открыть карту", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportMap()
    {
        if (map is null) return;
        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить модель в VRML 2.0",
            Filter = "VRML 2.0 (*.vrml)|*.vrml",
            FileName = "DepthMap_2.vrml",
            DefaultExt = "vrml",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            VrmlExporter.Export(map, dialog.FileName);
            status.Text = $"Экспортировано: {Path.GetFileName(dialog.FileName)}";
            MessageBox.Show(this, "Модель сохранена в формате VRML 2.0.", "Экспорт завершён", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка экспорта", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DrawMap(DepthMap data)
    {
        NativeGl.glEnable(NativeGl.Lighting);
        NativeGl.glEnable(NativeGl.Light0);
        NativeGl.glEnable(NativeGl.DepthTest);
        NativeGl.glEnable(NativeGl.Normalize);
        NativeGl.glEnable(NativeGl.ColorMaterial);
        NativeGl.glColorMaterial(NativeGl.FrontAndBack, NativeGl.AmbientAndDiffuse);
        NativeGl.glShadeModel(NativeGl.Smooth);
        NativeGl.glBegin(NativeGl.Triangles);
        for (var row = 0; row < data.Height - 1; row++)
        for (var col = 0; col < data.Width - 1; col++)
        {
            var a = row * data.Width + col;
            var b = (row + 1) * data.Width + col;
            var c = (row + 1) * data.Width + col + 1;
            var d = row * data.Width + col + 1;
            if (data.Values[a] == 0 || data.Values[b] == 0 || data.Values[c] == 0 || data.Values[d] == 0) continue;
            var va = Vertex(row, col, data[a / data.Width, a % data.Width]);
            var vb = Vertex(row + 1, col, data[b / data.Width, b % data.Width]);
            var vc = Vertex(row + 1, col + 1, data[c / data.Width, c % data.Width]);
            var vd = Vertex(row, col + 1, data[d / data.Width, d % data.Width]);
            Triangle(va, vb, vc);
            Triangle(va, vc, vd);
        }
        NativeGl.glEnd();
        NativeGl.glDisable(NativeGl.Lighting);
    }

    private (double X, double Y, double Z, double T) Vertex(int row, int col, double depth)
    {
        var x = (col / (double)(map!.Width - 1) - 0.5) * 1.65;
        var y = (depthCenter - depth) / Math.Max(map.Width, map.Height) * 2.2;
        var z = (0.5 - row / (double)(map.Height - 1)) * 1.25;
        var t = depthMax == depthMin ? 0.5 : (depth - depthMin) / (depthMax - depthMin);
        return (x, y, z, t);
    }

    private static void Triangle((double X, double Y, double Z, double T) a, (double X, double Y, double Z, double T) b, (double X, double Y, double Z, double T) c)
    {
        var ux = b.X - a.X; var uy = b.Y - a.Y; var uz = b.Z - a.Z;
        var vx = c.X - a.X; var vy = c.Y - a.Y; var vz = c.Z - a.Z;
        var nx = uy * vz - uz * vy; var ny = uz * vx - ux * vz; var nz = ux * vy - uy * vx;
        NativeGl.glNormal3d(nx, ny, nz);
        VertexColor(a.T); NativeGl.glVertex3d(a.X, a.Y, a.Z);
        VertexColor(b.T); NativeGl.glVertex3d(b.X, b.Y, b.Z);
        VertexColor(c.T); NativeGl.glVertex3d(c.X, c.Y, c.Z);
    }

    private static void VertexColor(double t)
    {
        // Smooth blue-to-warm depth coloring makes relief easier to read.
        NativeGl.glColor3d(0.12 + 0.75 * t, 0.34 + 0.30 * (1 - Math.Abs(2 * t - 1)), 0.82 - 0.68 * t);
    }

    private void InitializeOpenGl()
    {
        deviceContext = NativeGl.GetDC(Handle);
        var descriptor = new NativeGl.PixelFormatDescriptor
        {
            Size = (ushort)Marshal.SizeOf<NativeGl.PixelFormatDescriptor>(),
            Version = 1,
            Flags = NativeGl.DrawToWindow | NativeGl.SupportOpenGl | NativeGl.DoubleBuffer,
            PixelType = NativeGl.TypeRgba,
            ColorBits = 32,
            DepthBits = 24,
            StencilBits = 8,
            LayerType = NativeGl.MainPlane
        };
        var format = NativeGl.ChoosePixelFormat(deviceContext, ref descriptor);
        if (format == 0 || !NativeGl.SetPixelFormat(deviceContext, format, ref descriptor))
        {
            status.Text = "Не удалось настроить OpenGL.";
            return;
        }
        renderingContext = NativeGl.wglCreateContext(deviceContext);
        if (renderingContext == IntPtr.Zero || !NativeGl.wglMakeCurrent(deviceContext, renderingContext))
        {
            status.Text = "Не удалось создать контекст OpenGL.";
            return;
        }
        NativeGl.glClearColor(0.12f, 0.14f, 0.17f, 1f);
        NativeGl.glEnable(NativeGl.DepthTest);
        NativeGl.glEnable(NativeGl.Lighting);
        NativeGl.glEnable(NativeGl.Light0);
        NativeGl.glLightfv(NativeGl.Light0, NativeGl.Ambient, new float[] { 0.35f, 0.35f, 0.35f, 1f });
        NativeGl.glLightfv(NativeGl.Light0, NativeGl.Diffuse, new float[] { 0.85f, 0.85f, 0.85f, 1f });
        glReady = true;
        Invalidate();
    }

    private void ReleaseOpenGl()
    {
        if (renderingContext != IntPtr.Zero)
        {
            NativeGl.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
            NativeGl.wglDeleteContext(renderingContext);
        }
        if (deviceContext != IntPtr.Zero) NativeGl.ReleaseDC(Handle, deviceContext);
    }
}

internal static class NativeGl
{
    internal const uint DrawToWindow = 0x00000004, SupportOpenGl = 0x00000020, DoubleBuffer = 0x00000001;
    internal const byte TypeRgba = 0, MainPlane = 0;
    internal const uint ColorBufferBit = 0x00004000, DepthBufferBit = 0x00000100;
    internal const uint Projection = 0x1701, Modelview = 0x1700;
    internal const uint Lighting = 0x0B50, Light0 = 0x4000, DepthTest = 0x0B71, Normalize = 0x0BA1, ColorMaterial = 0x0B57;
    internal const uint FrontAndBack = 0x0408, AmbientAndDiffuse = 0x1602, Position = 0x1203, Ambient = 0x1200, Diffuse = 0x1201;
    internal const uint Smooth = 0x1D01, Triangles = 0x0004;

    [StructLayout(LayoutKind.Sequential)]
    internal struct PixelFormatDescriptor
    {
        public ushort Size, Version;
        public uint Flags;
        public byte PixelType, ColorBits;
        public byte RedBits, RedShift, GreenBits, GreenShift, BlueBits, BlueShift, AlphaBits, AlphaShift;
        public byte AccumBits, AccumRedBits, AccumGreenBits, AccumBlueBits, AccumAlphaBits;
        public byte DepthBits, StencilBits, AuxBuffers, LayerType, Reserved;
        public uint LayerMask, VisibleMask, DamageMask;
    }

    [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    [DllImport("gdi32.dll", SetLastError = true)] internal static extern int ChoosePixelFormat(IntPtr hdc, ref PixelFormatDescriptor pfd);
    [DllImport("gdi32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool SetPixelFormat(IntPtr hdc, int format, ref PixelFormatDescriptor pfd);
    [DllImport("gdi32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool SwapBuffers(IntPtr hdc);
    [DllImport("opengl32.dll")] internal static extern IntPtr wglCreateContext(IntPtr hdc);
    [DllImport("opengl32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool wglMakeCurrent(IntPtr hdc, IntPtr hglrc);
    [DllImport("opengl32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool wglDeleteContext(IntPtr hglrc);
    [DllImport("opengl32.dll")] internal static extern void glViewport(int x, int y, int width, int height);
    [DllImport("opengl32.dll")] internal static extern void glClear(uint mask);
    [DllImport("opengl32.dll")] internal static extern void glClearColor(float red, float green, float blue, float alpha);
    [DllImport("opengl32.dll")] internal static extern void glEnable(uint cap);
    [DllImport("opengl32.dll")] internal static extern void glDisable(uint cap);
    [DllImport("opengl32.dll")] internal static extern void glMatrixMode(uint mode);
    [DllImport("opengl32.dll")] internal static extern void glLoadIdentity();
    [DllImport("opengl32.dll")] internal static extern void glFrustum(double left, double right, double bottom, double top, double nearVal, double farVal);
    [DllImport("opengl32.dll")] internal static extern void glTranslated(double x, double y, double z);
    [DllImport("opengl32.dll")] internal static extern void glRotated(double angle, double x, double y, double z);
    [DllImport("opengl32.dll")] internal static extern void glBegin(uint mode);
    [DllImport("opengl32.dll")] internal static extern void glEnd();
    [DllImport("opengl32.dll")] internal static extern void glVertex3d(double x, double y, double z);
    [DllImport("opengl32.dll")] internal static extern void glNormal3d(double nx, double ny, double nz);
    [DllImport("opengl32.dll")] internal static extern void glColor3d(double red, double green, double blue);
    [DllImport("opengl32.dll")] internal static extern void glColorMaterial(uint face, uint mode);
    [DllImport("opengl32.dll")] internal static extern void glShadeModel(uint mode);
    [DllImport("opengl32.dll")] internal static extern void glLightfv(uint light, uint pname, float[] parameters);
}
