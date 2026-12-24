using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Artwork is rendered once at each button size. The snow follows the top edge
// of the plank, with separate profiles for the windblown crest and hanging lip.
static class SnowSign
{
    public const int MainHeight = 64;
    public const int FooterHeight = 44;

    static Color Rgb(int hex) { return Color.FromArgb(255, Color.FromArgb(hex)); }
    static readonly Color Shadow = Rgb(0x091725);
    static readonly Color Cream = Rgb(0xffedcd);

    public static Bitmap Render(int width, int height, bool primary)
    {
        var result = new Bitmap(width,height);
        var random = new Random(width*71 + height);
        using (var surface = new Bitmap(width*3,height*3))
        using (var g = Graphics.FromImage(surface))
        {
            g.ScaleTransform(3,3);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool small = height == FooterHeight;
            int top = small ? 6 : 8;
            DrawPlank(g,random,width,height,top,primary);
            DrawSnow(g,random,width,top,small);
            using (var target = Graphics.FromImage(result))
            {
                target.InterpolationMode = InterpolationMode.HighQualityBicubic;
                target.PixelOffsetMode = PixelOffsetMode.HighQuality;
                target.DrawImage(surface,new Rectangle(0,0,width,height));
            }
        }
        return result;
    }

    static void DrawPlank(Graphics g, Random random, int w, int h, int top, bool primary)
    {
        bool small = h == FooterHeight;
        int mid = (h+top)/2;
        var state = g.Save();
        using (var path = new GraphicsPath())
        {
            path.AddPolygon(new[] {
                new Point(2,top), new Point(w-3,top-1), new Point(w-2,mid-7),
                new Point(w-7,mid-5), new Point(w-3,mid-5), new Point(w-2,h-7),
                new Point(w-6,h-3), new Point(w-65,h-4), new Point(6,h-2),
                new Point(2,h-6), new Point(3,mid+4), new Point(9,mid+2), new Point(2,mid+2)
            });
            g.SetClip(path);
            using (var wood = new LinearGradientBrush(new Point(0,top),new Point(0,h),
                primary ? Rgb(0xb8693a) : Rgb(small ? 0x354758 : 0x485c6c),
                primary ? Rgb(0x672f1d) : Rgb(0x162734)))
                g.FillPath(wood,path);

            using (var grain = new Pen(Shadow))
            {
                for (int i=0; i<w; i++)
                {
                    int x=random.Next(-20,w), y=random.Next(top,h), len=random.Next(6,82);
                    grain.Color=Color.FromArgb(random.Next(9,small ? 29 : 52),i%2==0 ? Shadow : Cream);
                    grain.Width=random.Next(1,4)*.45f;
                    g.DrawBezier(grain,x,y,x+len/2,y-3,x+len/2,y+1,x+len,y-1);
                }
                grain.Color=Color.FromArgb(145,Shadow);
                grain.Width=4;
                g.DrawLine(grain,1,h-4,w,h-5);
                grain.Color=Color.FromArgb(114,Cream);
                grain.Width=.9f;
                g.DrawLine(grain,2,h-7,w-4,h-8);
            }
            DrawPin(g,small ? 7 : 12,mid-1,small ? 1.45f : 2.35f);
            DrawPin(g,w-(small ? 8 : 13),mid-2,small ? 1.45f : 2.35f);
        }
        g.Restore(state);
    }

    static void DrawPin(Graphics g, float x, float y, float radius)
    {
        using (var brush = new SolidBrush(Color.FromArgb(160,Shadow)))
        {
            g.FillEllipse(brush,x-radius,y-radius+1,radius*2,radius*2);
            brush.Color = Rgb(0xa18d72);
            g.FillEllipse(brush,x-radius,y-radius,radius*2,radius*2);
            brush.Color = Rgb(0xf5e6cb);
            g.FillEllipse(brush,x-radius*.8f,y-radius*.8f,radius*1.1f,radius*.6f);
            using (var groove = new Pen(Rgb(0x574738),.85f))
                g.DrawLine(groove,x-radius*.5f,y+radius*.5f,x+radius*.5f,y-radius*.5f);
        }
    }

    static void DrawSnow(Graphics g, Random random, int width, int top, bool small)
    {
        float scale = small ? .70f : 1;
        float phase = (float)random.NextDouble()*6;
        var crest = new PointF[width];
        var lip = new PointF[width];
        var bevel = new PointF[width];
        for (int x=0; x<width; x++)
        {
            float drift = (float)(1.4*Math.Sin(.082*x+phase) + .9*Math.Sin(.178*x+phase)
                + .55*Math.Sin(.48*x) + .8*(random.NextDouble()-.5));
            float end = Math.Max(0,1-Math.Min(x,width-1-x)/6f);
            float high = top - scale*(3.8f+drift)*(1-end*end);
            float low = top + scale*(2.1f+.6f*drift+(float)Math.Sin(.27*x+phase)
                + (float)random.NextDouble() - 2*end + 2.7f*(float)Math.Exp(-Math.Pow((x-width+6)/3f,2)));
            crest[x]=new PointF(x,Math.Max(1,high));
            lip[x]=new PointF(x,low);
            bevel[x]=new PointF(x,low-scale*(1.9f+(float)Math.Sin(.14*x)));
        }

        // Contact shadow on the timber, then small patches of ice and powder.
        using (var shadow = new Pen(Color.FromArgb(70,Shadow),scale*4))
        {
            g.TranslateTransform(0,1);
            g.DrawLines(shadow,lip);
            shadow.Width=scale*2;
            g.DrawLines(shadow,lip);
            g.TranslateTransform(0,-1);
        }
        using (var ice = new SolidBrush(Rgb(0x9fbfd4)))
        using (var glint = new Pen(Color.FromArgb(207,Color.White),.65f))
        {
            for (int x=random.Next(4,13); x<width-4; x+=random.Next(9,35))
            {
                float y=lip[x].Y-1;
                float len=Math.Min(scale*random.Next(3,10),(small ? 11 : 17)-y);
                if (len < 2) continue;
                ice.Color=Color.FromArgb(220,149,187,209);
                g.FillPolygon(ice,new[]{new PointF(x-2,y-1),new PointF(x+2,y-1),
                    new PointF(x+.5f,y+len*.6f),new PointF(x,y+len)});
                g.DrawLine(glint,x-.6f,y,x,y+len*.85f);
            }
            for (int i=0; i<width; i++)
            {
                int x=random.Next(3,width-3);
                float depth=(float)random.NextDouble();
                float size=(1-depth)*1.8f+.55f;
                ice.Color=Color.FromArgb((int)(210-144*depth),209,233,246);
                g.FillEllipse(ice,x,lip[x].Y+depth*depth*scale*6-.7f,size,size*.72f);
            }
        }
        FillSnow(g,crest,lip,top,0xd9ebf7,0x7199b7);
        FillSnow(g,crest,bevel,top,0xffffff,0xc7dfef);
        using (var rim = new Pen(Color.FromArgb(222,Color.White),.85f))
            g.DrawLines(rim,crest);
    }

    static void FillSnow(Graphics g, PointF[] crest, PointF[] underside, int top, int light, int shade)
    {
        using (var path = new GraphicsPath())
        using (var gradient = new LinearGradientBrush(new Point(0,1),new Point(0,top+4),Rgb(light),Rgb(shade)))
        {
            path.AddLines(underside);
            path.Reverse();
            path.AddLines(crest);
            path.CloseFigure();
            g.FillPath(gradient,path);
        }
    }
}
