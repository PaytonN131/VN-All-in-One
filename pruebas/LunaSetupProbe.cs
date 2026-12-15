using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
class LunaSetupProbe {
 static int checks;
 static void Assert(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("OK: "+name);checks++;}
 static string Fixture(string parent,string name){string root=Path.Combine(parent,name);Directory.CreateDirectory(Path.Combine(root,"userconfig"));File.WriteAllBytes(Path.Combine(root,"LunaTranslator.exe"),new byte[0]);File.WriteAllText(Path.Combine(root,"userconfig/config.json"),"{\"ZoomFactor2\":1.5,\"keep\":{\"value\":\"original\"}}");File.WriteAllText(Path.Combine(root,"userconfig/ui_settings.json"),"{\"backcolor\":\"#F498FF\",\"transparent\":5,\"yuanjiao_r\":15,\"backtransparent\":false,\"transparent_EX\":true}");return root;}
 static Dictionary<string,object> Read(string file){return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(file));}
 static void Main(string[] args){
  string parent=Path.Combine(args[0],"fixtures-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(parent);
  string html=File.ReadAllText(Path.Combine(args[0],"fuentes/integrations/luna/extra-reading.html")),controller=File.ReadAllText(Path.Combine(args[0],"fuentes/integrations/luna/reading-controls.html"));
  string root=Fixture(parent,"Luna O'Brien á"),user=Path.Combine(root,"userconfig");
  File.WriteAllText(Path.Combine(user,"extrahtml.html"),"<p id='custom'>Contenido previo</p>");
  string original=File.ReadAllText(Path.Combine(user,"config.json"));
  string backup=LunaSetup.Install(root,html,controller);
  Assert(LunaSetup.Configured(root),"personalizacion reconocida");
  Assert(File.ReadAllText(Path.Combine(backup,"config.json"))==original,"respaldo exacto de configuracion");
  var config=Read(Path.Combine(user,"config.json"));
  Assert(((Dictionary<string,object>)config["keep"])["value"].ToString()=="original","conserva otros ajustes");
  Assert((bool)config["useextrahtml"]&&config["rendertext_using"].ToString()=="webview","activa HTML y motor WebView");
  string extra=File.ReadAllText(Path.Combine(user,"extrahtml.html"));
  Assert(extra.Contains("Contenido previo")&&!extra.Contains("__VN_READING_"),"conserva HTML y sustituye recursos");
  Assert(extra.Contains("frame.src=\"file:")&&!extra.Contains("frame.src='file:"),"ruta con apostrofe y acento serializada para JS");
  var bg=Read(Path.Combine(user,"vn-reading-background.json"));
  Assert(bg["color"].ToString()=="rgba(244,152,255,0.05)"&&Convert.ToDouble(bg["radius"])==10,"conserva color, transparencia y escalado");
  LunaSetup.Install(root,html,controller);extra=File.ReadAllText(Path.Combine(user,"extrahtml.html"));
  Assert(extra.Split(new[]{"<!-- VN_READING_CUSTOM_START -->"},StringSplitOptions.None).Length==2,"reinstalacion sin duplicar HTML");
  Assert(Read(Path.Combine(user,"vn-reading-background.json"))["color"].ToString()=="rgba(244,152,255,0.05)","reinstalacion conserva fondo original");
  string broken=Fixture(parent,"invalida");File.WriteAllText(Path.Combine(broken,"userconfig/config.json"),"{INVALID");bool rejected=false;
  try{LunaSetup.Install(broken,html,controller);}catch{rejected=true;}
  Assert(rejected&&File.ReadAllText(Path.Combine(broken,"userconfig/config.json"))=="{INVALID","JSON invalido no se modifica");
  string blocked=Fixture(parent,"fallo-escritura"),bu=Path.Combine(blocked,"userconfig");
  string bc=File.ReadAllText(Path.Combine(bu,"config.json")),bui=File.ReadAllText(Path.Combine(bu,"ui_settings.json"));
  Directory.CreateDirectory(Path.Combine(bu,"vn-reading-controls.html"));rejected=false;
  try{LunaSetup.Install(blocked,html,controller);}catch{rejected=true;}
  Assert(rejected&&File.ReadAllText(Path.Combine(bu,"config.json"))==bc&&File.ReadAllText(Path.Combine(bu,"ui_settings.json"))==bui&&!File.Exists(Path.Combine(bu,"extrahtml.html")),"restaura ajustes si falla una escritura");
  Console.WriteLine("Comprobaciones: "+checks+". Solo carpetas ficticias; no se ejecuto Luna.");
 }
}
