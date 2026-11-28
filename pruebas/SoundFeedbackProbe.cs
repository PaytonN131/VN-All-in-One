using System;
using System.IO;
using System.Media;
using System.Reflection;

// Plays only the three generated cue buffers; does not start or capture a game.
static class SoundFeedbackProbe {
    static int Main() {
        try {
            foreach(string cue in new[]{"started","completed","failed"}) {
                byte[] wave=(byte[])typeof(ActionSounds).GetField(cue,BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
                using(var stream=new MemoryStream(wave))using(var player=new SoundPlayer(stream)) {
                    player.Load();player.PlaySync();
                }
            }
            Console.WriteLine("PASS: Windows aceptó los avisos de inicio, confirmación y error sin excepciones de reproducción.");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
