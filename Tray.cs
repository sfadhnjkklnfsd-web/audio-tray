using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Tray : ApplicationContext {
    const string Key=@"HKEY_CURRENT_USER\Software\AudioTray";
    const string StopName=@"Local\AudioTray_Stop_v1";
    static readonly object logLock=new object();
    static void Log(string message){
        try{
            lock(logLock){
                string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AudioTray");
                Directory.CreateDirectory(dir);
                string file=Path.Combine(dir,"events.log");
                if(File.Exists(file)&&new FileInfo(file).Length>100000)File.Delete(file);
                File.AppendAllText(file,DateTime.Now.ToString("s")+" "+message+Environment.NewLine);
            }
        }catch{}
    }

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    static Icon Draw(int index){
        using(Bitmap b=new Bitmap(32,32))
        using(Graphics g=Graphics.FromImage(b))
        using(Pen p=new Pen(Color.White,2.7f)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
            if(index==0){
                g.DrawRectangle(p,2,7,28,18);
                g.DrawEllipse(p,6,12,8,8);
                g.FillEllipse(Brushes.White,19,14,4,4);
                g.FillEllipse(Brushes.White,25,14,3,4);
            }else if(index==1){
                g.DrawRectangle(p,7,2,18,28);
                g.DrawEllipse(p,11,15,10,10);
                g.FillEllipse(Brushes.White,13,6,6,6);
            }else if(index==2){
                g.DrawArc(p,3,4,26,26,180,180);
                g.DrawLine(p,3,17,3,23);g.DrawLine(p,29,17,29,23);
                g.FillRectangle(Brushes.White,4,16,6,12);
                g.FillRectangle(Brushes.White,22,16,6,12);
            }else if(index==3){
                g.DrawArc(p,4,4,24,24,10,270);g.DrawLine(p,17,4,21,8);
            }else{
                g.DrawPolygon(p,new Point[]{new Point(3,12),new Point(9,12),new Point(16,6),new Point(16,26),new Point(9,20),new Point(3,20)});
                g.DrawArc(p,15,9,10,14,-65,130);
            }
            IntPtr h=b.GetHicon();
            try{return (Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
        }
    }

    readonly NotifyIcon icon=new NotifyIcon();
    readonly Icon[] pictures={Draw(0),Draw(1),Draw(2),Draw(3),Draw(4)};
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=500};
    readonly EventWaitHandle stop=new EventWaitHandle(false,EventResetMode.AutoReset,StopName);
    string[] ids=Audio.Scan();
    int shown=-1, ticks;
    volatile bool busy;
    volatile string failure;
    string last;
    Volume cached;
    readonly int[] saved={-1,-1,-1};
    void Show(int idx,string tip){
        if(idx!=shown){icon.Icon=pictures[idx];shown=idx;}
        if(icon.Text!=tip)icon.Text=tip;
    }
    static int Read(int i){object value=Registry.GetValue(Key,Audio.Keys[i],null);return value is int?(int)value:-1;}
    void Remember(int i,float value){
        int n=(int)Math.Round(value*10000);
        if(n==saved[i])return;
        Registry.SetValue(Key,Audio.Keys[i],n);
        saved[i]=n;
    }
    void Release(){
        if(cached!=null){Marshal.ReleaseComObject(cached);cached=null;}
    }
    void Tick(){
        if(busy)return;
        if(stop.WaitOne(0)){ExitThread();return;}
        try{
            string id=Audio.Current();
            if(last!=id||++ticks>=60){
                Release();ticks=0;ids=Audio.Scan();last=id;
            }
            int i=id==null?-1:Array.IndexOf(ids,id);
            if(i<0)Show(4,"AudioTray · Другой выход");
            else{
                if(cached==null)cached=Audio.Level(id);
                float l;int mute;cached.Get(out l);cached.Muted(out mute);
                Remember(i,l);
                Show(i,Audio.Names[i]+" · "+Math.Round(l*100)+"%"+(mute!=0?" · Без звука":""));
            }
        }catch(Exception e){Release();Show(4,"AudioTray · Выход недоступен");if(ticks%60==0)Log(e.Message);}
        if(failure!=null){
            icon.ShowBalloonTip(3000,"AudioTray",failure,ToolTipIcon.Warning);
            failure=null;
        }
    }
    public static int Target(int current,int dir){return current<0?(dir>0?0:2):(current+dir+3)%3;}
    void Click(object sender,MouseEventArgs e){
        if(busy||(e.Button!=MouseButtons.Left&&e.Button!=MouseButtons.Right))return;
        try{
            Tick();
            string current=Audio.Current();
            int target=Target(current==null?-1:Array.IndexOf(ids,current),e.Button==MouseButtons.Left?1:-1);
            Release();
            Show(3,"Подключение · "+Audio.Names[target]);
            busy=true;
            ThreadPool.QueueUserWorkItem(delegate{
                try{Switch(target);}
                catch(Exception ex){Log(ex.ToString());failure=Audio.Names[target]+" — "+(ex is InvalidOperationException?ex.Message:"не удалось переключить звук.");}
                finally{busy=false;}
            });
        }catch(Exception ex){busy=false;Log(ex.ToString());failure="Ошибка выбора аудиовыхода.";}
    }

    public static void Switch(int index){
        string id=Audio.Scan()[index], before=Audio.Current(), media=Audio.Current(1);
        if(id==null)throw new InvalidOperationException("устройство не найдено.");
        int state=Audio.State(id);
        if(state!=1){
            if(index==0||state==2)throw new InvalidOperationException("выход недоступен.");
            Log("Reconnect "+Audio.Names[index]);
            int hr=Audio.Bluetooth(id,true);
            Log("Reconnect result "+hr.ToString("X"));
            for(int j=0;j<48&&Audio.State(id)!=1;j++)Thread.Sleep(250);
            if(Audio.State(id)!=1)throw new InvalidOperationException("нет подключения. Проверьте питание и Bluetooth.");
        }
        Volume v=null;
        float original=0;int mute=0;
        bool prepared=false,changed=false;
        try{
            for(int j=0;j<10;j++){
                try{v=Audio.Level(id);v.Get(out original);v.Muted(out mute);break;}
                catch(COMException){if(j==9)throw;Thread.Sleep(150);}
            }
            int n=Read(index);
            prepared=true;
            if(n>=0&&n<=10000&&Math.Abs(original-n/10000f)>0.0001f)v.Set(n/10000f,IntPtr.Zero);
            changed=true;
            Audio.Select(id,0);Audio.Select(id,1);
            for(int j=0;j<15&& (Audio.Current()!=id||Audio.Current(1)!=id);j++)Thread.Sleep(100);
            if(Audio.Current()!=id||Audio.Current(1)!=id||Audio.State(id)!=1)
                throw new InvalidOperationException("Windows не подтвердила смену выхода.");
            if(mute!=0)v.Mute(0,IntPtr.Zero);
            Log("Selected "+Audio.Names[index]);
        }catch{
            if(changed){
                try{if(before!=null&&Audio.Current()==id)Audio.Select(before,0);}catch(Exception e){Log(e.Message);}
                try{if(media!=null&&Audio.Current(1)==id)Audio.Select(media,1);}catch(Exception e){Log(e.Message);}
            }
            if(prepared)try{v.Set(original,IntPtr.Zero);v.Mute(mute,IntPtr.Zero);}catch(Exception e){Log(e.Message);}
            throw;
        }
    }
    Tray(){
        Tick();icon.MouseClick+=Click;icon.Visible=true;
        timer.Tick+=delegate{Tick();};timer.Start();Log("Started "+icon.Text);
    }
    protected override void ExitThreadCore(){
        timer.Dispose();Release();icon.Dispose();stop.Dispose();
        foreach(Icon p in pictures)p.Dispose();
        Log("Stopped");base.ExitThreadCore();
    }
    [STAThread] static void Main(string[] args){
        if(args.Length==1&&args[0]=="--stop"){
            EventWaitHandle e;if(EventWaitHandle.TryOpenExisting(StopName,out e))using(e)e.Set();
            return;
        }
        bool first;
        using(Mutex m=new Mutex(true,@"Local\AudioTray_App_v1",out first)){
            if(!first)return;
            Application.EnableVisualStyles();
            try{Application.Run(new Tray());}catch(Exception e){Log(e.ToString());MessageBox.Show(e.Message,"AudioTray");}
        }
    }
}

