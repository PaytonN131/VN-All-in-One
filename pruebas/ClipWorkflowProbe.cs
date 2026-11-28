using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// Uses synthetic media and a hidden editor; never selects or captures a user's game.
static class ClipWorkflowProbe {
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Field(object o,string name){return o.GetType().GetField(name,Private).GetValue(o);}
    static void Pump(){var f=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>f.Continue=false));Dispatcher.PushFrame(f);Thread.Sleep(10);}
    static void Wait(Func<bool> condition,string message){var clock=Stopwatch.StartNew();while(!condition()&&clock.ElapsedMilliseconds<20000)Pump();if(!condition())throw new Exception(message);}
    static void Await(Task task){Wait(()=>task.IsCompleted,"La tarea no terminó.");task.GetAwaiter().GetResult();}
    static string Hash(string path){using(var sha=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(f));}
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Render(FrameworkElement content,string path){
        content.UpdateLayout();var bitmap=new RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();using(var drawing=visual.RenderOpen())drawing.DrawRectangle(new VisualBrush(content),null,new Rect(0,0,content.ActualWidth,content.ActualHeight));bitmap.Render(visual);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var output=File.Create(path))png.Save(output);
    }
    static void Safety(string folder){
        Directory.CreateDirectory(folder);byte[] first=new byte[512],second=new byte[512];first[0]=1;second[0]=2;
        string source=Path.Combine(folder,"original.mp4"),temp=Path.Combine(folder,"temporal.mp4"),other=Path.Combine(folder,"ocupado.mp4"),dest=Path.Combine(folder,"final.mp4");
        File.WriteAllBytes(source,first);File.WriteAllBytes(temp,second);File.WriteAllBytes(other,second);
        bool blocked=false;try{SceneFiles.CommitEdit(source,temp,other);}catch(IOException){blocked=true;}
        Check(blocked&&Hash(source)!=Hash(other),"Se reemplazó otro clip por colisión.");
        blocked=false;using(var locked=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.None))try{SceneFiles.CommitEdit(source,temp,source);}catch(IOException){blocked=true;}
        Check(blocked&&File.ReadAllBytes(source)[0]==1&&File.Exists(temp),"Un fallo de reemplazo alteró el original.");
        blocked=false;using(var locked=new FileStream(temp,FileMode.Open,FileAccess.Read,FileShare.None))try{SceneFiles.CommitEdit(source,temp,dest);}catch(IOException){blocked=true;}
        Check(blocked&&File.Exists(source)&&!File.Exists(dest)&&File.ReadAllBytes(source)[0]==1,"No se restauró el nombre tras un fallo.");
        SceneFiles.CommitEdit(source,temp,dest);
        Check(!File.Exists(source)&&!File.Exists(temp)&&File.ReadAllBytes(dest)[0]==2,"No se confirmó un único archivo final.");
    }
    [STAThread] static int Main(string[] args){
        SceneEditor editor=null;Window owner=null;ControlWindow controls=null;
        try{
            new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            string folder=Path.GetFullPath(args[0]);Directory.CreateDirectory(folder);
            Safety(Path.Combine(folder,"seguridad"));
            Check(ClipPlayback.ContinueAt(7,2,10)==7&&ClipPlayback.ContinueAt(10,2,10)==2&&ClipPlayback.EndPreview(2,10)==7,"La reproducción no conserva el cursor.");
            foreach(string cue in new[]{"started","completed","failed"}){
                byte[] wave=(byte[])typeof(ActionSounds).GetField(cue,BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
                using(var stream=new MemoryStream(wave))using(var player=new System.Media.SoundPlayer(stream))player.Load();
                Check(wave.Length>44&&wave.Length<20000,"Aviso de audio inválido o demasiado grande.");
            }
            controls=new ControlWindow();var ui=(FrameworkElement)controls.Content;
            ((CheckBox)ui.FindName("ConfirmSounds")).IsChecked=false;
            var presets=(ComboBox)ui.FindName("Preset");Check(presets.Items.Count==12,"No están todos los estilos.");
            for(int i=0;i<12;i++){presets.SelectedIndex=i;ui.Measure(new Size(1000,900));}
            presets.SelectedItem="Sin ajustes";Check(((Slider)ui.FindName("Sharp")).Value==0&&((Slider)ui.FindName("Gamma")).Value==1,"El estilo sin ajustes no es neutro.");
            presets.SelectedItem="Frío suave";Check(((Slider)ui.FindName("Warmth")).Value<0,"El estilo frío no se aplica.");
            ((Slider)ui.FindName("Sharp")).Value=1.15;((Slider)ui.FindName("Brightness")).Value=.04;
            ((Button)ui.FindName("SaveStyle")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            ((Slider)ui.FindName("Sharp")).Value=.2;((Button)ui.FindName("LoadStyle")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(Math.Abs(((Slider)ui.FindName("Sharp")).Value-1.15)<.0001,"No se recuperó el estilo personal.");
            var saved=new System.Xml.XmlDocument();saved.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ajustes.xml"));
            Check(ImageStyles.ReadPersonal(saved.DocumentElement)!=null,"No se persistió el estilo.");
            ui.Width=880;ui.Height=620;var tabs=(TabControl)ui.FindName("Sections");
            foreach(int tab in new[]{1,3,5}){tabs.SelectedIndex=tab;ui.Measure(new Size(880,620));ui.Arrange(new Rect(0,0,880,620));ui.UpdateLayout();Render(ui,Path.Combine(folder,"panel-"+tab+".png"));}
            string mediaFolder=Path.Combine(folder,"clip");Directory.CreateDirectory(mediaFolder);string source=Path.Combine(mediaFolder,"original.mp4");
            using(var p=SceneFiles.Start("-f lavfi -i testsrc2=size=320x180:rate=60 -f lavfi -i sine=frequency=440:sample_rate=44100 -t 3 -c:v libx264 -pix_fmt yuv420p -c:a aac "+SceneFiles.Quote(source),false)){
                var errors=p.StandardError.ReadToEndAsync();Check(p.WaitForExit(20000)&&p.ExitCode==0,"No se creó el medio de prueba: "+errors.Result);
            }
            var scene=Field(controls,"sceneControls");scene.GetType().GetField("lastVideo",Private).SetValue(scene,source);
            scene.GetType().GetMethod("Refresh",Private).Invoke(scene,null);
            Check(((FrameworkElement)ui.FindName("LastClipBar")).Visibility==Visibility.Visible,"No aparece la opción del último clip.");
            tabs.SelectedIndex=3;ui.Measure(new Size(880,620));ui.Arrange(new Rect(0,0,880,620));Render(ui,Path.Combine(folder,"panel-3.png"));
            owner=new Window{ShowActivated=false,ShowInTaskbar=false,Opacity=0,Width=1000,Height=800};owner.Show();
            editor=new SceneEditor(owner,ui.Resources,source,"Prueba"){ShowActivated=false,ShowInTaskbar=false,Opacity=0};
            ((System.Windows.Controls.MediaElement)Field(editor,"media")).Volume=0;
            editor.Show();Wait(()=>(bool)Field(editor,"ready"),"No se pudo abrir el MP4 en el editor.");
            Check(!((TextBox)Field(editor,"fileName")).IsReadOnly,"El estilo de atajos bloqueó la edición del nombre.");
            var cursor=(Slider)Field(editor,"position");cursor.Value=1.2;
            typeof(SceneEditor).GetMethod("TogglePlayback",Private).Invoke(editor,null);
            Check(Math.Abs(cursor.Value-1.2)<.02,"▶ volvió al inicio en lugar de continuar.");
            typeof(SceneEditor).GetMethod("Pause",Private).Invoke(editor,null);
            string before=Hash(source);((TextBox)Field(editor,"fileName")).Text="Mi escena";
            Await((Task)typeof(SceneEditor).GetMethod("Export",Private).Invoke(editor,null));
            string result=Path.Combine(mediaFolder,"Mi escena.mp4");
            Check(File.Exists(result)&&!File.Exists(source)&&Hash(result)==before,"Renombrar recodificó el vídeo o dejó dos archivos.");
            Wait(()=>(bool)Field(editor,"ready"),"No se recargó la vista previa.");
            Check(Math.Abs(cursor.Value-1.2)<.12,"Guardar el nombre perdió la posición de reproducción.");
            ((Slider)Field(editor,"start")).Value=.5;((Slider)Field(editor,"end")).Value=1.8;
            ((Button)Field(editor,"reviewEnd")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            typeof(SceneEditor).GetMethod("Pause",Private).Invoke(editor,null);
            cursor.Value=1.2;
            Await((Task)typeof(SceneEditor).GetMethod("Export",Private).Invoke(editor,null));
            Check(Directory.GetFiles(mediaFolder,"*.mp4").Length==1&&File.Exists(result),"Recortar dejó copias adicionales.");
            double duration=SceneFiles.Duration(result,-1);Check(duration>1.15&&duration<1.5,"El recorte no respetó el tramo.");
            Wait(()=>(bool)Field(editor,"ready"),"No se pudo continuar editando tras guardar.");
            Check(Math.Abs(cursor.Value-.7)<.12,"El recorte no conservó el cursor relativo al nuevo tramo.");
            Check(Math.Abs(((Slider)Field(editor,"end")).Maximum-duration)<.02,"La línea de tiempo perdió fracciones de segundo.");
            var content=(FrameworkElement)editor.Content;content.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,PixelFormats.Pbgra32);
            var visual=new DrawingVisual();using(var drawing=visual.RenderOpen())drawing.DrawRectangle(new VisualBrush(content),null,new Rect(0,0,content.ActualWidth,content.ActualHeight));bmp.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var output=File.Create(Path.Combine(folder,"editor.png")))png.Save(output);
            Console.WriteLine("PASS: WAV válidos; 12 estilos y persistencia; ▶ continúa; renombrar sin recodificar; recorte único de 1,3 s; colisiones, bloqueos y reversión protegidos.");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{if(editor!=null)editor.Close();if(owner!=null)owner.Close();if(controls!=null)controls.Close();ActionSounds.Dispose();}
    }
}
