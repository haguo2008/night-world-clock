// 编译时指定 /main:Check，复用屏保代码，在隐藏测试窗口中验证嵌入式预览。
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Windows.Threading;
using System.Windows.Input;

static class Check {
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr handle,uint mode);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    static void Assert(bool ok,string why) {if(!ok)throw new Exception(why);}
    static void Render(FrameworkElement face,int w,int h,string file) {
        face.Measure(new Size(w,h));
        face.Arrange(new Rect(0,0,w,h));
        face.UpdateLayout();
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bitmap.Render(face);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=File.Create("dist/"+file+".png"))png.Save(stream);
    }
    static void Preview() {
        var p=new HwndSourceParameters("Hidden Preview Test",220,130){WindowStyle=unchecked((int)0x80000000)};
        Process child=null;
        try {
            using (var host=new HwndSource(p)) {
                var cmd=new ProcessStartInfo(Path.GetFullPath("dist/夜航世界钟.scr"),"/p "+host.Handle.ToInt64()){
                    UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
                child=Process.Start(cmd);
                IntPtr sub=IntPtr.Zero;
                for(int i=0;i<100 && !child.HasExited;i++) {
                    System.Windows.Forms.Application.DoEvents();
                    sub=GetWindow(host.Handle,5);
                    if (sub!=IntPtr.Zero) break;
                    Thread.Sleep(40);
                }
                int pid;
                GetWindowThreadProcessId(sub,out pid);
                Assert(sub!=IntPtr.Zero && pid==child.Id,"preview child not created");
                for(int i=0;i<15;i++){System.Windows.Forms.Application.DoEvents();Thread.Sleep(40);}
                Assert(!child.HasExited,"preview failed");
            }
            Assert(child.WaitForExit(3500) && child.ExitCode==0,"preview did not exit");
        } finally { if(child!=null){ if(!child.HasExited)child.Kill();child.Dispose();} }
    }
    // 测试自己的窗口。消息循环启动即检查并关闭，不向桌面发送输入。
    static void CheckWindows() {
        bool configured=false,exited=false;
        EventManager.RegisterClassHandler(typeof(Window),Window.LoadedEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs args){
            var w=(Window)sender;
            if(w.Content is StackPanel){
                configured=true;
                w.Close();
            }
        }));
        Saver.Main(new[]{"/c"});
        Assert(configured,"config window");
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Send,new Action(delegate {
            var a=Application.Current;
            var faces=a.Windows.Cast<Window>().Where(w=>w.Content is Face).ToArray();
            if(faces.Length!=1 || a.Windows.Count!=System.Windows.Forms.Screen.AllScreens.Length){
                a.Shutdown();return;
            }
            var k=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(faces[0]),0,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent};
            faces[0].RaiseEvent(k);
            exited=true;
        }));
        Saver.Main(new[]{"/s"});
        Assert(exited,"screen saver");
    }
    [STAThread] static int Main() {
        try{
            IntPtr h;
            Assert(Saver.Mode(new[]{"/P","459"},out h)=="p" && (long)h==459,"/p");
            Assert(Saver.Mode(new[]{"/c:123"},out h)=="c" && (long)h==123,"/c");
            Assert(Saver.Mode(new[]{"/S"},out h)=="s","/s");
            Assert(Saver.Mode(new string[0],out h)=="c","config");
            var utc=new DateTime(2026,3,8,6,59,0,DateTimeKind.Utc);
            Assert(Clock.Zones.Count==37,"city count");
            foreach(var city in Clock.Zones.Keys) Clock.TimeAt(city,utc);
            Assert(Clock.TimeAt("纽约",utc).Hour==1 && Clock.TimeAt("纽约",utc.AddMinutes(1)).Hour==3,"DST");
            Assert(Clock.TimeAt("新德里",utc).Minute==29,"Kolkata");
            Assert(Clock.TimeAt("东京",new DateTime(2026,12,31,15,30,0,DateTimeKind.Utc)).Year==2027,"new year");
            Console.WriteLine("OK: 37 zones, DST, midnight, arguments");
            Render(new Face(),1440,900,"win-screen");
            Render(new Face(),220,130,"win-small");
            var options=Saver.Options(new Face());
            var body=(StackPanel)options.Content;
            Render(body,430,410,"win-options");
            var cities=((StackPanel)body.Children[2]).Children.Cast<ComboBox>().ToArray();
            cities[0].SelectedItem="纽约";
            Assert(Clock.Cities.SequenceEqual(new[]{"纽约","伦敦","东京"}),"swap");
            Console.WriteLine("OK: render & city swap");
            Preview();
            Console.WriteLine("OK: embedded preview and clean exit");
            CheckWindows();
            Console.WriteLine("OK: configuration, display count and Esc exit");
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
