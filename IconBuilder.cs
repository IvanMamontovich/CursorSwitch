using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Compile the application glyph at each shell size, including a simplified
// small version where details smaller than a pixel would become noise.
static class IconBuilder
{
    static Color ColorOf(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
    static Brush Ink(string hex) { return new SolidColorBrush(ColorOf(hex)); }
    static void Shine(DrawingContext dc, double x, double y, double s, string color)
    {
        dc.PushTransform(new TranslateTransform(x,y));
        dc.PushTransform(new ScaleTransform(s,s));
        dc.DrawGeometry(Ink(color),null,Geometry.Parse("M0,-1 Q.1,-.12 1,0 Q.1,.12 0,1 Q-.1,.12 -1,0 Q-.1,-.12 0,-1 Z"));
        dc.Pop(); dc.Pop();
    }
    static byte[] Draw(int size)
    {
        DrawingVisual visual = new DrawingVisual();
        using(DrawingContext g = visual.RenderOpen())
        {
            double k = size / 128d;
            g.PushTransform(new ScaleTransform(k,k));
            var area = new Rect(3,3,122,122);
            g.DrawRoundedRectangle(Ink("#4520bc"), null, new Rect(3,4,122,123),30,30);
            var fill = new LinearGradientBrush(ColorOf("#a483ff"),ColorOf("#5224DF"),67);
            fill.GradientStops.Add(new GradientStop(ColorOf("#784AFB"),.51));
            g.DrawRoundedRectangle(fill,new Pen(Ink("#bda6ff"),1.2),area,30,30);
            var glaze=new RadialGradientBrush(ColorOf("#57fffaff"),ColorOf("#00f3ceff"));
            glaze.Center = glaze.GradientOrigin = new Point(.12,.06);
            glaze.RadiusX=.88; glaze.RadiusY=.66;
            g.DrawRoundedRectangle(glaze,null,area,30,30);
            if(size>=24) Shine(g,94,29,12,"#E7FF8C");
            if(size>=32) Shine(g,31,42,7,"#E4D7FF");
            if(size>=64) Shine(g,105,43,4.2,"#FFFFFF");
            var hand=Geometry.Parse("M32,60 L32,78 L22,69 C13,61 3,72 10,80 L33,105 C43,115 56,118 67,118 C88,118 104,104 104,82 L104,65 C104,53 86,53 86,65 L86,61 C86,49 68,49 68,61 L68,22 C68,10 50,10 50,22 L50,60 C50,48 32,48 32,60 Z M50,60 L50,81 M68,61 L68,81 M86,65 L86,82");
            g.PushTransform(new TranslateTransform(7,-2));
            if(size<=24) g.PushTransform(new ScaleTransform(1.055,1.055,56,66));
            var edge = new Pen(Ink("#21113F"),size<=20?6:size<=32?5:3.9);
            edge.LineJoin=PenLineJoin.Round; edge.StartLineCap=edge.EndLineCap=PenLineCap.Round;
            g.PushTransform(new TranslateTransform(0,3.8));
            g.DrawGeometry(Ink("#56270B77"),new Pen(Ink("#56270B77"),3.2),hand);
            g.Pop();
            g.DrawGeometry(Brushes.White,edge,hand);
            if(size<=24) g.Pop();
            g.Pop(); g.Pop();
        }
        var target=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
        target.Render(visual);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(target));
        using(var mem=new MemoryStream()) {png.Save(mem);return mem.ToArray();}
    }
    [STAThread] public static void Main()
    {
        int[] sizes = {16,20,24,32,40,48,64,96,128,256};
        byte[][] payload = Array.ConvertAll(sizes, Draw);
        using(var ico = new BinaryWriter(File.Create("CursorSwitch.ico"))) {
            ico.Write((short)0); ico.Write((short)1); ico.Write((short)sizes.Length);
            int start=6+sizes.Length*16;
            for(int i=0;i<sizes.Length;i++) {
                ico.Write((byte)sizes[i]); ico.Write((byte)sizes[i]); ico.Write((short)0);
                ico.Write((short)1); ico.Write((short)32); ico.Write(payload[i].Length); ico.Write(start);
                start+=payload[i].Length;
            }
            foreach (var data in payload) ico.Write(data);
        }
    }
}
