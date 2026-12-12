using System;

// Immutable snapshots cross from the UI to the capture worker. No Luna files or
// window styles are changed; optional layers share the game's D3D11 device.
sealed class LunaOptions {
    public static readonly LunaOptions Off=new LunaOptions(false);
    public readonly bool Include;
    public LunaOptions(bool include){Include=include;}
}
sealed class LunaPreferences {public volatile LunaOptions Current=LunaOptions.Off;}
sealed class LunaState {
    public readonly int Visible,Ready,Error;
    public LunaState(int visible,int ready,int error){Visible=visible;Ready=ready;Error=error;}
    public bool Complete {get{return Error>=0&&Visible==Ready;}}
    public string Issue {get{return Error<0?"Windows no permite capturar Luna ("+Error.ToString("X8")+"). Comprueba que su captura no esté protegida.":Ready<Visible?"Esperando la imagen de Luna…":null;}}
}
