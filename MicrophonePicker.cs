using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMEnumerator {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMEnumerator {
    int EnumAudioEndpoints(int flow, uint state, out IMMCollection collection);
    [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMCollection { int GetCount(out uint count); int Item(uint index, out IMMDevice device); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice {
    int Activate(ref Guid iid, uint context, IntPtr parameters, out IntPtr result);
    int OpenPropertyStore(uint mode, out IPropertyStore store);
    int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    int GetState(out uint state);
}
[StructLayout(LayoutKind.Sequential)] struct PropertyKey {
    public Guid format; public uint id;
    public PropertyKey(string guid, uint index) { format = new Guid(guid); id = index; }
}
[StructLayout(LayoutKind.Explicit, Size = 24)] struct PropVariant {
    [FieldOffset(0)] public ushort type;
    [FieldOffset(8)] public IntPtr value;
}
[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore {
    int GetCount(out uint count); int GetAt(uint index, out PropertyKey key);
    int GetValue(ref PropertyKey key, out PropVariant value);
}
[ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyConfig {}
[ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicyConfig {
    int GetMixFormat(string id, out IntPtr format);
    int GetDeviceFormat(string id, int def, out IntPtr format);
    int ResetDeviceFormat(string id); int SetDeviceFormat(string id, IntPtr endpoint, IntPtr mix);
    int GetProcessingPeriod(string id, int def, out long period, out long min);
    int SetProcessingPeriod(string id, ref long period);
    int GetShareMode(string id, IntPtr mode); int SetShareMode(string id, IntPtr mode);
    int GetPropertyValue(string id, IntPtr key, IntPtr value); int SetPropertyValue(string id, IntPtr key, IntPtr value);
    [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    int SetEndpointVisibility(string id, int visible);
}
class Mic { public string Id; public string Name; }
static class Audio {
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant value);
    public static string Default(int role) {
        var e = (IMMEnumerator)new MMEnumerator(); IMMDevice d = null;
        try { if(e.GetDefaultAudioEndpoint(1, role, out d) != 0) return null; string id; d.GetId(out id); return id; }
        finally { if(d != null) Marshal.ReleaseComObject(d); Marshal.ReleaseComObject(e); }
    }
    public static List<Mic> List() {
        var items = new List<Mic>(); var e = (IMMEnumerator)new MMEnumerator(); IMMCollection collection = null;
        try {
            e.EnumAudioEndpoints(1, 1, out collection); uint count; collection.GetCount(out count);
            for(uint i=0; i<count; i++) {
                IMMDevice d = null; IPropertyStore properties = null;
                try {
                    collection.Item(i, out d); string id; d.GetId(out id); d.OpenPropertyStore(0, out properties);
                    var key = new PropertyKey("a45c254e-df1c-4efd-8020-67d146a850e0", 14); PropVariant value;
                    properties.GetValue(ref key, out value);
                    string name;
                    try { name = value.type == 31 ? Marshal.PtrToStringUni(value.value) : null; }
                    finally { PropVariantClear(ref value); }
                    items.Add(new Mic { Id=id, Name=String.IsNullOrEmpty(name) ? id : name });
                } finally { if(properties != null) Marshal.ReleaseComObject(properties); if(d != null) Marshal.ReleaseComObject(d); }
            }
        } finally { if(collection != null) Marshal.ReleaseComObject(collection); Marshal.ReleaseComObject(e); }
        return items;
    }
    public static void Select(string id) {
        var old = new string[] {Default(0), Default(1), Default(2)};
        var p = (IPolicyConfig)new PolicyConfig();
        try {
            try {
                for(int role=0; role<3; role++) Marshal.ThrowExceptionForHR(p.SetDefaultEndpoint(id, role));
                for(int role=0; role<3; role++) if(Default(role) != id) throw new Exception("Windows가 입력 장치 변경을 적용하지 못했습니다.");
            } catch { for(int role=0; role<3; role++) if(old[role] != null) p.SetDefaultEndpoint(old[role], role); throw; }
        } finally { Marshal.ReleaseComObject(p); }
    }
}
class MicTray : ApplicationContext {
    readonly NotifyIcon tray; readonly ContextMenuStrip menu; readonly System.Windows.Forms.Timer timer;
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "OmenMicrophonePicker";
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    public MicTray() {
        menu = new ContextMenuStrip(); menu.Opening += delegate { BuildMenu(); };
        tray = new NotifyIcon { Icon=MakeIcon(), Text="마이크 선택", Visible=true, ContextMenuStrip=menu };
        tray.MouseClick += delegate(object sender, MouseEventArgs e) { if(e.Button == MouseButtons.Left) menu.Show(Cursor.Position); };
        timer = new System.Windows.Forms.Timer { Interval=3000 }; timer.Tick += delegate { UpdateTooltip(); }; timer.Start(); UpdateTooltip();
    }
    Icon MakeIcon() {
        using(var bmp = new Bitmap(32,32)) using(var g = Graphics.FromImage(bmp)) {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var blue = new SolidBrush(Color.FromArgb(28,112,216))) g.FillEllipse(blue,0,0,31,31);
            using(var pen = new Pen(Color.White,2.6f)) {
                g.FillEllipse(Brushes.White,12,5,8,8); g.FillRectangle(Brushes.White,12,9,8,8); g.FillEllipse(Brushes.White,12,13,8,8);
                g.DrawArc(pen,8,10,16,15,0,180); g.DrawLine(pen,16,24,16,27); g.DrawLine(pen,11,28,21,28);
            }
            IntPtr handle=bmp.GetHicon(); try{return (Icon)Icon.FromHandle(handle).Clone();}finally{DestroyIcon(handle);}
        }
    }
    void UpdateTooltip() {
        try { var id=Audio.Default(0); var mic=Audio.List().Find(m=>m.Id == id); string text="마이크: "+(mic == null ? "연결 없음" : mic.Name); tray.Text=text.Length>63 ? text.Substring(0,63) : text; }
        catch { tray.Text="마이크 선택 — 클릭해서 새로 확인"; }
    }
    bool AutoStart() { using(var key=Registry.CurrentUser.OpenSubKey(RunPath)) return key != null && key.GetValue(RunName) != null; }
    void BuildMenu() {
        while(menu.Items.Count>0) { var old=menu.Items[0]; menu.Items.RemoveAt(0); old.Dispose(); }
        menu.Items.Add(new ToolStripMenuItem("입력 장치 선택 · 일반/통화용 함께 변경") {Enabled=false});
        menu.Items.Add(new ToolStripSeparator());
        try {
            string normal=Audio.Default(0), calls=Audio.Default(2); var microphones=Audio.List();
            if(microphones.Count == 0) menu.Items.Add(new ToolStripMenuItem("연결된 입력 장치가 없습니다") {Enabled=false});
            foreach(var mic in microphones) {
                var choice=mic;
                string label=mic.Name+(mic.Id == calls && calls != normal ? " [통화용]" : "");
                var item=new ToolStripMenuItem(label) {Checked=mic.Id == normal, ToolTipText=mic.Id};
                item.Click += delegate {
                    try { Audio.Select(choice.Id); UpdateTooltip(); tray.ShowBalloonTip(2500,"마이크 변경 완료",choice.Name,ToolTipIcon.Info); }
                    catch(Exception error) { MessageBox.Show(error.Message,"마이크 변경 실패",MessageBoxButtons.OK,MessageBoxIcon.Error); }
                }; menu.Items.Add(item);
            }
        } catch(Exception error) { menu.Items.Add(new ToolStripMenuItem("장치 조회 실패: "+error.Message) {Enabled=false}); }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Windows 소리 설정",null,delegate { Process.Start(new ProcessStartInfo("ms-settings:sound") {UseShellExecute=true}); });
        var startup=new ToolStripMenuItem("로그인 시 자동 실행") {Checked=AutoStart()};
        startup.Click += delegate {
            try { using(var key=Registry.CurrentUser.CreateSubKey(RunPath)) {
                if(AutoStart()) key.DeleteValue(RunName,false); else key.SetValue(RunName,"\""+Application.ExecutablePath+"\"");
            }} catch(Exception error) {MessageBox.Show(error.Message,"자동 실행 설정 실패");}
        }; menu.Items.Add(startup);
        menu.Items.Add("종료",null,delegate {ExitThread();});
    }
    protected override void ExitThreadCore() {timer.Stop();timer.Dispose();tray.Visible=false;tray.Icon.Dispose();tray.Dispose();menu.Dispose();base.ExitThreadCore();}
}
static class Program {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static void Main(string[] args) {
        if(args.Length>0 && args[0] == "--diagnose") {
            string path=args.Length>1 ? args[1] : Path.Combine(Path.GetTempPath(),"microphone-picker-diagnostic.txt");
            var lines=new List<string>();foreach(var mic in Audio.List()) lines.Add(mic.Name+"\t"+mic.Id);
            for(int role=0;role<3;role++) lines.Add("Default role "+role+"\t"+Audio.Default(role));File.WriteAllLines(path,lines.ToArray());return;
        }
        bool created; using(var mutex=new Mutex(true,@"Local\OmenMicrophonePicker",out created)) {
            if(!created) return;
            SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MicTray());
        }
    }
}
