using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Isolated release checks. Does not create ControlWindow, register hotkeys or capture a game.
static class ReleaseVerificationProbe {
    [STAThread] static int Main(string[] args) {
        try {
            string folder=Path.GetFullPath(args[0]);Directory.CreateDirectory(folder);
            FrameworkElement ui;
            using(var x=typeof(AppInfo).Assembly.GetManifestResourceStream("Interfaz.xaml"))
                ui=(FrameworkElement)System.Windows.Markup.XamlReader.Load(x);
            var tabs=(TabControl)ui.FindName("Sections");
            if(tabs.Items.Count!=7)throw new Exception("Falta el panel Acerca de.");
            ((TextBlock)ui.FindName("AboutProduct")).Text=AppInfo.ProductName+" · "+AppInfo.DisplayName;
            ((TextBlock)ui.FindName("AboutVersion")).Text="Versión "+AppInfo.DisplayVersion;
            ((TextBlock)ui.FindName("AboutPublisher")).Text="Creado por "+AppInfo.Publisher;
            ((TextBlock)ui.FindName("AboutDescription")).Text=AppInfo.Description;
            ((TextBox)ui.FindName("AboutRepository")).Text=AppInfo.Repository;
            foreach(int width in new[]{880,1080}) {
                tabs.SelectedIndex=6;ui.Width=width;ui.Height=width==880?620:860;
                ui.Measure(new Size(ui.Width,ui.Height));ui.Arrange(new Rect(0,0,ui.Width,ui.Height));ui.UpdateLayout();
                var bmp=new RenderTargetBitmap(width,(int)ui.Height,96,96,PixelFormats.Pbgra32);bmp.Render(ui);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
                using(var output=File.Create(Path.Combine(folder,"acerca-"+width+".png")))encoder.Save(output);
            }
            var clip=new AudioClip(new byte[AudioRing.BytesPerSecond],"Prueba local");
            AudioFiles.Export(clip,0,AudioRing.Rate,Path.Combine(folder,"audio.mp3"));
            string source=Path.Combine(folder,"original.mp4");
            using(var p=SceneFiles.Start("-f lavfi -i testsrc2=size=160x90:rate=30 -f lavfi -i sine=frequency=440:sample_rate=44100 -t 1 -c:v libx264 -pix_fmt yuv420p -c:a aac "+SceneFiles.Quote(source),false)) {
                var error=p.StandardError.ReadToEndAsync();
                if(!p.WaitForExit(20000)){p.Kill();throw new Exception("Tiempo de creación agotado.");}
                if(p.ExitCode!=0)throw new Exception(error.Result);
            }
            double duration=SceneFiles.Duration(source,-1);
            if(duration<0.9||duration>1.2)throw new Exception("FFprobe no leyó el MP4 local.");
            SceneFiles.Trim(source,Path.Combine(folder,"recorte.mp4"),0.1,0.8);
            using(var p=SceneFiles.Start("-i sftp://127.0.0.1/blocked -f null -",false)) {
                var error=p.StandardError.ReadToEndAsync();
                if(!p.WaitForExit(5000)){p.Kill();throw new Exception("El protocolo de red no se rechazó de inmediato.");}
                string message=error.Result;
                if(p.ExitCode==0||message.IndexOf("whitelist",StringComparison.OrdinalIgnoreCase)<0)
                    throw new Exception("No se confirmó el bloqueo del protocolo SFTP: "+message);
            }
            Console.WriteLine("OK: Acerca de (880 y 1080), MP3 por pipe, MP4 local, duración, recorte NVENC y rechazo SFTP.");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
