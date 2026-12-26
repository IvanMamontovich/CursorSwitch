using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Microsoft.Win32;

[assembly: AssemblyTitle("Курсор посилань")]
[assembly: AssemblyDescription("Перемикач курсора посилань Windows")]
[assembly: AssemblyProduct("Курсор посилань")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace CursorSwitch
{
    internal static class Hand
    {
        const string KeyName = @"Control Panel\Cursors";
        const string DefaultHand = @"%SystemRoot%\cursors\aero_link.cur";
        static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiddleFingerCursor");
        static readonly string Custom = Path.Combine(Folder, "AeroMiddle.cur");
        static readonly string Legacy = Path.Combine(Folder, "MiddleFinger.cur");
        static readonly string Original = Path.Combine(Folder, "OriginalHand.txt");
        static readonly string Saved = Path.Combine(Folder, "BeforeSwitch.txt");

        [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern bool SystemParametersInfo(uint action, uint param, IntPtr data, uint flags);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)]
        static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int width, int height, uint flags);
        [DllImport("user32.dll")]
        static extern bool DestroyCursor(IntPtr cursor);

        internal static Stream Resource(string name)
        {
            return typeof(Hand).Assembly.GetManifestResourceStream(name);
        }

        static string Read(RegistryKey key)
        {
            return (string)key.GetValue("Hand",null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        }

        static bool Ours(string value)
        {
            string full = Environment.ExpandEnvironmentVariables(value ?? "");
            return String.Equals(full,Custom,StringComparison.OrdinalIgnoreCase) ||
                   String.Equals(full,Legacy,StringComparison.OrdinalIgnoreCase);
        }

        internal static string Current()
        {
            using (var key=Registry.CurrentUser.OpenSubKey(KeyName))
                return Read(key);
        }

        internal static bool IsOn(string value) { return Ours(value); }

        static void PrepareFile()
        {
            Directory.CreateDirectory(Folder);
            byte[] data;
            using (var source=Resource("Hand"))
            using (var memory=new MemoryStream()) {
                source.CopyTo(memory);
                data=memory.ToArray();
            }
            if (File.Exists(Custom) && System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(Custom),data))
                return;
            string temp=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".cur");
            try {
                File.WriteAllBytes(temp,data);
                var probe=LoadImage(IntPtr.Zero,temp,2,32,32,0x10);
                if (probe==IntPtr.Zero) throw new IOException("Windows не вдалося відкрити файл курсора.");
                DestroyCursor(probe);
                if (File.Exists(Custom)) File.Replace(temp,Custom,null);
                else File.Move(temp,Custom);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        static void Put(RegistryKey key, string value, RegistryValueKind kind)
        {
            if(value==null) key.DeleteValue("Hand",false);
            else key.SetValue("Hand",value,kind);
            key.Flush();
        }

        internal static void Set(bool enable)
        {
            using (var key=Registry.CurrentUser.OpenSubKey(KeyName,true)) {
                string before=Read(key);
                var beforeKind=before==null ? RegistryValueKind.None : key.GetValueKind("Hand");
                var kind=RegistryValueKind.ExpandString;
                string target;
                if (enable) {
                    PrepareFile();
                    if (!Ours(before)) {
                        // Remember a later change of Windows theme without replacing
                        // the original Aero backup made before the first installation.
                        string tag=before==null ? "-" : beforeKind==RegistryValueKind.String ? "S" : "E";
                        File.WriteAllText(Saved,tag+(before ?? ""));
                    }
                    target=Custom;
                } else {
                    if (!Ours(before)) return;
                    target=File.Exists(Original) ? File.ReadAllText(Original).TrimEnd('\r','\n') : DefaultHand;
                    if (File.Exists(Saved)) {
                        string backup=File.ReadAllText(Saved);
                        if(backup=="-") target=null;
                        else if(backup.StartsWith("S") || backup.StartsWith("E")) {
                            kind=backup[0]=='S' ? RegistryValueKind.String : RegistryValueKind.ExpandString;
                            target=backup.Substring(1);
                        }
                    }
                    if (!String.IsNullOrEmpty(target) && (Ours(target) || !File.Exists(Environment.ExpandEnvironmentVariables(target)))) {
                        target=DefaultHand;
                        kind=RegistryValueKind.ExpandString;
                    }
                }
                try {
                    Put(key,target,kind);
                    if (!SystemParametersInfo(0x57,0,IntPtr.Zero,0))
                        throw new IOException("Windows не вдалося оновити курсор.");
                } catch {
                    Put(key,before,beforeKind);
                    SystemParametersInfo(0x57,0,IntPtr.Zero,0);
                    throw;
                }
            }
        }

        // Display the actual Windows pointer. The transparent padding in CUR
        // resources varies with DPI and would otherwise shift the hand off centre.
        internal static BitmapSource Preview(string value)
        {
            var file=Environment.ExpandEnvironmentVariables(String.IsNullOrEmpty(value) ? DefaultHand : value);
            IntPtr cursor=LoadImage(IntPtr.Zero,file,2,128,128,0x10);
            if(cursor==IntPtr.Zero)
                cursor=LoadImage(IntPtr.Zero,Environment.ExpandEnvironmentVariables(DefaultHand),2,128,128,0x10);
            if(cursor==IntPtr.Zero) return null;
            try {
                var image=Imaging.CreateBitmapSourceFromHIcon(cursor,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                var rgba=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
                int w=rgba.PixelWidth,h=rgba.PixelHeight;
                byte[] pixels=new byte[w*h*4];
                rgba.CopyPixels(pixels,w*4,0);
                int left=w, top=h, right=-1, bottom=-1;
                for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                    if(pixels[4*(y*w+x)+3]<4) continue;
                    left=Math.Min(left,x); top=Math.Min(top,y);
                    right=Math.Max(right,x); bottom=Math.Max(bottom,y);
                }
                if(right<left) return null;
                var crop=new CroppedBitmap(rgba,new Int32Rect(left,top,right-left+1,bottom-top+1));
                crop.Freeze();
                return crop;
            } finally { DestroyCursor(cursor); }
        }
    }

    internal static class Program
    {
        static void Error(Exception ex)
        {
            MessageBox.Show(ex.Message, "Курсор посилань", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        internal static Window CreateWindow()
        {
            Window window;
            using (var xml=Hand.Resource("Layout")) window=(Window)XamlReader.Load(xml);
            using (var stream=Hand.Resource("Icon")) {
                var ico=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                window.Icon=ico.Frames[ico.Frames.Count-1];
                ((Image)window.FindName("Mark")).Source=ico.Frames[5];
            }
            WindowChrome.SetWindowChrome(window,new WindowChrome {
                CaptionHeight=50, CornerRadius=new CornerRadius(0), GlassFrameThickness=new Thickness(1),
                ResizeBorderThickness=new Thickness(0), UseAeroCaptionButtons=false
            });
            var minimize=(Button)window.FindName("Minimize");
            var close=(Button)window.FindName("CloseWindow");
            WindowChrome.SetIsHitTestVisibleInChrome(minimize,true);
            WindowChrome.SetIsHitTestVisibleInChrome(close,true);
            minimize.Click+=delegate {window.WindowState=WindowState.Minimized;};
            close.Click+=delegate {window.Close();};
            window.PreviewKeyDown+=delegate(object sender,KeyEventArgs e) {
                if(e.Key==Key.Escape) window.Close();
            };
            var toggle=(ToggleButton)window.FindName("Switch");
            string displayed=null;
            Action refresh=delegate {
                string value=Hand.Current();
                toggle.IsChecked=Hand.IsOn(value);
                if (displayed!=value || toggle.Tag==null) {
                    toggle.Tag=Hand.Preview(value);
                    displayed=value;
                }
                Mouse.UpdateCursor();
            };
            toggle.Click+=delegate {
                try { Hand.Set(toggle.IsChecked==true); }
                catch(Exception ex) { Error(ex); }
                refresh();
            };
            window.Activated+=delegate { refresh(); };
            refresh();
            return window;
        }

        [STAThread] public static void Main()
        {
            try {
                var app=new Application();
                app.Run(CreateWindow());
            } catch(Exception ex) { Error(ex); }
        }
    }
}
