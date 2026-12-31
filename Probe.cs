using System;
using System.Runtime.InteropServices;
using System.Threading;
[ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Meter {void Peak(out float value);}
class Probe {
 static Meter MeterFor(string id){
 Devices dev=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
 Device d;dev.Find(id,out d);Guid g=typeof(Meter).GUID; object o;
 d.Activate(ref g,23,IntPtr.Zero,out o);return (Meter)o;
 }
 static void Main(string[] args){
 string[] ids=Audio.Scan();string start=Audio.Current(),media=Audio.Current(1);
 int first=Array.IndexOf(ids,start);
 Console.WriteLine("Default "+first+" media "+Array.IndexOf(ids,media));
 bool ready=first>=0&&media==start;
 Meter[] meters=new Meter[3];
 for(int i=0;i<3;i++){
 string id=ids[i]; Console.WriteLine(Audio.Names[i]+" state "+Audio.State(id));
 if(Audio.State(id)!=1){ready=false;continue;}
 Volume v=Audio.Level(id);float l;int m;v.Get(out l);v.Muted(out m);Console.WriteLine("level "+l+" mute "+m);
 if(m!=0)ready=false;
 meters[i]=MeterFor(id);
 if(i>0) Console.WriteLine("BT interface "+Audio.Bluetooth(id,false));
 if(Tray.Target(i,1)!=(i+1)%3||Tray.Target(i,-1)!=(i+2)%3)throw new Exception("Cycle");
 }
 if(ready&&Array.IndexOf(args,"--same")>=0){System.Threading.Tasks.Task.Factory.StartNew(()=>Tray.Switch(first)).Wait();Console.WriteLine("Current output verified");}
 if(!ready||Array.IndexOf(args,"--cycle")<0)return;
 for(int n=0;n<40;n++){
 foreach(Meter meter in meters){float p;meter.Peak(out p);if(p>0.00001){Console.WriteLine("Playback active; skipping");return;}}
 Thread.Sleep(50);
 }
 if(Audio.Current()!=start)return;
 try{
 int current=first;
 for(int j=0;j<3;j++){
 current=Tray.Target(current,1);
 System.Threading.Tasks.Task.Factory.StartNew(()=>Tray.Switch(current)).Wait();
 Console.WriteLine("Selected "+Audio.Current()+" "+Audio.Names[current]);
 Thread.Sleep(300);
 }
 }finally{
 if(Audio.Current()!=start)Audio.Select(start,0);
 if(Audio.Current(1)!=media)Audio.Select(media,1);
 }
 }
}

