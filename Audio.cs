using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;

[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices {
    void All(int flow,int flags,out Collection list);
    void Default(int flow,int role,out Device d);
    void Find([MarshalAs(UnmanagedType.LPWStr)]string id,out Device d);
}
[ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Collection { void Count(out int n); void Item(int i,out Device d); }
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device {
    void Activate(ref Guid iid,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
    void Skip();
    void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);
    void State(out int state);
}
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Volume {
    void A();void B();void C();void D();
    void Set(float v,IntPtr context);
    void F();void Get(out float v);
    void H();void I();void J();void K();
    void Mute(int mute,IntPtr context);
    void Muted(out int mute);
}
[ComImport,Guid("f8679f50-850a-41cf-9c72-430f290290c8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Policy {
    void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();
    void Select([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
}
[ComImport,Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Topology { void Count(out int n); void Connector(int i,out Connector c); }
[ComImport,Guid("9c2c4058-23f5-41de-877a-df3af236a09e"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Connector {
    void A();void B();void C();void D();void E();void F();void G();
    void Remote([MarshalAs(UnmanagedType.LPWStr)]out string id);
}
[StructLayout(LayoutKind.Sequential)]
struct Property { public Guid set; public int id, flags; }
[ComImport,Guid("28F54685-06FD-11D2-B27A-00A0C9223196"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Control { [PreserveSig] int Request(ref Property key,int size,IntPtr data,int length,out int bytes); }

static class Audio {
    public static readonly string[] Names={"Volt 1","Marshall Acton","Sony WH-1000XM4"};
    public static readonly string[] Keys={"Volt 1","ACTON BLUETOOTH","WH-1000XM4"};
    static object Create(string cls) {return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(cls)));}
    static Devices devices=(Devices)Create("BCDE0395-E52F-467C-8E3D-C4579291692E");
    static T Open<T>(Device d) {
        Guid g=typeof(T).GUID; object o;
        d.Activate(ref g,23,IntPtr.Zero,out o); return (T)o;
    }
    static Device Find(string id){Device d;devices.Find(id,out d);return d;}
    static string Id(Device d){string s;d.Id(out s);return s;}
    public static string Current(int role=0){
        Device d;
        try {devices.Default(0,role,out d);} catch(COMException){return null;}
        try{return Id(d);}finally{Marshal.ReleaseComObject(d);}
    }
    public static int State(string id){
        if(id==null)return 0;
        try{int state;Find(id).State(out state);return state;}catch(COMException){return 0;}
    }
    public static string[] Scan(){
        string[] ids=new string[3];
        Collection list;int n;devices.All(0,15,out list);list.Count(out n);
        for(int i=0;i<n;i++){
            Device d;list.Item(i,out d);string id=Id(d);
            string path=@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\"+id.Substring(id.LastIndexOf('{'))+@"\Properties";
            string name=Registry.GetValue(path,"{b3f8fa53-0004-438e-9003-51a46e139bfc},6","") as string;
            if(string.IsNullOrEmpty(name)||name.IndexOf("Hands-Free",StringComparison.OrdinalIgnoreCase)>=0)continue;
            for(int j=0;j<3;j++)
                if(name.IndexOf(Keys[j],StringComparison.OrdinalIgnoreCase)>=0 && (ids[j]==null||State(id)==1||State(ids[j])==4))ids[j]=id;
        }
        return ids;
    }
    public static Volume Level(string id){return Open<Volume>(Find(id));}
    public static void Select(string id,int role){
        ((Policy)Create("870af99c-171d-4f9e-af0d-e63df40c2bc9")).Select(id,role);
    }
    // KSPROPSETID_BtAudio, KSPROPERTY_ONESHOT_RECONNECT on the adapter.
    public static int Bluetooth(string id,bool connect){
        Topology t=Open<Topology>(Find(id));int n;t.Count(out n);
        for(int i=0;i<n;i++){
            Connector c;string remote;t.Connector(i,out c);c.Remote(out remote);
            if(remote.IndexOf("bth",StringComparison.OrdinalIgnoreCase)<0 && remote.IndexOf("apxenum",StringComparison.OrdinalIgnoreCase)<0)continue;
            Control k=Open<Control>(Find(remote));
            if(!connect)return 0;
            Property p=new Property{set=new Guid("7fa06c40-b8f6-4c7e-8556-e8c33a12e54d"),flags=1};
            int bytes;return k.Request(ref p,24,IntPtr.Zero,0,out bytes);
        }
        throw new Exception("Нет Bluetooth-интерфейса");
    }
}

