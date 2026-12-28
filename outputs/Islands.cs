using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using P=System.IntPtr;

class Island {
 public P handle;public uint pid;
 public string label;
 public Point ledge,supply;
 public int goods,phase,miss,landing;
 public bool flag,built,frozen;
 public double work,ready,stay;
 public Pet worker,house=new Pet{particle=6,lake=true};
}
partial class Pet {
 public void Cottage(Graphics g,double t){
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
  if(stage==4){
   Bottle(g,t);
   return;
  }else{
   var grass=Poly(-83,6,-65,-16,-32,-25,15,-22,56,-16,76,9,57,32,8,38,-52,32);
   using(var outline=new Pen(Color.FromArgb(56,107,89),2))g.DrawClosedCurve(outline,grass);
   using(var lawn=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,-26),new Point(0,41),Color.FromArgb(210,231,117),Color.FromArgb(128,192,84)))g.FillClosedCurve(lawn,grass);
   for(int j=0;j<6;j++)g.FillEllipse(Brushes.Wheat,-33+j*10,20-(float)Math.Cos(j)*3,9,5);
   for(int j=0;j<stage;j++){
    int y=9-j*8;g.FillRectangle(Brushes.Sienna,2,y,43,8);g.FillRectangle(Brushes.Peru,2,y,43,5);
    g.FillEllipse(Brushes.BurlyWood,41,y,8,8);g.FillEllipse(Brushes.SaddleBrown,43,y+2,4,4);}
   if(stage==3)foreach(int x in new[]{-5,51}){g.FillRectangle(Brushes.SaddleBrown,x,-19,5,36);g.FillEllipse(Brushes.Wheat,x,-21,5,5);}
  }
  using(var pole=new Pen(Color.SaddleBrown,2))g.DrawLine(pole,-62,-2,-62,-26);
  g.FillPolygon(Brushes.Coral,Poly(-62,-26,-43,-23+(float)Math.Sin(t*4)*2,-48,-18,-43,-14,-62,-15));
  g.FillEllipse(Brushes.Gold,-64,-28,4,4);
 }
}
partial class World {
 delegate bool EnumProc(P h,P data);
 [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc cb,P data);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(P h);
 [DllImport("user32.dll")]static extern bool IsIconic(P h);
 [DllImport("user32.dll")]static extern bool IsZoomed(P h);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(P h,out uint pid);
 [DllImport("user32.dll")]static extern bool GetWindowRect(P h,out Rectangle r);
 [DllImport("user32.dll")]static extern P GetAncestor(P h,int type);
 [DllImport("user32.dll")]static extern int GetWindowLong(P h,int index);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(P h,int key,out Rectangle r,int size);
 readonly List<Island> islands=new List<Island>();
 readonly int own=System.Diagnostics.Process.GetCurrentProcess().Id;
 double scanAt,collectAt;int islandNumber;
 bool Ledge(P h,out Point pt,P backing=default(P),bool room=false){
  pt=Point.Empty;Rectangle r;
  if(IsIconic(h)||!room&&IsZoomed(h)||!IsWindowVisible(h))return false;
  // Native RECT stores right and bottom in the last two integers.
  if(DwmGetWindowAttribute(h,9,out r,16)!=0&&!GetWindowRect(h,out r))return false;
  var b=Screen.PrimaryScreen.WorkingArea;
  if(r.Width-r.X<232||r.Height-r.Y<172)return false;
  pt=new Point(r.Width-108,r.Height-72);
  if(!b.IntersectsWith(new Rectangle(pt.X-92,pt.Y-62,184,114)))return false;
  // This determines whether the island can work. Partial occlusion is
  // handled by the native stack above its owner, like desktop terrain.
  return OnHost(h,pt.X,pt.Y)||OnHost(h,pt.X-84,pt.Y-42)||OnHost(h,pt.X+84,pt.Y-42)
   ||OnHost(h,pt.X-84,pt.Y+42)||OnHost(h,pt.X+84,pt.Y+42);
 }
 static bool OnHost(P h,int x,int y){
  return GetAncestor(Sprite.WindowFromPoint(new Point(x,y)),2)==h;
 }
 void MoveIsland(Island i,bool available,Point at){
  if(i.frozen==available&&i.flag)Record(i.label+(available?"重新出现。":"暂停活动，保留居民与物资。"));
  i.frozen=!available;
  if(available)i.ledge=at;
  if(!available){i.house.win.Hide();if(i.worker!=null)i.worker.win.Hide();}
 }
 void Detach(Pet p){
  var i=p.island;if(i==null)return;
  if(p.carrying){city.stock++;p.carrying=false;}
  i.worker=null;p.onWindow=P.Zero;p.island=null;p.interrupt=false;p.job=-1;p.left=0;p.shape=0;p.land=clock.Elapsed.TotalSeconds;
 }
 void Retire(Island i,bool closed){
  var p=i.worker;
  if(p!=null){
   Detach(p);if(closed)IslandLanding(p,i);
  }
  city.stock+=i.goods;
  if(i.flag||p!=null)Record(i.label+(closed?"消失":"撤营")+"，撤回 "+(p==null?0:1)+" 只，回收 "+i.goods+" 份建材。");
  islands.Remove(i);i.house.win.Dispose();
 }
 void PositionIslands(double t){
  for(int j=islands.Count-1;j>=0;j--){
   var i=islands[j];
   uint pid;if(GetWindowThreadProcessId(i.handle,out pid)==0||pid!=i.pid){
    MoveIsland(i,false,Point.Empty);if(++i.miss>=3)Retire(i,true);continue;}
   i.miss=0;Point at;bool ok=Ledge(i.handle,out at)&&!openRooms.ContainsKey(i.handle);MoveIsland(i,ok,at);
  }
 }
 void Survey(double t){
  if(islands.Count>=2)return;
  EnumWindows((h,data)=>{
   uint pid;GetWindowThreadProcessId(h,out pid);Point at;
   if(pid==own||openRooms.ContainsKey(h)||!IsWindowVisible(h)||(GetWindowLong(h,-20)&0x80)!=0||(GetWindowLong(h,-16)&0xc00000)==0||islands.Exists(i=>i.handle==h)||!Ledge(h,out at))return true;
   islands.Add(new Island{handle=h,pid=pid,ledge=at,label="空岛 "+(++islandNumber)+" 号",ready=t+3});return islands.Count<2;
  },P.Zero);
 }
 void Dispatch(Island i,double t){
  if(i.worker!=null||i.frozen||t<i.ready)return;
  var p=pets.Where(a=>a.placed&&!a.busy&&a!=pressed&&a.island==null&&!a.King&&!a.Little&&!a.held&&!a.flying&&!a.invited&&!a.recycled&&!a.playing&&a.job!=4&&a.job!=5&&a.eatEnd<t&&!a.interrupt&&a.fatigue<80)
   .OrderByDescending(a=>a.mind.traits[7]+a.mind.pride-Distance(a.point,i.ledge)/26).FirstOrDefault();
  if(p==null)return;
  i.worker=p;p.island=i;p.interrupt=true;p.friend=null;p.mode=1;p.scale=1;p.shape=0;p.bath=p.fish=p.tending=p.meeting=false;p.poolTarget=Point.Empty;
  i.phase=i.built?4:!i.flag?0:i.goods<3?1:3;i.stay=0;
  i.supply=apps.Count>0?apps.OrderBy(a=>Distance(a.pos,i.ledge)).First().pos:new Point(i.ledge.X,Math.Max(45,i.ledge.Y-105));
  i.supply.Y=Math.Max(28,i.supply.Y-28);
 }
 void Build(Island i,double t,double dt){
  if(i.frozen)return;
  var p=i.worker;if(p==null)return;
  Point dock=new Point(i.ledge.X-48,i.ledge.Y+10);
  if(i.phase==4&&i.stay>1){
   double progress=Math.Min(1,(i.stay-1)/4);
   dock=Offset(dock,(int)(progress*40),(int)(Math.Sin(progress*Math.PI)*9+progress*7));
  }
  p.activity=tasks[i.phase];
  p.point=p.target=i.phase==1?i.supply:dock;p.focus=i.ledge;
  if(i.phase==3||i.phase==4&&i.stay>0){p.px=dock.X;p.py=dock.Y;}
  Walk(p,dt);if(Distance(p.point,p.target)>2)return;
  if(i.phase==0){i.flag=true;i.phase=1;i.landing=Event(p,"登上"+i.label+"并插旗",4,30).id;Record((p.index+1)+" 号登上"+i.label+"，插下第一面旗。");}
  else if(i.phase==1&&city.stock>0){city.stock--;p.carrying=true;i.phase=2;}
  else if(i.phase==2){i.goods++;p.carrying=false;i.phase=i.goods==3?3:1;Event(p,"给"+i.label+"运来第 "+i.goods+" 份建材",0,10,-1,i.landing);}
  else if(i.phase==3){
   i.work+=dt;p.hop=4*Math.Abs(Math.Sin(t*5));
   if(i.work>=9){i.built=true;string msg="在"+i.label+"盖好了房子";Event(p,msg,0,25,-1,i.landing);Remember(p,msg);Record((p.index+1)+" 号"+msg+"。");p.mind.rep=Limit(p.mind.rep+6);p.mind.pride=0;i.phase=4;}
  }
  else if(i.phase==4){
   i.stay+=dt;p.fatigue=Math.Max(0,p.fatigue-dt*.7);p.mode=i.stay>6?0:1;
   if(i.stay>75){i.ready=t+50;Detach(p);}
  }
 }
 static readonly string[] tasks={"攀上空岛","领取建材","搬运建材","盖房子","在空岛小屋休息"};
 void SkyTowns(double t,double dt){
  if(!city.islands)return;
  PositionIslands(t);
  if(!paused&&t>=scanAt){Survey(t);scanAt=t+.4;}
  if(!paused&&t>=collectAt&&city.produced<9){city.stock++;city.produced++;collectAt=t+12;}
  foreach(var i in islands){
   if(i.frozen)continue;
   if(!paused){Dispatch(i,t);if(pressed==null||i.worker!=pressed)Build(i,t,dt);}
   if(i.flag){i.house.onWindow=i.handle;i.house.point=i.ledge;i.house.stage=i.built?4:i.goods;i.house.sleepers=0;if(i.worker!=null&&i.phase==4&&i.worker.mode==0)i.house.Tuck(i.worker);i.house.win.PaintAt(i.house,t,true);}
  }
 }
}
