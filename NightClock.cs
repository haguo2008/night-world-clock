// NightClock.cs · 夜航世界钟 Windows 屏幕保护程序。使用系统 .NET Framework 4.8 离线编译。
// 在源码目录打开 Windows PowerShell，运行以下两行。
// $fx="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
// & "$fx\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:夜航世界钟.scr "/lib:$fx\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll NightClock.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("夜航世界钟")]
[assembly: System.Reflection.AssemblyProduct("夜航世界钟")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

static class Clock {
    // 用城市名保存选择，Windows 负责历史时差及夏令时。
    internal static readonly Dictionary<string,string> Zones = new Dictionary<string,string> {
        {"北京","China"}, {"上海","China"}, {"香港","China"}, {"台北","Taipei"},
        {"东京","Tokyo"}, {"首尔","Korea"}, {"新加坡","Singapore"}, {"曼谷","SE Asia"},
        {"迪拜","Arabian"}, {"新德里","India"}, {"雅加达","SE Asia"}, {"吉隆坡","Singapore"},
        {"伦敦","GMT"}, {"巴黎","Romance"}, {"柏林","W. Europe"}, {"罗马","W. Europe"},
        {"马德里","Romance"}, {"莫斯科","Russian"}, {"伊斯坦布尔","Turkey"},
        {"纽约","Eastern"}, {"洛杉矶","Pacific"}, {"多伦多","Eastern"}, {"温哥华","British Columbia"},
        {"芝加哥","Central"}, {"墨西哥城","Central Standard Time (Mexico)"},
        {"圣保罗","E. South America"}, {"利马","SA Pacific"}, {"圣地亚哥","Pacific SA"}, {"波哥大","SA Pacific"},
        {"开普敦","South Africa"}, {"开罗","Egypt"}, {"内罗毕","E. Africa"}, {"拉各斯","W. Central Africa"},
        {"悉尼","AUS Eastern"}, {"墨尔本","AUS Eastern"}, {"奥克兰","New Zealand"}, {"珀斯","W. Australia"}
    };
    internal static readonly string[] Cities = {"伦敦","纽约","东京"};
    internal static readonly int[] Levels = {100,78,55,35};
    internal static int Level = 1;
    static readonly string FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NightWorldClock","settings.txt");

    internal static DateTime TimeAt(string city, DateTime utc) {
        string zone = Zones[city];
        if (!zone.Contains("Standard Time")) zone += " Standard Time";
        try { return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(utc,zone); }
        catch (TimeZoneNotFoundException) {
            if (city != "温哥华") throw;
            return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(utc,"Pacific Standard Time");
        }
    }

    // 只有在配置窗口主动保存时才会写入偏好，不修改系统屏保或电源设置。
    internal static void Load() {
        try {
            if (!File.Exists(FileName) || new FileInfo(FileName).Length>1024) return;
            var lines=File.ReadAllLines(FileName);
            int level;
            if (lines.Length!=4 || !Int32.TryParse(lines[3],out level) || level<0 || level>=Levels.Length
                || !lines.Take(3).All(Zones.ContainsKey) || lines.Take(3).Distinct().Count()!=3) return;
            Array.Copy(lines,Cities,3);
            Level=level;
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    internal static void Save() {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        File.WriteAllLines(FileName,Cities.Concat(new[]{Level.ToString()}));
    }
}

// 复用离线网页的数字路径。只在整分钟或窗口大小改变时重绘。
sealed class Face : FrameworkElement {
    static readonly Geometry[] Digits = new string[] {
        "M0 31C0 -10 60 -10 60 31V73C60 114 0 114 0 73Z",
        "M8 22L34 1V104",
        "M1 27C4 -10 59 -9 59 26Q59 39 45 53L0 101V104H60",
        "M3 2H56L24 46H31C72 46 69 104 30 104Q8 104 1 84",
        "M47 104V1H44L0 73V76H60",
        "M56 2H7L3 50C20 32 59 36 59 71C59 109 12 114 1 87",
        "M54 13C40 -8 0 -7 0 44V74A30 30 0 1 0 0 73",
        "M0 2H60L19 104",
        "M30 48C-6 48 -6 0 30 0S66 48 30 48C-10 48 -10 104 30 104S70 48 30 48",
        "M6 91C20 112 60 111 60 60V30A30 30 0 1 0 60 31"
    }.Select(Geometry.Parse).ToArray();
    static readonly Geometry Sun=Geometry.Parse("M12 1v3m0 16v3M1 12h3m16 0h3M4.2 4.2l2.2 2.2m11.2 11.2 2.2 2.2M4.2 19.8l2.2-2.2M17.6 6.4l2.2-2.2");
    static readonly Geometry Moon=Geometry.Parse("M20.9 14.8A9.2 9.2 0 0 1 9.2 3.1a9.25 9.25 0 1 0 11.7 11.7Z M17 3v5m-2.5-2.5h5");
    static readonly Typeface Chinese=new Typeface("Microsoft YaHei UI");
    static readonly Typeface Numbers=new Typeface("Segoe UI Light");
    static readonly CultureInfo Zh=CultureInfo.GetCultureInfo("zh-CN");
    static readonly string[] Days={"前天","昨天","今天","明天","后天"};
    static readonly int[] ShiftX={0,10,-8,-11,8},ShiftY={0,-7,-10,7,10};
    static readonly int[] DigitsX={4,84,208,288};

    static Brush Ink(byte r,byte g,byte b) {
        int k=Clock.Levels[Clock.Level];
        return new SolidColorBrush(Color.FromRgb((byte)(r*k/100),(byte)(g*k/100),(byte)(b*k/100)));
    }
    static Pen Stroke(Brush color,double thickness) {
        return new Pen(color,thickness) {StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    }
    void Text(DrawingContext dc,string text,double x,double y,double size,Brush ink,bool time=false) {
        var label=new FormattedText(text,Zh,FlowDirection.LeftToRight,time?Numbers:Chinese,size,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(label,new Point(x-label.Width/2,y-label.Height/2));
    }

    protected override void OnRender(DrawingContext dc) {
        dc.DrawRectangle(Brushes.Black,null,new Rect(RenderSize));
        if (ActualWidth<=0 || ActualHeight<=0) return;
        DateTime utc=DateTime.UtcNow,local=utc.ToLocalTime();
        int shift=(int)(utc.Ticks/TimeSpan.TicksPerMinute/5%5);
        double scale=Math.Min(ActualWidth/1240,ActualHeight/860);
        if (ActualWidth<650) scale=Math.Min(ActualWidth/970,ActualHeight/650);
        dc.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));
        dc.PushTransform(new ScaleTransform(scale,scale));
        dc.PushTransform(new TranslateTransform(ShiftX[shift],ShiftY[shift]));
        Brush ink=Ink(178,194,212),soft=Ink(144,163,184),gold=Ink(197,153,96),blue=Ink(133,180,207);
        var stroke=Stroke(ink,6);
        dc.PushTransform(new TranslateTransform(-369.6,-252));
        dc.PushTransform(new ScaleTransform(2.1,2.1));
        string digits=local.ToString("HHmm",CultureInfo.InvariantCulture);
        for(int i=0;i<4;i++) {
            dc.PushTransform(new TranslateTransform(DigitsX[i],4));
            dc.DrawGeometry(null,stroke,Digits[digits[i]-'0']);
            dc.Pop();
        }
        dc.DrawEllipse(soft,null,new Point(176,36),4.5,4.5);
        dc.DrawEllipse(soft,null,new Point(176,76),4.5,4.5);
        dc.Pop(); dc.Pop();
        Text(dc,local.ToString("M月d日   ·   dddd",Zh),0,46,25,soft);
        foreach(int x in new[]{-145,145}) dc.DrawLine(new Pen(Ink(40,52,65),1),new Point(x,137),new Point(x,225));
        for(int i=0;i<3;i++) {
            int x=(i-1)*290;
            string city=Clock.Cities[i];
            DateTime t;
            try { t=Clock.TimeAt(city,utc); }
            catch (Exception e) {
                if (!(e is TimeZoneNotFoundException || e is InvalidTimeZoneException)) throw;
                Text(dc,city+" · 时区不可用",x,186,18,soft);
                continue;
            }
            bool day=t.Hour>=6 && t.Hour<18;
            dc.PushTransform(new TranslateTransform(x-city.Length*10-15,132));
            var line=Stroke(day?gold:blue,1.65);
            dc.DrawGeometry(null,line,day?Sun:Moon);
            if (day) dc.DrawEllipse(null,line,new Point(12,12),4.5,4.5);
            dc.Pop();
            Text(dc,city,x+15,144,20,soft);
            Text(dc,t.ToString("HH:mm",CultureInfo.InvariantCulture),x,196,46,Ink(163,181,200),true);
            Text(dc,Days[(t.Date-local.Date).Days+2],x,246,16,soft);
        }
        dc.Pop(); dc.Pop(); dc.Pop();
    }
}

static class Saver {
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr parent,out RECT rect);
    [StructLayout(LayoutKind.Sequential)] struct RECT {public int Left,Top,Right,Bottom;}

    // 支持 /p 123、/p:123 和 /c:123 两种参数写法。
    internal static string Mode(string[] args,out IntPtr parent) {
        parent=IntPtr.Zero;
        if (args.Length==0) return "c";
        var fields=String.Join(" ",args).Trim().Split(new[]{':',' '},StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length==0) return "";
        long hwnd;
        if (fields.Length>1 && long.TryParse(fields[1],out hwnd) && hwnd>0 && (IntPtr.Size==8 || hwnd<=Int32.MaxValue))
            parent=new IntPtr(hwnd);
        return fields[0].TrimStart('/','-').ToLowerInvariant();
    }

    [STAThread]
    public static void Main(string[] args) {
        IntPtr parent;
        string mode=Mode(args,out parent);
        if (mode!="s" && mode!="c" && mode!="p") return;
        Clock.Load();
        var face=new Face();
        var timer=new DispatcherTimer();
        timer.Tick+=delegate {
            face.InvalidateVisual();
            timer.Interval=NextMinute();
        };
        timer.Interval=NextMinute();
        timer.Start();
        if (mode=="p") {
            Preview(parent,face);
        } else if (mode=="s") {
            FullScreen(face);
        } else {
            var window=Options(face);
            RECT rc;
            if (parent!=IntPtr.Zero && GetClientRect(parent,out rc))
                new WindowInteropHelper(window).Owner=parent;
            window.ShowDialog();
        }
        timer.Stop();
    }
    static TimeSpan NextMinute() {
        return TimeSpan.FromTicks(TimeSpan.TicksPerMinute-DateTime.UtcNow.Ticks%TimeSpan.TicksPerMinute+TimeSpan.TicksPerMillisecond*20);
    }

    // 控制面板预览直接嵌入系统提供的小窗口，随宿主销毁退出。
    static void Preview(IntPtr parent,Face face) {
        RECT rc;
        if (parent==IntPtr.Zero || !GetClientRect(parent,out rc) || rc.Right<=0 || rc.Bottom<=0) return;
        var p=new HwndSourceParameters("夜航世界钟",rc.Right,rc.Bottom) {
            ParentWindow=parent,WindowStyle=0x50000000,PositionX=0,PositionY=0
        };
        using(var source=new HwndSource(p)) {
            source.SizeToContent=SizeToContent.Manual;
            source.RootVisual=face;
            var frame=new DispatcherFrame();
            source.Disposed+=delegate {frame.Continue=false;};
            Dispatcher.PushFrame(frame);
        }
    }

    // 主屏显示时钟，其他屏幕纯黑。任何一个屏幕收到输入都退出。
    static void FullScreen(Face face) {
        var app=new Application();
        var origin=Forms.Cursor.Position;
        foreach(var screen in Forms.Screen.AllScreens.OrderBy(s=>s.Primary)) {
            var r=screen.Bounds;
            var w=new Window {Title="夜航世界钟",Background=Brushes.Black,WindowStyle=WindowStyle.None,
                ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.Manual,
                ShowInTaskbar=false,ShowActivated=screen.Primary,Topmost=true,Cursor=Cursors.None};
            if (screen.Primary) w.Content=face;
            var handle=new WindowInteropHelper(w).EnsureHandle();
            var transform=HwndSource.FromHwnd(handle).CompositionTarget.TransformFromDevice;
            var bounds=Rect.Transform(new Rect(r.X,r.Y,r.Width,r.Height),transform);
            w.Left=bounds.X; w.Top=bounds.Y; w.Width=bounds.Width; w.Height=bounds.Height;
            w.PreviewKeyDown+=delegate {app.Shutdown();};
            w.PreviewMouseDown+=delegate {app.Shutdown();};
            w.PreviewMouseWheel+=delegate {app.Shutdown();};
            w.PreviewTouchDown+=delegate {app.Shutdown();};
            w.PreviewMouseMove+=delegate {
                var now=Forms.Cursor.Position;
                if (Math.Abs(now.X-origin.X)>4 || Math.Abs(now.Y-origin.Y)>4) app.Shutdown();
            };
            w.Show();
        }
        app.Deactivated+=delegate {app.Shutdown();};
        app.Run();
    }

    // 更换城市时若已在其他位置显示，则自动交换顺序。
    internal static Window Options(Face face) {
        var body=new StackPanel {Margin=new Thickness(22,18,22,20)};
        var window=new Window {Title="夜航世界钟 · 屏保设置",Content=body,Background=new SolidColorBrush(Color.FromRgb(18,23,30)),
            Foreground=Brushes.Gainsboro,FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14,
            Width=474,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,UseLayoutRounding=true};
        face.Height=210;
        body.Children.Add(face);
        body.Children.Add(new TextBlock { Text="世界时钟",Margin=new Thickness(0,18,0,8) });
        var row=new StackPanel {Orientation=Orientation.Horizontal};
        body.Children.Add(row);
        var boxes=new ComboBox[3];
        bool syncing=false;
        for(int i=0;i<3;i++) {
            int slot=i;
            var box=new ComboBox {Width=132,Height=32,Margin=new Thickness(i==0?0:9,0,0,0),VerticalContentAlignment=VerticalAlignment.Center,
                ItemsSource=Clock.Zones.Keys.ToArray(),SelectedItem=Clock.Cities[i]};
            boxes[i]=box;
            AutomationProperties.SetName(box,"城市 "+(i+1));
            row.Children.Add(box);
            box.SelectionChanged+=delegate {
                if (syncing || box.SelectedItem==null) return;
                syncing=true;
                var next=(string)box.SelectedItem;
                int other=Array.IndexOf(Clock.Cities,next);
                if(other>=0) boxes[other].SelectedItem=Clock.Cities[other]=Clock.Cities[slot];
                Clock.Cities[slot]=next;
                syncing=false;
                face.InvalidateVisual();
            };
        }
        var bar=new DockPanel {Margin=new Thickness(0,22,0,0),LastChildFill=false};
        bar.Children.Add(new TextBlock {Text="时钟亮度",VerticalAlignment=VerticalAlignment.Center});
        var brightness=new ComboBox {Width=85,Height=32,Margin=new Thickness(10,0,0,0),VerticalContentAlignment=VerticalAlignment.Center,
            ItemsSource=Clock.Levels.Select(n=>n+"%").ToArray(),SelectedIndex=Clock.Level};
        AutomationProperties.SetName(brightness,"时钟亮度");
        brightness.SelectionChanged+=delegate {Clock.Level=brightness.SelectedIndex; face.InvalidateVisual();};
        bar.Children.Add(brightness);
        var cancel=new Button {Content="取消",IsCancel=true,Width=72,Height=32};
        var save=new Button {Content="保存",IsDefault=true,Width=72,Height=32,Margin=new Thickness(0,0,10,0)};
        save.Click+=delegate {
            try {Clock.Save();window.DialogResult=true;}
            catch(Exception ex) {
                if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                MessageBox.Show(window,"无法保存设置。\n"+ex.Message,"夜航世界钟",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        };
        DockPanel.SetDock(cancel,Dock.Right);DockPanel.SetDock(save,Dock.Right);
        bar.Children.Add(cancel); bar.Children.Add(save);
        body.Children.Add(bar);
        return window;
    }
}
