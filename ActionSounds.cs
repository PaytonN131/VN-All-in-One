using System;
using System.Collections.Concurrent;
using System.IO;
using System.Media;
using System.Threading;

// Short local cues. The queue never delays capture or encoding on the UI thread.
static class ActionSounds {
    static readonly BlockingCollection<byte[]> queue = new BlockingCollection<byte[]>(8);
    static readonly byte[] started = Tone(new[]{660.0}, .065),
        completed = Tone(new[]{880.0,1174.0}, .065),
        failed = Tone(new[]{300.0,220.0}, .11);
    static int initialized, disposed;
    public static volatile bool Enabled = true;
    public static void Initialize() {
        if(Interlocked.Exchange(ref initialized,1)!=0)return;
        new Thread(delegate() {
            foreach(byte[] wave in queue.GetConsumingEnumerable()) {
                if(!Enabled)continue;
                try { using(var input=new MemoryStream(wave,false))using(var player=new SoundPlayer(input))player.PlaySync(); }
                catch { /* Audio-device failures must not interrupt recording. */ }
            }
        }) { IsBackground=true,Name="Nitidez confirmation sounds" }.Start();
    }
    static void Send(byte[] wave) {
        if(!Enabled||Volatile.Read(ref disposed)!=0)return;
        Initialize();
        try { queue.TryAdd(wave); }catch(InvalidOperationException){}
    }
    public static void Start(){Send(started);}
    public static void Success(){Send(completed);}
    public static void Error(){Send(failed);}
    public static void Dispose(){if(Interlocked.Exchange(ref disposed,1)==0)queue.CompleteAdding();}
    static byte[] Tone(double[] frequencies,double seconds) {
        const int rate=22050;
        int count=(int)(seconds*rate),gap=(int)(.015*rate),samples=frequencies.Length*(count+gap);
        using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)) {
            writer.Write(0x46464952);writer.Write(36+samples*2);writer.Write(0x45564157);
            writer.Write(0x20746d66);writer.Write(16);writer.Write((short)1);writer.Write((short)1);
            writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
            writer.Write(0x61746164);writer.Write(samples*2);
            foreach(double frequency in frequencies) {
                for(int i=0;i<count;i++) {
                    double envelope=Math.Min(1,Math.Min(i/(rate*.006),(count-1-i)/(rate*.012)));
                    writer.Write((short)(Math.Sin(2*Math.PI*frequency*i/rate)*3800*Math.Max(0,envelope)));
                }
                for(int i=0;i<gap;i++)writer.Write((short)0);
            }
            writer.Flush();return stream.ToArray();
        }
    }
}
