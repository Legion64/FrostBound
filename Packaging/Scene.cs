using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed partial class Launcher
{
    [StructLayout(LayoutKind.Sequential)]
    struct Margins { public int Left, Right, Top, Bottom; }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref Margins margins);

    [DllImport("gdi32.dll")]
    static extern bool GdiFlush();

    [DllImport("dwmapi.dll")]
    static extern int DwmFlush();

    bool firstFrameReady;
    const int DWMWA_TRANSITIONS_FORCEDISABLED = 3;
    const int DWMWA_CLOAK = 13;

    void SetWindowFlag(int attribute, bool enabled)
    {
        int value = enabled ? 1 : 0;
        DwmSetWindowAttribute(Handle, attribute, ref value, sizeof(int));
    }

    void ShowFirstFrame()
    {
        // Finish the initial z-order changes and paint before exposing the surface.
        TopMost = true;
        TopMost = false;
        Refresh();
        GdiFlush();
        DwmFlush();
        firstFrameReady = true;
        SetWindowFlag(DWMWA_CLOAK, false);
        Activate();
        DwmFlush();
        SetWindowFlag(DWMWA_TRANSITIONS_FORCEDISABLED, false);
        frames.Start();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Keep the initial empty surface off the desktop until the controls are painted.
        if (!firstFrameReady)
        {
            SetWindowFlag(DWMWA_TRANSITIONS_FORCEDISABLED, true);
            SetWindowFlag(DWMWA_CLOAK, true);
        }
        // Let Windows draw the shadow around the borderless launcher.
        const int DWMWA_NCRENDERING_POLICY = 2;
        int enabled = 2; // DWMNCRP_ENABLED
        var margins = new Margins { Left = 1, Right = 1, Top = 1, Bottom = 1 };
        if (DwmSetWindowAttribute(Handle, DWMWA_NCRENDERING_POLICY, ref enabled, sizeof(int)) == 0)
            DwmExtendFrameIntoClientArea(Handle, ref margins);
    }

    static readonly Color Ice = Color.FromArgb(121,244,211);
    static readonly Color Ink = Color.FromArgb(8,19,30);
    static readonly Color Mist = Color.FromArgb(177,199,217);
    readonly Timer frames = new Timer { Interval = 32 };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Bitmap scene = new Bitmap(960,540);
    string folder, installedVersion, status;
    bool updateAvailable;
    Bitmap versionRow;
    string cachedVersion;
    bool cachedUpdate;
    int progress = -1;
    FrostButton browse, check, install, play, select, remove;
    Point drag;
    readonly PointF[] flakes = new PointF[125];

    static void SmoothText(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.TextContrast = 4;
    }

    static void Write(Graphics g,string text,float x,float y,float size,Color color,string face="Segoe UI",float width=460)
    {
        using (var font = new Font(face,size,FontStyle.Regular,GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisPath })
            g.DrawString(text ?? "",font,brush,new RectangleF(x,y,width,size*1.7f),format);
    }

    // Rasterize text at 4x once, then reuse the downsampled layer during animation.
    static Bitmap RenderLettering(int width,int height,Action<Graphics> draw)
    {
        const int scale = 4;
        var result = new Bitmap(width,height);
        using (var large = new Bitmap(width*scale,height*scale))
        {
            using (var source = Graphics.FromImage(large))
            {
                source.ScaleTransform(scale,scale);
                SmoothText(source);
                source.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                draw(source);
            }
            using (var target = Graphics.FromImage(result))
            {
                target.InterpolationMode = InterpolationMode.HighQualityBicubic;
                target.PixelOffsetMode = PixelOffsetMode.HighQuality;
                target.DrawImage(large,new Rectangle(0,0,width,height));
            }
        }
        return result;
    }

    void DrawVersionRow(Graphics g)
    {
        float versionX = 0;
        if (installedVersion != null)
        {
            string modLabel = "Mod " + installedVersion;
            Write(g,modLabel,versionX,0,15,Mist,"Segoe UI Semibold");
            using (var font = new Font("Segoe UI Semibold",15,GraphicsUnit.Pixel))
                versionX += g.MeasureString(modLabel,font).Width;
            if (updateAvailable)
            {
                using (var arrow = new Pen(Mist,1.6f))
                {
                    arrow.StartCap = arrow.EndCap = LineCap.Round;
                    arrow.LineJoin = LineJoin.Round;
                    float x = versionX + 8;
                    g.DrawLines(arrow,new[]{new PointF(x-5,10),new PointF(x,5),new PointF(x+5,10)});
                    g.DrawLine(arrow,x,5,x,17);
                    versionX += 16;
                }
            }
            using (var separator = new SolidBrush(Mist))
                g.FillEllipse(separator,versionX+6,9,4,4);
            versionX += 16;
        }
        Write(g,"Launcher v" + Release.Display(Release.LauncherVersion),versionX,0,15,Mist);
    }

    static void DrawWindowCorner(Graphics g)
    {
        // Broken ink edges follow the direction of the painted sky.
        var state = g.Save();
        g.TranslateTransform(891,33);
        g.RotateTransform(-4);
        var rand = new Random(64);
        using (var paint = new SolidBrush(Color.FromArgb(227,8,23,35)))
        {
            g.FillPolygon(paint,new[]{new Point(-59,-10),new Point(-41,-14),new Point(-46,-15),
                new Point(4,-16),new Point(54,-13),new Point(42,-10),new Point(58,-8),
                new Point(51,-3),new Point(56,0),new Point(47,7),new Point(51,10),
                new Point(18,16),new Point(24,13),new Point(-47,16),new Point(-39,12),
                new Point(-57,10),new Point(-46,6),new Point(-61,3),new Point(-51,0),
                new Point(-54,-6),new Point(-45,-9)});
        }
        using (var bristle = new Pen(Ink))
        {
            for (int i=0;i<86;i++)
            {
                float y=rand.Next(-17,18);
                int start=rand.Next(-66,30);
                bristle.Color=Color.FromArgb(rand.Next(38,185),Ink);
                g.DrawLine(bristle,start,y,start+rand.Next(4,36),y-rand.Next(3));
            }
        }
        g.Restore(state);
    }

    void InitializeScene()
    {
        Text = "FrostBound Launcher";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(typeof(Launcher).Assembly.Location);
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = scene.Size;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        BackColor = Ink;
        using (var g = Graphics.FromImage(scene))
        using (var stream = typeof(Launcher).Assembly.GetManifestResourceStream("aurora"))
        using (var art = Image.FromStream(stream))
        using (var shade = new LinearGradientBrush(new Rectangle(0,0,550,540),Color.FromArgb(135,5,14,25),Color.Transparent,0f))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(art,0,0,960,540);
            g.FillRectangle(shade,0,0,550,540);
            SmoothText(g);
            DrawWindowCorner(g);
            using (var logoStream = typeof(Launcher).Assembly.GetManifestResourceStream("logo"))
            using (var logo = Image.FromStream(logoStream))
                g.DrawImage(logo,38,26,408,136);
            g.SmoothingMode = SmoothingMode.None;
            using (var footer = new SolidBrush(Ink)) g.FillRectangle(footer,0,464,960,76);
            using (var divider = new SolidBrush(Color.FromArgb(54,54,54)))
                g.FillRectangle(divider,0,464,scene.Width,1);
        }
        var random = new Random(71);
        for (int i=0;i<flakes.Length;i++) flakes[i] = new PointF(random.Next(960),random.Next(464));
        MouseDown += delegate(object s,MouseEventArgs e) { drag = e.Location; };
        MouseMove += delegate(object s,MouseEventArgs e) {
            if (e.Button == MouseButtons.Left && Capture) Location = new Point(Left+e.X-drag.X,Top+e.Y-drag.Y);
        };
        frames.Tick += delegate {
            if (WindowState == FormWindowState.Minimized) return;
            Invalidate(new Rectangle(0,0,960,464));
            foreach (FrostButton b in Controls) b.Step();
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (Icon != null) Icon.Dispose();
            if (versionRow != null) versionRow.Dispose();
            frames.Dispose();
            scene.Dispose();
        }
        base.Dispose(disposing);
    }

    static void Glow(Graphics g,Rectangle area,Color light)
    {
        using (var path = new GraphicsPath())
        {
            path.AddEllipse(area);
            using (var b = new PathGradientBrush(path))
            {
                b.CenterColor = light;
                b.SurroundColors = new[]{Color.FromArgb(0,light)};
                g.FillEllipse(b,area);
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.DrawImageUnscaled(scene,0,0);
        SmoothText(g);
        double t = clock.Elapsed.TotalSeconds;
        Glow(g,new Rectangle(633,314,165,105),Color.FromArgb(48+(int)(16*Math.Sin(3*t)+7*Math.Cos(7*t)),255,164,43));
        Glow(g,new Rectangle(492+(int)(24*Math.Sin(t*.42)),-66,328,201),Color.FromArgb(37+(int)(20*Math.Sin(t)),69,255,206));
        using (var flake = new SolidBrush(Color.White))
        for (int i=0;i<flakes.Length;i++)
        {
            float d = 1+i%4*.6f;
            float x = (float)((flakes[i].X+t*6*d+11*Math.Sin(i+t*.78)+960)%960);
            float y = (float)((flakes[i].Y+t*12*d)%461);
            if (x > 842 && y < 58) continue;
            flake.Color = Color.FromArgb((int)((x<430 ? 17 : 49)*d),Color.White);
            g.FillEllipse(flake,x,y,d,d);
        }
        if (versionRow == null || cachedVersion != installedVersion || cachedUpdate != updateAvailable)
        {
            if (versionRow != null) versionRow.Dispose();
            versionRow = RenderLettering(460,26,DrawVersionRow);
            cachedVersion = installedVersion;
            cachedUpdate = updateAvailable;
        }
        g.DrawImageUnscaled(versionRow,46,426);
        if (!String.IsNullOrEmpty(status))
        {
            using (var dot = new SolidBrush(busy ? Color.Gold : latest == null ? Color.SandyBrown : Ice))
                g.FillEllipse(dot,50,177,8,8);
            Write(g,status,65,169,15,Color.White);
        }
        if (progress>=0)
        {
            g.FillRectangle(Brushes.SlateGray,48,203,356,3);
            using (var p = new SolidBrush(Ice)) g.FillRectangle(p,48,203,356*progress/100,3);
        }
        Color signal = relay == RelayState.Ready ? Ice : relay == RelayState.Checking ? Color.Gold :
            relay == RelayState.Unavailable ? Color.Salmon : Mist;
        using (var dot = new SolidBrush(signal)) g.FillEllipse(dot,50,408,8,8);
        Write(g,RelayCheck.Label(relay),65,401,14,signal,"Segoe UI",381);
        Write(g,folder,browse.Right+14,490,14,Mist,"Segoe UI",(remove.Visible ? remove.Left : check.Left)-browse.Right-32);
    }

    FrostButton ActionButton(string text,int x,int y,int w,int h,EventHandler click)
    {
        var b = new FrostButton { Text=text, Bounds=new Rectangle(x,y,w,h), Cursor=Cursors.Hand, TabStop=true };
        b.Click += click;
        Controls.Add(b);
        return b;
    }

    sealed class FrostButton : Button
    {
        public bool Primary;
        bool over, down;
        float hover, pressure, startPressure;
        readonly Stopwatch transition = new Stopwatch();
        public FrostButton() { DoubleBuffered = true; }

        void Press(bool value)
        {
            if (down == value) return;
            down = value;
            startPressure = pressure;
            transition.Restart();
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); over=true; Step(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); over=false; Press(false); Step(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) Press(true);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Press(false);
            base.OnMouseUp(e);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture) Press(false);
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnClick(EventArgs e)
        {
            // Start the release before a modal dialog opens, even on a quick tap.
            if (pressure < .55f) pressure = .55f;
            down = true;
            Press(false);
            base.OnClick(e);
        }

        public void Step()
        {
            float target = over && Enabled ? 1 : 0;
            if (hover==target && !transition.IsRunning) return;
            hover = Math.Abs(target-hover)<.03 ? target : hover+(target-hover)*.36f;
            if (transition.IsRunning)
            {
                float t = Math.Min(1f,(float)transition.Elapsed.TotalMilliseconds/(down ? 95f : 185f));
                float ease = 1-(1-t)*(1-t)*(1-t);
                pressure = startPressure + ((down ? 1f : 0f)-startPressure)*ease;
                if (t>=1) transition.Stop();
            }
            Invalidate();
        }
        void DrawWindowControl(Graphics g)
        {
            bool close = Text == "Close";
            float emphasis = Focused && ShowFocusCues ? 1f : hover;
            Color accent = close ? Color.FromArgb(255,145,95) : Ice;
            using (var ink = new SolidBrush(Color.FromArgb(238,246,248)))
            using (var tint = new SolidBrush(Color.FromArgb((int)(255*emphasis),accent)))
            {
                g.TranslateTransform(Width/2f,Height/2f+pressure);
                float k=1+.12f*emphasis-.13f*pressure;
                g.ScaleTransform(k,k);
                for (int i=0;i<(close ? 2 : 1);i++)
                {
                    if (close) g.RotateTransform(i==0?46:-93);
                    var stroke = new[]{new PointF(-9,-.6f),new PointF(-6,-1.6f),new PointF(6,-1.2f),new PointF(9,-1.5f),
                        new PointF(7,.7f),new PointF(8,1),new PointF(-4,1.6f),new PointF(-8,1.2f),new PointF(-6,.6f)};
                    g.FillPolygon(ink,stroke);
                    g.FillPolygon(tint,stroke);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            var host=(Launcher)Parent;
            g.DrawImageUnscaled(host.scene,-Left,-Top);
            SmoothText(g);
            if (Text=="Minimize" || Text=="Close")
            {
                DrawWindowControl(g);
                return;
            }
            DrawSign(g);
        }

        Bitmap sign;
        bool signPrimary;
        Bitmap lettering;
        string cachedText;
        bool cachedEnabled;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (sign != null) sign.Dispose();
                if (lettering != null) lettering.Dispose();
            }
            base.Dispose(disposing);
        }

        void DrawSign(Graphics g)
        {
            if (sign == null || sign.Size != Size || signPrimary != Primary)
            {
                if (sign != null) sign.Dispose();
                sign = SnowSign.Render(Width,Height,Primary);
                signPrimary = Primary;
                cachedText = null;
            }
            int offset = (int)Math.Round(pressure*1.5f);
            g.DrawImageUnscaled(sign,0,offset);
            g.TranslateTransform(0,offset);
            bool small = Height == SnowSign.FooterHeight;
            float focus = Focused && ShowFocusCues ? 1 : hover;
            if (focus > 0 && Enabled)
            {
                Glow(g,new Rectangle(3,6,Width-6,Height-10),Color.FromArgb((int)(focus*94),255,207,130));
                using (var glow = new Pen(Color.FromArgb((int)(focus*220),255,226,174),1.25f))
                    g.DrawLine(glow,10,Height-7,Width-10,Height-8);
            }

            if (lettering == null || cachedText != Text || cachedEnabled != Enabled)
            {
                if (lettering != null) lettering.Dispose();
                lettering = RenderLettering(Width,Height,source => DrawLettering(source,small));
                cachedText = Text;
                cachedEnabled = Enabled;
            }
            g.DrawImageUnscaled(lettering,0,0);
        }

        void DrawLettering(Graphics g,bool small)
        {
            Color pale = Enabled ? Color.FromArgb(255,237,205) : Color.FromArgb(161,163,164);
            float y = Height/2f + (small ? 1f : 1.5f);
            float x = Width/2f;
            if (small)
            {
                float iconX = x - (Text=="Game folder" ? 49 : 56);
                Color accent = Enabled ? Color.FromArgb(242,183,119) : pale;
                if (Text=="Game folder") DrawFolder(g,iconX,y,accent);
                else if (Text=="Uninstall mod")
                {
                    using (var pen = new Pen(accent,1.6f))
                    {
                        g.DrawRectangle(pen,iconX-5,y-3,10,10);
                        g.DrawLine(pen,iconX-7,y-6,iconX+7,y-6);
                        g.DrawLine(pen,iconX-2,y-8,iconX+2,y-8);
                    }
                }
                else
                {
                    using (var pen = new Pen(accent,1.5f))
                    {
                        pen.LineJoin = LineJoin.Round;
                        g.DrawArc(pen,iconX-6,y-6,12,12,-45,290);
                        g.DrawLines(pen,new[]{new PointF(iconX+4.5f,y-8),new PointF(iconX+4.5f,y-4),
                            new PointF(iconX+.5f,y-4)});
                    }
                }
                x += 13;
            }
            else if (Primary)
            {
                DrawPrimaryLabel(g,x,y,pale);
                return;
            }
            string face = small ? "Segoe UI Semibold" : "Georgia";
            float size = small ? 14.5f : 19;
            Label(g,Text,x,y+1.2f,size,Color.FromArgb(160,Ink),face);
            Label(g,Text,x,y,size,pale,face);
        }

        void DrawPrimaryLabel(Graphics g,float x,float y,Color color)
        {
            const float gap=8;
            bool folder = Text=="Select tld.exe";
            float iconWidth = Text=="Play" ? 14 : 16;
            using (var letters = new GraphicsPath())
            using (var face = new FontFamily("Georgia"))
            using (var format = StringFormat.GenericTypographic)
            using (var ink = new SolidBrush(color))
            using (var shadow = new SolidBrush(Color.FromArgb(160,Ink)))
            {
                letters.AddString(folder ? Text : Text.ToUpperInvariant(),face,0,Text=="Play" ? 24 : 21,
                    PointF.Empty,format);
                // Center the visible outlines together, excluding the font's line padding.
                RectangleF bounds = letters.GetBounds();
                float left = x-(iconWidth+gap+bounds.Width)/2;
                float iconX = left+iconWidth/2;
                if (Text=="Play")
                    g.FillPolygon(ink,new[]{new PointF(left,y-8),new PointF(left+iconWidth,y),new PointF(left,y+8)});
                else if (folder) DrawFolder(g,iconX,y,color);
                else Label(g,"\uE896",iconX,y,17,color,"Segoe MDL2 Assets");
                var state = g.Save();
                g.TranslateTransform(left+iconWidth+gap-bounds.Left,y-bounds.Top-bounds.Height/2+1.2f);
                g.FillPath(shadow,letters);
                g.TranslateTransform(0,-1.2f);
                using (var edge = new Pen(color,.25f) { LineJoin=LineJoin.Round })
                    g.DrawPath(edge,letters);
                g.FillPath(ink,letters);
                g.Restore(state);
            }
        }

        static void DrawFolder(Graphics g,float x,float y,Color color)
        {
            using (var pen = new Pen(color,1.35f))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawPolygon(pen,new[]{new PointF(x-8,y-6),new PointF(x-2,y-6),new PointF(x,y-4),
                    new PointF(x+8,y-4),new PointF(x+8,y+6),new PointF(x-8,y+6)});
            }
        }

        static void Label(Graphics g,string caption,float x,float y,float size,Color color,string face)
        {
            using (var font = new Font(face,size,GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat { Alignment=StringAlignment.Center,
                LineAlignment=StringAlignment.Center, FormatFlags=StringFormatFlags.NoWrap })
                g.DrawString(caption,font,brush,x,y,format);
        }
    }
}
