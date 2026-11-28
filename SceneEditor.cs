using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

static class ClipPlayback {
    public static double ContinueAt(double position,double first,double last) {
        return position<first||position>=last-.001?first:position;
    }
    public static double EndPreview(double first,double last){return Math.Max(first,last-3);}
}

sealed class SceneEditor : Window {
    string source;
    readonly string outputFolder;
    readonly TextBox fileName=new TextBox{IsReadOnly=false,Cursor=Cursors.IBeam,ToolTip="Nombre final del clip, sin .mp4",Margin=new Thickness(0,5,0,8)};
    readonly Button folderButton=new Button{Content="Abrir carpeta"};
    readonly MediaElement media=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,ScrubbingEnabled=true,Stretch=Stretch.Uniform};
    readonly Slider position=new Slider(),start=new Slider(),end=new Slider();
    readonly TextBlock positionTime=new TextBlock{Margin=new Thickness(0,0,0,8)},trimInfo=new TextBlock{TextWrapping=TextWrapping.Wrap},status=new TextBlock{TextWrapping=TextWrapping.Wrap};
    readonly Button play=new Button{Content="▶ Reproducir",ToolTip="Continúa desde el cursor dentro del tramo elegido. Espacio: reproducir o pausar."},
        stop=new Button{Content="↶ Al inicio",ToolTip="Volver al inicio del tramo seleccionado"},
        reviewEnd=new Button{Content="▶ Ver final",ToolTip="Revisar solo los últimos 3 segundos de la selección"},
        stepBack=new Button{Content="−0,1 s"},stepForward=new Button{Content="+0,1 s"},
        save=new Button{Content="Guardar cambios · reemplazar clip"},
        recycle=new Button{Content="Enviar clip a la Papelera"},
        markStart=new Button{Content="Usar cursor como inicio"},markEnd=new Button{Content="Usar cursor como final"};
    readonly CheckBox loop=new CheckBox{Content="Repetir selección",Margin=new Thickness(0,10,0,0)};
    readonly DispatcherTimer timer;
    readonly System.Threading.CancellationTokenSource previewCancellation=new System.Threading.CancellationTokenSource();
    readonly List<string> temporaryPreviews=new List<string>();
    string previewPath;
    bool preparingPreview,ready,updating,playing,closed,exporting,removing,resetRange=true;
    int generation;
    double pendingPosition;
    public bool Busy{get{return exporting||removing;}}
    public string CurrentFile{get{return source;}}
    public bool HasPendingEdits{get{return ready&&(start.Value>.000001||Math.Abs(end.Value-end.Maximum)>.000001||!String.Equals(fileName.Text,Path.GetFileNameWithoutExtension(source),StringComparison.Ordinal));}}
    public event Action<string> Recycled;
    public event Action<string,string> Saved;

    public SceneEditor(Window owner,ResourceDictionary style,string source,string game=null) {
        Owner=owner;this.source=Path.GetFullPath(source);outputFolder=Path.GetDirectoryName(this.source);Resources.MergedDictionaries.Add(style);
        Title="Nitidez VN · Editar clip";Width=Math.Min(1880,SystemParameters.WorkArea.Width-30);Height=Math.Min(1020,SystemParameters.WorkArea.Height-25);
        MinWidth=940;MinHeight=680;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Background=new SolidColorBrush(Color.FromRgb(33,29,38));Foreground=Brushes.White;
        Grid main;StackPanel side;EditorLayout.ClipShell(this,"Editar clip","Revisa el tramo, elige un nombre y guarda un único archivo final.",out main,out side);
        media.SnapsToDevicePixels=true;media.UseLayoutRounding=true;
        main.Children.Add(new Border{Background=Brushes.Black,Child=media,CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,0,12)});
        var transport=new StackPanel();Grid.SetRow(transport,1);main.Children.Add(transport);
        transport.Children.Add(position);transport.Children.Add(positionTime);
        EditorLayout.Buttons(transport,play,stop,reviewEnd,stepBack,stepForward);transport.Children.Add(loop);
        transport.Children.Add(EditorLayout.Note("▶ continúa donde dejaste el cursor. Espacio pausa; ← y → avanzan 0,1 segundos."));
        var trim=EditorLayout.Card(side,"1. Elige el tramo");
        trim.Children.Add(EditorLayout.Note("Busca el momento con la barra. Usa los botones para marcar lo que quieres conservar."));
        trim.Children.Add(new TextBlock{Text="Inicio"});trim.Children.Add(start);markStart.Margin=new Thickness(0,4,0,14);trim.Children.Add(markStart);
        trim.Children.Add(new TextBlock{Text="Final"});trim.Children.Add(end);markEnd.Margin=new Thickness(0,4,0,8);trim.Children.Add(markEnd);
        trimInfo.Margin=new Thickness(0,8,0,0);trim.Children.Add(trimInfo);
        var output=EditorLayout.Card(side,"2. Nombre y archivo final");
        output.Children.Add(EditorLayout.Note("Escribe el nombre, sin .mp4. Guardar sustituye este clip por el tramo elegido: queda un único archivo final."));
        fileName.Text=Path.GetFileNameWithoutExtension(source);output.Children.Add(fileName);EditorLayout.SaveButton(save);output.Children.Add(save);
        fileName.GotKeyboardFocus+=delegate{fileName.SelectAll();};
        folderButton.Margin=new Thickness(0,0,0,14);output.Children.Add(folderButton);
        output.Children.Add(EditorLayout.Note("Si solo cambias el nombre, el vídeo no se recodifica. Si falla un recorte, el archivo previo se conserva."));
        EditorLayout.Card(side,"Estado").Children.Add(status);
        recycle.Margin=new Thickness(0,0,0,10);side.Children.Add(recycle);
        timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(33)};
        timer.Tick+=delegate{
            if(media.Position.TotalSeconds>=end.Value){if(loop.IsChecked==true)PlayFrom(start.Value);else{Pause();Seek(end.Value);}}
            else SetPosition(media.Position.TotalSeconds);
        };
        media.MediaOpened+=async delegate{
            int request=generation;
            double fallback=media.NaturalDuration.HasTimeSpan?media.NaturalDuration.TimeSpan.TotalSeconds:0;
            string loadedSource=this.source;
            Pause();
            // WPF may round MP4 duration; retain the precise file duration for trimming.
            double duration=await Task.Run(()=>SceneFiles.Duration(loadedSource,fallback));
            if(closed||removing||request!=generation)return;
            if(duration<=0){status.Text="El clip no informó su duración.";ActionSounds.Error();return;}
            updating=true;position.Maximum=start.Maximum=end.Maximum=duration;
            if(resetRange){start.Value=0;end.Value=duration;resetRange=false;}
            updating=false;ready=true;
            Seek(Math.Max(start.Value,Math.Min(end.Value,pendingPosition)));UpdateControls();
        };
        media.MediaFailed+=delegate(object sender,ExceptionRoutedEventArgs e){
            if(closed||preparingPreview||Busy)return;
            if(previewPath==null){LoadFallbackPreview();return;}
            ready=false;Pause();status.Text="No se pudo reproducir: "+e.ErrorException.Message;ActionSounds.Error();UpdateControls();
        };
        media.MediaEnded+=delegate{if(!playing)return;if(loop.IsChecked==true)PlayFrom(start.Value);else{Pause();Seek(end.Value);}};
        position.ValueChanged+=delegate{if(ready&&!updating){Pause();Seek(position.Value);}};
        start.ValueChanged+=delegate{Adjust(true);};end.ValueChanged+=delegate{Adjust(false);};
        play.Click+=delegate{TogglePlayback();};stop.Click+=delegate{Pause();Seek(start.Value);};
        reviewEnd.Click+=delegate{PlayFrom(ClipPlayback.EndPreview(start.Value,end.Value));};
        stepBack.Click+=delegate{Step(-.1);};stepForward.Click+=delegate{Step(.1);};
        markStart.Click+=delegate{start.Value=position.Value;};markEnd.Click+=delegate{end.Value=position.Value;};
        save.Click+=async delegate{await Export();};recycle.Click+=async delegate{await RecycleVideo();};
        folderButton.Click+=delegate{try{CaptureFiles.OpenPath(outputFolder);}catch(Exception ex){status.Text="No se pudo abrir la carpeta: "+ex.Message;ActionSounds.Error();}};
        PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase||Keyboard.FocusedElement is System.Windows.Controls.Primitives.ButtonBase||!ready||Busy)return;
            if(e.Key==Key.Space){TogglePlayback();e.Handled=true;}
            else if(e.Key==Key.Left||e.Key==Key.Right){Step(e.Key==Key.Left?-.1:.1);e.Handled=true;}
        };
        Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(Busy){e.Cancel=true;status.Text="Espera a que termine de guardarse el archivo antes de cerrar.";}};
        Closed+=delegate{closed=true;generation++;previewCancellation.Cancel();timer.Stop();media.Close();DeletePreviews();};
        Deactivated+=delegate{Pause();};UpdateControls();LoadMedia(0);
    }
    void LoadMedia(double cursor){generation++;pendingPosition=cursor;ready=false;media.Source=new Uri(previewPath??source);media.Play();UpdateControls();}
    async void LoadFallbackPreview(){
        preparingPreview=true;Pause();media.Close();UpdateControls();status.Text="Preparando vista previa…";
        previewPath=Path.Combine(Path.GetTempPath(),"Nitidez-previa-"+Guid.NewGuid().ToString("N")+".mp4");temporaryPreviews.Add(previewPath);
        try{await Task.Run(()=>SceneFiles.Preview(source,previewPath,previewCancellation.Token));if(!closed){status.Text="Vista previa lista.";LoadMedia(position.Value);}}
        catch(OperationCanceledException){}
        catch(Exception ex){if(!closed){status.Text="No se pudo preparar la vista previa: "+ex.GetBaseException().Message;ActionSounds.Error();}}
        finally{preparingPreview=false;if(closed)DeletePreviews();else UpdateControls();}
    }
    void DeletePreviews(){foreach(string path in temporaryPreviews)try{if(File.Exists(path))File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}}
    void SetPosition(double seconds){updating=true;position.Value=seconds;updating=false;positionTime.Text="Cursor "+Time(seconds)+" / "+Time(position.Maximum);}
    static string Time(double seconds){return TimeSpan.FromSeconds(Math.Max(0,seconds)).ToString(@"mm\:ss\.fff");}
    void Seek(double seconds){if(ready){seconds=Math.Max(0,Math.Min(position.Maximum,seconds));media.Position=TimeSpan.FromSeconds(seconds);SetPosition(seconds);}}
    void Pause(){timer.Stop();media.Pause();playing=false;play.Content="▶ Reproducir";}
    void PlayFrom(double seconds){if(!ready||Busy||preparingPreview)return;Seek(seconds);media.Play();playing=true;play.Content="❚❚ Pausar";timer.Start();}
    void TogglePlayback(){if(playing)Pause();else PlayFrom(ClipPlayback.ContinueAt(position.Value,start.Value,end.Value));}
    void Step(double delta){Pause();Seek(Math.Max(start.Value,Math.Min(end.Value,position.Value+delta)));}
    void Adjust(bool movedStart){
        if(updating||!ready)return;Pause();updating=true;
        double minimum=Math.Min(1.0/60,end.Maximum);
        if(movedStart)start.Value=Math.Max(0,Math.Min(start.Value,end.Value-minimum));else end.Value=Math.Min(end.Maximum,Math.Max(end.Value,start.Value+minimum));
        updating=false;Seek(movedStart?start.Value:end.Value);UpdateControls();
    }
    void UpdateControls(){
        bool enabled=ready&&!Busy&&!preparingPreview;
        position.IsEnabled=start.IsEnabled=end.IsEnabled=play.IsEnabled=stop.IsEnabled=reviewEnd.IsEnabled=stepBack.IsEnabled=stepForward.IsEnabled=markStart.IsEnabled=markEnd.IsEnabled=save.IsEnabled=enabled;
        loop.IsEnabled=enabled;fileName.IsEnabled=enabled;
        recycle.IsEnabled=!Busy&&!preparingPreview&&IsManagedVideo()&&File.Exists(source);
        trimInfo.Text="Desde "+Time(start.Value)+" hasta "+Time(end.Value)+"\nDuración final: "+Time(Math.Max(0,end.Value-start.Value));
    }
    async Task Export(){
        if(!ready||Busy||preparingPreview)return;
        Pause();exporting=true;UpdateControls();status.Text="Preparando el archivo final…";ActionSounds.Start();
        string temporary=null,oldSource=source;
        bool released=false;
        double first=start.Value,last=end.Value,cursor=position.Value;
        try{
            string destination=SceneFiles.EditedDestination(source,fileName.Text);
            bool trim=first>.000001||Math.Abs(last-end.Maximum)>.000001;
            if(trim){temporary=SceneFiles.EditTemporary(source);await Task.Run(()=>SceneFiles.Trim(oldSource,temporary,first,last));}
            pendingPosition=trim?Math.Max(0,Math.Min(last-first,cursor-first)):cursor;
            media.Close();media.Source=null;ready=false;released=true;generation++;await Task.Delay(150);
            string pending=temporary;
            await Task.Run(()=>SceneFiles.CommitEdit(oldSource,pending,destination));
            temporary=null;source=destination;fileName.Text=Path.GetFileNameWithoutExtension(source);resetRange=true;
            DeletePreviews();previewPath=null;
            status.Text="Guardado: "+source+"\nQuedó un único clip final.";ActionSounds.Success();
            var handler=Saved;if(handler!=null)handler(oldSource,source);
            exporting=false;
            LoadMedia(pendingPosition);
        }catch(Exception ex){
            string preserved=ex.Data["PreservedClip"] as string;
            if(preserved!=null&&File.Exists(preserved)){source=preserved;fileName.Text=Path.GetFileNameWithoutExtension(source);}
            status.Text="No se pudo guardar: "+ex.Message;ActionSounds.Error();
            if(released&&File.Exists(source)){exporting=false;LoadMedia(cursor);}
        }finally{
            if(temporary!=null)try{if(File.Exists(temporary))File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}
            exporting=false;UpdateControls();
        }
    }
    bool IsManagedVideo(){return CaptureFiles.Inside(source,SceneFiles.Clips);}
    async Task RecycleVideo(){
        if(Busy||!IsManagedVideo())return;
        if(MessageBox.Show(this,"¿Enviar este clip a la Papelera?\n\n"+Path.GetFileName(source),"Nitidez VN",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        removing=true;ready=false;Pause();media.Close();UpdateControls();
        try{await Task.Delay(150);SceneFiles.Recycle(new WindowInteropHelper(this).Handle,source);}
        catch(Exception ex){status.Text="No se pudo enviar a la Papelera: "+ex.Message;ActionSounds.Error();removing=false;LoadMedia(position.Value);return;}
        removing=false;var handler=Recycled;if(handler!=null)handler(source);Close();
    }
}
