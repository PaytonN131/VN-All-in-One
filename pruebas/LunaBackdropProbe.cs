using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using SD=System.Drawing;

static class LunaBackdropProbe {
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr h,IntPtr dc);
    [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleBitmap(IntPtr dc,int w,int h);
    [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr o);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]static extern bool BitBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,uint op);
    [DllImport("gdi32.dll")]static extern uint GetPixel(IntPtr dc,int x,int y);
    static SD.Color Pixel(int x,int y){var screen=GetDC(IntPtr.Zero);var dc=CreateCompatibleDC(screen);var bmp=CreateCompatibleBitmap(screen,1,1);var old=SelectObject(dc,bmp);try{if(!BitBlt(dc,0,0,1,1,screen,x,y,0x40CC0020))throw new Exception("BitBlt de prueba falló");uint rgb=GetPixel(dc,0,0);return SD.Color.FromArgb((int)(rgb&255),(int)((rgb>>8)&255),(int)((rgb>>16)&255));}finally{SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);ReleaseDC(IntPtr.Zero,screen);}}
    static void Pump(int ms){var f=new DispatcherFrame();var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};t.Tick+=delegate{t.Stop();f.Continue=false;};t.Start();Dispatcher.PushFrame(f);}
    static object Field(object value,string name){return value.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(value);}
    [STAThread]static int Main(string[] args){
        Native.SetProcessDpiAwarenessContext(new IntPtr(-4));new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        Window game=null;ControlWindow controls=null;Process child=null;Overlay overlay=null;string handleFile=null;
        try{
            string folder=Path.GetFullPath(args[0]);Directory.CreateDirectory(folder);handleFile=Path.Combine(folder,Guid.NewGuid().ToString("N")+".hwnd");
            game=new Window{Title="Prueba fondo filtrado",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Left=100,Top=100,Width=640,Height=360,Background=new SolidColorBrush(Color.FromRgb(40,80,120)),ShowInTaskbar=true,ShowActivated=true};game.Show();Pump(100);
            child=Process.Start(new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LunaTranslator.exe"),"--luna "+SceneFiles.Quote(handleFile)){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
            var wait=Stopwatch.StartNew();while(!File.Exists(handleFile)){if(wait.ElapsedMilliseconds>5000)throw new Exception("No abrió la Luna de prueba");Pump(15);}
            IntPtr luna=new IntPtr(Int64.Parse(File.ReadAllText(handleFile)));IntPtr gameHandle=new WindowInteropHelper(game).Handle;
            controls=new ControlWindow{ShowActivated=false,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.Manual,Left=-20000,Top=-20000};controls.Show();Pump(50);
            var ui=(FrameworkElement)controls.Content;((ComboBox)ui.FindName("CaptureQuality")).SelectedIndex=2;((ComboBox)ui.FindName("Fps")).SelectedItem=60;
            ((CheckBox)ui.FindName("AudioEnabled")).IsChecked=false;((CheckBox)ui.FindName("ConfirmSounds")).IsChecked=false;
            ((Slider)ui.FindName("Brightness")).Value=-.2;((Slider)ui.FindName("Contrast")).Value=1;((Slider)ui.FindName("Gamma")).Value=1;((Slider)ui.FindName("Saturation")).Value=1;
            var list=(ComboBox)ui.FindName("Windows");list.Items.Add(new Choice{H=gameHandle,Pid=(uint)Process.GetCurrentProcess().Id,Title=game.Title});list.SelectedIndex=list.Items.Count-1;
            ((Button)ui.FindName("Start")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));SetForegroundWindow(gameHandle);
            wait.Restart();while(Field(controls,"overlay")==null||!((Overlay)Field(controls,"overlay")).Visible){if(wait.ElapsedMilliseconds>90000)throw new Exception(((TextBlock)ui.FindName("Status")).Text);Pump(25);}
            overlay=(Overlay)Field(controls,"overlay");Pump(250);
            if(overlay.LunaAreas!=0)throw new Exception("Persisten agujeros rectangulares bajo Luna.");
            if((Native.GetWindowLong(overlay.Hwnd,-20)&8)==0)throw new Exception("El filtro perdió su estado superior.");
            if(!Native.SetWindowDisplayAffinity(overlay.Hwnd,0))throw new Exception("No se pudo medir la salida sintética.");
            Pump(100);
            ((Slider)ui.FindName("Brightness")).Value=-.201;Pump(50);((Slider)ui.FindName("Brightness")).Value=-.2;Pump(100);
            var area=BorderlessWindow.ClientBounds(gameHandle);
            {
                Console.WriteLine("Fuera de Luna: "+Pixel(area.X+10,area.Y+10));
                var c=Pixel(area.X+120,area.Y+140);
                if(c.R<100||c.R>120||c.G<45||c.G>65||c.B<45||c.B>65)throw new Exception("El fondo bajo Luna no está filtrado: "+c);
                Console.WriteLine("PASS: juego filtrado bajo Luna transparente; píxel "+c+", sin agujeros y sin capturar Luna en vivo.");
            }
            if(((WindowCapture)Field(controls,"gpuCapture")).LunaSessionCounts[1]!=0)throw new Exception("Hay una captura de Luna durante el juego.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{
            if(overlay!=null)Native.SetWindowDisplayAffinity(overlay.Hwnd,0x11);
            if(controls!=null){typeof(ControlWindow).GetField("rememberedExe",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(controls,"");controls.Close();}
            if(child!=null&&!child.HasExited){File.WriteAllText(handleFile+".stop","");child.WaitForExit(3000);}
            if(game!=null)game.Close();
        }
    }
}
