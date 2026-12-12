using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xml;

sealed class LunaReadingControls : IDisposable {
    readonly Slider[] sliders;
    readonly TextBlock[] values;
    readonly TextBlock status;
    readonly DispatcherTimer delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
    bool loading;
    string folder;
    public LunaReadingControls(FrameworkElement ui){
        string[] names={"LunaReadingBrightness","LunaReadingContrast","LunaReadingColor"};
        sliders=new Slider[3];values=new TextBlock[3];status=(TextBlock)ui.FindName("LunaReadingStatus");
        for(int i=0;i<3;i++){sliders[i]=(Slider)ui.FindName(names[i]);values[i]=(TextBlock)ui.FindName(names[i]+"Value");sliders[i].ValueChanged+=delegate{Refresh();if(!loading){delay.Stop();delay.Start();}};}
        delay.Tick+=delegate{delay.Stop();Apply();};
        ((Button)ui.FindName("LunaReadingApply")).Click+=delegate{delay.Stop();Apply();};
        ((Button)ui.FindName("LunaReadingOriginal")).Click+=delegate{Preset(100,100,100);};
        ((Button)ui.FindName("LunaReadingSoft")).Click+=delegate{Preset(80,100,95);};
        ((Button)ui.FindName("LunaReadingNight")).Click+=delegate{Preset(60,100,85);};
        Refresh();
    }
    void Refresh(){for(int i=0;i<3;i++)values[i].Text=((int)sliders[i].Value)+"%";}
    void Preset(int brightness,int contrast,int color){loading=true;sliders[0].Value=brightness;sliders[1].Value=contrast;sliders[2].Value=color;loading=false;Refresh();delay.Stop();Apply();}
    static bool Installed(string path){return !String.IsNullOrEmpty(path)&&File.Exists(Path.Combine(path,"vn-reading-controls.html"))&&File.Exists(Path.Combine(path,"vn-reading-background.json"));}
    string FindFolder(){
        foreach(string name in new[]{"LunaTranslator","LunaTranslator_admin"})foreach(var process in Process.GetProcessesByName(name))using(process)try{
            var path=Path.Combine(Path.GetDirectoryName(process.MainModule.FileName),"userconfig");if(Installed(path))return folder=path;
        }catch{}
        return Installed(folder)?folder:null;
    }
    public static void WriteSettings(string target,int brightness,int contrast,int color){
        if(!Installed(target))throw new IOException("Falta la personalización de brillo de Luna.");
        string json=String.Format(CultureInfo.InvariantCulture,"window.VNReadingApplySettings({{\"brightness\":{0},\"contrast\":{1},\"saturation\":{2}}});",Math.Max(35,Math.Min(100,brightness)),Math.Max(80,Math.Min(125,contrast)),Math.Max(0,Math.Min(120,color)));
        string file=Path.Combine(target,"vn-reading-settings.js"),temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temp,json,new UTF8Encoding(false));if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    void Apply(){try{var target=FindFolder();if(target==null){status.Text="Abre Luna con la personalización instalada y pulsa Aplicar a Luna.";return;}WriteSettings(target,(int)sliders[0].Value,(int)sliders[1].Value,(int)sliders[2].Value);status.Text="Aplicado al texto y al fondo de Luna. La traducción no muestra controles.";}catch(Exception ex){status.Text="No se pudo actualizar Luna: "+ex.Message;}}
    public void Load(XmlElement node){loading=true;try{for(int i=0;i<3;i++){int n;if(Int32.TryParse(node.GetAttribute("lunaLectura"+i),out n))sliders[i].Value=Math.Max(sliders[i].Minimum,Math.Min(sliders[i].Maximum,n));}folder=node.GetAttribute("lunaCarpetaAjustes");}finally{loading=false;Refresh();}}
    public void Save(XmlWriter writer){for(int i=0;i<3;i++)writer.WriteAttributeString("lunaLectura"+i,((int)sliders[i].Value).ToString(CultureInfo.InvariantCulture));writer.WriteAttributeString("lunaCarpetaAjustes",folder??"");}
    public void Dispose(){if(delay.IsEnabled){delay.Stop();Apply();}}
}
