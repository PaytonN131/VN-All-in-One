using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xml;
using System.Windows.Media;
using System.Reflection;

sealed class LunaReadingControls : IDisposable {
    readonly Slider[] sliders;
    readonly TextBlock[] values;
    readonly TextBlock status;
    readonly FrameworkElement ui;
    readonly Func<bool> gameConnected;
    readonly DispatcherTimer connections=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
    string signature="";
    bool configured;
    readonly DispatcherTimer delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
    bool loading;
    string folder;
    public LunaReadingControls(FrameworkElement ui,Func<bool> gameConnected){
        this.ui=ui;this.gameConnected=gameConnected;
        string[] names={"LunaReadingBrightness","LunaReadingContrast","LunaReadingColor"};
        sliders=new Slider[3];values=new TextBlock[3];status=(TextBlock)ui.FindName("LunaReadingStatus");
        for(int i=0;i<3;i++){sliders[i]=(Slider)ui.FindName(names[i]);values[i]=(TextBlock)ui.FindName(names[i]+"Value");sliders[i].ValueChanged+=delegate{Refresh();if(!loading){delay.Stop();delay.Start();}};}
        delay.Tick+=delegate{delay.Stop();Apply();};
        ((Button)ui.FindName("LunaReadingApply")).Click+=delegate{delay.Stop();Apply();};
        ((Button)ui.FindName("LunaReadingOriginal")).Click+=delegate{Preset(100,100,100);};
        ((Button)ui.FindName("LunaReadingSoft")).Click+=delegate{Preset(80,100,95);};
        ((Button)ui.FindName("LunaReadingNight")).Click+=delegate{Preset(60,100,85);};
        ((Button)ui.FindName("LunaPrepare")).Click+=delegate{Prepare();};
        ((Button)ui.FindName("LunaChoose")).Click+=delegate{Choose();};
        connections.Tick+=delegate{RefreshLinks();};connections.Start();RefreshLinks();
        Refresh();
    }
    void Refresh(){for(int i=0;i<3;i++)values[i].Text=((int)sliders[i].Value)+"%";}
    void Preset(int brightness,int contrast,int color){loading=true;sliders[0].Value=brightness;sliders[1].Value=contrast;sliders[2].Value=color;loading=false;Refresh();delay.Stop();Apply();}
    static bool Installed(string path){return !String.IsNullOrEmpty(path)&&LunaSetup.Configured(Path.GetDirectoryName(path));}
    string FindFolder(){
        RefreshLinks();
        return Installed(folder)?folder:null;
    }
    string Root(){return !String.IsNullOrEmpty(folder)&&LunaSetup.Executable(Path.GetDirectoryName(folder))!=null?Path.GetDirectoryName(folder):null;}
    void Light(string name,bool ready,string message,string detail){
        var label=(TextBlock)ui.FindName(name);label.Text=(ready?"● ":"● ")+message;
        label.Foreground=new SolidColorBrush(ready?Color.FromRgb(132,219,174):Color.FromRgb(232,143,158));label.ToolTip=detail;
        System.Windows.Automation.AutomationProperties.SetName(label,(ready?"Correcto: ":"No listo: ")+message+". "+detail);
    }
    void RefreshLinks(){try{
        var roots=LunaSetup.RunningRoots();var root=Root();
        if(root==null&&roots.Count==1){root=roots[0];folder=Path.Combine(root,"userconfig");}
        string current=LunaSetup.Signature(root);
        if(current!=signature){signature=current;configured=root!=null&&LunaSetup.Configured(root);}
        bool running=root!=null&&roots.Exists(x=>String.Equals(root,x,StringComparison.OrdinalIgnoreCase));
        Light("LinkGame",gameConnected(),gameConnected()?"Juego: conectado":"Juego: sin conectar","Selecciona la novela en Inicio. No indica que el filtro esté activado.");
        Light("LinkLuna",running,running?"Luna: detectada":"Luna: no detectada","Opcional. Si no usas Luna Translator, ignora este indicador.");
        Light("LinkLunaSetup",configured,configured?"Brillo: preparado":"Brillo: sin preparar","Opcional. Verifica la configuración y los archivos de Luna; no certifica que su motor WebView esté renderizando.");
        bool media=false;try{var ff=AudioFiles.FindFfmpeg();media=File.Exists(ff)&&File.Exists(Path.Combine(Path.GetDirectoryName(ff),"ffprobe.exe"));}catch{}
        Light("LinkMedia",media,media?"FFmpeg: disponible":"FFmpeg: no disponible","Los clips requieren además una NVIDIA compatible. Este indicador comprueba que existen FFmpeg y FFprobe.");
        ((TextBox)ui.FindName("LunaFolder")).Text=root??"Abre Luna para detectarla o elige LunaTranslator.exe.";
        ((TextBlock)ui.FindName("LunaSetupStatus")).Text=configured?"Personalización preparada. Abre Luna y ajusta el brillo aquí.":"Opcional: pulsa Preparar Luna para configurar el brillo, sin scripts. Si no usas Luna, ignora esta sección.";
    }catch(Exception ex){((TextBlock)ui.FindName("LunaSetupStatus")).Text="No se pudo comprobar Luna: "+ex.Message;}}
    bool Choose(){
        var dialog=new Microsoft.Win32.OpenFileDialog{Title="Selecciona LunaTranslator.exe de tu instalación",Filter="Luna Translator|LunaTranslator.exe;LunaTranslator_admin.exe",CheckFileExists=true};
        if(dialog.ShowDialog()!=true)return false;
        string root=Path.GetDirectoryName(dialog.FileName);if(LunaSetup.Executable(root)==null)return false;
        folder=Path.Combine(root,"userconfig");signature="";RefreshLinks();return true;
    }
    static string Resource(string name){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){if(stream==null)throw new IOException("Falta un recurso de la personalización de Luna.");using(var reader=new StreamReader(stream))return reader.ReadToEnd();}}
    void Prepare(){try{
        RefreshLinks();if(Root()==null&&!Choose())return;string root=Root();
        if(LunaSetup.Configured(root)){status.Text="Luna ya tiene la personalización. Puedes ajustar el brillo desde aquí.";Apply();return;}
        if(LunaSetup.Running(root)){MessageBox.Show("Encontré Luna. Cierra Luna Translator y vuelve a pulsar Preparar Luna. Puedes dejar abierta la novela. No cerraré tus programas automáticamente.","Preparar Luna",MessageBoxButton.OK,MessageBoxImage.Information);return;}
        if(MessageBox.Show("Se preparará esta instalación de Luna:\n"+root+"\n\nSe activará su HTML personalizado y WebView, conservando el texto, el fondo y tus otros ajustes. Guardaré un respaldo antes de cambiar nada. Al terminar abriré Luna.\n\n¿Continuar?","Preparar Luna",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        string backup=LunaSetup.Install(root,Resource("LunaExtraReading.html"),Resource("LunaReadingController.html"));
        signature="";RefreshLinks();WriteSettings(folder,(int)sliders[0].Value,(int)sliders[1].Value,(int)sliders[2].Value);
        status.Text="Luna preparada. Respaldo guardado en: "+backup;
        try{Process.Start(new ProcessStartInfo(LunaSetup.Executable(root)){UseShellExecute=true,WorkingDirectory=root});}catch{status.Text+=". Ábrela desde su acceso habitual.";}
    }catch(Exception ex){status.Text="No se pudo preparar Luna: "+ex.Message;signature="";RefreshLinks();}}
    public static void WriteSettings(string target,int brightness,int contrast,int color){
        if(!Installed(target))throw new IOException("Falta la personalización de brillo de Luna.");
        string json=String.Format(CultureInfo.InvariantCulture,"window.VNReadingApplySettings({{\"brightness\":{0},\"contrast\":{1},\"saturation\":{2}}});",Math.Max(35,Math.Min(100,brightness)),Math.Max(80,Math.Min(125,contrast)),Math.Max(0,Math.Min(120,color)));
        string file=Path.Combine(target,"vn-reading-settings.js"),temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temp,json,new UTF8Encoding(false));if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    void Apply(){try{var target=FindFolder();if(target==null){status.Text="Primero pulsa Preparar Luna. No necesitas ejecutar archivos de la carpeta Luna - Brillo.";return;}WriteSettings(target,(int)sliders[0].Value,(int)sliders[1].Value,(int)sliders[2].Value);status.Text="Ajuste guardado para el texto y el fondo. Con Luna abierta se aplica sin mostrar botones sobre el juego.";}catch(Exception ex){status.Text="No se pudo actualizar Luna: "+ex.Message;}}
    public void Load(XmlElement node){loading=true;try{for(int i=0;i<3;i++){int n;if(Int32.TryParse(node.GetAttribute("lunaLectura"+i),out n))sliders[i].Value=Math.Max(sliders[i].Minimum,Math.Min(sliders[i].Maximum,n));}folder=node.GetAttribute("lunaCarpetaAjustes");}finally{loading=false;Refresh();}}
    public void Save(XmlWriter writer){for(int i=0;i<3;i++)writer.WriteAttributeString("lunaLectura"+i,((int)sliders[i].Value).ToString(CultureInfo.InvariantCulture));writer.WriteAttributeString("lunaCarpetaAjustes",folder??"");}
    public void Dispose(){connections.Stop();if(delay.IsEnabled){delay.Stop();Apply();}}
}
