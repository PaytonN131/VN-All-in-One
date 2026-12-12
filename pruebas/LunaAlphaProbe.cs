using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
static class LunaAlphaProbe {
    [StructLayout(LayoutKind.Sequential)] struct Rect{public int L,T,R,B;}
    [DllImport("WindowCapture.dll")] static extern int NVCreate(IntPtr hwnd,out IntPtr capture);
    [DllImport("WindowCapture.dll")] static extern int NVReadLayer(IntPtr capture,Rect area,[Out]byte[] pixels,uint width,uint height);
    [DllImport("WindowCapture.dll")] static extern void NVClose(IntPtr capture);
    [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr p);
    [DllImport("user32.dll")]static extern bool GetWindowDisplayAffinity(IntPtr h,out uint flags);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int a,out Rect r,int n);
    [STAThread]static int Main(string[] args){IntPtr capture=IntPtr.Zero;try{
        SetProcessDpiAwarenessContext(new IntPtr(-4));var hwnd=new IntPtr(Int64.Parse(args[0]));uint pid,affinity;GetWindowThreadProcessId(hwnd,out pid);
        using(var p=Process.GetProcessById((int)pid))if(!p.ProcessName.StartsWith("LunaTranslator",StringComparison.OrdinalIgnoreCase))throw new Exception("La ventana ya no pertenece a Luna.");
        GetWindowDisplayAffinity(hwnd,out affinity);Rect area;Marshal.ThrowExceptionForHR(DwmGetWindowAttribute(hwnd,9,out area,16));
        int w=area.R-area.L,h=area.B-area.T;var data=new byte[checked(w*h*4)];Marshal.ThrowExceptionForHR(NVCreate(hwnd,out capture));
        var clock=Stopwatch.StartNew();int result;do{result=NVReadLayer(capture,area,data,(uint)w,(uint)h);Marshal.ThrowExceptionForHR(result);if(result!=0)Thread.Sleep(10);}while(result!=0&&clock.ElapsedMilliseconds<4000);
        if(result!=0)throw new Exception("Luna no entregó un fotograma.");
        int zero=0,partial=0,full=0,over=0;for(int i=0;i<data.Length;i+=4){int a=data[i+3];if(a==0)zero++;else if(a==255)full++;else partial++;if(data[i]>a||data[i+1]>a||data[i+2]>a)over++;}
        var frame=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,data,w*4);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(frame));using(var f=File.Create(args[1]))png.Save(f);
        Console.WriteLine("Bounds="+area.L+","+area.T+" "+w+"x"+h+" Affinity="+affinity+" AlphaZero="+zero+" Partial="+partial+" Full="+full+" RGBAboveAlpha="+over);return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(capture!=IntPtr.Zero)NVClose(capture);}}
}
