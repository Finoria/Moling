using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using P=System.IntPtr;

// Shared-mode WASAPI loopback, default render endpoint only.
class Pulse {
 delegate int DefaultDevice(P self,int flow,int role,out P endpoint);
 delegate int Activate(P self,ref Guid iid,int flags,P args,out P client);
 delegate int DeviceFormat(P self,out P fmt);
 delegate int Initialize(P self,int mode,int flags,long duration,long period,P format,P session);
 delegate int Service(P self,ref Guid iid,out P data);
 delegate int Simple(P self);
 delegate int Acquire(P self,out P data,out int frames,out int flags,P position,P timestamp);
 delegate int Release(P self,int count);
 static T Fn<T>(P o,int i) where T:class{return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o),i*P.Size),typeof(T)) as T;}
 static void Check(int hr){Marshal.ThrowExceptionForHR(hr);}
 volatile bool quitting;
 public volatile bool enabled;
 public volatile string status="等待系统音频";
 public volatile int style;
 public volatile float strength;
 public volatile int reads;
 public void Start(){new Thread(Run){IsBackground=true,Name="墨灵节拍"}.Start();}
 public void Stop(){quitting=true;}
 void Run(){
  while(!quitting){
   if(!enabled){strength=0;status="关闭";Thread.Sleep(250);continue;}
   try{Listen();}catch(Exception){strength=0;status="等待可用输出设备";Thread.Sleep(3000);}
  }
 }
 void Listen(){
  object enumerator=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
  P root=P.Zero,unknown=P.Zero,endpoint=P.Zero,client=P.Zero,format=P.Zero,reader=P.Zero;
  try{
   unknown=Marshal.GetIUnknownForObject(enumerator);
   var id=new Guid("A95664D2-9614-4F35-A746-DE8DB63617E6");Check(Marshal.QueryInterface(unknown,ref id,out root));
   Check(Fn<DefaultDevice>(root,4)(root,0,0,out endpoint));
   id=new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");Check(Fn<Activate>(endpoint,3)(endpoint,ref id,23,P.Zero,out client));
   Check(Fn<DeviceFormat>(client,8)(client,out format));
   int tag=Marshal.ReadInt16(format),rate=Marshal.ReadInt32(format,4),stride=Marshal.ReadInt16(format,12),bits=Marshal.ReadInt16(format,14);
   if(tag==-2)tag=Marshal.ReadInt16(format,24);
   bool floating=tag==3&&bits==32;
   if(!floating&&!(tag==1&&bits==16))throw new NotSupportedException();
   Check(Fn<Initialize>(client,3)(client,0,0x20000,1000000,0,format,P.Zero));
   id=new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");Check(Fn<Service>(client,14)(client,ref id,out reader));
   var acquire=Fn<Acquire>(reader,3);var release=Fn<Release>(reader,4);
   Check(Fn<Simple>(client,10)(client));status="聆听中";var clock=Stopwatch.StartNew();double active=0;
   energy=low=prev=average=lastBeat=interval=0;beats=0;strength=0;
   while(enabled&&!quitting){
    Thread.Sleep(14);double t=clock.Elapsed.TotalSeconds;strength*=.91f;
    while(enabled&&!quitting){
     int count,flags;P ptr;int result=acquire(reader,out ptr,out count,out flags,P.Zero,P.Zero);Check(result);
     if(result==0x8890001||count==0)break;
     try{
      if((flags&2)!=0||ptr==P.Zero)continue;
      double sum=0,bass=0,high=0;int n=0;
      double filter=1-Math.Exp(-2*Math.PI*160*3/rate);
      for(int j=0;j<count;j+=3){
       int offset=j*stride;
       double sample=floating?new FloatBits{bits=Marshal.ReadInt32(ptr,offset)}.value:Marshal.ReadInt16(ptr,offset)/32768.0;
       low+=filter*(sample-low);sum+=sample*sample;bass+=low*low;high+=(sample-prev)*(sample-prev);prev=sample;n++;
      }
      reads++;if(sum>.0001*n)active=t;
      Analyze(t,Math.Sqrt(sum/n),bass/(sum+1e-9),high/(sum+1e-9));
     }finally{Check(release(reader,count));}
    }
    if(t-active>1.4||t-lastBeat>1.8){strength=0;beats=0;status="等待明显节拍";}
   }
   Fn<Simple>(client,11)(client);
  }finally{
   if(format!=P.Zero)Marshal.FreeCoTaskMem(format);
   foreach(var p in new[]{reader,client,endpoint,root,unknown})if(p!=P.Zero)Marshal.Release(p);
   Marshal.FinalReleaseComObject(enumerator);
  }
 }
 [StructLayout(LayoutKind.Explicit)]struct FloatBits{[FieldOffset(0)]public int bits;[FieldOffset(0)]public float value;}
 double energy,low,prev,average,lastBeat,interval;int beats;
 public void Analyze(double t,double volume,double bass,double high){
  double level=volume*(1+Math.Min(1,bass));
  average=.962*average+.038*level;
  bool hit=volume>.012&&level>average*1.24&&level>energy*1.08&&t-lastBeat>.29;
  energy=energy*.65+level*.35;if(!hit)return;
  double gap=t-lastBeat;lastBeat=t;
  if(gap>1.1||beats==0){beats=1;interval=0;return;}
  if(interval==0||Math.Abs(gap-interval)<.115||Math.Abs(gap-interval*2)<.1)beats=Math.Min(12,beats+1);
  else beats=Math.Max(1,beats-1);
  interval=interval==0?gap:interval*.78+gap*.22;
  if(beats<4)return;
  style=bass>.48?1:high>.28?2:interval>.58?3:4;
  status=new[]{"","重低音","明亮","舒缓","律动"}[style]+" · 约 "+(int)Math.Round(60/interval)+" BPM";
  strength=1;
 }
}
partial class World {
 readonly Pulse audio=new Pulse();
 static readonly Color[] hues={Color.Black,Color.MediumPurple,Color.Coral,Color.Turquoise,Color.DeepSkyBlue};
 void Music(Pet p,double t,double dt){
  float amount=audio.enabled&&p.index%3==1&&p.mode!=0&&!p.held&&!p.flying&&!p.busy&&!p.interrupt&&!p.invited&&!p.tending&&!p.fish&&!p.bath&&p.scared<t&&p.cry<t&&p.angry<t?audio.strength:0;
  p.beat+=(amount-p.beat)*(1-Math.Exp(-dt*(amount>p.beat?28:9)));
  if(p.beat<.02||amount<=0)return;
  p.hop+=8*p.beat;p.squish-=p.beat*.12;
  if(tint==-1)p.ink=Mix(p.ink,hues[audio.style],Math.Min(.92,.24+p.beat));
 }
}
partial class Pet{public double beat;}
