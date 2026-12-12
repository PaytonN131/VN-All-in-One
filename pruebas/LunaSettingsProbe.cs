using System;
using System.IO;
static class LunaSettingsProbe {
    static int Main(string[] args){try{
        string folder=Path.GetFullPath(args[0]);Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder,"vn-reading-controls.html"),"prueba local");File.WriteAllText(Path.Combine(folder,"vn-reading-background.json"),"{}");
        string file=Path.Combine(folder,"vn-reading-settings.js");
        LunaReadingControls.WriteSettings(folder,60,100,85);string before=File.ReadAllText(file);
        if(!before.Contains("\"brightness\":60"))throw new Exception("No se guardó el brillo");
        using(var locked=new FileStream(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
            bool blocked=false;try{LunaReadingControls.WriteSettings(folder,100,100,100);}catch(IOException){blocked=true;}
            if(!blocked)throw new Exception("No se respetó el bloqueo de escritura");
        }
        if(File.ReadAllText(file)!=before)throw new Exception("Un fallo alteró los ajustes anteriores");
        LunaReadingControls.WriteSettings(folder,-5,500,900);string clamped=File.ReadAllText(file);
        if(!clamped.Contains("\"brightness\":35")||!clamped.Contains("\"contrast\":125")||!clamped.Contains("\"saturation\":120"))throw new Exception("Límites incorrectos");
        if(Directory.GetFiles(folder,"*.tmp").Length!=0)throw new Exception("Quedaron archivos temporales");
        Console.WriteLine("PASS: ajustes locales, límites y reemplazo atómico; un archivo bloqueado conserva los valores anteriores.");return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
