using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using P=System.IntPtr;
class Site { public Bitmap picture; public IconStudy study; public bool other; public Point pos; public bool home,bin; public string id; }
partial class Desktop {
 delegate int Find(P s,ref object x,ref object y,int type,out int hwnd,int flags,out P browser);
 delegate int Query(P s,ref Guid service,ref Guid iid,out P b);
 delegate int View(P s,out P v);
 delegate int Count(P s,int flags,out int n);
 delegate int Item(P s,int i,out P id);
 delegate int Position(P s,P id,out Point p);
 [DllImport("shell32.dll")]static extern int SHGetNameFromIDList(P id,uint type,out P name);
 static T Fn<T>(P o,int i) where T:class{return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o),i*P.Size),typeof(T)) as T;}
 static void Check(int hr){Marshal.ThrowExceptionForHR(hr);}
 static object windows=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
 [DllImport("user32.dll")]static extern bool ClientToScreen(P h,ref Point p);
  public static int size=72;
 static dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 static Dictionary<string,Tuple<DateTime,bool>> cache=new Dictionary<string,Tuple<DateTime,bool>>();
 static bool IsApp(string path){
 if(!path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))return false;
 var stamp=File.GetLastWriteTimeUtc(path);Tuple<DateTime,bool> old;
 if(cache.TryGetValue(path,out old)&&stamp==old.Item1)return old.Item2;
 try{dynamic link=shell.CreateShortcut(path);string target=link.TargetPath;Marshal.FinalReleaseComObject(link);
 bool app=string.Equals(Path.GetExtension(target),".exe",StringComparison.OrdinalIgnoreCase);
 cache[path]=Tuple.Create(stamp,app);return app;}catch{return false;}
 }
 public static List<Site> Read(Func<P,P,string,Point,Point,bool> pick=null){
 var list=new List<Site>();var refs=new List<P>();
 try{
 P w=Marshal.GetIDispatchForObject(pick==null?windows:Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))));refs.Add(w);
 Guid sw=new Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"),sp=new Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),sb=new Guid("000214E2-0000-0000-C000-000000000046"),top=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),fv=new Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE");
 P a,b,c,d,e,f; Check(Marshal.QueryInterface(w,ref sw,out a));refs.Add(a);
 object x=0,y=null;int hwnd;Check(Fn<Find>(a,15)(a,ref x,ref y,8,out hwnd,1,out b));if(b==P.Zero)return list;refs.Add(b);
 Check(Marshal.QueryInterface(b,ref sp,out c));refs.Add(c);
 Check(Fn<Query>(c,3)(c,ref top,ref sb,out d));refs.Add(d);
 Check(Fn<View>(d,15)(d,out e));refs.Add(e);
 Check(Marshal.QueryInterface(e,ref fv,out f));refs.Add(f);
 int n;Check(Fn<Count>(f,7)(f,2,out n));
 P handle;Check(Fn<View>(e,3)(e,out handle));
 for(int i=0;i<n;i++){
 P id;if(Fn<Item>(f,6)(f,i,out id)!=0)continue;
 try{Point p;P name;if(Fn<Position>(f,11)(f,id,out p)!=0)continue;
 bool bin=false;
 if(SHGetNameFromIDList(id,0x80058000,out name)!=0){
 if(SHGetNameFromIDList(id,0x80028000,out name)!=0)continue;
 bin=Marshal.PtrToStringUni(name).IndexOf("645FF040-5081-101B-9F08-00AA002F954E",StringComparison.OrdinalIgnoreCase)>=0;
 if(!bin){Marshal.FreeCoTaskMem(name);continue;}
 }
 string path=Marshal.PtrToStringUni(name);Marshal.FreeCoTaskMem(name);
 var client=p;ClientToScreen(handle,ref p);p.Offset(size/2,size/2);if(!Screen.PrimaryScreen.WorkingArea.Contains(p))continue;
 if(pick!=null){if(!bin&&pick(f,id,path,p,client))break;continue;}
 bool home=!bin&&Directory.Exists(path);
 list.Add(new Site{other=!(bin||home||IsApp(path)),bin=bin,pos=p,id=path,home=home});
 }finally{Marshal.FreeCoTaskMem(id);}
 }
 return list;
 }finally{refs.Reverse();foreach(P r in refs)if(r!=P.Zero)Marshal.Release(r);}
 }
}
class Program{
 public static readonly System.Threading.EventWaitHandle OpenCloset=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\MolingClosetRequest");
 public static readonly System.Threading.EventWaitHandle OpenTable=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\MolingTableRequest");
 public static readonly System.Threading.EventWaitHandle OpenWorkshop=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\MolingWorkshopRequest");
 public static readonly System.Threading.EventWaitHandle OpenFishing=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\MolingFishingRequest");
 public static readonly Icon Badge=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(P c);
 public static void LogError(string stage,Exception ex){
  try{
   var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Moling");
   Directory.CreateDirectory(dir);
   string path=Path.Combine(dir,"error.log");
   if(File.Exists(path)&&new FileInfo(path).Length>524288)File.WriteAllText(path,"");
   File.AppendAllText(path,DateTime.Now.ToString("s")+" "+stage+" "+ex+Environment.NewLine);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 [STAThread]static void Main(string[] args){
 SetProcessDpiAwarenessContext(new P(-4));

 AppDomain.CurrentDomain.UnhandledException+=(s,e)=>LogError("fatal",e.ExceptionObject as Exception);
 Application.EnableVisualStyles();Workshop.Resolve();
 if(args.Length>0&&args[0]=="dressdemo"){World.DressDemo();return;}
 if(args.Length>0&&args[0]=="workshopcheck"){Workshop.Checks();return;}
 if(args.Length>0&&args[0]=="crowd"){World.CrowdMode(args.Length>1);return;}
 if(args.Length>0&&args[0]=="marathon"){try{World.Marathon();}catch(Exception e){File.AppendAllText("work/marathon.txt",e.ToString());}return;}
 if(args.Length>0&&args[0]=="stress"){try{World.Stress();}catch(Exception e){File.WriteAllText("work/stress.txt",e.ToString());}return;}
 if(args.Length>0&&args[0]=="fishdemo"){World.PracticeBay();return;}
 if(args.Length>0&&args[0]=="baycheck"){World.BayTests();return;}
 if(args.Length>0&&args[0]=="toys"){World.OpenToys();return;}
 if(args.Length>0&&args[0]=="toycheck"){World.TestToys();return;}
 if(args.Length>0&&args[0]=="pets"){World.StageMode();return;}
 if(args.Length>0&&args[0]=="stagecheck"){World.RecordStage();return;}
 if(args.Length>0&&args[0]=="petcheck"){World.RunPetChecks();return;}
 if(args.Length>0&&args[0]=="story"){World.StoryMode();return;}
 if(args.Length>0 && args[0]=="test"){try{World.Test();}catch(Exception ex){File.WriteAllText("work/test.txt",ex.ToString());}return;}
 bool first;using(var m=new System.Threading.Mutex(true,"Local\\MolingDesktop01",out first)){
 bool toolsFirst;
 using(var toolsHost=new System.Threading.Mutex(false,@"Local\MolingWorkshopHost01",out toolsFirst)){
 bool requestTools=args.Length>0&&args[0]=="workshop";
 if(requestTools)OpenWorkshop.Set();
 if(args.Length>0&&args[0]=="dress")OpenCloset.Set();
 if(args.Length>0&&args[0]=="table")OpenTable.Set();
 if(args.Length>0&&args[0]=="fish")OpenFishing.Set();
 // A pre-workshop build can still own the desktop mutex across an update.
 if(!first&&requestTools&&toolsFirst)first=Workshop.BesideOlderBuild(m);
 if(first){
 Application.ThreadException+=(s,e)=>{LogError("UI",e.Exception);using(var dialog=new ThreadExceptionDialog(e.Exception)){
  if(dialog.ShowDialog()==DialogResult.Abort)Application.Exit();
 }};
 int count=0;
 if(args.Length>0&&args[0].StartsWith("lab"))int.TryParse(args[0].Substring(3),out count);
 if(count!=8&&count!=30&&count!=50&&count!=100)count=0;
 Application.Run(new World(false,count));}}}
 }
}
partial class Sprite:Form{
 [StructLayout(LayoutKind.Sequential)]struct Blend{public byte op,flags,alpha,format;}
 [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(P h,P dest,ref Point p,ref Size s,P src,ref Point origin,int key,ref Blend blend,int flags);
 [DllImport("gdi32.dll")]static extern P CreateCompatibleDC(P dc);
 [DllImport("gdi32.dll")]static extern P SelectObject(P dc,P obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(P obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(P dc);
 [DllImport("user32.dll")]public static extern P WindowFromPoint(Point pt);
 [DllImport("user32.dll")]static extern P GetAncestor(P h,int flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(P h,System.Text.StringBuilder b,int len);
 public static bool ClearAt(Point p){
 P h=WindowFromPoint(p);if(h!=P.Zero&&h==GroundBrush.input)return true;var b=new System.Text.StringBuilder(80);GetClassName(GetAncestor(h,2),b,80);return b.ToString()=="Progman"||b.ToString()=="WorkerW";
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var a=base.CreateParams;a.ExStyle|=0x80800A0;return a;}}
 [DllImport("user32.dll")]static extern int SetWindowLong(P h,int n,int v);
 [DllImport("user32.dll")]static extern int GetWindowLong(P h,int n);
 bool interactive;
 public void Hit(bool on){
 if(interactive==on)return;
 int style=GetWindowLong(Handle,-20);SetWindowLong(Handle,-20,on?style&~32:style|32);interactive=on;
 }
 protected override void WndProc(ref Message m){if(m.Msg==0x46)Showing(m.LParam);if(m.Msg==33){m.Result=new P(3);return;}base.WndProc(ref m);}
 public Sprite(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-200,-200,96,96);}
 P dc,hb,old;
 double redraw=-1,retryAfter=-1;
 public void RefreshInk(){redraw=-1;}
 int lastShape=-1,lastMode=-1,lastColor;
 protected override void Dispose(bool disposing){
 ForgetLayer();ReleaseCanvas();
 base.Dispose(disposing);
 }
 [DllImport("user32.dll")]static extern bool SetWindowPos(P h,P after,int x,int y,int w,int height,int flags);
 public void PaintAt(Pet pet,double t,bool check){
 if(t<retryAfter)return;
 Point p=pet.point;P owner=pet.onWindow;
 bool behind=false;
 if(check){
  if(p.IsEmpty&&pet.lake&&pet.groundImage==null){Hide();return;}
  if(owner!=P.Zero&&(!IsWindowVisible(owner)||IsIconic(owner))){Hide();return;}
  JoinLayer(owner,Rank(pet),pet.held);
  RememberHost(pet);
  behind=owner==P.Zero&&!pet.held&&Covered(p,pet.lake);
  Exposed=!behind;
 }else if(!TopMost)TopMost=true;
 bool changed=surface==null||redraw<0||redraw-t>.17||t>=redraw||pet.shape!=lastShape||pet.mode!=lastMode||
  pet.ink.ToArgb()!=lastColor&&!World.Moving||(!Visible&&check);
 if(check&&Visible&&surface!=null){
  if(pet.groundImage!=null&&(pet.groundKinds&2)==0&&redraw>=0)return;
  if(behind&&redraw>=0){
   // Retain the last texture while covered. Windows can uncover it even
   // between simulation ticks, without a blank frame or a Show/Hide cycle.
   if(t>=redraw)redraw=NextPaint(pet,t);
   MoveSurface(p);return;
  }
  if(!changed){MoveSurface(p);return;}
 }
 if(changed){
 Canvas(pet.lake);canvas.ResetTransform();canvas.ResetClip();canvas.Clear(Color.Transparent);
 var state=canvas.Save();
 canvas.TranslateTransform(surface.Width/2,surface.Height/2);pet.Draw(canvas,t);canvas.Restore(state);canvas.Flush();
 lastColor=pet.ink.ToArgb();lastMode=pet.mode;lastShape=pet.shape;redraw=NextPaint(pet,t);
 }
 Size s=pet.lake?new Size(224,128):new Size(80,80);p.Offset(-s.Width/2,-s.Height/2);Point origin=Point.Empty;Blend blend=new Blend{alpha=255,format=1};
 if(!UpdateLayeredWindow(Handle,P.Zero,ref p,ref s,dc,ref origin,0,ref blend,2)){
 int error=Marshal.GetLastWin32Error();
 if(retryAfter<0)Program.LogError("UpdateLayeredWindow",new System.ComponentModel.Win32Exception(error));
 retryAfter=t+.5;redraw=-1;Hide();return;
 }
 shown=pet.point;retryAfter=-1;
 if(check&&!Visible)ShowLayer();
 }
 static double NextPaint(Pet pet,double t){
  if(pet.Member!=CelKind.None&&t>=pet.laughAt&&t<pet.laughAt+3.56&&LaughMotion.Local!=null){
   var motion=LaughMotion.Local;
   return Math.Min(t+.029,pet.laughAt+.01*motion.Until(motion.Frame(t-pet.laughAt)));
  }
  // Stagger the animated water and crop tiles instead of repainting a
  // whole meadow together every 120 ms.
  if(pet.lake&&!pet.quickPaint&&pet.particle!=4&&pet.particle!=5){
   int slot=pet.groundImage==null?pet.point.X*5+pet.point.Y:pet.point.X/224+pet.point.Y/128*3;
   double phase=(slot&7)*.015;
   return phase+.12*(1+Math.Floor((t-phase)/.12));
  }
  return t+(pet.quickPaint?.022:pet.particle==4?.032:pet.particle==5?.065:pet.lake?.12:pet.particle==3?.017:pet.mode==0?.09:.029);
 }
}
enum Mood { 平静,好奇,开心,受惊,害羞,孤单,困倦,熟睡,哭泣,气鼓鼓 }
partial class Pet{
 public bool lake,bath,fish,farm,tending;
 public double immersed;
 public P onWindow;
 public int job=-1,slot,cycle,partner=-1,harvest,stage;
 public double fatigue,left,duration,growth;
 public bool flying,scribe;
 public int rebounds;
 public double vx,vy,height,lift,patUntil,writing;
 public int mate=-1,parentA=-1,parentB=-1;
 public long birth;
 public double happy=48,together,loveUntil;
 public float Growth(long now){return birth==0?1:(float)Math.Max(0,Math.Min(1,(now-birth)/(30.0*TimeSpan.TicksPerDay)));}
 public bool Little{get{return Growth(DateTime.UtcNow.Ticks)<1;}}
 public int[] bonds=new int[9],likes=new int[4];
 public string last="刚刚醒来";
 public PointF[] edge;
 public void Reshape(Random rand){
 edge=new PointF[20];double seed=rand.NextDouble()*6.28,seed2=rand.NextDouble()*6.28;
 for(int i=0;i<edge.Length;i++){
 double a=i*Math.PI/10;
 double f=.83+.135*Math.Sin(3*a+seed)+.105*Math.Sin(2*a+seed2)+.09*rand.NextDouble();
 edge[i]=new PointF((float)(Math.Cos(a)*Math.Min(102,95*f)),(float)(Math.Sin(a)*Math.Min(52,47*f)));}
 }
 public GraphicsPath Border(){var p=new GraphicsPath();p.AddClosedCurve(edge,.42f);return p;}
 public bool Inside(Point at){if(point.IsEmpty)return false;using(var path=Border())return path.IsVisible(at.X-point.X,at.Y-point.Y);}
 public Point Seat(int dx,int dy){
 using(var path=Border()){
 for(int k=0;k<100;k++){int x=(int)(dx*(1-k*.01)),y=(int)(dy*(1-k*.01));if(path.IsVisible(x,y))return new Point(point.X+x,point.Y+y);}
 return point;}}
 static readonly Dictionary<string,Bitmap> art=new Dictionary<string,Bitmap>();
 public static Bitmap Spring(string name){
  Bitmap bm;if(art.TryGetValue(name,out bm))return bm;
  using(var stream=typeof(Pet).Assembly.GetManifestResourceStream(name+".png"))
  using(var source=new Bitmap(stream)){
   bm=new Bitmap(name=="Monument"?320:512,name=="Monument"?320:256,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(bm)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(source,0,0,bm.Width,bm.Height);}
   art.Add(name,bm);return bm;
  }
 }
 Bitmap surface;PointF[] previousEdge;
 void Terrain(Graphics g,GraphicsPath path){
  if(surface==null||!edge.SequenceEqual(previousEdge)){
   if(surface!=null)surface.Dispose();
   previousEdge=(PointF[])edge.Clone();
   surface=new Bitmap(448,256,PixelFormat.Format32bppPArgb);
   var src=Spring(farm?"Field":"Pond");
   using(var flat=(GraphicsPath)path.Clone()){
    flat.Flatten(null,.4f);var poly=flat.PathPoints;
    // Fit each texture column to the editable shoreline, preserving the grassy rim.
    var rect=path.GetBounds();
    for(int x=0;x<448;x++){
     float u=(x+.5f)/2-112;if(u<=rect.Left||u>=rect.Right)continue;
     float lo=64,hi=-64;
     for(int k=0;k<poly.Length;k++){
      var a=poly[k];var b=poly[(k+1)%poly.Length];
      if((a.X>u)==(b.X>u))continue;
      float v=a.Y+(b.Y-a.Y)*(u-a.X)/(b.X-a.X);lo=Math.Min(lo,v);hi=Math.Max(hi,v);
     }
     if(hi<=lo)continue;
     int sx=Math.Max(0,Math.Min(511,5+(int)(502*(u-rect.Left)/rect.Width)));
     int top=0,end=255;
     while(top<255&&src.GetPixel(sx,top).A<155)top++;
     while(end>top&&src.GetPixel(sx,end).A<155)end--;
     if(top==255)continue;
     for(int y=Math.Max(0,(int)(128+lo*2));y<Math.Min(256,129+hi*2);y++){
      int sy=top+(int)((end-top)*Math.Max(0,Math.Min(1,((y-128)*.5-lo)/(hi-lo))));
      surface.SetPixel(x,y,src.GetPixel(sx,sy));
     }
    }
   }
  }
  var state=g.Save();g.SetClip(path,CombineMode.Intersect);
  g.DrawImage(surface,-112,-64,224,128);g.Restore(state);
  using(var rim=new Pen(Color.FromArgb(51,98,87),1.25f){LineJoin=LineJoin.Round})g.DrawPath(rim,path);
 }
 public void Garden(Graphics g){
 using(var path=Border()){
 Terrain(g,path);
 var state=g.Save();g.SetClip(path,CombineMode.Intersect);
 var box=path.GetBounds();
 for(int row=0;row<3;row++)for(int col=0;col<5;col++){
 int x=(int)(box.X+box.Width*(.18+.16*col)),y=(int)(box.Y+box.Height*(.3+.23*row));
 if(!path.IsVisible(x,y-11)||!path.IsVisible(x,y+6))continue;
 g.FillEllipse(Brushes.SaddleBrown,x-6,y-2,12,5);
 if(stage==0){g.FillEllipse(Brushes.Wheat,x-2,y-2,4,3);continue;}
 g.FillEllipse(Brushes.OliveDrab,x-8,y-6,9,6);g.FillEllipse(Brushes.YellowGreen,x,y-8,8,7);
 if(stage>=2)g.FillEllipse(Brushes.GreenYellow,x-4,y-12,6,9);
 if(stage>=3){g.FillEllipse(Brushes.Indigo,x-5,y-7,11,10);g.FillEllipse(Brushes.Plum,x-3,y-6,4,3);}
 }g.Restore(state);}}

 public double stride,pace;
 public Point poolTarget;

 public Mood mood;
 public static readonly string[] traits={"胆小","急性子","爱热闹","好奇心强","爱哭","贪吃","慢性子","爱照顾人"};
 public double cry,angry,lastShock=-30,lastGrab=-30,calmUntil;
 public int shocks,seated=-1,prop=-1;
 public double partyTime;
 public bool invited;
 public Point seat;
 public string Trait{get{return King?"墨灵王":(Little?"幼崽 · ":"")+traits[index%8];}}
 public bool King{get{return index==8;}}
 public double trust,eatEnd,hugEnd,runEnd,contactAfter,talkEnd;
 public bool playing,interrupt;
 public Point escape;
 public int bites,particle,listener=-1;
 public string Attitude{get{return trust<0?"怕鼠标":trust>=2?"亲近鼠标":"观望中";}}
 public static void Crumb(Graphics g,float x,float y,float radius){
 g.FillEllipse(Brushes.White,x-radius-.65f,y-radius-.65f,radius*2+1.3f,radius*2+1.3f);
 g.FillEllipse(Brushes.Black,x-radius,y-radius,radius*2,radius*2);}
 public Point biteFrom;
 public const double Swallow=.65;
 public void Startle(double t){
 if(t<scared||t<calmUntil)return;
 shocks=t-lastShock<10?shocks+1:1;lastShock=t;
 scared=t+(index==0?3.1:index==6?1.1:1.8);
 if(index==4||index==0||shocks>=2){
 if(index==1||index==3||index==5)angry=scared+6;else cry=scared+(index==4?9:6);
 calmUntil=scared+9;
 }}
 public void Props(Graphics g,double t){
 if(prop==0){
 for(int i=-5;i<5;i++)for(int j=-3;j<3;j++)g.FillRectangle((i+j)%2==0?Brushes.LightCoral:Brushes.MistyRose,i*10,j*8,10,8);
 g.FillEllipse(Brushes.White,-38,-14,33,23);g.FillEllipse(Brushes.Goldenrod,-33,-11,23,16);
 for(int j=0;j<3;j++)g.FillEllipse(Brushes.Indigo,5+j*9,-6+(j%2)*7,10,10);
 using(var border=new Pen(Color.White,2))g.DrawRectangle(border,-50,-24,100,48);SavedSeat(g,t);
 }else if(prop==1){
 using(var ring=new Pen(Color.White,2){DashStyle=DashStyle.Dot})g.DrawEllipse(ring,-45,-46,90,92);
 }else{
 using(var cord=new Pen(Color.White,2))g.DrawBezier(cord,-73,-47,-41,-27,41,-27,73,-47);
 for(int j=-3;j<=3;j++){int x=j*19,y=-32-j*j;g.FillPolygon(j%2==0?Brushes.Gold:Brushes.HotPink,Poly(x-7,y,x+7,y,x,y+12));}
 g.FillEllipse(Brushes.White,-25,-2,50,18);g.FillRectangle(Brushes.Pink,-21,-12,42,20);g.FillEllipse(Brushes.MistyRose,-21,-18,42,13);
 for(int j=-1;j<=1;j++)g.FillEllipse(Brushes.Crimson,j*11-4,-17,8,7);}
 }

 public Pet friend;
 public double joy,alone,land=-10,hop,squish,meetTime;
 public string activity="";
 public bool meeting;


 public string homeId;

 public Point freeAt,focus;
 public bool held,recycled;
 public float lookX,lookY;
 public PointF[] icon;
 public Color iconColor;
 public Sprite win=new Sprite();
 public Point point;
 public int learned,study;
 public double until,scared,mix,px,py;
 public bool placed;
 public int shape,mode,index;
 public double scale=1;
 public Color ink=Colors[0];
 public static Color[] Colors={Color.FromArgb(19,18,29),Color.FromArgb(109,66,218),Color.FromArgb(0,144,144),Color.FromArgb(225,65,101),Color.FromArgb(38,101,222),Color.FromArgb(221,103,24)};
 static PointF[] Poly(params float[] v){var a=new PointF[v.Length/2];for(int i=0;i<a.Length;i++)a[i]=new PointF(v[i*2],v[i*2+1]);return a;}
 const int N=128;
 static Dictionary<int,PointF[]> outlines=new Dictionary<int,PointF[]>();
 static PointF[] Sample(GraphicsPath path){
 path.Flatten(null,.25f);var a=path.PathPoints;int n=a.Length,start=0;double area=0,min=1e6;
 for(int i=0;i<n;i++){
 var q=a[(i+1)%n];area+=a[i].X*q.Y-q.X*a[i].Y;
 double score=Math.Atan2(Math.Abs(a[i].X),-a[i].Y);
 if(score<min){min=score;start=i;}
 }
 var pts=new PointF[n+1];var len=new double[n+1];
 for(int i=0;i<=n;i++){pts[i]=a[(start+n+(area<0?-i:i))%n];if(i>0){
 double dx=pts[i].X-pts[i-1].X,dy=pts[i].Y-pts[i-1].Y;len[i]=len[i-1]+Math.Sqrt(dx*dx+dy*dy);}}
 var outp=new PointF[N];int j=1;
 for(int i=0;i<N;i++){double d=len[n]*i/N;while(j<n&&len[j]<=d)j++;
 outp[i]=Lerp(pts[j-1],pts[j],(float)((d-len[j-1])/Math.Max(.0001,len[j]-len[j-1])));}
 return outp;
 }
 static PointF Lerp(PointF a,PointF b,float k){return new PointF(a.X+(b.X-a.X)*k,a.Y+(b.Y-a.Y)*k);}
 PointF[] current=new PointF[N],source=new PointF[N],goal;
 float eyeY,eyeX,gap,startY,startX,startGap;
 double changed;
 PointF[] Outline(int shape){
 if(shape==11&&icon!=null)return icon;
 PointF[] result;if(outlines.TryGetValue(shape,out result))return result;
 using(var path=new GraphicsPath()){
  switch(shape){
 case 1:path.AddArc(-14,-14,9,9,180,90);path.AddArc(5,-14,9,9,270,90);path.AddArc(5,5,9,9,0,90);path.AddArc(-14,5,9,9,90,90);break;
 case 2:path.AddPolygon(Poly(-14,-21,16,2,5,4,12,17,4,21,-3,7,-13,16));break;
 case 3:path.AddBezier(0,-21,-3,-12,-14,-6,-13,4);path.AddBezier(-13,4,-12,21,13,21,13,4);path.AddBezier(13,4,13,-6,3,-12,0,-21);break;
 case 4:path.AddClosedCurve(Poly(-25,-5,0,-8,25,-5,12,5,0,7,-12,5));break;
 case 5:path.AddClosedCurve(Poly(-6,-21,5,-22,8,-1,4,13,7,22,-2,23,-7,10,-8,-3));break;
 case 6:path.AddEllipse(-15,-15,30,30);break;
 case 7:path.AddClosedCurve(Poly(-11,-17,10,-17,13,-6,-3,0,12,4,10,9,-4,12,10,16,10,20,-12,17,-11,10,2,7,-12,4,-11,-1,1,-4,-12,-6));break;
 case 8:path.AddPie(-23,-18,46,50,208,124);break;
 case 10:path.AddPolygon(Poly(-14,-9,-10,15,10,15,14,-9,17,-9,17,-13,6,-13,5,-17,-5,-17,-6,-13,-17,-13,-17,-9));break;
 case 9:path.AddPolygon(Poly(-18,-12,-5,-12,-1,-7,17,-7,17,13,-18,13));break;
 default:path.AddClosedCurve(Poly(-17,6,-15,-2,-10,-10,-4,-13,3,-13,10,-10,15,-3,17,6,14,11,6,13,-7,13,-14,11),.48f);break;
 }

 path.CloseFigure();return outlines[shape]=Sample(path);}
 }
 public void Water(Graphics g,double t){
 float wave=(float)Math.Sin(t*2+index);
 if(farm){Garden(g);return;}
 using(var path=Border()){
 Terrain(g,path);var clip=g.Save();g.SetClip(path,CombineMode.Intersect);
 var box=path.GetBounds();g.TranslateTransform(box.X+box.Width/2,box.Y+box.Height/2);g.ScaleTransform(box.Width/230,box.Height/130);
 using(var p=new Pen(Color.FromArgb(145,220,255,255),2)){
 g.DrawArc(p,-84,-19,173,51,14,127);
 for(int j=0;j<6;j++){float x=-74+27*j,y=(j%2==0?-12:17)+wave*2;g.DrawLine(p,x,y,x+11,y);g.DrawLine(p,x+14,y,x+16,y);}
 g.DrawEllipse(p,-21+wave,-8,44-wave*2,15);}
 g.Restore(clip);
 }}
 public void Draw(Graphics g,double t){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 if(paint!=null){paint(g,t);return;}
 if(perched){DrawPerch(g,t);return;}
 if(particle==6){Cottage(g,t);return;}
 if(particle==4){
 double age=t-land;
 if(age<.46){
 float y=(float)(58-94*age/.46);
 using(var trail=new Pen(Color.Gold,2))g.DrawLine(trail,0,y,0,y+14);
 g.FillEllipse(Brushes.White,-2,y-2,5,5);
 }else{
 double progress=Math.Min(1,(age-.46)/1.18);
 for(int j=0;j<28;j++){
 double a=j*Math.PI/14+index,r=(1-Math.Pow(1-progress,3))*(j%2==0?48:33);
 float x=(float)(Math.Cos(a)*r),y=(float)(Math.Sin(a)*r-12+32*progress*progress);
 using(var star=new Pen(Color.FromArgb((int)(255*(1-progress*progress)),j%3==0?Color.Gold:ink),2.6f){EndCap=LineCap.Round})
 g.DrawLine(star,x*.83f,y-(float)Math.Sin(a)*7,x,y);
 }}
 return;}
 if(particle==5){
 for(int j=0;j<12;j++){
 float progress=(float)((t*(index==2?.36:index==3?.14:1.14)+j*.371)%1);
 float x=(j*47)%196-96,y=progress*106-53;
 if(index==1||index==4){
 using(var rain=new Pen(Color.FromArgb(193,175,225,255),1.7f))g.DrawLine(rain,x,y,x-4,y+11);
 if(index==4&&j==0&&t%4<.35)using(var bolt=new Pen(Color.Gold,3))g.DrawLines(bolt,Poly(8,-52,-9,-23,6,-24,-11,6));
 }else if(index==2){using(var sun=new Pen(Color.FromArgb(138,255,192,74),2))g.DrawBezier(sun,x,-y,x-6,-y-5,x+6,-y-12,x,-y-18);}
 else if(index==3){using(var mist=new SolidBrush(Color.FromArgb(32,231,244,251)))g.FillEllipse(mist,x-24+(float)Math.Sin(t+j)*12,y-10,54,15);}
 else if(j<4){using(var wind=new Pen(Color.FromArgb(157,221,253,230),2))g.DrawArc(wind,progress*155-94,y/2,38,11,20,139);}
 }return;}
 if(particle==3){
 double puff=Math.Max(0,Math.Min(1,(t-land)/.67));
 for(int i=0;i<5+bites*2;i++){
 double a=2.4*i+index,r=(4+4*bites)*(1-Math.Pow(1-puff,3));
 float x=(float)(Math.Cos(a)*r),y=(float)(Math.Sin(a)*r*.55-puff*(7+bites*1.45)),d=(float)((2+bites*.72)*(1+.6*puff));
 using(var b=new SolidBrush(Color.FromArgb((int)(153*(1-puff)),i%2==0?Color.WhiteSmoke:Color.SlateGray)))g.FillEllipse(b,x-d,y-d,d*2,d*2);}
 return;}
 if(particle>0){
 if(particle==1){for(int j=0;j<bites;j++)Crumb(g,3+j*4,13+(j%2)*4,2);}
 else Crumb(g,0,0,3.4f);
 return;}
 if(prop>=0){Props(g,t);return;}
 if(lake){Water(g,t);
 double hour=DateTime.Now.TimeOfDay.TotalHours;
 int dim=(int)(46*Math.Max(0,Math.Cos((hour-1)*Math.PI/12)));
 if(dim>0){using(var area=Border())using(var dusk=new SolidBrush(Color.FromArgb(dim,24,32,95)))g.FillPath(dusk,area);
 for(int k=0;k<3;k++){float x=(float)(Math.Sin(t*.61+k*2+index)*57),y=(float)(Math.Sin(t*.82+k)*14-25);
 using(var glow=new SolidBrush(Color.FromArgb(dim,255,241,134)))g.FillEllipse(glow,x-5,y-5,10,10);
 using(var light=new SolidBrush(Color.FromArgb(dim*5,255,251,183)))g.FillEllipse(light,x-1.7f,y-1.7f,3.4f,3.4f);}}
 return;}
 float z=(float)scale;
 float baseY=held||flying?0:13*(1-z);
 float depth=held||flying?0:(float)immersed;
 float surfaceY=baseY+z*(13-depth*(11.8f+.6f*(float)Math.Sin(t*3+index)));
 using(var pad=new SolidBrush(Color.FromArgb(2,20,20,20)))g.FillEllipse(pad,-17*z,baseY-15*z,34*z,31*z);
 Reflection(g,surfaceY,z,depth,t);
 if(!held&&!flying&&!stacked&&!bubbleRide&&depth<.95f){
 float width=(mode==0?26:31)*z;
 if(FullLook){
  using(var oval=new GraphicsPath()){
   oval.AddEllipse(-width*.64f,baseY+9*z,width*1.28f,8*z);
   using(var fade=new PathGradientBrush(oval)){
    fade.CenterColor=Color.FromArgb((int)(110*(1-depth)),45,33,10);
    fade.SurroundColors=new[]{Color.FromArgb(0,45,33,10)};g.FillPath(fade,oval);
   }
  }
 }else using(var shadow=new SolidBrush(Color.FromArgb((int)(78*(1-depth)),15,20,36)))g.FillEllipse(shadow,-width/2,baseY+(mode==0?5:10)*z,width,6*z);
 }
 if(tending){
 g.FillRectangle(Brushes.DarkTurquoise,11,1,12,9);
 g.DrawLine(Pens.Azure,20,6,30,2);
 for(int j=0;j<3;j++)g.FillEllipse(Brushes.Aqua,29+j,4+(float)((t*15+j*4)%12),2,3);}
 if(fish){
 float y=(float)Math.Sin(t*3)*2+9;
 using(var rod=new Pen(Color.SaddleBrown,2.5f))g.DrawLine(rod,6,6,29,-21);
 g.DrawLine(Pens.White,29,-21,33,y);
 g.FillEllipse(Brushes.OrangeRed,30,y-2,6,6);
 g.DrawEllipse(Pens.Azure,26,y+1,13,4);
 double catchPhase=(t+index)%5;
 if(catchPhase>3.7){float fy=y-4-14*(float)Math.Sin((catchPhase-3.7)*Math.PI/1.3);
 g.FillEllipse(Brushes.Gold,25,fy,11,6);g.FillPolygon(Brushes.Orange,Poly(26,fy+3,21,fy,21,fy+6));g.FillEllipse(Brushes.Black,33,fy+1,2,2);}}
 var body=g.Save();
 if(depth>.01f)g.SetClip(new RectangleF(-42,-42,84,42+surfaceY),CombineMode.Intersect);
 g.TranslateTransform(0,baseY);
 float laugh=Giggle(t);
 bool timedLaugh=laugh>0&&Member!=CelKind.None&&LaughMotion.Local!=null;
 if(!timedLaugh&&mood==Mood.受惊){
 g.TranslateTransform((float)(2.2*Math.Sin(51*t)),(float)Math.Cos(36*t));
 using(var pen=new Pen(Color.White,1.7f))foreach(int side in new[]{1,-1})g.DrawLines(pen,Poly(side*20,-9,side*23,-5,side*20,0,side*23,5));}
 if(!timedLaugh&&mood==Mood.气鼓鼓)g.ScaleTransform(1.17f+(float)Math.Sin(6*t)*.035f,1.04f);
 if(!timedLaugh&&mood==Mood.哭泣)g.TranslateTransform(0,(float)(1.3*Math.Abs(Math.Sin(t*9))));

 float wave=timedLaugh?0:(float)Math.Sin(t*5+index);
 g.ScaleTransform(z,z);
 // The timed poses already contain the head tilt, squashing and recovery.
 if(!timedLaugh){
  Tilt(g,t);
  if(InSuit||laugh>0)DressPose(g,t,laugh);
  float press=(float)squish;
  g.TranslateTransform(0,13*press-(float)hop);
  g.ScaleTransform(1/(1-press),1-press);
 }
 if(mode==0){
 using(var pen=new Pen(Color.FromArgb(215,255,255,255),2)){
 for(int i=0;i<2;i++){float x=7+i*8,y=-9-i*8+wave*2;g.DrawLines(pen,Poly(x,y,x+5,y,x,y+5,x+5,y+5));}}
 if(SpringLook){g.TranslateTransform(0,2.6f);g.ScaleTransform(1,.71f);g.RotateTransform(index%2==0?-84:84);}
 else if(FullLook){g.TranslateTransform(0,5.2f);g.ScaleTransform(.94f,.6f);}
 else g.ScaleTransform(.78f,.58f);}

 if(!bath&&!fish&&mode==3&&friend==null&&mood==Mood.开心){using(var p=new Pen(Color.White,1.7f)){g.DrawLine(p,17,-16,17,-8);g.DrawLine(p,13,-12,21,-12);}}
 if(FullLook)g.TranslateTransform(0,-13*wave*.045f);
 g.ScaleTransform(1-wave*.034f,1+wave*.045f);
 var next=InSuit?DressShape():Outline(shape);
 if(goal!=next||t<changed){
 bool ready=goal==null&&UseCel;
 if(goal==null){
  Array.Copy(FullLook?next:Outline(0),current,N);gap=4.4f;
  if(FullLook){eyeY=-13.5f;gap=4.7f;}
 }
 Array.Copy(current,source,N);goal=next;changed=ready?t-.78:t;startX=eyeX;startY=eyeY;startGap=gap;}
 float u=(float)Math.Min(1,(t-changed)/.78),f=u*u*(3-2*u);
 float squash=(float)Math.Sin(Math.PI*u)*(FullLook?.07f:.14f);
 if(!timedLaugh)g.ScaleTransform(1+squash,1-squash);
 for(int i=0;i<N;i++)current[i]=Lerp(source[i],goal[i],f);
 bool puppet=FullLook;
 if(puppet){
  if(timedLaugh)LaughMotion.Local.DrawResident(g,t-laughAt);
  else if(UseCel)CelDraw(g,t,laugh,f,depth);
  else PuppetDraw(g,t,laugh,mode==0);
 }
 else using(var path=new GraphicsPath()){
 path.AddPolygon(Flex(t));
 using(var outline=new Pen(Color.FromArgb(229,255,255,255),3.2f){LineJoin=LineJoin.Round})
 using(var brush=new SolidBrush(InSuit?(scared>t?Color.LightGray:dress.Cloth):ink)){g.DrawPath(outline,path);g.FillPath(brush,path);}
 if(InSuit)DressDetail(g,path,t);
 else if(coat>0&&shape==0&&scared<=t)Costume.Detail(g,path,coat,t,false,King||ChosenPin(t)>0);
 if(!InSuit&&(shape==0||shape==6))using(var shine=new Pen(Color.FromArgb(150,255,255,255),1.8f){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(shine,-10,-6,-7,-8);
 float ty=InSuit?0:shape==7?-11:shape==8?-6:shape==3||shape==9?4:0;
 eyeY=startY+(ty-startY)*f;eyeX=startX+((!InSuit&&shape==2?-3:0)-startX)*f;
 gap=startGap+((!InSuit&&shape==5?3:4.4f)-startGap)*f;
 double blink=(t+index*1.83)%(3.1+index*.22);
 float h=mode==0?2:(!InSuit&&(shape==4||shape==7)?6:7)-(float)(5.5*Math.Max(0,1-Math.Abs(blink-.18)/.105));
 float range=shape==5||shape==7||shape==2||shape==4?.4f:1;
 float x=eyeX+lookX*range,y=eyeY+lookY*range;if(depth>.05f)y=Math.Min(y,10-13.8f*depth);
 bool simple=InSuit||shape==0||shape==6||shape==1||shape==3||shape==9;
 if(mood==Mood.困倦)h*=.52f;
 if(mood==Mood.受惊)h=8;
 if(laugh>0)h=Math.Max(1.65f,h*(1-laugh*.67f));
 Brush eyes=!InSuit&&ink.GetBrightness()>.64f?Brushes.Black:Brushes.White;
 using(var line=new Pen(eyes,1.5f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
 for(int sign=-1;sign<=1;sign+=2){
 float a=x+sign*gap;
 float eh=t<shamUntil&&(!peeking||sign<0)?1.5f:h;
 if(shut>0)eh=(float)Math.Max(1.25,eh*(1-shut));
 if(gesture==Gesture.Rub)eh=Math.Max(1.5f,eh*.48f);
 g.FillEllipse(eyes,a-1.95f,y-eh/2,3.9f,eh);
 if(simple&&mode!=0){
 if(mood==Mood.开心||mood==Mood.害羞)g.FillEllipse(Brushes.LightPink,a+sign*4-2.2f,y+2,4.4f,2);
 if(mood==Mood.孤单||mood==Mood.受惊||mood==Mood.哭泣)g.DrawLine(line,a-sign*1.2f,y-6,a+sign*1.3f,y-4.6f);
 if(mood==Mood.哭泣){
 float drop=(float)((t*1.55+(sign+1)*.24)%1);
 float tx=a+sign*(1+drop*3),ty2=y+3+drop*drop*21;
 using(var tear=new Pen(Color.DeepSkyBlue,2.7f){EndCap=LineCap.Round})g.DrawLine(tear,a,y+2,a+sign,y+5);
 g.FillEllipse(Brushes.White,tx-2.4f,ty2-1,4.8f,6);g.FillEllipse(Brushes.DeepSkyBlue,tx-1.85f,ty2,3.7f,4.3f);}
 if(mood==Mood.气鼓鼓){
 g.DrawLine(line,a-sign*2,y-4.3f,a+sign*2,y-7);
 g.FillEllipse(Brushes.LightCoral,a+sign*5-2.6f,y+.6f,5.2f,3.7f);}
 if(mood==Mood.好奇&&sign==1)g.DrawArc(line,a-2,y-7,4,3,210,110);
 }}
 if(simple&&mode!=0){
 if(laugh>0)LaughFace(g,x,y,t);
 else if(chewing){float bite=2+(float)Math.Abs(Math.Sin(9*t))*5;g.FillEllipse(Brushes.White,x-4,y+4,8,bite);}
 else if(eatEnd>t+Swallow*.5)g.DrawEllipse(line,x-2,y+3,4,3);
 else if(mood==Mood.开心||mood==Mood.害羞)g.DrawArc(line,x-2.4f,y+2,4.8f,4,10,160);
 if(mood==Mood.气鼓鼓){
 g.DrawLines(line,Poly(x-2,y+5,x,y+4,x+2,y+5));
 using(var tick=new Pen(Color.Tomato,1.9f))for(int j=0;j<4;j++)g.DrawArc(tick,8+j%2*7,-23+j/2*7,7,7,new[]{0,90,270,180}[j],90);}
 if(mood==Mood.哭泣)g.DrawArc(line,x-2.8f,y+5,5.6f,3.4f,190,160);
 if(mood==Mood.孤单)g.DrawArc(line,x-2,y+4,4,3,190,160);
 if(mood==Mood.好奇||mood==Mood.受惊)g.DrawEllipse(line,x-1.15f,y+4,2.3f,mood==Mood.好奇?2:3.6f);
 }}
 if(!InSuit&&shape==10&&f>.7)using(var pen=new Pen(Color.FromArgb((int)(140*(f-.7)/.3),255,255,255),2)){g.DrawLine(pen,-13,-9,13,-9);g.DrawLine(pen,-4,6,-4,11);g.DrawLine(pen,4,6,4,11);}
 }
 if(friend!=null&&meetTime>1.2&&meetTime<4.8){
 float top=-19-(float)Math.Sin(meetTime*4)*1.5f;
 using(var heart=new GraphicsPath()){heart.AddBezier(0,top,-12,top-7,-3,top-12,0,top-7);heart.AddBezier(0,top-7,3,top-12,12,top-7,0,top);
 using(var edge=new Pen(Color.White,2))g.DrawPath(edge,heart);g.FillPath(Brushes.HotPink,heart);}}

 PatDetails(g,t);HandsFree(g,t);ExtrasInk(g,t);LittleFrame(g,t);Souvenir(g,t);
 if(scribe&&mode!=0){
 g.FillRectangle(Brushes.Wheat,9,4,12,10);
 g.DrawLine(Pens.SaddleBrown,11,8,17,8);g.DrawLine(Pens.SaddleBrown,11,11,16,11);
 float penX=writing>t?18+(float)Math.Sin(t*17)*3:19;
 using(var quill=new Pen(Color.DarkCyan,3))g.DrawLine(quill,penX,9,penX+6,-5);
 g.FillEllipse(Brushes.Turquoise,penX+3,-9,6,9);}
 if(King&&mode!=0){
 var crownPose=g.Save();if(puppet)g.TranslateTransform(0,26-(UseCel?CelHeight:dress.Puppet.face[3]));
 var crown=Poly(-10,-12,-13,-24,-6,-19,0,-28,6,-19,13,-24,10,-12);
 using(var line=new Pen(Color.White,2))g.DrawPolygon(line,crown);
 g.FillPolygon(Brushes.Gold,crown);g.FillEllipse(Brushes.Crimson,-2,-19,4,4);g.Restore(crownPose);}
 if(eatEnd>t){
 float phase=(float)(1-(eatEnd-t)/Swallow);
 if(phase<.47f){
 float f1=Math.Max(0,phase/.47f);
 float radius=3.4f*(1-f1*f1);
 Crumb(g,biteFrom.X*(1-f1)+(puppet?puppetMouth.X:0)*f1,biteFrom.Y*(1-f1)+(puppet?puppetMouth.Y:5)*f1,radius);}
 }
 if((patUntil>t||hugEnd>t||loveUntil>t)&&scared<=t&&t>=shamUntil){
 float y2=(puppet?-28:-22)+(float)Math.Sin(t*6)*2;
 g.FillEllipse(Brushes.HotPink,-6,y2-3,7,7);g.FillEllipse(Brushes.HotPink,-1,y2-3,7,7);
 g.FillPolygon(Brushes.HotPink,Poly(-6,y2+1,6,y2+1,0,y2+8));}
 if(talkEnd>t){g.FillEllipse(Brushes.White,9,-26,20,13);for(int j=0;j<3;j++)g.FillEllipse(Brushes.Black,13+j*4,-20+(float)Math.Sin(t*7+j),2,2);}
 if(seated>=0&&mood!=Mood.哭泣&&mood!=Mood.气鼓鼓&&mood!=Mood.受惊){
 if(seated==0){
 float y2=12-(float)Math.Max(0,Math.Sin(partyTime*2+index))*5;
 g.FillEllipse(Brushes.MediumVioletRed,5,y2,8,8);g.FillEllipse(Brushes.YellowGreen,9,y2-2,5,3);}
 if(seated==1){
 using(var lens=new Pen(Color.Gold,2)){g.DrawEllipse(lens,9,-6,10,10);g.DrawLine(lens,18,3,23,9);}
 if(((int)partyTime+index)%4<2)using(var pen=new Pen(Color.White,2)){g.DrawArc(pen,-3,-26,6,6,185,240);g.DrawLine(pen,0,-21,0,-19);g.FillEllipse(Brushes.White,-1,-17,2,2);}}
 if(seated==2){
 var cap=g.Save();if(FullLook)g.TranslateTransform(0,-6);
 g.FillPolygon(index%2==0?Brushes.HotPink:Brushes.DeepSkyBlue,Poly(-8,-12,0,-27,8,-12));g.FillEllipse(Brushes.Gold,-2,-29,4,4);g.Restore(cap);
 for(int j=0;j<5;j++){float a=(float)((partyTime*.74+j*.27+index*.1)%1);g.FillRectangle(j%2==0?Brushes.Gold:Brushes.HotPink,j%2==0?18+j: -22-j,-28+43*a,3,3);}}
 }
 ToolDetails(g,t);g.Restore(body);if(inEnsemble&&foilUntil>t)ShowFoil(g,t);HomePlay(g,t);DrawFriend(g,t);DriftMail(g,t);
 if(depth>.03f){
 float radius=20*z;
 using(var ripple=new Pen(Color.FromArgb((int)(231*depth),227,255,255),Math.Max(1,1.55f*z))){
  g.DrawArc(ripple,-radius,surfaceY-3*z,radius*2,6*z,5,170);
  g.DrawLine(ripple,-16*z,surfaceY,16*z,surfaceY);
  if(bath)for(int j=0;j<3;j++)g.DrawEllipse(ripple,(-20+j*4)*z,surfaceY-(4+j%2*3)*z,3*z,3*z);
 }
 }
 }
}
class IconStudy{
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Info{public P icon;public int i,attr;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern P SHGetFileInfo(string file,int attrs,out Info info,int size,int flags);
 [DllImport("user32.dll")]static extern bool DestroyIcon(P icon);
 public PointF[] edge;public Color dye;
 public static Bitmap Snapshot(string path){
 Info info;
 if(SHGetFileInfo(path,0,out info,Marshal.SizeOf(typeof(Info)),256)==P.Zero||info.icon==P.Zero)return null;
 try{using(var icon=Icon.FromHandle(info.icon))return icon.ToBitmap();}catch(ArgumentException){return null;}finally{DestroyIcon(info.icon);}
 }
 static Dictionary<string,IconStudy> cache=new Dictionary<string,IconStudy>();
 public static IconStudy Read(string id){
 IconStudy found;if(cache.TryGetValue(id,out found))return found;
 cache[id]=null;Info info;
 if(SHGetFileInfo(id,0,out info,Marshal.SizeOf(typeof(Info)),256)==P.Zero||info.icon==P.Zero)return null;
 try{using(var image=Icon.FromHandle(info.icon).ToBitmap()){
 var pts=new PointF[128];int n=0,r=0,g=0,b=0;
 for(int i=0;i<128;i++){double a=i*Math.PI/64-Math.PI/2,x=Math.Cos(a),y=Math.Sin(a);int rad=9;
 for(int k=23;k>=1;k--){int xx=(int)((.5+x*k/32)*image.Width),yy=(int)((.5+y*k/32)*image.Height);
 if(xx<0||xx>=image.Width||yy<0||yy>=image.Height)continue;
 var c=image.GetPixel(xx,yy);if(c.A<128)continue;
 rad=Math.Max(9,k);break;}
 pts[i]=new PointF((float)(rad*x),(float)(rad*y));}
 for(int x=0;x<image.Width;x+=2)for(int y=0;y<image.Height;y+=2){var c=image.GetPixel(x,y);if(c.A>180&&c.GetSaturation()>.35){n++;r+=c.R;g+=c.G;b+=c.B;}}
 var smooth=new PointF[128];for(int i=0;i<128;i++)for(int j=-2;j<=2;j++){var v=pts[(i+j+128)%128];smooth[i].X+=v.X/5;smooth[i].Y+=v.Y/5;}return cache[id]=new IconStudy{edge=smooth,dye=n>0?Color.FromArgb(r/n,g/n,b/n):Pet.Colors[0]};
 }}finally{DestroyIcon(info.icon);}
 }
}
class Table:Form{
 public class Ball{public double x,y,u,v;public bool sunk;public Pet p;
 public Ball(double x,double y,Pet p){this.x=x;this.y=y;this.p=p;}}
 public List<Ball> balls=new List<Ball>();
 readonly Timer timer=new Timer{Interval=15};
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly List<Pet> players;
 static readonly Point[] pockets={new Point(55,90),new Point(415,90),new Point(775,90),new Point(55,450),new Point(415,450),new Point(775,450)};
 bool dirty=true;bool aiming;Point pull;double stamp;int shots;
 public int score;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;return cp;}}
 [DllImport("user32.dll")]static extern bool SetWindowPos(P h,P after,int x,int y,int w,int height,int flags);
 [DllImport("user32.dll")]static extern bool ShowWindow(P h,int cmd);
 public void OnDesk(){
 Show();ShowWindow(Handle,4);
 SetWindowPos(Handle,new P(1),0,0,0,0,0x33);
 }
 protected override void WndProc(ref Message m){if(m.Msg==33){m.Result=new P(3);return;}base.WndProc(ref m);}
 bool moving;Point anchor;
 public Table(List<Pet> group){
 players=group;Icon=Program.Badge;Text="墨灵台球";DoubleBuffered=true;ClientSize=new Size(830,526);
 FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
 TransparencyKey=Color.FromArgb(222,17,193);
 BackColor=Color.FromArgb(24,36,45);Font=new Font("Microsoft YaHei UI",19,GraphicsUnit.Pixel);Rack();
 timer.Tick+=(s,e)=>{double now=watch.Elapsed.TotalSeconds;Advance(Math.Min(.05,now-stamp));stamp=now;if(!Idle()||aiming||dirty){dirty=!Idle()||aiming;Invalidate();}};timer.Start();}
 protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
 void Rack(){
 balls.Clear();shots=score=0;aiming=false;balls.Add(new Ball(219,270,null));
 int i=0;for(int col=0;i<players.Count;col++)for(int j=0;j<=col&&i<players.Count;j++)balls.Add(new Ball(543+col*38,270+(j-col*.5)*43,players[i++]));
 }
 public bool Idle(){return !balls.Exists(b=>!b.sunk&&(b.u!=0||b.v!=0));}
 public void Shoot(double dx,double dy){
 double len=Math.Sqrt(dx*dx+dy*dy);if(!Idle()||len<4)return;
 double k=Math.Min(6,1050/len);balls[0].u=dx*k;balls[0].v=dy*k;shots++;}
 public void Advance(double duration){
 while(duration>0){double dt=Math.Min(.004,duration);duration-=dt;
 foreach(var b in balls){
 if(b.sunk)continue;
 b.x+=b.u*dt;b.y+=b.v*dt;
 double speed=Math.Sqrt(b.u*b.u+b.v*b.v);
 if(speed>0){double drag=Math.Max(0,1-dt*(.64+95/speed));b.u*=drag;b.v*=drag;}
 foreach(var hole in pockets)if(Math.Pow(b.x-hole.X,2)+Math.Pow(b.y-hole.Y,2)<33*33){
 b.sunk=true;b.u=b.v=0;if(b.p!=null)score++;break;}
 if(b.sunk)continue;
 if(b.x<75||b.x>755){b.x=Math.Max(75,Math.Min(755,b.x));b.u*=-.87;}
 if(b.y<110||b.y>430){b.y=Math.Max(110,Math.Min(430,b.y));b.v*=-.87;}
 }
 for(int i=0;i<balls.Count;i++)for(int j=i+1;j<balls.Count;j++){
 var a=balls[i];var b=balls[j];if(a.sunk||b.sunk)continue;
 double x=b.x-a.x,y=b.y-a.y,d=Math.Sqrt(x*x+y*y);if(d>=40||d<.0001)continue;
 x/=d;y/=d;double sep=(40-d)/2;
 a.x-=x*sep;a.y-=y*sep;b.x+=x*sep;b.y+=y*sep;
 double push=((a.u-b.u)*x+(a.v-b.v)*y)*.965;if(push<=0)continue;
 a.u-=push*x;a.v-=push*y;b.u+=push*x;b.v+=push*y;}
 }
 if(Idle()&&balls[0].sunk)for(int x=219;x<735;x+=45)for(int y=270;y<=425;y+=45){
 if(!balls.Exists(a=>!a.sunk&&Math.Pow(a.x-x,2)+Math.Pow(a.y-y,2)<1681)){balls[0]=new Ball(x,y,null);return;}}
 }
 protected override void OnMouseDown(MouseEventArgs e){
 if(e.Button!=MouseButtons.Left)return;
 if(e.Y<64){
 if(e.X>680){Close();return;}
 if(e.X>=530){Rack();Invalidate();return;}
 moving=true;anchor=e.Location;Capture=true;return;}
 var b=balls[0];if(Idle()&&Math.Pow(e.X-b.x,2)+Math.Pow(e.Y-b.y,2)<900){pull=e.Location;aiming=true;Capture=true;}}
 protected override void OnMouseMove(MouseEventArgs e){if(moving){var bounds=Screen.PrimaryScreen.WorkingArea;
 Location=new Point(Math.Max(0,Math.Min(bounds.Right-Width,Left+e.X-anchor.X)),Math.Max(0,Math.Min(bounds.Bottom-Height,Top+e.Y-anchor.Y)));}
 if(aiming)pull=e.Location;}
 protected override void OnMouseUp(MouseEventArgs e){if(moving){moving=false;Capture=false;return;}if(!aiming)return;aiming=false;Capture=false;dirty=true;Shoot(balls[0].x-e.X,balls[0].y-e.Y);}
 protected override void OnPaint(PaintEventArgs e){Render(e.Graphics);}
 public void Render(Graphics g){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(TransparencyKey);
 using(var panel=new SolidBrush(BackColor)){
 g.FillRectangle(panel,34,10,348,46);g.FillRectangle(panel,536,10,129,46);g.FillRectangle(panel,682,10,115,46);
 g.FillRectangle(panel,34,476,762,44);}
 g.DrawString("墨灵台球   "+score+" / "+players.Count+" 入袋    "+shots+" 杆",Font,Brushes.White,48,18);
 g.DrawString("重新摆球",Font,Brushes.Gold,547,18);g.DrawString("收起球桌",Font,Brushes.White,697,18);
 using(var rail=new Pen(BackColor,8))g.DrawRectangle(rail,55,90,720,360);
 using(var trim=new Pen(Color.MediumAquamarine,3))g.DrawRectangle(trim,55,90,720,360);
 foreach(var h in pockets){g.FillEllipse(Brushes.MediumAquamarine,h.X-26,h.Y-26,52,52);g.FillEllipse(Brushes.Black,h.X-23,h.Y-23,46,46);}
 foreach(var b in balls){
 if(b.sunk)continue;var state=g.Save();g.TranslateTransform((float)b.x,(float)b.y);
 g.FillEllipse(Brushes.DarkSlateGray,-22,-21,44,44);
 bool dressed=b.p!=null&&b.p.FullLook;
 if(dressed){
  using(var paint=new SolidBrush(b.p.dress.Cloth))g.FillEllipse(paint,-20,-20,40,40);
  var pose=g.Save();
  using(var clip=new GraphicsPath()){clip.AddEllipse(-20,-20,40,40);g.SetClip(clip,CombineMode.Intersect);}
  g.TranslateTransform(0,4);g.ScaleTransform(1.13f,1.07f);
  b.p.MiniLook(g,watch.Elapsed.TotalSeconds,false);g.Restore(pose);
 }else g.FillEllipse(b.p==null?Brushes.White:Brushes.Black,-20,-20,40,40);
 if(b.p!=null){
 using(var pen=new Pen(Pet.Colors[1+b.p.index%5],3))g.DrawEllipse(pen,-19,-19,38,38);
 if(!dressed)for(int j=-1;j<=1;j+=2)g.FillEllipse(Brushes.White,j*6-2+(float)(b.u/500),-8,5,8);
 g.DrawString((b.p.index+1).ToString(),SystemFonts.DefaultFont,dressed?Brushes.SaddleBrown:Brushes.White,-4,2);
 }else if(aiming){
 float dx=(float)b.x-pull.X,dy=(float)b.y-pull.Y;float len=Math.Max(1,(float)Math.Sqrt(dx*dx+dy*dy));
 using(var guide=new Pen(Color.White,2){DashStyle=DashStyle.Dot})g.DrawLine(guide,0,0,dx/len*175,dy/len*175);
 using(var cue=new Pen(Color.Wheat,5))g.DrawLine(cue,-dx/len*24,-dy/len*24,-dx,-dy);}
 g.Restore(state);}
 g.DrawString(score==players.Count?"全部入袋！点击右上角重新摆球。":"按住白球后拉，松手击球。拖左上角计分栏移动球桌。",Font,Brushes.White,35,487);
 }}
partial class World:ApplicationContext{
 List<Site> homes=new List<Site>(),apps=new List<Site>();
 Pet[] pets=new Pet[9];
 NotifyIcon tray=new NotifyIcon();
 Timer timer=new Timer{Interval=15};
 Site bin;
 Point previousMouse;
 double lastTime;


 static double Distance(Point a,Point b){double x=a.X-b.X,y=a.Y-b.Y;return Math.Sqrt(x*x+y*y);}
 static Color Mix(Color a,Color b,double f){return Color.FromArgb((int)(a.R+(b.R-a.R)*f),(int)(a.G+(b.G-a.G)*f),(int)(a.B+(b.B-a.B)*f));}

 Stopwatch clock=Stopwatch.StartNew();
 Pet[] ponds={new Pet(),new Pet(),new Pet(),new Pet()};
 readonly Random rand=new Random();
 bool testing;
 double nextSave;
 string savePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Moling","life-v4.dat");
 void Save(bool background=false){
 if(testing||lab!=0||protectSave)return;
 if(saving!=null&&!saving.IsCompleted){if(background)return;saving.Wait();}
 try{
 Directory.CreateDirectory(Path.GetDirectoryName(savePath));
 using(var buffer=new MemoryStream()){using(var w=new BinaryWriter(buffer)){
 w.Write(6104);w.Write(pets.Length);
 foreach(var p in pets){w.Write(p.learned);w.Write(p.harvest);w.Write(p.last);foreach(int v in p.likes)w.Write(v);foreach(int v in p.bonds)w.Write(v);w.Write(p.trust);w.Write(p.bites);w.Write(p.mate);w.Write(p.parentA);w.Write(p.parentB);w.Write(p.birth);w.Write(p.happy);w.Write(p.together);}
 foreach(var a in ponds){w.Write(a.growth);foreach(var v in a.edge){w.Write(v.X);w.Write(v.Y);}}
 w.Write(familiarity);w.Write(historian);w.Write(autoSky);w.Write(history.Count);foreach(var entry in history)w.Write(entry);}
 var data=CaptureCity();byte[] header=buffer.ToArray();
 if(background)saving=System.Threading.Tasks.Task.Run(()=>WriteSnapshot(data,header));
 else WriteSnapshot(data,header);}
 }catch(IOException ex){Program.LogError("save",ex);}catch(UnauthorizedAccessException ex){Program.LogError("save",ex);}
 }
 void RestoreLife(byte[] bytes){
 using(var rd=new BinaryReader(new MemoryStream(bytes))){
 int version=rd.ReadInt32();if(version<6101||version>6104)throw new InvalidDataException();int n=version>=6103?rd.ReadInt32():version==6101?8:9;if(n<8||n>1024)throw new InvalidDataException();
 if(n<pets.Length&&pets.Length>9){for(int i=Math.Max(9,n);i<pets.Length;i++)pets[i].win.Dispose();Array.Resize(ref pets,Math.Max(9,n));foreach(var p in pets)Array.Resize(ref p.bonds,pets.Length);}
 if(n>pets.Length)GrowTo(n);
 foreach(var p in pets){if(p.index>=n)break;p.learned=rd.ReadInt32();p.harvest=rd.ReadInt32();p.last=rd.ReadString();for(int i=0;i<4;i++)p.likes[i]=rd.ReadInt32();for(int i=0;i<n;i++)p.bonds[i]=rd.ReadInt32();if(n>=9){p.trust=rd.ReadDouble();p.bites=rd.ReadInt32();}if(version>=6103){p.mate=rd.ReadInt32();p.parentA=rd.ReadInt32();p.parentB=rd.ReadInt32();p.birth=rd.ReadInt64();p.happy=rd.ReadDouble();p.together=rd.ReadDouble();}}
 foreach(var a in ponds){a.growth=rd.ReadDouble();for(int i=0;i<20;i++)a.edge[i]=new PointF(rd.ReadSingle(),rd.ReadSingle());}
 if(version>=6104){familiarity=rd.ReadDouble();historian=rd.ReadInt32();autoSky=rd.ReadBoolean();int count=rd.ReadInt32();if(count<0||count>2500||historian<0||historian>=n)throw new InvalidDataException();history.Clear();for(int i=0;i<count;i++)history.Add(rd.ReadString());ReadCity(rd);}
 }
 }

 bool hidden,paused;
 int forced=-1,tint=-1;
 static readonly string[] names={"墨水团","小方糖","鼠标光标","水滴","扁平薄膜","细长线条","圆球","弹簧","扇形","文件夹轮廓","回收站"};
 Pet held;
 static readonly string[] places={"水岸","水岸","田间","田间"};
 ToolStripMenuItem agenda=new ToolStripMenuItem("作息与记忆");
 static int Best(int[] a){return Array.IndexOf(a,Math.Max(0,Max(a)));}
 static int Max(int[] a){int v=0;foreach(int x in a)v=Math.Max(v,x);return v;}
 void Agenda(){
 while(agenda.DropDownItems.Count>0)agenda.DropDownItems[0].Dispose();
 agenda.DropDownItems.Add("本地时间  "+DateTime.Now.ToString("MM月dd日  HH:mm:ss"));
 foreach(var p in pets){
 var item=agenda.DropDownItems.Add((p.index+1)+" 号 · "+p.Trait+(p.scribe?" · 史官":"")+"    "+(p.recycled?"已回收":p.activity+" · "+p.mood+"    疲劳 "+(int)p.fatigue+"%")) as ToolStripMenuItem;
 item.DropDownItems.Add("幸福 "+(int)p.happy+"%    "+(p.mate<0?"单身":"伴侣 "+(p.mate+1)+" 号"));
 if(p.birth>0)item.DropDownItems.Add("双亲 "+(p.parentA+1)+" 号和 "+(p.parentB+1)+" 号 · 成长 "+(int)(p.Growth(DateTime.UtcNow.Ticks)*100)+"%");
 foreach(var child in pets)if(child.parentA==p.index||child.parentB==p.index)item.DropDownItems.Add("孩子 "+(child.index+1)+" 号");
 item.DropDownItems.Add((Reaction(p)<0?"怕鼠标":Reaction(p)>=2?"亲近鼠标":"观望中")+" · 吃过 "+p.bites+" 颗灰");
 if(p.specialty>=0)item.DropDownItems.Add("工坊手艺  ·  "+(Trade)p.specialty);
 item.DropDownItems.Add("最近   "+p.last);
 item.DropDownItems.Add("常去   "+(Max(p.likes)>0?places[Best(p.likes)]:"还在探索"));
 item.DropDownItems.Add("好友   "+(Max(p.bonds)>0?(Best(p.bonds)+1)+" 号 · 相聚 "+Max(p.bonds)+" 次":"还在认识伙伴"));
 item.DropDownItems.Add("采收   "+p.harvest+" 次");}}
 readonly List<string> history=new List<string>();
 Form book;RichTextBox pages;Label heading;
 int historian=3;
 double familiarity=30;
 string Era{get{return familiarity<20?"戒备":familiarity<45?"试探":familiarity<75?"熟悉":"亲近";}}
 double Reaction(Pet p){return p.trust+(familiarity-30)/26-p.mind.feelings[3]*.04+Math.Min(1.4,p.mind.approaches*.24+p.mind.thanks*.1)-(p.caution>city.now?1.4:0);}
 void Familiar(double change){
 string old=Era;familiarity=Math.Max(0,Math.Min(100,familiarity+change));
 if(old!=Era)Record("聚落对鼠标的态度变为「"+Era+"」。");Header();}
 void Assign(){
 if(!pets[historian].recycled&&pets[historian].scribe)return;
 foreach(var p in pets)p.scribe=false;
 if(pets[historian].recycled){var next=Array.Find(pets,p=>!p.recycled&&!p.Little&&!p.King);
 if(next==null)return;historian=next.index;}
 pets[historian].scribe=true;}
 void Record(string note){
 Assign();var h=pets[historian];h.writing=clock.Elapsed.TotalSeconds+3;
 history.Add(DateTime.Now.ToString("yyyy-MM-dd  HH:mm:ss")+"    "+(h.scribe?(historian+1)+" 号记":"编年录")+"    "+note);
 if(history.Count>2500)history.RemoveAt(0);
 if(book!=null&&!book.IsDisposed){pages.Text=Journal();Header();}}
 string Journal(){var lines=history.ToArray();Array.Reverse(lines);return string.Join(Environment.NewLine+Environment.NewLine,lines);}
 void Header(){if(book!=null&&!book.IsDisposed)heading.Text="  墨灵年表     ·     史官 "+(historian+1)+" 号     ·     鼠标熟悉度 "+(int)familiarity+" / 100  "+Era+"     ·     "+climate;}
 void OpenBook(){
 if(book!=null&&!book.IsDisposed){book.WindowState=FormWindowState.Normal;book.Activate();return;}
 book=new Form{Text="墨灵文明 · 历史年表",Icon=Program.Badge,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(850,570),MinimumSize=new Size(580,360),BackColor=Color.FromArgb(249,246,232)};
 heading=new Label{Dock=DockStyle.Top,Height=66,BackColor=Color.FromArgb(32,54,57),ForeColor=Color.White,Font=new Font("Microsoft YaHei UI",18,FontStyle.Bold,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleLeft};
 pages=new RichTextBox{Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,ReadOnly=true,DetectUrls=false,Font=new Font("Microsoft YaHei UI",16,GraphicsUnit.Pixel),BackColor=book.BackColor,ForeColor=Color.FromArgb(45,57,57),Text=Journal()};
 var host=new Panel{Dock=DockStyle.Fill,Padding=new Padding(22)};host.Controls.Add(pages);book.Controls.Add(host);book.Controls.Add(heading);Header();book.Show();}
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 [StructLayout(LayoutKind.Sequential)]struct Memory{public uint length,percent;public ulong a,b,c,d,e,f,g;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Memory data);
 long idle0,total0;
 int cpu,mem,weather,lastCpu=-1;
 double nextWeather,changeAt,nextRocket,festivalEnd;
 bool autoSky=true;
 string climate="晴";
 readonly Pet[] sky={new Pet{lake=true,particle=5},new Pet{lake=true,particle=5},new Pet{lake=true,particle=5},new Pet{lake=true,particle=5}};
 readonly Pet[] rockets={new Pet{lake=true,particle=4},new Pet{lake=true,particle=4},new Pet{lake=true,particle=4}};
 int launch;
 static int Forecast(int load,int memory,int delta){return load>=80?4:memory>=80?3:load>=55?2:delta>=15||load>=30?1:load<12?5:0;}
 void Weather(double t){
 if(t<nextWeather)return;nextWeather=t+4;
 int state=0;
 if(autoSky){
 long idle,k,u;Memory info=new Memory{length=(uint)Marshal.SizeOf(typeof(Memory))};
 if(!GetSystemTimes(out idle,out k,out u)||!GlobalMemoryStatusEx(ref info))return;
 long total=k+u;mem=(int)info.percent;
 if(total0!=0&&total>total0){
 cpu=(int)Math.Max(0,Math.Min(100,100-100*(idle-idle0)/(total-total0)));
 state=Forecast(cpu,mem,lastCpu<0?0:cpu-lastCpu);lastCpu=cpu;}
 total0=total;idle0=idle;}
 if(state==weather||autoSky&&changeAt>t)return;
 weather=state;changeAt=t+45;climate=new[]{"晴","阵雨","热浪","薄雾","雷雨","微风"}[state];
 Record("天气转为"+climate+"。");}
 void Fireworks(double t){
 var source=Array.Find(pets,p=>p.seated==2&&!p.recycled)??Array.Find(pets,p=>!p.recycled&&!p.playing&&p.mode!=0);
 if(source==null||hidden||paused)return;
 festivalEnd=t+9;nextRocket=t;launch=0;source.joy=t+10;
 Record((source.index+1)+" 号发起了烟花表演。");}
 void Sky(double t){
 Weather(t);var b=Screen.PrimaryScreen.WorkingArea;
 for(int i=0;i<4;i++){var art=sky[i];art.index=weather;var center=ponds[i].point;
 if(weather==0||center.IsEmpty){art.win.Hide();continue;}
 art.point=new Point(center.X,Math.Max(70,center.Y-75));art.win.PaintAt(art,t,true);}
 if(t<festivalEnd&&t>=nextRocket){
 var a=rockets[launch%3];a.index=launch;a.land=t;a.left=t+1.64;
 var pos=party==2?arena:ponds[launch%4].point;
 if(pos.IsEmpty)pos=new Point(b.Width/2,b.Height/2);
 a.point=new Point(Math.Max(116,Math.Min(b.Right-116,pos.X+rand.Next(-145,146))),Math.Max(70,pos.Y-rand.Next(90,205)));
 a.ink=new[]{Color.HotPink,Color.Aquamarine,Color.Coral,Color.SkyBlue}[launch%4];launch++;nextRocket=t+.69;}
 foreach(var a in rockets){if(t<a.left)a.win.PaintAt(a,t,true);else a.win.Hide();}}
 void Remember(Pet p,string note){p.last=DateTime.Now.ToString("MM/dd HH:mm")+"  "+note;}
 void Edit(Pet a){
 using(var f=new Form{Text=places[a.index]+"   拖动白点修改轮廓",ClientSize=new Size(690,440),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
 var view=new PictureBox{Width=690,Height=380,BackColor=Color.FromArgb(41,54,63)};
 f.Controls.Add(view);var draft=new Pet{farm=a.farm,stage=3,edge=(PointF[])a.edge.Clone()};
 int picked=-1;
 view.Paint+=(o,e)=>{var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(345,190);g.ScaleTransform(3,3);draft.Water(g,0);foreach(var v in draft.edge){g.FillEllipse(Brushes.White,v.X-2,v.Y-2,4,4);g.DrawEllipse(Pens.Black,v.X-2,v.Y-2,4,4);}};
 view.MouseDown+=(o,e)=>{for(int i=0;i<20;i++){var v=draft.edge[i];if(Math.Abs(345+v.X*3-e.X)<12&&Math.Abs(190+v.Y*3-e.Y)<12){picked=i;break;}}};
 view.MouseUp+=(o,e)=>picked=-1;
 view.MouseMove+=(o,e)=>{if(picked<0)return;var v=draft.edge[picked];draft.edge[picked]=new PointF(Math.Max(-102,Math.Min(102,(e.X-345)/3f)),Math.Max(-53,Math.Min(53,(e.Y-190)/3f)));
 using(var b=draft.Border())if(!b.IsVisible(0,0))draft.edge[picked]=v;view.Invalidate();};
 var roll=new Button{Text="随机形状",Left=16,Top=390,Width=120,Height=36};roll.Click+=(o,e)=>{draft.Reshape(rand);view.Invalidate();};f.Controls.Add(roll);
 f.Controls.Add(new Button{Text="保存",Left=550,Top=390,Width=120,Height=36,DialogResult=DialogResult.OK});
 if(f.ShowDialog()==DialogResult.OK){a.edge=draft.edge;a.win.Hide();Save();}
 draft.win.Dispose();}}
 Pet pressed;Point downAt,dragLast;
 bool cycleOnTap;
 double dragTime,sx,sy;
 void Press(Pet p,Point pos,double t){
 if(paused||hidden||held!=null||pressed!=null||p.recycled)return;
 if(take!=null&&take.Slot(p)>=0)StopAct();
 cycleOnTap=(Control.ModifierKeys&Keys.Control)!=0;
 pressed=p;downAt=dragLast=pos;dragTime=t;sx=sy=0;p.win.Capture=true;
 }
 void Drag(Point pos,double t){
 if(pressed==null&&held==null)return;
 if(pressed!=null&&Distance(pos,downAt)>=6){var p=pressed;pressed=null;p.lastDressTap=-50;Grab(p);}
 double dt=t-dragTime;
 if(dt<.004)return;
 double k=1-Math.Exp(-dt*27);
 sx+=((pos.X-dragLast.X)/dt-sx)*k;sy+=((pos.Y-dragLast.Y)/dt-sy)*k;
 dragLast=pos;dragTime=t;
 }
 void Pat(Pet p,double t){
 if(t>=p.patUntil){Lucky(FindReason.Company,p);Touch(p,false);Note(p,null,"摸头","被鼠标摸了摸头",0,15,0,true);p.mind.feelings[3]*=.4;Familiar(1.2);p.trust=Math.Min(6,p.trust+.18);p.happy=Math.Min(100,p.happy+3);}
 if(club!=null&&p.inEnsemble)club.Greet(p,t);
 GentlePat(p,t);p.angry=p.cry=p.scared=p.runEnd=0;p.joy=t+6;p.contactAfter=t+5;p.patUntil=t+1.65;
 }
 void Release(Point pos,double t,bool desktop){
 Drag(pos,t);
 if(pressed!=null){var tap=pressed;pressed=null;tap.win.Capture=false;
 if(cycleOnTap&&tap.CycleMember(t))return;
 Pat(tap,t);DressTap(tap,pos,t);return;}
 if(held==null)return;
 double v=Math.Sqrt(sx*sx+sy*sy);
 if((land!=null&&land.At(pos.X,pos.Y)>0)||v<560||!desktop||bin!=null&&Near(pos,bin.pos)||homes.Exists(h=>Near(pos,h.pos))||land==null&&Array.Exists(ponds,a=>a.Inside(pos))||patches.Exists(z=>z.spec.done>=1&&z.spec.kind<=Craft.Field&&z.tile.Inside(pos))){Drop(pos,desktop);return;}
 var p=held;held=null;p.held=false;p.win.Capture=false;
 Launch(p,pos,sx,sy,t);}
 void Launch(Pet p,Point at,double x,double y,double t){
 double speed=Math.Sqrt(x*x+y*y),gain=Math.Min(1,880/Math.Max(1,speed));
 p.soft=speed<=1100;bool playful=p.soft&&Reaction(p)>=0;
 p.mind.needsFact=Note(p,null,"抛起",playful?"被轻轻抛了起来":"被鼠标甩了出去",playful?4:3,playful?13:48,0,true).id;p.flying=true;p.vx=x*gain;p.vy=y*gain*.68;p.lift=Math.Min(550,275+speed*.12);p.height=0;p.rebounds=0;
 p.px=at.X;p.py=at.Y;p.contactAfter=t+6;p.land=t-1;p.placed=true;Familiar(p.soft&&Reaction(p)>=0?0:-1.8);}
 void Flight(Pet p,double dt,double t){
 var b=Screen.PrimaryScreen.WorkingArea;
 while(dt>0&&p.flying){
 double h=Math.Min(dt,.01);dt-=h;p.px+=p.vx*h;p.py+=p.vy*h;
 p.lift-=1440*h;p.height+=p.lift*h;
 if(p.px<23||p.px>b.Right-23){p.px=Math.Max(23,Math.Min(b.Right-23,p.px));p.vx*=-.74;}
 if(p.py>b.Bottom-26){p.py=b.Bottom-26;p.vy*=-.65;}
 if(p.py-p.height<33){p.py=p.height+33;p.vy=Math.Abs(p.vy)*.5;p.lift=-Math.Abs(p.lift)*.55;}
 if(p.height<=0&&p.lift<0){p.height=0;p.rebounds++;p.lift*=-.59;p.vx*=.7;p.vy*=.7;p.land=t;
 if(p.lift<48||p.rebounds>=6){p.flying=false;p.freeAt=new Point((int)p.px,(int)p.py);Begin(p,6,0,4);p.scared=t+.8;Landed(p,t);}}}
 if(p.inEnsemble)BumpCast(p,t);
 p.point=new Point((int)p.px,(int)(p.py-p.height));p.mode=1;p.shape=6;p.pace=0;p.interrupt=true;p.activity="弹跳";p.fish=p.bath=p.tending=false;}
 void Grab(Pet p){
 if(held!=null||p.recycled||hidden||paused)return;
 bool solo=!p.busy&&p.island==null;p.pickedFrom=p.point;p.shamUntil=0;
 if(work!=null&&work.team.Contains(p))CancelCrew();
 if(Acting(p))EndScene(clock.Elapsed.TotalSeconds);
 if(Riding(p)){EndRide(clock.Elapsed.TotalSeconds);nextRide=clock.Elapsed.TotalSeconds+240;}
 if(p==builder)StopConstruction();var promise=errands.Find(z=>z.a==p||z.b==p);if(promise!=null)EndErrand(promise,false);
 double now=clock.Elapsed.TotalSeconds;
 Detach(p);Event(p,"被鼠标举起",3,15);if(now-p.lastGrab<(p.index==1?14:7)){if(p.index==4||p.index==0)p.cry=now+9;else p.angry=now+8;}
 p.hugEnd=p.eatEnd=p.runEnd=0;p.contactAfter=now+5;p.lastGrab=now;p.invited=false;p.seated=-1;
 p.flying=false;held=p;p.held=true;if(solo)Piggyback(p,now);p.win.Capture=true;timer.Interval=15;
 }
 void Drop(Point pos,bool desktop){
 var p=held;if(p==null)return;held=null;p.held=false;p.win.Capture=false;p.land=clock.Elapsed.TotalSeconds;
 double t=clock.Elapsed.TotalSeconds;
 p.until=0;p.partner=-1;
 if(!desktop&&Pin(p,pos,t))return;
 if(!desktop)PutAt(p,SafePoint(p.point,Area));
 if(desktop&&bin!=null&&Near(pos,bin.pos)){p.recycled=true;p.win.Hide();Assign();Record((p.index+1)+" 号暂时离开了聚落。");Status();return;}
 Site h=desktop?homes.Find(x=>Near(pos,x.pos)):null;
 if(h!=null){p.homeId=h.id;p.learned|=512;Begin(p,4,0,60);Remember(p,"搬进新家");Record((p.index+1)+" 号搬进新家。");}
 else if(desktop){PutAt(p,SafePoint(pos,Area,23));p.freeAt=pos;Begin(p,6,0,25);
 if(land!=null){
  int tile=land.At(pos.X,pos.Y);
  if(tile>0&&tile<10){Begin(p,tile==1?0:2,tile==1?0:2,72);p.plotGoal=pos;}return;}
 foreach(var z in patches)if(z.spec.done>=1&&z.spec.kind<=Craft.Field&&z.tile.Inside(pos)){Begin(p,z.tile.farm?2:0,z.tile.farm?2:0,72);p.extra=z.tile;return;}
 foreach(var a in ponds)if(a.Inside(pos)){Begin(p,a.farm?2:0,a.index,72);p.extra=null;p.likes[a.index]+=2;Remember(p,"被带到"+places[a.index]);break;}}
 }
 static bool Near(Point a,Point b){return Math.Abs(a.X-b.X)<=Desktop.size*.58&&Math.Abs(a.Y-b.Y)<=Desktop.size*.58;}
 void CreatePet(int i){

 var p=pets[i]=new Pet{index=i,trust=i>8?1:new double[]{-3,0,3,1,-2,2,0,3,1}[i]};
 Array.Resize(ref p.bonds,pets.Length);InitMind(p);if(workshop!=null)WireToolPet(p);p.win.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left&&observe){Inspect(p);return;}if(e.Button==MouseButtons.Left)Press(p,Cursor.Position,clock.Elapsed.TotalSeconds);};
 p.win.MouseMove+=(s,e)=>{if(pressed==p||held==p)Drag(Cursor.Position,clock.Elapsed.TotalSeconds);};
 p.win.MouseUp+=(s,e)=>{if((held==p||pressed==p)&&e.Button==MouseButtons.Left){
 Point at=Cursor.Position;foreach(var q in pets)q.win.Hit(false);
 Release(at,clock.Elapsed.TotalSeconds,Sprite.ClearAt(at));}};
 }
 void GrowTo(int n){
 int old=pets.Length;Array.Resize(ref pets,n);for(int i=old;i<n;i++)CreatePet(i);
 foreach(var p in pets)Array.Resize(ref p.bonds,n);}
 readonly int lab;
 public World(bool test=false,int population=0){
 lab=population;if(population>0)pets=new Pet[population];
 for(int i=0;i<pets.Length;i++)CreatePet(i);
 testing=test;if(test||lab>0)rand=new Random(1289);
 for(int z=0;z<4;z++){var plot=ponds[z];plot.lake=true;plot.farm=z>=2;plot.index=z;plot.Reshape(rand);}
 foreach(var p in pets)p.fatigue=(p.index%9)*7;
 if(!test&&lab==0)LoadLife();Assign();
 if(history.Count==0)Record("史官开始记事，聚落共有 "+pets.Length+" 只墨灵。");
 if(test){pending=lab==0?Scan():new List<Site>();RefreshSites();return;}
 if(lab==0)foreach(var pet in pets)WireToolPet(pet);
 WatchFiles();var worker=new System.Threading.Thread(ScanLoop){IsBackground=true};
 worker.SetApartmentState(System.Threading.ApartmentState.STA);worker.Start();
 if(lab==0){StartWorkshop();LoadDresses(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Moling","Outfits","closet.json"));}
 var menu=MakeTray(workshop);
 tray.Icon=Program.Badge;tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Middle)Inspect(pets[0]);};tray.MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Play();};tray.ContextMenuStrip=menu;tray.Visible=true;Status();if(recovered||protectSave)tray.ShowBalloonTip(4000,"墨灵存档",protectSave?"存档无法读取，本次已关闭写入，保留原件。":"已从备用存档恢复。",ToolTipIcon.Info);
 timer.Tick+=(s,e)=>Tick();timer.Start();
 }
 Color custom;
 void Status(){tray.Text="墨灵 · "+(stash.unseen!=0?"有新收藏 · ":"")+"中键观察册 · 双击台球 · "+homes.Count+" 个家 / "+apps.Count+" 个游乐场 · "+Array.FindAll(pets,x=>x.recycled).Length+" 只已回收";}
 volatile List<Site> pending;
 volatile bool closing;
 Dictionary<string,Bitmap> pictures=new Dictionary<string,Bitmap>();
 List<Site> Scan(){
 using(Graphics g=Graphics.FromHwnd(P.Zero)){
 Desktop.size=(int)(Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\Shell\Bags\1\Desktop","IconSize",48))*g.DpiX/96);}
 var all=Desktop.Read();all.Sort((x,y)=>string.CompareOrdinal(x.id,y.id));
 var current=new Dictionary<string,Bitmap>();
 foreach(var a in all)if(!a.bin){
 if(!a.home&&!a.other)a.study=IconStudy.Read(a.id);
 if(!pictures.TryGetValue(a.id,out a.picture))a.picture=IconStudy.Snapshot(a.id);
 current[a.id]=a.picture;}
 pictures=current;
 return all;
 }
 void ScanLoop(){
 while(!closing){
 try{var all=Scan();pending=all;
 try{openRooms=Desktop.Rooms(all);}catch(COMException){openRooms=new Dictionary<P,string>();}catch(Microsoft.CSharp.RuntimeBinder.RuntimeBinderException){openRooms=new Dictionary<P,string>();}
 }catch(COMException){}catch(IOException){}catch(UnauthorizedAccessException){}
 System.Threading.Thread.Sleep(1800);
 }}
 bool ready;
 void RefreshSites(){
 var all=pending;if(all==null)return;pending=null;
 if(!testing)Changes(all,clock.Elapsed.TotalSeconds);avoid.Clear();avoid.AddRange(all.Select(a=>a.pos));
 homes=all.FindAll(x=>x.home);apps=all.FindAll(x=>!x.home&&!x.bin&&!x.other);bin=all.Find(x=>x.bin);
 var b=Screen.PrimaryScreen.WorkingArea;
 if(land!=null)return;
 for(int i=0;i<ponds.Length;i++){
 var lake=ponds[i];lake.lake=true;lake.index=i;
 Point best=Point.Empty;double score=double.MaxValue;
 for(int y=95;y<b.Bottom-86;y+=80)for(int x=125;x<b.Right-120;x+=98){
 Point candidate=new Point(x,y);
 double cost=Distance(candidate,new Point((int)(b.Width*(i==0?.55:i==1?.29:i==2?.32:.56)),(int)(b.Height*(i==0?.36:i==1?.67:i==2?.34:.69))));
 if(cost>=score||all.Exists(a=>Math.Abs(a.pos.X-x)<155&&Math.Abs(a.pos.Y-y)<137))continue;
 bool overlap=false;for(int j=0;j<i;j++)if(Distance(candidate,ponds[j].point)<260)overlap=true;if(overlap)continue;
 best=candidate;score=cost;}
 lake.point=best;}
 if(!testing)InitGround();ready=true;
 }
  static Point Move(Point a,Point b,double t){t=t*t*(3-2*t);return new Point((int)(a.X+(b.X-a.X)*t),(int)(a.Y+(b.Y-a.Y)*t));}
 // Jobs: bathe, fish, garden, explore, sleep, visit, idle.
 void Begin(Pet p,int job,int slot,double seconds){
 p.plotGoal=Point.Empty;p.extra=null;
 if(job>=0&&job<3&&patches.Count!=0){
 var opts=patches.FindAll(z=>z.spec.done>=1&&z.spec.kind==(job==2?Craft.Field:Craft.Pond));
 if(opts.Count>0&&rand.Next(opts.Count+2)<opts.Count)p.extra=opts[rand.Next(opts.Count)].tile;}
 p.descent=false;p.job=job;p.slot=slot;p.left=p.duration=seconds;p.meetTime=0;p.partner=-1;p.cycle++;
 }
 void Decide(Pet p){
 if(p.Little&&p.cycle%3==0){Begin(p,8,0,45);return;}
 if(p.King){Begin(p,7,p.cycle%4,18);return;}
 if(p.fatigue>=(p.index==6?64:77)){p.reason="疲劳太高，先回家睡一觉。";Begin(p,4,0,rand.Next(65,106));return;}
 if(city.smart&&p.cycle>0){Think(p,true);return;}
 if(p.cycle>0&&(p.alone>(p.index==2?65:130)||p.cycle%4==2)){
 Pet candidate=null;double score=-1;
 foreach(var q in pets){
 if(q.island!=null||q.busy||q==p||q.King||q.interrupt||q.playing||q.invited||q.held||q.recycled||q.job==4||q.job==5||q.left>12||q.fatigue>=77)continue;
 double v=(p.mate==q.index?75:0)+(p.index==7&&q.alone>90?100:0)+p.bonds[q.index]*3+q.bonds[p.index]+rand.NextDouble()*2;
 if(v>score){score=v;candidate=q;}}
 if(candidate!=null){
 var q=candidate;int slot=Best(p.likes);
 Begin(p,5,slot,50);Begin(q,5,slot,50);p.partner=q.index;q.partner=p.index;return;}
 }
 int job=p.cycle==0?new[]{0,1,2,3,2,0,1,3}[p.index%8]:rand.Next(4);
 if(rand.NextDouble()<.56){if(p.index==3)job=3;if(p.index==5)job=2;if(p.index==0)job=0;if(p.index==6)job=1;}
 if(job==p.job)job=(job+1)%4;
 int place=job==2?2+rand.Next(2):rand.Next(2);
 if(Max(p.likes)>0&&rand.NextDouble()<.52&&Best(p.likes)!=p.slot){
 place=Best(p.likes);job=place>=2?2:rand.Next(2);}
 if(p.cycle==0&&Max(p.likes)==0)place=new[]{0,1,2,0,3,1,0,1}[p.index%8];
 if(ponds[place].point.IsEmpty)job=3;
 Begin(p,job,place,p.index==6?100:p.index==1?45:rand.Next(50,91));
 }
 static readonly string[] events={"集体野餐","研究软件图标","庆祝会","月光舞会","结伴探险"};
 Pet scene=new Pet{lake=true};
 Site topic;
 int party=-1,rotation,meetingId;
 double frameTime,nextAudience;
 double nextParty=65,called,elapsed;
 bool underway;
 Point arena;
 ToolStripMenuItem groupMenu=new ToolStripMenuItem("集体活动");
 void Finish(double t){
 if(writingQuestion){letterShown=writingQuestion=reply=false;modelUntil=0;board.win.Hide();}
 foreach(var a in pets){a.invited=false;a.seated=-1;}
 if(!sandbox)scene.win.Hide();party=-1;underway=false;nextParty=t+125;groupMenu.Text="集体活动";
 }
 bool Call(int kind,double t,bool manual){
 if(!ready||paused||hidden||kind==1&&apps.Count==0)return false;
 var available=new List<Pet>();
 foreach(var a in pets)if(!a.busy&&a.island==null&&!a.flying&&!a.playing&&!a.recycled&&!a.held&&a.eatEnd<=t&&(manual||a.mode!=0&&a.job!=5&&a.fatigue<85))available.Add(a);
 if(available.Count<(kind>=3?2:3))return false;
 Finish(t);
 var screen=Area;
 topic=null;
 if(kind==1||kind==4&&apps.Count>0){
 var candidates=apps.FindAll(z=>z.pos.X>110&&z.pos.Y>106&&z.pos.X<screen.Right-110&&z.pos.Y<screen.Bottom-106);
 topic=candidates.Count==0?apps[0]:candidates[rand.Next(candidates.Count)];arena=topic.pos;
 }else{
 var land=ponds[kind==0?2:0].point;
 arena=land.IsEmpty?new Point(screen.Width/2,screen.Height/2):new Point(land.X+215,land.Y+120);
 }
 arena.X=Math.Max(110,Math.Min(screen.Right-110,arena.X));arena.Y=Math.Max(100,Math.Min(screen.Bottom-100,arena.Y));
 int fan=kind==0?5:kind==1?3:2;
 if(kind>=3||!manual)fan=available.OrderByDescending(a=>a.mind.bored+Limit(a.alone)*.4+a.mind.traits[kind==3?1:0]*.4+a.mind.rep*.25+(a.delegateMark?20:0)).First().index;
 available.Sort((a,b)=>((a.index==fan?0:1)*100+Distance(a.point,arena)/24).CompareTo((b.index==fan?0:1)*100+Distance(b.point,arena)/24));
 host=available[0];
 if(kind>=3||!manual){
 foreach(var a in available.ToArray())if(a!=host){
 var m=a.mind;
 double willingness=m.bored*.4+Limit(a.alone)*.21+m.traits[kind==3?1:0]*.35+m.Preference(host.index)+m.traits[6]*.1+host.mind.rep*.1+(host.delegateMark?6:0)-Math.Max(0,m.hunger-50)*.32-Distance(a.point,arena)/100-a.fatigue*.23;
 if(willingness<(manual?2:23)){a.reason="这次没有接受"+events[kind]+"的邀请";available.Remove(a);}
 }}
 meetingId=Note(host,null,"邀请","发起"+events[kind]+"，有 "+Math.Min(available.Count,manual?8:5)+" 只报名",4,5,0,false).id;
 nextAudience=t+6;party=kind;called=t;elapsed=0;scene.prop=kind;scene.point=arena;
 int count=Math.Min(available.Count,manual?8:5);
 for(int i=0;i<count;i++){
 var a=available[i];double theta=i*2*Math.PI/count;
 a.seat=new Point(arena.X+(int)(85*Math.Cos(theta)),arena.Y+(int)(68*Math.Sin(theta)));
 a.sharedDance=false;a.invited=true;a.friend=null;a.seated=-1;
 }
 groupMenu.Text=events[kind]+" · 集合中";return true;
 }
 void Gather(double t,double dt){
 if(party<0){
 if(t>=nextParty){
 int kind=(rotation+3)%5;
 if(kind>=3){
 var volunteer=pets.Where(a=>!a.King&&!a.invited&&!a.held&&!a.recycled&&a.island==null&&!a.playing&&a.mode!=0).OrderByDescending(a=>a.mind.bored+Limit(a.alone)*.4+a.mind.rep*.15).FirstOrDefault();
 if(volunteer!=null)kind=volunteer.mind.traits[0]+volunteer.mind.bored*.4>volunteer.mind.traits[1]+Limit(volunteer.alone)*.4?4:3;
 }
 if(Call(kind,t,false))rotation++;else nextParty=t+15;}
 return;}
 int here=0;
 foreach(var a in pets)if(a.invited&&Distance(a.point,a.seat)<6)here++;
 if(!writingQuestion&&party>=3&&host.invited&&here>0&&t>=nextAudience&&elapsed<24){
  nextAudience=t+6;
  int registered=pets.Count(q=>q.invited);
  if(registered<8){
   var guest=pets.Where(q=>CanGo(q,t)&&q.left<18&&Distance(q.point,arena)<185)
    .OrderByDescending(q=>q.mind.traits[6]+q.mind.Preference(host.index)).FirstOrDefault();
   if(guest!=null&&guest.mind.bored*.4+guest.mind.traits[6]*Math.Min(.24,.24*here/registered)+guest.mind.Preference(host.index)>33){
    var seats=pets.Where(q=>q.invited).Select(q=>q.seat).ToList();
    guest.seat=Enumerable.Range(0,24).Select(j=>Offset(arena,(int)(86*Math.Cos(j*Math.PI/12)),(int)(70*Math.Sin(j*Math.PI/12))))
     .OrderByDescending(pt=>seats.Min(q=>Distance(q,pt))).First();
    guest.invited=true;guest.sharedDance=false;guest.friend=null;guest.seated=-1;
    guest.reason="看到 "+here+" 位伙伴到场，决定加入"+events[party];
    Note(guest,null,"加入","在附近看到伙伴们，报名参加"+events[party],4,4,meetingId,false);
   }
  }
 }
 if((party==4||party==1)&&topic!=null&&!apps.Exists(a=>a.id==topic.id&&a.pos==topic.pos)){Note(host,null,"流会","目标图标位置变化，队伍解散",1,0,meetingId,true);Finish(t);return;}
 if(!host.invited||host.recycled||host.playing||host.held||host.flying){Note(host,null,"流会",events[party]+"因发起者离开而取消",1,0,meetingId,true);Finish(t);return;}
 if(here<(party>=3&&!writingQuestion?2:3)||Distance(host.point,host.seat)>=6){
 if(t-called>45||underway){
 if(!underway&&!host.held&&host.invited)Reputation(host,-2);
 Note(host,null,"流会",events[party]+"因人数不足或发起者未到场而取消",1,9,meetingId,true);Finish(t);}return;}
 if(!underway){Record(here+" 只墨灵到场，"+events[party]+"开始了。");if(!sandbox&&party==2)Fireworks(t);underway=true;groupMenu.Text=events[party]+" · 进行中";}
 elapsed+=dt;
 foreach(var a in pets)if(a.invited&&Distance(a.point,a.seat)<6){
 if(a.seated<0){
 a.seated=party;a.joy=t+6;
 Remember(a,"参加了"+events[party]);}
 Visit(a,t);a.activity=events[party];a.partyTime=elapsed;a.fatigue=Math.Min(100,a.fatigue+.17*dt);
 if(elapsed>4){a.cry=Math.Min(a.cry,t);a.angry=Math.Min(a.angry,t);}
 }
 if(writingQuestion){QuestionStep(t,here);return;}
 if(elapsed>=55){
 var arrived=Array.FindAll(pets,a=>a.invited&&a.seated==party&&Distance(a.point,a.seat)<6);
 CompleteGathering(arrived);
 Reputation(host,5);Finish(t);}
 }
 void Step(Pet p,double t){
 if(p.invited){p.point=p.seat;p.focus=arena;p.mode=1;p.scale=1;p.shape=0;p.meeting=p.tending=p.bath=p.fish=false;p.poolTarget=Point.Empty;p.activity="去参加"+events[party];return;}

 int i=p.index;
 if(p.job<0||p.left<=0)Decide(p);
 if(p.busy)return;
 if(p.alone>(p.index==4?125:225)&&t>p.calmUntil&&p.job!=4&&p.scared<t){p.calmUntil=t+160;if(p.index==1)p.angry=t+6;else p.cry=t+7;}
 Site house=homes.Find(h=>h.id==p.homeId);
 if(house==null&&homes.Count>0){house=homes[(i/4)%homes.Count];p.homeId=house.id;}
 Point home=house!=null?house.pos:new Point(110+i*50,Screen.PrimaryScreen.WorkingArea.Bottom-60);
 var a=p.extra??ponds[p.slot];Point center=a.point.IsEmpty?home:a.point;
 p.scale=1;p.mode=1;p.shape=0;p.bath=p.fish=p.tending=false;p.meeting=false;p.focus=center;p.poolTarget=Point.Empty;
 if(p.held){p.activity="被抱起";p.point=Cursor.Position;p.point.Offset(0,13);p.shape=3;return;}
 if(p.focusing&&p.placed&&p.job==3&&p.index%3!=1&&!p.Little&&p.scared<t&&p.runEnd<t){
  p.point=new Point((int)p.px,(int)p.py);p.focus=Offset(p.point,0,16);
  p.activity=p.index%2==0?"安静地陪你读书":"戴着耳机陪你工作";return;
 }
 if(p.job==8){
 var parent=pets[p.cycle%2==0?p.parentA:p.parentB];p.activity="跟着家人";p.focus=parent.recycled||parent.playing||parent.perched?home:parent.point;p.point=new Point(Math.Min(Screen.PrimaryScreen.WorkingArea.Right-20,p.focus.X+30),Math.Min(Screen.PrimaryScreen.WorkingArea.Bottom-20,p.focus.Y+17));
 if(parent.recycled||parent.playing||parent.perched)p.activity="在家玩";return;}
 if(p.job==7){
 p.activity="巡视领地";p.point=new Point(center.X,center.Y-65);
 if(p.listener>=0&&p.talkEnd>t){p.activity="与 "+(p.listener+1)+" 号交谈";p.point=new Point((int)p.px,(int)p.py);p.focus=pets[p.listener].point;}
 else if(p.left<10){
 Pet closest=null;double nearest=double.MaxValue;
 foreach(var q in pets)if(q.island==null&&!q.King&&!q.recycled&&!q.held&&!q.playing&&!q.invited&&q.mode!=0){
 double dist=Distance(center,q.point);if(dist<nearest){nearest=dist;closest=q;}}
 if(closest!=null){
 p.point=new Point(closest.point.X+42,closest.point.Y);
 if(Distance(new Point((int)p.px,(int)p.py),closest.point)<64){
 p.listener=closest.index;p.talkEnd=closest.talkEnd=t+8;p.left=7.5;
 closest.joy=t+12;closest.bonds[8]++;p.bonds[closest.index]++;
 Remember(closest,"和墨灵王聊天");Remember(p,"拜访了 "+(closest.index+1)+" 号");}}}
 var box=Area;p.point=new Point(Math.Max(30,Math.Min(box.Right-30,p.point.X)),Math.Max(36,Math.Min(box.Bottom-28,p.point.Y)));return;}
 if(a.point.IsEmpty&&p.job<3)Begin(p,3,0,50);
 if(p.job<3){
 if(land!=null){
  var choices=spots[p.job==2?1:0];if(p.plotGoal.IsEmpty)p.plotGoal=choices[rand.Next(choices.Count)];
  p.point=p.poolTarget=p.plotGoal;
 }else p.point=p.poolTarget=a.Seat(p.job==1?-85:((i*37)%78-39),((i*17)%39)-19);
 p.activity=p.job==2?"去田里":p.job==1?"去钓鱼":"去泡澡";
 }else if(p.job==4){p.mode=0;p.activity="睡觉";p.point=new Point(home.X+(i%2==0?-14:14),home.Y+10);}
 else if(p.job==5){
 if(p.partner<0||pets[p.partner].job!=5||pets[p.partner].partner!=i||pets[p.partner].held||pets[p.partner].recycled){
 Begin(p,6,0,22);p.freeAt=p.point;p.activity="等伙伴";return;}
 p.meeting=true;p.activity="赴约";p.point=new Point(center.X+(p.partner>i?-24:24),center.Y+63);
 }else if(p.job==6){p.point=p.freeAt;p.activity=p.descent?"缓降":"闲逛";if(p.descent&&Distance(new Point((int)p.px,(int)p.py),p.freeAt)<6)p.descent=false;}
 else{
 Site visit=p.cycle%5==0&&bin!=null?bin:apps.Count>0?apps[(i+p.cycle)%apps.Count]:null;
 p.focus=visit==null?home:visit.pos;double angle=t*.41+i;
 int spread=pets.Length>100?(i*47%97)-23:0;
 p.point=new Point(p.focus.X+(int)((55+spread)*Math.Cos(angle)),p.focus.Y+(int)((39+spread)*Math.Sin(angle)));
 p.mode=3;p.activity="探索";
 if(visit!=null&&visit.study!=null&&p.duration-p.left>17&&p.duration-p.left<19&&p.win.Exposed){p.icon=visit.study.edge;p.iconColor=visit.study.dye;p.shape=11;}
 }
 var b=Area;p.point=new Point(Math.Max(24,Math.Min(b.Right-24,p.point.X)),Math.Max(25,Math.Min(b.Bottom-26,p.point.Y)));
 }
 void Social(double t,double dt){
 foreach(var p in pets){
 p.friend=null;if(p.recycled||p.busy||p.held||p.invited||p.playing||p.interrupt)continue;
 if(p.meeting&&p.partner>=0){var other=pets[p.partner];
 if(!other.playing&&!other.interrupt&&!other.invited&&!other.held&&!other.recycled&&other.meeting&&other.partner==p.index&&p.scared<=t&&other.scared<=t&&Distance(p.point,other.point)<68)p.friend=other;}
 if(p.friend!=null){
 if(p.mind.missing==p.friend.index){
  Note(p,p.friend,"重逢","终于见到了"+p.friend.Nick,0,26,p.mind.absenceFact,true);p.mind.missing=-1;
  Change(p,p.friend,4,1,1);p.loveUntil=t+4;
 }
 if(p.meetTime>2){p.cry=Math.Min(t,p.cry);p.angry=Math.Min(t,p.angry);}
 p.alone=0;p.joy=t+6;p.activity=p.meetTime<5?"打招呼":p.meetTime%16<12?"聊天":"一起跳";
 if(p.meetTime<2.6&&p.meetTime+dt>=2.6&&(sandbox||p.win.Exposed&&p.friend.win.Exposed))CopyStyle(p,p.friend,t);
 if(p.meetTime<5&&p.meetTime+dt>=5){Tell(p,p.friend,t);p.bonds[p.partner]++;Remember(p,"和 "+(p.partner+1)+" 号聊天");}
 OfferFlower(p,p.friend,t,dt);Rehearse(p,3,dt);p.meetTime+=dt;if(p.meetTime>5&&p.mind.skills[3].method>0)p.friend.mind.feelings[1]=Limit(p.friend.mind.feelings[1]-dt*Bonus(p,3));
 }else if(p.job!=4)p.alone+=dt;
 bool arrived=p.job==5?p.friend!=null:p.job==4?p.mode==0:p.job<3?p.tending||p.fish||p.bath:p.pace<.94;
 if(!arrived)continue;
 if(p.fish)Rehearse(p,2,dt);
 p.left-=dt*(p.fish?1+Bonus(p,2):1);
 p.fatigue=Math.Min(100,Math.Max(0,p.fatigue+dt*(p.job==4?-1.65:p.job==2?.45:p.job==0?.16:.31)));
 if(p.tending&&land!=null)Farm(p,t,dt);else if(p.tending){
 var a=p.extra??ponds[p.slot];a.growth+=dt;a.stage=Math.Min(3,(int)(a.growth/15));
 p.activity=a.stage==0?"播种":a.stage==1?"浇水":a.stage==2?"照料幼苗":"采收墨果";
 if(a.growth>=60){a.growth=0;a.stage=0;p.harvest++;BringHome(p,0,3,"采收墨果");if(p.harvest==1||p.harvest%10==0)Record((p.index+1)+" 号完成第 "+p.harvest+" 次采收。");p.likes[p.slot]++;p.joy=t+9;Remember(p,"在"+(p.extra==null?places[p.slot]:p.extra.farm?"新田地":"新水池")+"收获墨果");}}
 if(p.left<=0&&p.job==1&&p.fish)BringHome(p,1,2,"钓到了鱼");
 if(p.left<=0&&p.job!=4){p.mind.bored=Limit(p.mind.bored-45);if(p.job==2)p.mind.pride=0;
 if(p.job==3){Event(p,"探索了桌面",4,18);city.towns[p.mind.clan].finds++;}}
 if(p.left<=0&&p.job<2&&land!=null){p.likes[p.slot]++;Remember(p,p.job==0?"在水池泡了澡":"在水边钓了鱼");}
 if(p.left<=0&&p.job<3&&land==null){p.likes[p.slot]++;Remember(p,"在"+(p.extra==null?places[p.slot]:p.extra.farm?"新田地":"新水池")+(p.job==0?"泡了澡":p.job==1?"钓了鱼":"照料了田地"));}
 }
 PassFlower(t);
 }
 double familyCheck=60;
 bool Related(Pet a,Pet b){
 var seen=new HashSet<int>();var pending=new Stack<int>();pending.Push(a.index);
 while(pending.Count>0){var p=pets[pending.Pop()];if(!seen.Add(p.index))continue;if(p.parentA>=0){pending.Push(p.parentA);pending.Push(p.parentB);}}
 pending.Push(b.index);while(pending.Count>0){var p=pets[pending.Pop()];if(seen.Contains(p.index))return true;if(p.parentA>=0){pending.Push(p.parentA);pending.Push(p.parentB);}}return false;}
 bool Happy(Pet p,double t){return p.island==null&&!p.King&&!p.Little&&!p.recycled&&!p.held&&!p.playing&&p.happy>=65&&p.scared<=t&&p.cry<=t&&p.angry<=t;}
 bool Pair(Pet a,Pet b,double t,double roll){
 if(a==b||!Happy(a,t)||!Happy(b,t)||a.mate>=0||b.mate>=0||a.bonds[b.index]<2||roll>=.02||Related(a,b))return false;
 Record((a.index+1)+" 号与 "+(b.index+1)+" 号结为伴侣。");a.mate=b.index;b.mate=a.index;Note(a,b,"结伴","和"+b.Nick+"结为了伴侣",0,21,0,false);a.loveUntil=b.loveUntil=t+12;
 Remember(a,"和 "+(b.index+1)+" 号相爱了");Remember(b,"和 "+(a.index+1)+" 号相爱了");return true;}
 bool Welcome(Pet a,Pet b,double t,double roll){
 if(lab!=0||a.mate!=b.index||b.mate!=a.index||!Happy(a,t)||!Happy(b,t)||a.together<600||roll>=.01||pets.Length>=1024)return false;
 foreach(var child in pets)if((child.parentA==a.index||child.parentB==a.index)&&child.Little)return false;
 int id=pets.Length;GrowTo(id+1);Pet baby=pets[id];baby.parentA=a.index;baby.parentB=b.index;baby.birth=DateTime.UtcNow.Ticks;baby.homeId=a.homeId;baby.mind.clan=a.mind.clan;
 if(outfits!=null)outfits.ApplyOne(baby);
 baby.px=a.point.X;baby.py=a.point.Y;baby.placed=true;baby.point=a.point;baby.mind.childhood=1;Note(baby,a,"出生","出生了，双亲是"+a.Nick+"和"+b.Nick,0,25,0,false);
 a.together=b.together=0;baby.loveUntil=a.loveUntil=b.loveUntil=t+12;
 Remember(a,"迎来 "+(id+1)+" 号小墨灵");Remember(b,"迎来 "+(id+1)+" 号小墨灵");Remember(baby,"来到了桌面");
 Record((a.index+1)+" 号与 "+(b.index+1)+" 号迎来了小墨灵 "+(id+1)+" 号。");Fireworks(t);
 if(!testing){Save();Status();tray.ShowBalloonTip(4000,"小墨灵出生了",(a.index+1)+" 号和 "+(b.index+1)+" 号迎来了 "+(id+1)+" 号。",ToolTipIcon.Info);}return true;}
 void Families(double t,double dt){
 foreach(var p in pets){
 if(p.recycled||p.island!=null)continue;
 bool bad=p.scared>t||p.angry>t||p.cry>t;
 double change=bad?-1.3:p.friend!=null||p.seated>=0||p.joy>t?.34:p.mood==Mood.开心?.13:p.mood==Mood.孤单?-.12:0;
 p.happy=Math.Min(100,Math.Max(0,p.happy+change*dt));
 if(p.mate>p.index&&Happy(p,t)&&Happy(pets[p.mate],t)){
 var q=pets[p.mate];p.together+=dt;q.together=p.together;
 if(Distance(p.point,q.point)<90&&t%60<3)p.loveUntil=q.loveUntil=t+1;}
 }
 if(t<familyCheck)return;familyCheck=t+60;
 foreach(var p in pets){
 if(!Happy(p,t))continue;
 if(p.mate>p.index){if(Welcome(p,pets[p.mate],t,rand.NextDouble()))break;}
 else if(p.mate<0){Pet choice=null;foreach(var q in pets)if(q.index>p.index&&q.mate<0&&Happy(q,t)&&p.bonds[q.index]>=2&&!Related(p,q)&&(choice==null||p.bonds[q.index]>p.bonds[choice.index]))choice=q;
 if(choice!=null)Pair(p,choice,t,rand.NextDouble());}
 }}
 void Emotion(Pet p,double t,Point mouse){
 bool alert=Distance(mouse,p.point)<115;
 p.mood=p.mode==0?Mood.熟睡:p.held?Mood.害羞:p.scared>t?Mood.受惊:p.friend!=null||t<p.joy?Mood.开心:
 p.activity=="回家"?Mood.困倦:alert||p.until>t?Mood.好奇:p.alone>155?Mood.孤单:p.mode==3?Mood.开心:Mood.平静;
 if(p.friend!=null&&forced<0){p.shape=0;p.scale=1;p.ink=Mix(p.ink,Color.FromArgb(239,79,143),.28);}
 if(p.mood==Mood.孤单){p.ink=Mix(p.ink,Color.FromArgb(60,58,89),.6);if(p.mode==3&&forced<0)p.shape=0;}
 double elapsed=t-p.land;
 double cycle=p.friend!=null?p.meetTime*1.45+(p.index<4?0:.45):t*(p.mood==Mood.孤单?.64:1.12)+p.index*.37;
 double v=cycle-Math.Floor(cycle);
 double strength=p.mode==0||p.held?0:p.friend!=null?(p.meetTime<3?.35:1):p.mood==Mood.孤单?.23:p.mode==3?.65:.38;
 double lift=Math.Sin(Math.PI*Math.Min(1,v/.72));
 p.hop=p.friend!=null&&p.meetTime%16>12?strength*lift*lift*4:0;
 if(p.friend==null)strength=0;
 double elasticity=elapsed>=0&&elapsed<1?.29*Math.Exp(-5*elapsed)*Math.Cos(18*elapsed):0;
 p.squish=Math.Max(-.26,Math.Min(.28,elasticity+.052*p.pace*Math.Cos(2*p.stride)+(p.held?-.21:strength*(.23*Math.Exp(-Math.Pow((v-.82)/.105,2))-.14*lift))));
 }
 void React(Pet p,double t,double dt,Point mouse,bool fast,bool visible){
 // Scale is a per-frame pose. Step and Crew may both be skipped while editing.
 p.scale=1;
 int clan=p.mind.clan;
 double blend=0;
 foreach(var other in p.neighbors)if(!other.recycled&&other.mind.clan!=clan&&other.mode!=0)
 blend=Math.Max(blend,.5*Math.Max(0,1-Distance(p.point,other.point)/95));
 p.mix+=(blend-p.mix)*(1-Math.Exp(-dt*4));

 p.ink=Pet.Colors[0];
 if(visible&&p.mode!=0){
 double d=Distance(mouse,p.point);
 if(Reaction(p)<0&&d<108&&fast&&!p.held&&!p.busy&&p.runEnd<=t&&p.contactAfter<=t)p.Startle(t);
 int seen=0;
 if(d<111&&(p.learned&4)==0)seen=2;
 else if(bin!=null&&Distance(bin.pos,p.point)<85&&(p.learned&1024)==0)seen=10;
 else if((p.learned&512)==0&&homes.Exists(h=>Distance(h.pos,p.point)<75))seen=9;
 if(seen!=0){Event(p,"第一次见到"+names[seen],4,30);city.towns[p.mind.clan].finds++;p.learned|=1<<seen;p.study=seen;p.until=t+2.1;}
 }
 if((p.shape==2||p.shape==9||p.shape==10)&&(p.learned&(1<<p.shape))==0)p.shape=0;
 if(t<p.until&&p.mode!=0){
 double age=2.1-(p.until-t);
 p.shape=age<.3?0:p.study;
 p.scale*=1-.19*Math.Abs(Math.Sin(age*6))*Math.Max(0,1-age/2);
 }
 if(p.scared>t){p.ink=Mix(p.ink,Color.FromArgb(211,218,225),Math.Min(1,(p.scared-t)*2));p.scale*=.8;}
 if(forced>=0){p.shape=forced;if(p.mode==0)p.mode=1;}
 if(p.shape==11)p.ink=Mix(p.ink,p.iconColor,.8);
 Point gaze=p.focus;double near=140;
 foreach(var q in p.neighbors)if(q!=p&&!q.recycled&&q.mode!=0&&Distance(q.point,p.point)<near){near=Distance(q.point,p.point);gaze=q.point;}
 if(p.friend!=null)gaze=p.friend.point;
 if(p.invited)gaze=arena;
 if(p.held||Distance(mouse,p.point)<100)gaze=mouse;
 Emotion(p,t,mouse);
 double len=Math.Max(1,Distance(gaze,p.point)),ease=1-Math.Exp(-dt*9);
 p.lookX+=(float)(((gaze.X-p.point.X)*2.65/len-p.lookX)*ease);
 p.lookY+=(float)(((gaze.Y-p.point.Y)*1.9/len-p.lookY)*ease);
 if(p.bath||p.fish||p.tending){p.shape=0;p.scale=1;p.mood=Mood.开心;}
 if(forced<0&&!p.held&&p.scared<=t&&p.shape!=11){
 p.ink=Pet.Colors[0];
 if(p.friend!=null&&p.meetTime>1&&p.meetTime<3)p.ink=Mix(p.ink,Pet.Colors[clan+1],.12+.16*p.mix);}
 if(p.seated>=0){
 p.mood=p.seated==1?Mood.好奇:Mood.开心;
 if(p.island!=null&&p.island.phase==3)p.hop=4*Math.Abs(Math.Sin(t*5));if(p.seated==2)p.hop=6*Math.Max(0,Math.Sin(5*p.partyTime+p.index*.45));
 if(p.seated==1&&topic!=null&&topic.study!=null&&(p.partyTime+p.index*3)%19<3){p.icon=topic.study.edge;p.shape=11;}}
 if(!p.held&&p.mode!=0){
 if(t<p.scared)p.mood=Mood.受惊;
 else if(t<p.cry)p.mood=Mood.哭泣;
 else if(t<p.angry)p.mood=Mood.气鼓鼓;
 if(p.mood==Mood.哭泣||p.mood==Mood.气鼓鼓||p.mood==Mood.受惊){p.shape=0;p.hop=0;p.lookX*=.5f;p.lookY*=.5f;}}
 if((p.hugEnd>t||p.eatEnd>t)&&!p.held){p.mood=Mood.开心;p.shape=0;p.ink=Pet.Colors[0];p.scale=1+.085*Math.Sin(11*t);}
 if(p.eatEnd>t&&!p.held){
 double phase=1-(p.eatEnd-t)/Pet.Swallow;
 p.squish=.17*Math.Sin(phase*2*Math.PI);p.scale=1+.09*Math.Sin(Math.PI*phase);p.hop=0;}
 if(p.held){p.mode=1;p.shape=3;}
 if(p.patUntil>t&&!p.held&&!p.flying){p.mood=Mood.开心;p.shape=0;p.squish=.12*Math.Sin((p.patUntil-t)*8);}
 if(p.flying){p.shape=6;p.mood=p.soft&&Reaction(p)>=0?Mood.开心:Mood.受惊;p.hop=0;p.squish=elapsed<.25?.25*Math.Exp(-elapsed*9)*Math.Cos(elapsed*22):-.08;}
 if(p.mind!=null&&p.mode!=0&&!p.held&&!p.flying&&p.scared<=t){
 if(p.seated==3||p.dancing&&p.trialEnd>t){p.hop=7*Math.Abs(Math.Sin(t*4));p.squish=.105*Math.Cos(t*8);p.mood=Mood.开心;}
 if(p.seated==4){p.lookX=(float)Math.Cos(t*2)*2;p.hop=3*Math.Abs(Math.Sin(t*3));}
 if(forced<0&&(p.friend!=null&&p.meetTime>1&&p.meetTime<4||p.seated==3&&p.partyTime%12<3)){
 p.shape=p.mind.form;p.ink=Pet.Colors[p.mind.dye];p.hop=3*(1+p.mind.greet)*Math.Abs(Math.Sin(t*4));}
 }
 if(p.rolling>t&&forced<0&&p.pace>.6&&p.mode==1&&!p.held&&!p.busy&&!p.flying&&p.scared<=t&&p.shape==0){p.shape=6;if(p.mind.skills[0].method==2)p.squish-=.1;}
 if(p.descent&&forced<0&&!p.held)p.shape=8;
 if(p.birth>0)p.scale*=.53+.47*p.Growth(DateTime.UtcNow.Ticks);
 if(p.mind!=null&&p.mode!=0&&!p.held&&!p.flying&&p.mood==Mood.平静){
 if(p.mind.feelings[0]>30){p.mood=Mood.开心;p.hop+=2*Math.Max(0,Math.Sin(t*5));}
 else if(p.mind.feelings[4]>24){p.mood=Mood.好奇;p.squish-=.05;}
 else if(p.mind.feelings[1]>24){p.mood=Mood.孤单;p.squish+=.11;}}
 if(p.mode!=0&&!p.held&&!p.flying&&p.mood==Mood.平静){
  if(t>=p.reactionUntil){
   var feelings=p.mind.feelings;
   p.socialMood=feelings[2]>37?Mood.气鼓鼓:feelings[3]>36?Mood.受惊:feelings[1]>31?Mood.哭泣:Mood.平静;
   p.reactionUntil=t+1.5;
  }
  p.mood=p.socialMood;
 }
 if(p.busy){p.hop=p.bounce;p.squish+=p.bounce*.008;if(p.bounce>0)p.mood=Mood.开心;}
 p.useToys=city.bringToysHome;
 if(p.Knows(ToyKind.Firefly)&&p.job==4)p.twilight=AfterDark(DateTime.Now.Hour);
 p.hasArrow=city.cursorBuddy&&p.index==city.arrowKeeper;
 if(p.hasArrow)p.LittleFriend(mouse,t,dt,visible||sandbox);
 p.Pose(t,mouse);p.AnswerPat(t);if(pets.Length<=100)p.SpringBody(dt,t);
 p.coat=p.mind.coat;
 if(p.coat>0&&p.shape==0&&p.scared<=t)p.ink=Costume.Tone(p.coat);
 Music(p,t,dt);if(tint!=-1)p.ink=tint==-2?custom:Pet.Colors[tint];
 }
 void Immerse(Pet p,double dt){
 bool wet=land!=null&&land.At(p.point.X,p.point.Y)==1&&p.onWindow==P.Zero&&!p.flying&&!p.held&&!p.descent;
 p.immersed=p.held||p.flying?0:p.immersed+((wet?1:0)-p.immersed)*(1-Math.Exp(-dt*17));
 }
 void Walk(Pet p,double dt){
 double dx=p.point.X-p.px,dy=p.point.Y-p.py,d=Math.Sqrt(dx*dx+dy*dy);
 double walk=p.index==6?64:p.index==1?95:78;
 double speed=p.hauling?94:Math.Min(1.5*walk,p.interrupt?1.5*walk:p.meeting||p.mode==0||p.activity=="回家"?105:walk);
 if(p.mind!=null&&p.placed&&!p.held&&!p.hauling&&!p.interrupt)speed=Math.Min(1.5*walk,speed*(1+Bonus(p,0)));
 double a=p.placed&&!p.held?Math.Min(1,Math.Min(dt,.04)*speed/Math.Max(.01,d)):1;
 if(p.held||!p.placed)a=1;
 p.pace=!p.placed||p.held?0:Math.Min(1,d*a/Math.Max(.01,dt*45));
 if(p.mind!=null&&p.placed)Rehearse(p,0,d*a);
 p.stride+=d*a*.145;
 p.px+=dx*a;p.py+=dy*a;p.placed=true;
 p.point=new Point((int)Math.Round(p.px),(int)Math.Round(p.py));
 if(!p.poolTarget.IsEmpty&&Distance(p.point,p.poolTarget)<5){
 p.fish=p.job==1;p.bath=p.job==0;p.tending=p.job==2;p.activity=p.fish?"钓鱼":p.tending?"种田":"泡澡";p.pace=0;}
 if(p.mode==0&&d>20){p.mode=1;p.activity="回家";}
 }
 readonly Pet flecks=new Pet{particle=1};
 readonly Pet[] food={new Pet{particle=2},new Pet{particle=2},new Pet{particle=2},new Pet{particle=2},new Pet{particle=2}};
 [StructLayout(LayoutKind.Sequential)]struct InputAge{public uint size,stamp;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref InputAge info);
 double travel,dustTime,moveFuel,clickFuel;
 bool Working(){
  var a=new InputAge{size=8};return testing||!GetLastInputInfo(ref a)||unchecked((uint)Environment.TickCount-a.stamp)<90000;
 }
 bool wasDesktop,wasDown;
 Table table;
 List<Pet> Players(double t){return new List<Pet>(Array.FindAll(pets,p=>!p.busy&&p.island==null&&!p.flying&&!p.recycled&&!p.held&&!p.King&&!p.Little&&Reaction(p)>=0&&p.scared<=t&&p.eatEnd<=t));}
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr hwnd,int cmd);
 void Reveal(){table.OnDesk();}
 void Play(){
 if(table!=null){Reveal();return;}
 var players=Players(clock.Elapsed.TotalSeconds);
 if(players.Count<4){tray.ShowBalloonTip(2600,"墨灵台球","需要至少四只不怕鼠标的普通墨灵。多喂几颗灰试试。",ToolTipIcon.Info);return;}
 Finish(clock.Elapsed.TotalSeconds);
 foreach(var p in players){p.playing=true;p.activity="玩台球";p.win.Hide();}
 table=new Table(players);table.FormClosed+=(s,e)=>{
 Record("墨灵台球散场，"+table.score+" 只入袋。");foreach(var p in players){p.playing=false;p.joy=clock.Elapsed.TotalSeconds+10;Remember(p,"和伙伴玩了墨灵台球");}table=null;};
 Reveal();}

 readonly Pet[] smoke={new Pet{particle=3},new Pet{particle=3,index=1},new Pet{particle=3,index=2},new Pet{particle=3,index=3}};
 int nextCloud;
 bool CursorFood(Point mouse,bool desktop,bool down,double distance,double t){
 double span=Math.Max(0,Math.Min(1,t-dustTime));dustTime=t;
 if(!paused&&Working()){
  moveFuel=Math.Min(10,moveFuel+Math.Min(300,distance)/150);
  if(down&&!wasDown)clickFuel=Math.Min(10,clickFuel+1.5);
  double motion=Math.Min(span,moveFuel),tap=Math.Min(span,clickFuel);
  moveFuel-=motion;clickFuel-=tap;
  travel=Math.Min(30000,travel+span*7+motion*1.5+tap*1.5);
 }
 bool click=desktop&&wasDesktop&&down&&!wasDown&&held==null&&pressed==null;
 if(click){var cloud=smoke[nextCloud++%smoke.Length];cloud.point=mouse;cloud.bites=(int)(travel/5000);cloud.land=t;cloud.left=t+.67;}
 bool drop=click&&travel>=5000;
 wasDown=down;wasDesktop=desktop;
 if(drop){
 foreach(var f in food)if(f.left<=t){
 f.freeAt=mouse;f.point=mouse;f.left=t+100;f.land=t;travel-=5000;break;}}
 flecks.point=mouse;flecks.bites=(int)(travel/5000);
 return desktop&&flecks.bites>0&&held==null;
 }
 void Feed(double t){
 foreach(var f in food){
 if(f.left<=t){f.win.Hide();continue;}
 double u=Math.Min(1,(t-f.land)/.5);
 f.point=new Point(f.freeAt.X,Math.Min(Screen.PrimaryScreen.WorkingArea.Bottom-9,f.freeAt.Y+(int)(32*u*u)));
 if(!testing)f.win.PaintAt(f,t,true);
 if(u<1)continue;
 Pet eater=null;double nearest=double.MaxValue;
 foreach(var p in pets){
 if(p.island!=null||p.recycled||p.held||p.playing||p.invited||p.mode==0||p.interrupt||p.runEnd>t||p.eatEnd>t||!p.placed)continue;
 double dist=Distance(new Point((int)p.px,(int)p.py),f.point);
 if(dist<nearest){nearest=dist;eater=p;}}
 if(eater==null)continue;
 eater.interrupt=true;eater.point=f.point;eater.activity="去吃灰";eater.mode=1;eater.shape=0;eater.bath=eater.fish=eater.tending=false;eater.poolTarget=Point.Empty;
 if(nearest<=15){
 f.left=0;f.win.Hide();eater.bites++;ObserveReward(eater,t);if(eater.trialEnd>=t)eater.paid=true;Event(eater,"吃到了鼠标灰",0,20);Familiar(1);eater.trust=Math.Min(6,eater.trust+1);eater.biteFrom=new Point(f.point.X-(int)eater.px,f.point.Y-(int)eater.py);eater.eatEnd=t+Pet.Swallow;eater.joy=t+9;eater.hugEnd=0;
 Remember(eater,"吃到了鼠标抖落的灰");}
 }}
 void Contact(Pet p,Point mouse,bool desktop,double t){
 p.interrupt=false;
 if(!p.placed||p.invited||p.held||p.mode==0||p.playing||p.recycled||p.King&&p.talkEnd>t)return;
 Point at=new Point((int)p.px,(int)p.py);double d=Distance(at,mouse);
 if(!desktop)p.hugEnd=0;
 if(desktop&&t>=p.contactAfter&&p.eatEnd<=t&&held==null){
 if(Reaction(p)<0&&(stillAt.IsEmpty||t-stillSince<.45)&&d<Math.Max(55,119-familiarity*.5)){
 double a=d<1?p.index:Math.Atan2(at.Y-mouse.Y,at.X-mouse.X);
 var b=Screen.PrimaryScreen.WorkingArea;
 Point dest=at;double best=0;
 foreach(double da in new double[]{0,1.3,-1.3,3.14}){
 Point next=new Point(Math.Max(24,Math.Min(b.Right-24,at.X+(int)(225*Math.Cos(a+da)))),Math.Max(25,Math.Min(b.Bottom-25,at.Y+(int)(225*Math.Sin(a+da)))));
 double v=Distance(mouse,next);if(v>best){best=v;dest=next;}}
 Familiar(-.35);p.escape=dest;p.Startle(t);p.runEnd=t+1.4;p.contactAfter=t+5;}
 else if(Reaction(p)>=2&&d<210+familiarity&&Cling(p,t)){p.hugEnd=t+4;p.contactAfter=t+17;}
 }
 if(p.shamUntil>t){p.point=at;p.activity="装睡";}
 else if(p.runEnd>t){p.point=p.escape;p.activity="吓跑了";}
 else if(p.eatEnd>t){p.point=at;p.activity="一口吞";}
 else if(p.hugEnd>t&&desktop&&d<380){p.point=new Point(mouse.X+(p.index%2==0?-15:15),mouse.Y+11);p.activity=d<32?"和鼠标贴贴":"奔向鼠标";}
 else if(!p.King&&p.talkEnd>t){p.point=at;p.activity="和墨灵王聊天";}
 else return;
 var bounds=Screen.PrimaryScreen.WorkingArea;p.point=new Point(Math.Max(25,Math.Min(bounds.Right-25,p.point.X)),Math.Max(33,Math.Min(bounds.Bottom-25,p.point.Y)));
 p.interrupt=true;p.mode=1;p.shape=0;p.fish=p.bath=p.tending=false;p.poolTarget=Point.Empty;
 }
 public static bool Moving=true;
 void Tick(){
 if(closing)return;
 if(Program.OpenTable.WaitOne(0))Play();Moving=!paused;
 double t=clock.Elapsed.TotalSeconds,dt=Math.Max(0,Math.Min(.2,t-lastTime));lastTime=t;
 if(workshop!=null&&Program.OpenWorkshop.WaitOne(0))workshop.Open(null);
 if(outfits!=null&&!capturing&&!presenting&&Program.OpenCloset.WaitOne(0))DressUp();
 if(take!=null&&(paused||hidden||presenting||capturing||Editing))StopAct();
 if(club!=null&&(hidden||presenting||capturing||!ready||Editing))club.Hide();
 if(capturing){timer.Interval=100;return;}
 BayStep(t,dt);ClearInputs(t);
 if(hidden||presenting){HideShoal();if(toy!=null||queuedToy>=0)PutAway(t);stocking.win.Hide();card.win.Hide();berry.win.Hide();board.win.Hide();CloseStreets(false);EndPick();CloseRooms(false);if(Editing)brush.Close();foreach(var tile in terrain)tile.win.Hide();CleanWorks(false);foreach(var i in islands)i.house.win.Hide();foreach(var a in sky)a.win.Hide();foreach(var a in rockets)a.win.Hide();foreach(var cloud in smoke)cloud.win.Hide();flecks.win.Hide();foreach(var f in food)f.win.Hide();wasDesktop=false;scene.win.Hide();foreach(var lake in ponds)lake.win.Hide();foreach(var p in pets)p.win.Hide();timer.Interval=250;return;}
 TrackDrag(Cursor.Position,(Control.MouseButtons&MouseButtons.Left)!=0,t);
 if(pending!=null){RefreshSites();Status();}
 if(!ready){foreach(var p in pets)p.win.Hide();timer.Interval=250;return;}
 Sprite.Frame(t,GetForegroundWindow());
 Point mouse=Cursor.Position;
 foreach(var q in pets)if(!q.held&&q!=pressed)q.win.Hit(false);
 if(held!=null||pressed!=null){
 if((Control.MouseButtons&MouseButtons.Left)==0){(held??pressed).win.Hit(false);Release(mouse,t,Sprite.ClearAt(mouse));}else Drag(mouse,t);}
 bool desktop=!paused&&porter==null&&!Editing&&Screen.PrimaryScreen.WorkingArea.Contains(mouse)&&Sprite.ClearAt(mouse);
 FrameGesture(mouse,desktop,(Control.MouseButtons&MouseButtons.Left)!=0,t);
 if(CursorFood(mouse,desktop&&paper==null,(Control.MouseButtons&MouseButtons.Left)!=0,paused||previousMouse.IsEmpty?0:Distance(previousMouse,mouse),t))flecks.win.PaintAt(flecks,t,true);else flecks.win.Hide();
 foreach(var cloud in smoke){if(t<cloud.left&&desktop)cloud.win.PaintAt(cloud,t,true);else cloud.win.Hide();}
 bool fast=dt>0&&Distance(previousMouse,mouse)>Math.Max(12,dt*950)&&t>.3;previousMouse=mouse;
 DesktopLife(t,dt,mouse,desktop);Follow(t,dt,mouse);SkyTowns(t,dt);if(!Editing)Crew(t,dt,mouse,desktop);Nearby(t);Minds(t,dt,desktop,mouse);
 if(club!=null)club.Advance(t,dt);
 AdvanceAct(t,dt);LifeStep(t,dt,desktop,mouse);
 foreach(var tile in terrain)tile.win.PaintAt(tile,t,true);PaintWorks(t);Streets(t);SwimBay(t,dt,desktop?mouse:absent);
 Gather(t,dt);Picnic(t,dt,mouse,desktop);ShowLetter(t);Sky(t);
 if(underway&&party<3)scene.win.PaintAt(scene,t,true);
 RoomsTick(t,dt);Social(t,dt);Families(t,dt);if(t>=nextSave){nextSave=t+30;Save(true);}
 PaintResidents(t,dt,mouse,fast,desktop);PaintCard(mouse,t,desktop);EnablePaper(mouse);
 }
 void LifeStep(double t,double dt,bool desktop,Point mouse){
 if(land!=null)Frame();CommunityTick(t,dt);TownLife(t,dt);StudyPlayer(t,sandbox?mouse!=absent:desktop,mouse);
 foreach(var p in pets){
 if(p.busy||p.island!=null||p.recycled||p.playing)continue;
 if(p==pressed||p.flying){p.interrupt=true;continue;}Step(p,t);if(p.busy)continue;
 if(!p.inEnsemble||!AnswerSound(p,t)&&!(club!=null&&club.Accompany(p,t,desktop,mouse))){
  if(!sandbox)Contact(p,mouse,desktop,t);else p.interrupt=false;
 }
 p.target=p.point;}
 if(!sandbox)Feed(t);
 foreach(var p in pets){if(p.busy||p.island!=null||p.recycled||p.playing||p==pressed)continue;if(p.flying)Flight(p,dt,t);else Walk(p,dt);
 }
 }
 void PaintResidents(double t,double dt,Point mouse,bool fast,bool desktop){
 bool active=false;
 foreach(var p in pets){
 if(p.inCup||p.island!=null&&p.island.built&&p.island.phase==4&&p.mode==0){p.win.Hide();continue;}
 if(indoors.Contains(p)||p.island!=null&&p.island.frozen||p.recycled||p.playing||p==pressed)continue;
 if(Riding(p)&&ride.concealed){p.win.Hide();continue;}
 if(!p.perched&&!p.win.Exposed&&p.island==null&&!p.held&&p.nextPaint>t&&Distance(mouse,p.point)>155)continue;
 React(p,t,dt,mouse,fast,p.win.Exposed&&desktop);
 if(t<p.stainTo)p.ink=p.stain;
 p.nextPaint=t+.12+.009*(p.index%5);
 if(!p.perched)p.onWindow=p.island==null?P.Zero:p.island.handle;
 if(!p.perched&&p.onWindow!=P.Zero&&GetAncestor(Sprite.WindowFromPoint(p.point),2)!=p.onWindow)p.onWindow=P.Zero;
 Immerse(p,dt);
 p.UpdateMember(t,false);
 if(p.inEnsemble){p.CostumeAct(t);if(club!=null)club.Pose(p,t,mouse);ActPose(p,t,mouse);}
 p.win.PaintAt(p,t,true);
 active|=p.win.Exposed&&p.mode!=0&&(!p.perched||ride==null||ride.speed>20||ride.duck>.02||ride.visible<1||ride.relief!=null);
 }
 if(writingQuestion&&board.win.Visible)board.win.RaisePet();
 foreach(var q in pets)if(q.win.Visible&&q.win.Exposed&&porter==null&&!Editing&&paper==null&&!tracingBox&&(!Riding(q)&&q.onWindow==P.Zero||q.perched&&Shifted)&&!paused&&(q==pressed||q.held||Distance(mouse,q.point)<165))q.win.Hit(true);
 int interval=paused?120:active||desktop||held!=null?15:ride!=null&&!ride.concealed?31:45;
 if(timer.Interval!=interval)timer.Interval=interval;
 }
 protected override void ExitThreadCore(){
 // Closing forms can pump queued Windows messages. Stop repainting before releasing any sprites.
 if(closing)return;
 closing=true;timer.Stop();StopAct();if(club!=null)club.Dispose();
 if(closet!=null)closet.Dispose();if(workshop!=null)workshop.Dispose();CloseBay();if(rehearsal!=null&&!rehearsal.IsDisposed)rehearsal.Close();if(gallery!=null&&!gallery.IsDisposed)gallery.Close();if(proof!=null)proof.Dispose();card.win.Dispose();EndScene(clock.Elapsed.TotalSeconds);if(toyRoom!=null&&!toyRoom.IsDisposed)toyRoom.Close();toyTile.win.Dispose();stocking.win.Dispose();berry.win.Dispose();EndRide(clock.Elapsed.TotalSeconds);if(archive!=null&&!archive.IsDisposed)archive.Close();board.win.Dispose();CloseStreets(true);EndAllErrands();EndPick();CloseRooms(true);if(carrier!=null)carrier.Dispose();audio.Stop();if(brush!=null)brush.Dispose();ClearTiles();CleanWorks(true);foreach(var i in islands)i.house.win.Dispose();if(viewer!=null)viewer.Close();if(book!=null&&!book.IsDisposed)book.Close();foreach(var a in sky)a.win.Dispose();foreach(var a in rockets)a.win.Dispose();foreach(var cloud in smoke)cloud.win.Dispose();if(table!=null)table.Close();flecks.win.Dispose();foreach(var f in food)f.win.Dispose();scene.win.Dispose();Save();foreach(var lake in ponds)lake.win.Dispose();tray.Visible=false;var popup=tray.ContextMenuStrip;tray.ContextMenuStrip=null;tray.Dispose();if(popup!=null)popup.Dispose();foreach(var p in pets)p.win.Dispose();base.ExitThreadCore();}
 [DllImport("user32.dll")]static extern P SendMessage(P hwnd,int msg,P w,P l);
 void CheckNew(){
 var actor=pets[2];actor.placed=true;actor.recycled=false;actor.job=0;actor.mode=1;actor.patUntil=0;
 var contact=new Point(480,305);
 var before=familiarity;
 Press(actor,contact,5000);Release(contact,5000.1,true);
 if(actor.patUntil<=5000||held!=null||actor.held||before>=familiarity)throw new Exception("pat");
 var blank=new Point(810,420);var b=Screen.PrimaryScreen.WorkingArea;
 for(int x=150;x<b.Right-100;x+=50)if(!homes.Exists(z=>Near(new Point(x,420),z.pos))&&(bin==null||!Near(new Point(x,420),bin.pos))&&!Array.Exists(ponds,z=>z.Inside(new Point(x,420)))){blank=new Point(x,420);break;}
 Press(actor,new Point(blank.X-110,blank.Y),5010);Drag(new Point(blank.X-54,blank.Y),5010.032);Release(blank,5010.064,true);
 if(!actor.flying)throw new Exception("release");
 for(int i=0;i<240&&actor.flying;i++)Flight(actor,.016,5010.1+i*.016);
 if(actor.flying||actor.rebounds<2)throw new Exception("bounce");
 var q=pets[1];q.trust=0;familiarity=5;if(Reaction(q)>=0)throw new Exception("fear");
 Familiar(95);if(Reaction(q)<2)throw new Exception("hug");
 if(Forecast(90,60,0)!=4||Forecast(32,81,0)!=3||Forecast(70,39,0)!=2||Forecast(35,30,0)!=1||Forecast(4,25,0)!=5||Forecast(21,25,0)!=0)throw new Exception("forecast");
 Weather(1);System.Threading.Thread.Sleep(180);Weather(6);
 if(mem<=0||total0<=0)throw new Exception("sensors");
 actor.seated=2;Fireworks(88);if(festivalEnd<=90)throw new Exception("fireworks");
 Record("测试事件");savePath="work/history-test.dat";testing=false;Save();testing=true;
 var verify=new World(true);verify.savePath=savePath;verify.LoadLife();
 if(!verify.Journal().Contains("测试事件")||verify.familiarity!=100||verify.historian!=historian)throw new Exception("log");
 verify.ExitThreadCore();
 actor.point=new Point(260,210);actor.win.PaintAt(actor,5020,false);actor.win.Show();actor.win.Hit(true);
 var layer=ponds[0];layer.point=actor.point;layer.win.PaintAt(layer,5020,false);layer.win.Show();layer.win.Hit(true);
 bool beneath=Sprite.WindowFromPoint(actor.point)==layer.win.Handle;
 actor.win.RaisePet();bool above=Sprite.WindowFromPoint(actor.point)==actor.win.Handle;
 actor.win.Hide();layer.win.Hide();
 File.AppendAllText("work/test.txt"," pat bounces="+actor.rebounds+" familiar history weather="+cpu+"/"+mem+" fires layer="+beneath+"->"+above);
 if(!above)throw new Exception("layer");
 }
 void CheckFamilies(){
 var a=pets[1];var b=pets[3];a.bonds[3]=b.bonds[1]=4;a.happy=20;b.happy=90;
 if(Pair(a,b,3000,0))throw new Exception("unhappy");
 a.happy=90;
 if(Pair(a,b,3000,.9)||!Pair(a,b,3000,.001))throw new Exception("pair probability");
 if(Welcome(a,b,3000,0))throw new Exception("early");
 a.together=601;if(!Welcome(a,b,3602,.001))throw new Exception("birth");
 var small=pets[9];if(!small.Little||!Related(a,small)||Players(4000).Contains(small)||small.Growth(small.birth+TimeSpan.TicksPerDay*30)!=1)throw new Exception("growth");
 for(int i=0;i<2000;i++){double t=3800+i*.05;foreach(var q in pets){Step(q,t);Walk(q,.05);React(q,t,.05,Point.Empty,false,true);}Social(t,.05);}
 savePath="work/family-test.dat";testing=false;Save();testing=true;
 var reload=new World(true);reload.savePath=savePath;reload.LoadLife();
 if(reload.pets.Length!=10||reload.pets[9].birth!=small.birth||reload.pets[1].mate!=3||reload.pets[9].parentB!=3)throw new Exception("reload");
 reload.ExitThreadCore();File.AppendAllText("work/test.txt"," family growth reload");
 }
 void Extras(){
 Point click=new Point(300,300);
 for(int i=0;i<16;i++)if(CursorFood(click,false,false,400,i))throw new Exception("dust visible off desktop");
 CursorFood(click,false,true,0,20);
 if(food[0].left>0||travel>200||travel<=112)throw new Exception("off desktop drop");travel=5000;
 CursorFood(click,true,false,0,21);CursorFood(click,true,true,0,22);
 if(nextCloud!=1||smoke[0].bites!=1||food[0].left<=22||travel>20)throw new Exception("desktop drop");
 foreach(var q in pets){q.interrupt=q.held=q.recycled=q.invited=false;q.mode=1;q.placed=true;q.scared=q.cry=q.angry=q.calmUntil=0;q.px=q.py=750;}
 var hungry=pets[5];hungry.px=300;hungry.py=332;Feed(23);
 if(hungry.bites!=1||hungry.eatEnd<=23||food[0].left!=0)throw new Exception("bite");
 var shy=pets[0];var pal=pets[2];Point cursor=new Point(735,735);
 Contact(shy,cursor,true,30);Contact(pal,cursor,true,30);
 if(shy.runEnd<30||pal.hugEnd<30||Distance(cursor,shy.point)<100)throw new Exception("response");
 var roster=Players(45);if(roster.Count!=6)throw new Exception("roster "+roster.Count);
 using(var tab=new Table(roster)){
 using(var bm=new Bitmap(830,526))using(var g=Graphics.FromImage(bm)){tab.Render(g);bm.Save("work/table.png");}
 tab.Shoot(160,0);tab.Advance(.4);if(tab.balls[1].x==543)throw new Exception("collision");
 tab.Advance(9);if(!tab.Idle())throw new Exception("friction");
 int n=tab.score;var b=tab.balls.Find(x=>x.p!=null&&!x.sunk);b.x=415;b.y=112;tab.Advance(.01);if(tab.score!=n+1)throw new Exception("pocket");}
 var king=pets[8];king.job=-1;king.cycle=0;Step(king,40);king.left=8;
 foreach(var q in pets)if(!q.King){q.point=click;q.mode=1;}
 king.px=340;king.py=300;Step(king,41);if(king.talkEnd<=41)throw new Exception("royal visit");
 foreach(var actor in pets){
 foreach(bool dash in new[]{false,true})foreach(bool rush in new[]{false,true}){
 actor.held=false;actor.placed=true;actor.interrupt=dash;actor.meeting=rush;actor.point=new Point(600,800);actor.px=actor.py=0;
 Walk(actor,.02);double actual=Math.Sqrt(actor.px*actor.px+actor.py*actor.py)/.02;
 double cap=1.5*(actor.index==1?95:actor.index==6?64:78);
 if(actual>cap+.0001||dash&&Math.Abs(actual-cap)>.0001)throw new Exception("speed limit");}}
 File.AppendAllText("work/test.txt"," dust bite run hug king table speed");
 }
 public static void Test(){
 var w=new World(true);w.savePath="work/life-test.dat";
 int[] frames=new int[8];int harvest=0,met=0;
 for(int n=0;n<36000;n++){
 double t=n*.05;
 foreach(var p in w.pets){w.Step(p,t);w.Walk(p,.05);}
 w.Social(t,.05);
 foreach(var p in w.pets){
 if(p.friend!=null&&p.friend.friend!=p)throw new Exception("pair");
 if(p.left<p.duration)frames[p.job]++;
 if(n%20==0)w.React(p,t,.05,Point.Empty,false,true);}}
 foreach(var p in w.pets){harvest+=p.harvest;met+=Max(p.bonds);}
 File.WriteAllText("work/test.txt","jobs="+string.Join(",",frames)+" harvest="+harvest+" met="+met);
 if(harvest<1||met<1||frames[4]==0)throw new Exception("life cycle");
 w.Agenda();
 var a=w.pets[0];for(int i=0;i<4;i++){w.held=a;w.Drop(w.ponds[i].point,true);if(a.job!=(i<2?0:2))throw new Exception("terrain");}
 w.held=a;w.Drop(w.homes[0].pos,true);if(a.job!=4)throw new Exception("home");
 var saved=w.ponds[0].edge[3];int visits=a.likes[2];w.testing=false;w.Save();w.testing=true;a.likes[2]=0;w.ponds[0].Reshape(w.rand);w.LoadLife();
 if(saved!=w.ponds[0].edge[3]||a.likes[2]!=visits)throw new Exception("memory");
 using(var bm=new Bitmap(1000,558))using(var g=Graphics.FromImage(bm)){
 g.Clear(Color.FromArgb(225,238,225));
 for(int j=0;j<4;j++){var l=w.ponds[j];l.stage=j==2?1:3;g.ResetTransform();g.TranslateTransform(250+500*(j%2),139+279*(j/2));g.ScaleTransform(2.25f,2.25f);l.Draw(g,1);
 var p=w.pets[j];p.mode=1;p.shape=0;p.scale=1;p.bath=j==0;p.fish=j==1;p.tending=j>1;p.ink=Pet.Colors[0];p.mood=Mood.开心;p.friend=null;
 g.TranslateTransform(j==0?0:-40,0);p.Draw(g,1);}
 bm.Save("work/life.png");}
 for(int kind=0;kind<3;kind++){
 double at=1900+kind*110;if(!w.Call(kind,at,true))throw new Exception("call");
 int max=0;
 for(int tick=0;tick<2100;tick++){
 double now=at+tick*.04;
 w.frameTime=now;w.AdvanceErrands(now,.04);
 foreach(var q in w.pets)if(!q.busy){w.Step(q,now);if(!q.busy)w.Walk(q,.04);}
 w.Gather(now,.04);w.Social(now,.04);
 int count=Array.FindAll(w.pets,q=>q.seated==kind).Length;max=Math.Max(max,count);
 if(tick==900){var leaving=w.pets[0];leaving.invited=false;leaving.seated=-1;}
 }
 File.AppendAllText("work/test.txt"," "+events[kind]+"="+max);
 if(max<3||w.party!=-1)throw new Exception("group");}
 var timid=w.pets[0];timid.mode=1;timid.Startle(2500);w.React(timid,2501,.02,Point.Empty,false,false);if(timid.mood!=Mood.受惊)throw new Exception("shake");
 w.React(timid,2504,.02,Point.Empty,false,false);if(timid.mood!=Mood.哭泣)throw new Exception("tears");
 var grumpy=w.pets[1];grumpy.mode=1;grumpy.Startle(2500);grumpy.Startle(2503);w.React(grumpy,2506,.02,Point.Empty,false,false);if(grumpy.mood!=Mood.气鼓鼓)throw new Exception("anger");
 w.Agenda();if(w.agenda.DropDownItems.Count!=10)throw new Exception("agenda");w.EndAllErrands();
 var extras=new World(true,9);extras.Extras();extras.ExitThreadCore();
 w.CheckFamilies();w.CheckNew();w.CheckSociety();w.BrushTests();File.AppendAllText("work/test.txt"," PASS");w.ExitThreadCore();
 }
}
