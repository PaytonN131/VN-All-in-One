using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SD=System.Drawing;

static class LunaCompositionProbe {
    static void Pump(int milliseconds){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
    static Window Layer(){
        var grid=new Grid();grid.Children.Add(new Border{Background=new SolidColorBrush(Color.FromArgb(128,220,80,40)),Margin=new Thickness(0,30,0,0)});
        grid.Children.Add(new TextBlock{Text="Traducción de Luna · Texto legible",Foreground=Brushes.White,FontSize=25,Margin=new Thickness(16,60,0,0)});
        return new Window{Title="Prueba Luna",WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,Left=180,Top=200,Width=500,Height=150,Content=grid,ShowActivated=false,ShowInTaskbar=false,Topmost=true};
    }
    static byte[] Photo(WindowCapture capture,SD.Rectangle area,bool strict){var bytes=new byte[area.Width*area.Height*4];var watch=Stopwatch.StartNew();while(!capture.Snapshot(area,bytes,area.Width,area.Height,new WindowCapture.Filter{Contrast=1,Saturation=1,Gamma=1},strict)){if(watch.ElapsedMilliseconds>5000)throw new Exception("No llegó el fotograma compuesto.");Pump(15);}return bytes;}
    static void Save(string folder,string name,byte[] bytes,int width,int height){var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,bytes,width*4)));using(var f=File.Create(Path.Combine(folder,name+".png")))png.Save(f);}
    static int At(SD.Rectangle area,int screenX,int screenY){return ((screenY-area.Top)*area.Width+screenX-area.Left)*4;}
    static void Near(int actual,int expected,string message){if(Math.Abs(actual-expected)>5)throw new Exception(message+": "+actual+" esperado "+expected);}
    [STAThread]static int Main(string[] args){
        Native.SetProcessDpiAwarenessContext(new IntPtr(-4));new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(args.Length>0&&args[0]=="--luna"){var child=Layer();child.Show();File.WriteAllText(args[1]+".writing",new WindowInteropHelper(child).Handle.ToInt64().ToString());File.Move(args[1]+".writing",args[1]);
            var life=Stopwatch.StartNew();var exit=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};int counter=0;
            exit.Tick+=delegate{
                ((TextBlock)((Grid)child.Content).Children[1]).Text="Traducción de Luna · "+(++counter);
                if(File.Exists(args[1]+".move")){child.Left=60;child.Top=180;}
                if(File.Exists(args[1]+".resize"))child.Height=counter%2==0?190:150;
                if(File.Exists(args[1]+".stop")||life.ElapsedMilliseconds>45000){exit.Stop();child.Close();Application.Current.Shutdown();}
            };exit.Start();Application.Current.Run();return 0;}
        Window game=null;Process childProcess=null;Overlay overlay=null;string handleFile=null;
        try{
            string folder=Path.GetFullPath(args[0]);Directory.CreateDirectory(folder);
            game=new Window{Title="Juego sintético",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Left=100,Top=100,Width=640,Height=360,Background=new SolidColorBrush(Color.FromRgb(40,80,120)),ShowActivated=false,ShowInTaskbar=false};game.Show();Pump(150);
            handleFile=Path.Combine(folder,Guid.NewGuid().ToString("N")+".hwnd");
            childProcess=Process.Start(new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LunaTranslator.exe"),"--luna "+SceneFiles.Quote(handleFile)){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
            var watch=Stopwatch.StartNew();IntPtr luna=IntPtr.Zero;
            while(luna==IntPtr.Zero){if(File.Exists(handleFile))luna=new IntPtr(Int64.Parse(File.ReadAllText(handleFile)));if(childProcess.HasExited||watch.ElapsedMilliseconds>5000)throw new Exception("No se abrió la Luna sintética.");Pump(30);}
            var area=BorderlessWindow.ClientBounds(new WindowInteropHelper(game).Handle);
            using(var capture=new WindowCapture(new WindowInteropHelper(game).Handle)){
                var plain=Photo(capture,area,false);Save(folder,"solo-juego",plain,area.Width,area.Height);
                capture.SetLuna(new[]{luna},1);var included=Photo(capture,area,true);Save(folder,"luna-incluida",included,area.Width,area.Height);
                if(!capture.LunaState.Complete||capture.LunaState.Ready!=1)throw new Exception("No se preparó la capa de Luna.");
                int at=At(area,220,240);Near(included[at+2],130,"Mezcla roja con transparencia");Near(included[at+1],80,"Mezcla verde");Near(included[at],80,"Mezcla azul");
                int clear=At(area,220,210);for(int c=0;c<3;c++)Near(included[clear+c],plain[clear+c],"Fondo transparente");
                capture.SetLuna(new[]{luna},.55f);var dim=Photo(capture,area,true);Save(folder,"luna-atenuada",dim,area.Width,area.Height);
                Near(dim[at+2],80,"Atenuación roja");Near(dim[at+1],62,"Atenuación verde");Near(dim[at],71,"Atenuación azul");
                int outside=At(area,110,110);for(int c=0;c<3;c++)Near(dim[outside+c],plain[outside+c],"Juego intacto fuera de Luna");
                capture.SetLuna(new IntPtr[0],1);var off=Photo(capture,area,true);for(int c=0;c<3;c++)Near(off[at+c],plain[at+c],"Desactivación reversible");
                capture.SetLuna(new[]{luna},.7f);overlay=new Overlay();overlay.UseDirectVideo(true);overlay.Place(area.X,area.Y,area.Width,area.Height);
                int presented=0;var settings=new WindowCapture.Filter{Sharp=.7f,Brightness=-.2f,Contrast=1,Saturation=1,Gamma=1};
                for(int i=0;i<90;i++){if(capture.Present(overlay.VideoHwnd,area,320,180,settings))presented++;Pump(16);}
                if(presented==0||!capture.LunaState.Complete)throw new Exception("Falló la presentación GPU con Luna a resolución nativa.");
                overlay.Close();overlay=null;
                Console.WriteLine("PASS: composición GPU, alpha premultiplicado, transparencia, brillo independiente, apagado y presentación 180p + texto nativo; "+presented+" presentaciones.");
                using(var auxiliary=new System.Windows.Forms.Form()){
                    var second=auxiliary.Handle;capture.SetLuna(new[]{luna,second},.55f);
                    uint created=capture.LunaSessionCounts[0];
                    for(int i=0;i<60;i++){
                        capture.SetLuna(i%3==0?new[]{second,luna}:i%3==1?new[]{luna}:new IntPtr[0],.55f);
                        capture.WarmLuna(area);Pump(5);
                    }
                    capture.SetLuna(new[]{luna,second},.55f);
                    if(capture.LunaSessionCounts[0]!=created)throw new Exception("Se reinició la captura de Luna al cambiar el orden o esconderse.");
                    Console.WriteLine("PASS: 60 cambios de lista/orden/visibilidad sin crear nuevas sesiones de Luna.");
                }
                capture.SetLuna(new[]{luna},.55f);Photo(capture,area,true);
                File.WriteAllText(handleFile+".resize","");int gaps=0;
                for(int i=0;i<90;i++){capture.WarmLuna(area);if(capture.LunaState.Ready==0)gaps++;Pump(12);}
                File.Delete(handleFile+".resize");
                if(gaps!=0)throw new Exception("El cambio de tamaño descubrió Luna sin atenuar: "+gaps);
                capture.SetLuna(new IntPtr[0],1,false);
                if(capture.LunaSessionCounts[1]!=0)throw new Exception("No se liberaron las capas al desactivar.");
                Console.WriteLine("PASS: 90 muestras de tamaño alternante sin descubrir la caja original; desactivación libera las sesiones.");
            }
            uint pid=(uint)Process.GetCurrentProcess().Id;var choice=new Choice{H=new WindowInteropHelper(game).Handle,Pid=pid,Title=game.Title};
            var preferences=new LunaPreferences{Current=new LunaOptions(true,true,.55f)};
            using(var prepared=new PreparedScene(choice,preferences)){
                watch.Restart();while(!prepared.Ready){if(prepared.Error!=null||watch.ElapsedMilliseconds>5000)throw new Exception(prepared.Error??"Captura no lista");Pump(15);}
                var task=prepared.Photo(new SceneLook(.4,-.2,1,1,0,1,preferences.Current));while(!task.IsCompleted)Pump(15);
                var frame=task.GetAwaiter().GetResult();if(frame.LunaIssue!=null)throw new Exception(frame.LunaIssue);Save(folder,"captura-integrada",frame.Pixels,frame.Width,frame.Height);
                // Verify export frames through the same native snapshot path used by clips.
                string video=Path.Combine(folder,"clip-luna-"+Guid.NewGuid().ToString("N")+".mp4");
                using(var capture=new WindowCapture(choice.H))using(var encoder=SceneFiles.Start("-f rawvideo -pixel_format bgra -video_size 640x360 -framerate 30 -i pipe:0 -an -c:v libx264 -crf 12 -pix_fmt yuv420p "+SceneFiles.Quote(video),true)){
                    var error=encoder.StandardError.ReadToEndAsync();encoder.BeginOutputReadLine();capture.SetLuna(new[]{luna},.55f);
                    for(int i=0;i<60;i++){var pixels=Photo(capture,area,true);encoder.StandardInput.BaseStream.Write(pixels,0,pixels.Length);if(i==29){var textTask=prepared.Photo(new SceneLook(0,0,1,1,0,1));while(!textTask.IsCompleted)Pump(10);if(textTask.Result.LunaIssue!=null)throw new Exception("Apagado de Luna en foto");}Pump(10);}
                    encoder.StandardInput.Close();encoder.WaitForExit();if(encoder.ExitCode!=0)throw new Exception(error.Result);
                }
                Console.WriteLine("PASS: detección por proceso, captura PNG integrada y MP4 60 fotogramas con Luna.");
            }
            using(var capture=new WindowCapture(choice.H)){
                File.WriteAllText(handleFile+".move","");Pump(250);capture.SetLuna(new[]{luna},1);
                var clipped=Photo(capture,area,true);int at=At(area,110,220);Near(clipped[at+2],130,"Recorte de Luna fuera del juego");Save(folder,"luna-parcial",clipped,area.Width,area.Height);
                bool blocked=false;
                using(var protectedSource=new Overlay()){
                    capture.SetLuna(new[]{protectedSource.Hwnd},1);
                    try{Photo(capture,area,true);}catch{blocked=capture.LunaState.Error<0;}
                }
                if(!blocked)throw new Exception("No se respetó la protección de la fuente.");
                capture.SetLuna(new IntPtr[0],1);Photo(capture,area,true);
                Console.WriteLine("PASS: Luna parcialmente fuera del juego, captura protegida rechazada y retorno a solo juego.");
            }
            if(LunaOptions.BrightnessGain(-1,1,1)!=.55f||LunaOptions.BrightnessGain(0,1,1)!=1||LunaOptions.BrightnessGain(1,1,1)!=1)throw new Exception("Límites de legibilidad incorrectos.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{if(overlay!=null)overlay.Close();if(childProcess!=null&&!childProcess.HasExited){File.WriteAllText(handleFile+".stop","");childProcess.WaitForExit(3000);}if(game!=null)game.Close();}
    }
}
