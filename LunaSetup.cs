using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Only Luna's supported user HTML/configuration is changed. No game files,
// process injection, internal Luna code, credentials or translation providers.
static class LunaSetup {
    const string Begin="<!-- VN_READING_CUSTOM_START -->",End="<!-- VN_READING_CUSTOM_END -->";
    static readonly string[] Names={"config.json","ui_settings.json","extrahtml.html","vn-reading-controls.html","vn-reading-background.json","vn-reading-settings.js"};
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
    static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=16*1024*1024,RecursionLimit=256};}
    static Dictionary<string,object> Read(string path){
        var value=Json().DeserializeObject(File.ReadAllText(path)) as Dictionary<string,object>;
        if(value==null)throw new IOException("La configuración de Luna no tiene el formato esperado.");return value;
    }
    static bool Flag(Dictionary<string,object> data,string key){object value;return data.TryGetValue(key,out value)&&value is bool&&(bool)value;}
    static double Number(Dictionary<string,object> data,string key,double fallback){object value;double result;return data.TryGetValue(key,out value)&&Double.TryParse(Convert.ToString(value,CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out result)&&!Double.IsNaN(result)&&!Double.IsInfinity(result)?result:fallback;}
    public static string Executable(string root){
        if(String.IsNullOrEmpty(root))return null;
        foreach(var name in new[]{"LunaTranslator.exe","LunaTranslator_admin.exe"}){string path=Path.Combine(root,name);if(File.Exists(path))return path;}
        return null;
    }
    public static List<string> RunningRoots(){
        var roots=new List<string>();
        foreach(var name in new[]{"LunaTranslator","LunaTranslator_admin"})foreach(var p in Process.GetProcessesByName(name))using(p)try{
            string root=Path.GetDirectoryName(p.MainModule.FileName);
            if(!roots.Exists(x=>String.Equals(x,root,StringComparison.OrdinalIgnoreCase)))roots.Add(root);
        }catch{}
        return roots;
    }
    public static bool Running(string root){
        foreach(var name in new[]{"LunaTranslator","LunaTranslator_admin"})foreach(var p in Process.GetProcessesByName(name))using(p)try{
            if(String.Equals(Path.GetDirectoryName(p.MainModule.FileName),root,StringComparison.OrdinalIgnoreCase))return true;
        }catch{return true;} // Never modify config when process access prevents a safe check.
        return false;
    }
    public static bool Configured(string root){
        if(Executable(root)==null)return false;
        string user=Path.Combine(root,"userconfig");
        try{
            foreach(var name in Names)if(!File.Exists(Path.Combine(user,name)))return false;
            var config=Read(Path.Combine(user,"config.json"));var ui=Read(Path.Combine(user,"ui_settings.json"));
            object renderer;if(config.TryGetValue("rendertext_using",out renderer)&&!String.Equals(renderer as string,"webview",StringComparison.OrdinalIgnoreCase))return false;
            string extra=File.ReadAllText(Path.Combine(user,"extrahtml.html"));
            return Flag(config,"useextrahtml")&&Flag(ui,"backtransparent")&&Flag(ui,"transparent_EX")&&extra.Contains(Begin)&&extra.Contains(End)&&extra.Contains("vn-reading-background")&&extra.Contains("vn-reading-v2");
        }catch{return false;}
    }
    public static string Signature(string root){
        if(String.IsNullOrEmpty(root))return "";
        var value=new StringBuilder(root);
        foreach(var name in Names){var file=new FileInfo(Path.Combine(root,"userconfig",name));value.Append('|').Append(file.Exists?file.LastWriteTimeUtc.Ticks:0).Append(':').Append(file.Exists?file.Length:0);}
        return value.ToString();
    }
    public static string Install(string selectedRoot,string snippet,string controller){
        string root=Path.GetFullPath(selectedRoot);
        if(Executable(root)==null)throw new IOException("Selecciona la carpeta que contiene LunaTranslator.exe.");
        if(Running(root))throw new IOException("Cierra Luna Translator y vuelve a pulsar Preparar Luna. La novela puede seguir abierta.");
        string user=Path.Combine(root,"userconfig");
        if(!File.Exists(Path.Combine(user,"config.json"))||!File.Exists(Path.Combine(user,"ui_settings.json")))
            throw new IOException("Abre Luna una vez para que cree sus ajustes, ciérrala y vuelve a intentarlo.");
        var config=Read(Path.Combine(user,"config.json"));var ui=Read(Path.Combine(user,"ui_settings.json"));
        string previous=File.Exists(Path.Combine(user,"extrahtml.html"))?File.ReadAllText(Path.Combine(user,"extrahtml.html")):"";
        if(previous.Contains(Begin)!=previous.Contains(End))throw new IOException("La personalización anterior está incompleta. No se modificó nada.");
        previous=Regex.Replace(previous,@"(?s)<!-- VN_READING_CUSTOM_START -->.*?<!-- VN_READING_CUSTOM_END -->","");
        Dictionary<string,object> background;
        if(File.Exists(Path.Combine(user,"vn-reading-background.json")))background=Read(Path.Combine(user,"vn-reading-background.json"));
        else{
            object colorValue;string color=ui.TryGetValue("backcolor",out colorValue)?colorValue as string:null;
            if(color==null||!Regex.IsMatch(color,@"^#[0-9a-fA-F]{6}$"))throw new IOException("No reconozco el color de fondo de esta versión de Luna. No se modificó nada.");
            int r=Convert.ToInt32(color.Substring(1,2),16),g=Convert.ToInt32(color.Substring(3,2),16),b=Convert.ToInt32(color.Substring(5,2),16);
            double opacity=Math.Max(0,Math.Min(1,Number(ui,"transparent",100)/100));
            if(Flag(ui,"backtransparent"))opacity=0;else if(!Flag(ui,"transparent_EX"))opacity=Math.Max(1.0/255,opacity);
            double zoom=Number(config,"ZoomFactor2",1);if(zoom<=0)zoom=1;
            background=new Dictionary<string,object>{{"color",String.Format(CultureInfo.InvariantCulture,"rgba({0},{1},{2},{3:0.########})",r,g,b,opacity)},{"radius",Math.Max(0,Number(ui,"yuanjiao_r",0)/zoom)}};
        }
        object bgColor,bgRadius;
        if(!background.TryGetValue("color",out bgColor)||!(bgColor is string)||!background.TryGetValue("radius",out bgRadius))throw new IOException("No reconozco la personalización anterior del fondo de Luna.");
        if(!snippet.Contains(Begin)||!snippet.Contains(End)||!snippet.Contains("__VN_READING_URL__")||!controller.Contains("VNReadingApplySettings"))throw new IOException("Faltan los recursos de Luna en esta entrega.");
        config["useextrahtml"]=true;
        config["rendertext_using"]="webview";
        ui["backtransparent"]=true;ui["transparent_EX"]=true;
        snippet=snippet.Replace("'__VN_READING_URL__'",Json().Serialize(new Uri(Path.Combine(user,"vn-reading-controls.html")).AbsoluteUri)).Replace("__VN_READING_BACKGROUND__",Json().Serialize(background));
        var originals=new Dictionary<string,byte[]>();
        foreach(var name in Names){string file=Path.Combine(user,name);originals[name]=File.Exists(file)?File.ReadAllBytes(file):null;}
        string backup=Path.Combine(user,"respaldo-brillo-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
        Directory.CreateDirectory(backup);
        foreach(var entry in originals)if(entry.Value!=null)File.WriteAllBytes(Path.Combine(backup,entry.Key),entry.Value);
        var existed=new Dictionary<string,bool>();foreach(var entry in originals)existed[entry.Key]=entry.Value!=null;
        File.WriteAllText(Path.Combine(backup,"archivos-previos.json"),Json().Serialize(existed),Utf8);
        var changes=new Dictionary<string,string>{{"config.json",Json().Serialize(config)},{"ui_settings.json",Json().Serialize(ui)},
            {"extrahtml.html",previous+Environment.NewLine+snippet},{"vn-reading-controls.html",controller},
            {"vn-reading-background.json",Json().Serialize(background)}};
        if(originals["vn-reading-settings.js"]==null)changes["vn-reading-settings.js"]="window.VNReadingApplySettings(null);";
        if(Running(root))throw new IOException("Luna se abrió durante la preparación. Ciérrala y vuelve a intentarlo.");
        foreach(var entry in originals){string file=Path.Combine(user,entry.Key);byte[] now=File.Exists(file)?File.ReadAllBytes(file):null;
            if(!Same(entry.Value,now))throw new IOException("Los ajustes de Luna cambiaron durante la preparación. No se aplicó la personalización.");}
        try{
            foreach(var entry in changes)AtomicWrite(Path.Combine(user,entry.Key),entry.Value);
        }catch(Exception failure){
            bool failed=false;
            foreach(var entry in originals)try{string file=Path.Combine(user,entry.Key);byte[] now=File.Exists(file)?File.ReadAllBytes(file):null;
                if(Same(now,entry.Value))continue;
                if(entry.Value!=null)File.WriteAllBytes(file,entry.Value);else if(File.Exists(file))File.Delete(file);
            }catch{failed=true;}
            if(failed)throw new IOException("No se pudo completar la preparación. Conserva el respaldo para restaurar Luna: "+backup,failure);
            throw;
        }
        return backup;
    }
    static bool Same(byte[] a,byte[] b){if(a==null||b==null)return a==b;if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
    static void AtomicWrite(string file,string content){string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(temp,content,Utf8);if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}finally{if(File.Exists(temp))File.Delete(temp);}}
}
