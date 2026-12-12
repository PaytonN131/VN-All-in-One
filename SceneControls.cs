using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed class SceneControls : IDisposable {
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern short VkKeyScanEx(char ch, IntPtr layout);
    readonly Window owner;
    readonly FrameworkElement ui;
    readonly Func<SceneLook> look;
    readonly AudioClips audioClips;
    readonly TextBlock status, keys;
    readonly ComboBox resolution, videoFps;
    readonly ComboBoxItem automaticResolution=new ComboBoxItem{Content="Del juego · automática"};
    readonly Button record, screenshot, edit;
    readonly DispatcherTimer timer;
    readonly string[] keyLabels = { "{", "}", "<" };
    readonly bool[] registered = new bool[3];
    readonly ShortcutBinding[] shortcuts=new ShortcutBinding[3];
    Choice target;
    IntPtr hwnd, currentLayout;
    bool attempted, capturing, readyCuePlayed;
    FastSceneRecording recording;
    PreparedScene prepared;
    readonly LunaPreferences lunaPreferences;
    SceneEditor editor;
    string lastVideo, notice;

    public SceneControls(Window owner, FrameworkElement ui, Func<SceneLook> look, AudioClips audioClips, ShortcutCatalog catalog,LunaPreferences lunaPreferences=null) {
        this.lunaPreferences=lunaPreferences??new LunaPreferences();
        this.owner = owner; this.ui = ui; this.look = look;
        this.audioClips = audioClips;
        status = (TextBlock)ui.FindName("SceneStatus"); keys = (TextBlock)ui.FindName("SceneKeys");
        resolution = (ComboBox)ui.FindName("SceneResolution");
        resolution.Items.Add(automaticResolution);resolution.Items.Add("1080p"); resolution.Items.Add("720p"); resolution.SelectedIndex = 0;
        videoFps = (ComboBox)ui.FindName("SceneFps");
        videoFps.Items.Add("60 FPS"); videoFps.Items.Add("30 FPS"); videoFps.SelectedIndex = 0;
        record = (Button)ui.FindName("SceneRecord"); screenshot = (Button)ui.FindName("SceneScreenshot"); edit = (Button)ui.FindName("SceneEdit");
        record.Click += delegate { if (recording != null) Stop(); else Start(); };
        screenshot.Click += delegate { Screenshot(); };
        edit.Click += delegate { if(File.Exists(lastVideo))OpenEditor(lastVideo);else Edit(); };
        ((Button)ui.FindName("SceneBrowse")).Click+=delegate{Edit();};
        ((Button)ui.FindName("EditLastQuick")).Click+=delegate{if(File.Exists(lastVideo))OpenEditor(lastVideo);};
        ((Button)ui.FindName("VideoFolder")).Click+=delegate{try{CaptureFiles.OpenFolder("Clips",target);}catch(Exception ex){notice="No se pudo abrir la carpeta: "+ex.Message;}Refresh();};
        ((Button)ui.FindName("ScreenshotFolder")).Click+=delegate{try{CaptureFiles.OpenFolder("Capturas",target);}catch(Exception ex){notice="No se pudo abrir la carpeta: "+ex.Message;}Refresh();};
        ((Button)ui.FindName("SceneRename")).Click+=delegate{
            try{string renamed=CaptureFiles.RenameDialog(owner,ui.Resources,"Clips");if(renamed!=null){lastVideo=renamed;notice="Clip renombrado: "+renamed;}}
            catch(Exception ex){notice="No se pudo renombrar: "+ex.Message;}Refresh();
        };
        string[] controls={"VideoStartKey","VideoStopKey","ScreenshotKey"};
        string[] actions={"Iniciar clip","Detener clip","Capturar PNG"};
        string symbols="{}<";
        for(int i=0;i<3;i++){
            uint[] symbol=ShortcutBinding.Symbol(symbols[i]);
            shortcuts[i]=catalog.Add(ui,controls[i],actions[i],symbol[0],symbol[1],symbols[i].ToString());
            shortcuts[i].Changed+=delegate{Unregister();UpdateKeyLabels();};
        }
        UpdateKeyLabels();
        timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(100) };
        timer.Tick += delegate { Refresh(); };
        Refresh();
    }

    public void Initialize(IntPtr handle) { hwnd = handle; timer.Start(); }
    public void Load(System.Xml.XmlElement node) {
        for(int i=0;i<3;i++)shortcuts[i].Load(node,"atajoEscena"+i);
        UpdateKeyLabels();
        string selected=node.GetAttribute("clipsResolucion45");
        resolution.SelectedIndex=selected=="720p"?2:selected=="1080p"?1:0;
        videoFps.SelectedIndex = node.GetAttribute("clipsFps") == "30" ? 1 : 0;
    }
    public void Save(System.Xml.XmlWriter writer) {
        for(int i=0;i<3;i++)shortcuts[i].Save(writer,"atajoEscena"+i);
        writer.WriteAttributeString("clipsResolucion45",resolution.SelectedIndex==0?"automatica":resolution.SelectedIndex==1?"1080p":"720p");
        writer.WriteAttributeString("clipsFps", videoFps.SelectedIndex == 1 ? "30" : "60");
    }

    public void Select(Choice game) {
        if (target != null && target.H == game.H && target.Pid == game.Pid) return;
        if (recording != null) Stop();
        if(prepared!=null)prepared.Dispose();
        target = game; Unregister(); notice = null;
        prepared=new PreparedScene(game,lunaPreferences);
        Refresh();
    }

    bool Valid() {
        if (target == null || !Native.IsWindow(target.H)) return false;
        uint pid;
        Native.GetWindowThreadProcessId(target.H, out pid);
        return pid == target.Pid && !Native.IsIconic(target.H);
    }

    void Refresh() {
        bool valid = Valid();
        if(valid){try{var bounds=BorderlessWindow.ClientBounds(target.H);valid=bounds.Width>1&&bounds.Height>1;string label="Del juego · "+bounds.Width+" × "+bounds.Height;if(!Equals(automaticResolution.Content,label))automaticResolution.Content=label;}catch(InvalidOperationException){valid=false;}}
        if (!valid && recording != null) Stop();
        if (valid && Native.GetForegroundWindow() == target.H && hwnd != IntPtr.Zero) {
            uint pid;
            uint thread = Native.GetWindowThreadProcessId(target.H, out pid);
            IntPtr layout = GetKeyboardLayout(thread);
            if (!attempted || currentLayout != layout) Register(layout);
        } else if (attempted) Unregister();

        record.IsEnabled = recording == null ? valid&&prepared!=null&&prepared.Ready&&prepared.Error==null : !recording.Stopping;
        resolution.IsEnabled = recording == null;
        videoFps.IsEnabled = recording == null;
        screenshot.IsEnabled = valid && !capturing&&prepared!=null&&prepared.Ready;
        edit.IsEnabled = recording == null;
        bool hasLast=File.Exists(lastVideo);
        edit.Content=hasLast?"Editar último clip":"Abrir editor de clip…";
        ((TextBlock)ui.FindName("LastVideoInfo")).Text=hasLast?"Último clip: "+Path.GetFileName(lastVideo):"Cuando termines de grabar, podrás abrir el clip aquí sin buscarlo.";
        ((FrameworkElement)ui.FindName("LastClipBar")).Visibility=hasLast?Visibility.Visible:Visibility.Collapsed;
        ((TextBlock)ui.FindName("LastClipName")).Text=hasLast?Path.GetFileName(lastVideo):"";
        ((Button)ui.FindName("EditLastQuick")).IsEnabled=recording==null;
        record.Content = recording == null ? "Grabar MP4 con filtro" : recording.Stopping ? "Finalizando…" : "Detener clip";
        if (recording != null && recording.HasFrames && !recording.Stopping && !readyCuePlayed) {
            readyCuePlayed = true;
            ActionSounds.Start();
        }
        string state = recording == null ? "" : recording.Stopping ? "Finalizando MP4… " :
            "● Grabando · " + recording.Width+" × "+recording.Height+" · "+recording.RecordedElapsed.ToString(@"mm\:ss") + "  ";
        if (capturing) state += "Capturando PNG… ";
        if(recording!=null&&prepared!=null&&prepared.LunaNotice!=null)state+=prepared.LunaNotice+" ";
        string message = state + (notice ?? (valid ? prepared!=null&&prepared.Error!=null?prepared.Error:prepared!=null&&prepared.LunaNotice!=null?prepared.LunaNotice:
            prepared!=null&&prepared.Ready?"Captura lista · Se prioriza calidad, sin límite de peso.":"Preparando captura…" : "Selecciona la ventana del juego."));
        if (status.Text != message) status.Text = message;
        ((TextBlock)ui.FindName("ScreenshotStatus")).Text=message;
    }

    void Register(IntPtr layout) {
        Unregister();
        attempted = true; currentLayout = layout;
        for (int i = 0; i < shortcuts.Length; i++) {
            registered[i]=shortcuts[i].Register(hwnd,4+i);
        }
        UpdateKeyLabels();
    }

    void UpdateKeyLabels(){
        for(int i=0;i<3;i++)keyLabels[i]=shortcuts[i].Label+(attempted&&!registered[i]?" (ocupada; cambia en Teclas)":"");
        keys.Text="Grabar: "+keyLabels[0]+"\nDetener: "+keyLabels[1];
        ((TextBlock)ui.FindName("ScreenshotKeys")).Text="Captura PNG: "+keyLabels[2]+" · Cámbiala en Teclas";
    }

    void Unregister() {
        for (int i = 0; i < registered.Length; i++) {
            if (registered[i]) Native.UnregisterHotKey(hwnd, 4 + i);
            registered[i] = false;
        }
        attempted = false;
    }

    public void Hotkey(int id) {
        if (!Valid() || Native.GetForegroundWindow() != target.H) return;
        if (id == 4) Start();
        else if (id == 5) {if(recording!=null)Stop();else{notice="No hay un clip en grabación para detener.";ActionSounds.Error();Refresh();}}
        else if (id == 6) Screenshot();
    }

    async void Start() {
        if (recording != null || !Valid()||prepared==null||!prepared.Ready) {ActionSounds.Error();return;}
        try {
            int limit = resolution.SelectedIndex==0?0:resolution.SelectedIndex==2?720:1080;
            int fps = videoFps.SelectedIndex == 1 ? 30 : 60;
            string game=CaptureFiles.Game(target);
            string path = SceneFiles.Output(CaptureFiles.Folder("Clips",game), game, ".mp4");
            SceneLook recordingLook = look();
            readyCuePlayed = false;
            recording = prepared.Start(audioClips.AcquireVideoAudio(),recordingLook,path,limit,fps);
            notice = "";
            Refresh();
            lastVideo = await recording.Result;
            if(!readyCuePlayed)ActionSounds.Start();
            ActionSounds.Success();
            notice = "Clip con filtro guardado en " + lastVideo;
            if(recording.CompletionNotice!=null)notice=recording.CompletionNotice+"\n"+notice;
        } catch (Exception ex) { notice = "No se pudo grabar: " + ex.GetBaseException().Message;ActionSounds.Error(); }
        finally { audioClips.ReleaseVideoAudio(); recording = null; Refresh(); }
    }

    void Stop() { if (recording != null) recording.Stop(); }

    async void Screenshot() {
        if (!Valid() || capturing) {ActionSounds.Error();return;}
        capturing = true; notice = "";
        ActionSounds.Start();
        Refresh();
        try {
            SceneLook settings = look();
            string game=CaptureFiles.Game(target),path=null;
            if(prepared==null)throw new IOException("Selecciona la ventana primero.");
            SceneFrame frame=await prepared.Photo(settings);
            var image=BitmapSource.Create(frame.Width,frame.Height,96,96,PixelFormats.Bgra32,null,frame.Pixels,frame.Width*4);
            image.Freeze();
            await Task.Run(delegate{
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
                try{using(var output=CaptureFiles.NewScreenshot(game)){path=output.Name;png.Save(output);}}
                catch{if(path!=null&&File.Exists(path))File.Delete(path);throw;}
            });
            notice = "Captura guardada en " + path;
            if(frame.LunaIssue!=null)notice=frame.LunaIssue+"\n"+notice;
            ActionSounds.Success();
        } catch (Exception ex) { notice = "No se pudo guardar la captura: " + ex.GetBaseException().Message;ActionSounds.Error(); }
        finally { capturing = false; Refresh(); }
    }

    void Edit() {
        try {
            Directory.CreateDirectory(SceneFiles.Clips);
            var file = new Microsoft.Win32.OpenFileDialog { Title = "Abrir clip para recortar",
                Filter = "Clip MP4 (*.mp4)|*.mp4", InitialDirectory = File.Exists(lastVideo)?Path.GetDirectoryName(lastVideo):SceneFiles.Clips,
                FileName = File.Exists(lastVideo) ? Path.GetFileName(lastVideo) : "" };
            if (file.ShowDialog(owner) != true) return;
            OpenEditor(file.FileName);
        } catch (Exception ex) { notice = "No se pudo abrir el editor: " + ex.Message;ActionSounds.Error(); Refresh(); }
    }

    void OpenEditor(string path) {
        if(editor!=null){
            if(String.Equals(editor.CurrentFile,path,StringComparison.OrdinalIgnoreCase)||editor.Busy){editor.Activate();return;}
            if(editor.HasPendingEdits&&MessageBox.Show(editor,"¿Abrir el otro clip sin aplicar los ajustes pendientes?\nEl archivo anterior se conserva como está guardado.","Cambiar de clip",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            editor.Close();
        }
        try {
            editor = new SceneEditor(owner, ui.Resources, path,target==null?null:CaptureFiles.Game(target));
            editor.Saved+=delegate(string previous,string saved){lastVideo=saved;notice="Clip actualizado: "+Path.GetFileName(saved);Refresh();};
            editor.Recycled += delegate(string removedPath) {
                if (String.Equals(removedPath, lastVideo, StringComparison.OrdinalIgnoreCase)) lastVideo = null;
                notice = "Enviado a la Papelera: " + Path.GetFileName(removedPath);
                Refresh();
            };
            editor.Closed += delegate { editor = null; };
            editor.Show();
        } catch (Exception ex) { notice = "No se pudo abrir el editor: " + ex.Message;ActionSounds.Error(); Refresh(); }
    }

    public bool CanClose() {
        if (recording != null) {
            Stop(); notice = "El clip se está guardando. Cierra cuando termine.";
            Refresh();
            return false;
        }
        if (capturing || (editor != null && editor.Busy)) {
            notice = "Espera a que termine de guardarse el archivo."; Refresh();
            return false;
        }
        return true;
    }

    public void Dispose() { timer.Stop(); Unregister(); if(prepared!=null)prepared.Dispose(); if (editor != null) editor.Close(); }
}
