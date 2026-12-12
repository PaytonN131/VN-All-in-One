using System;

// Immutable snapshots cross from the UI to the capture worker. No Luna files or
// window styles are changed; optional layers share the game's D3D11 device.
sealed class LunaOptions {
    public static readonly LunaOptions Off=new LunaOptions(false,false,1);
    public readonly bool Include,Adapt;
    public readonly float Gain;
    public LunaOptions(bool include,bool adapt,float gain){Include=include;Adapt=adapt;Gain=gain;}
    public static float BrightnessGain(double brightness,double contrast,double gamma){
        double value=Math.Pow(Math.Max(0,Math.Min(1,(.8-.5)*contrast+.5+brightness)),1/Math.Max(.1,gamma));
        return (float)Math.Max(.55,Math.Min(1,value/.8));
    }
}
sealed class LunaPreferences {public volatile LunaOptions Current=LunaOptions.Off;}
sealed class LunaState {
    public readonly int Visible,Ready,Error;
    public LunaState(int visible,int ready,int error){Visible=visible;Ready=ready;Error=error;}
    public bool Complete {get{return Error>=0&&Visible==Ready;}}
    public string Issue {get{return Error<0?"Windows no permite capturar Luna ("+Error.ToString("X8")+"). Comprueba que su captura no esté protegida.":Ready<Visible?"Esperando la imagen de Luna…":null;}}
}
