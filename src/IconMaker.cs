using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class IconMaker {
    [STAThread] static void Main() {
        var mark = Geometry.Parse(File.ReadAllText("Mark.txt"));
        int[] sizes={16,20,24,32,40,48,64,128,256};
        using(var writer=new BinaryWriter(File.Create(@"..\build\StenBrowser.ico"))) {
            writer.Write((short)0);writer.Write((short)1);writer.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            using(var data=new MemoryStream()) {
                foreach (int n in sizes) {
                    var visual=new DrawingVisual();
                    using (var dc=visual.RenderOpen()) {
                        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(255,207,45)),null,new Rect(0,0,n,n),n*0.24,n*0.24);
                        dc.PushTransform(new TranslateTransform(n*0.13,n*0.13));
                        dc.PushTransform(new ScaleTransform(n*0.74/64,n*0.74/64));
                        dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(30,30,28)),null,mark);
                    }
                    var img=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32);
                    img.Render(visual); var enc=new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(img));
                    using(var png=new MemoryStream()) {
                        enc.Save(png);
                        writer.Write((byte)n);writer.Write((byte)n);writer.Write((short)0);
                        writer.Write((short)1);writer.Write((short)32);writer.Write((int)png.Length);
                        writer.Write(offset);offset+=(int)png.Length;data.Write(png.ToArray(),0,(int)png.Length);
                    }
                }
                writer.Write(data.ToArray());
            }
        }
    }
}
