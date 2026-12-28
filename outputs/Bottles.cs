using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using P=System.IntPtr;

partial class Desktop {
 delegate int Arrange(P view);
 delegate int PlaceItem(P view,uint count,ref P item,ref Point target,uint flags);
 [DllImport("shell32.dll")]static extern P ILClone(P id);
 public sealed class Carrier:IDisposable {
  P view,id;Point origin,expected;
  public Carrier(P v,P item,Point screen,Point client){
   view=v;Marshal.AddRef(v);id=ILClone(item);expected=client;origin=new Point(screen.X-client.X,screen.Y-client.Y);
  }
  public bool Move(Point center){
   Point before;
   if(id==P.Zero||Fn<Arrange>(view,14)(view)!=1||Fn<Position>(view,11)(view,id,out before)!=0||before!=expected)return false;
   Point target=new Point(center.X-origin.X,center.Y-origin.Y);
   if(target==before)return true;
   P item=id;
   if(Fn<PlaceItem>(view,16)(view,1,ref item,ref target,0x80000080)!=0)return false;
   return Fn<Position>(view,11)(view,id,out expected)==0&&Math.Abs(expected.X-target.X)<size*2&&Math.Abs(expected.Y-target.Y)<size*2;
  }
  public void Dispose(){if(id!=P.Zero)Marshal.FreeCoTaskMem(id);if(view!=P.Zero)Marshal.Release(view);id=view=P.Zero;}
 }
 public static Carrier Pick(Site site){
  Carrier result=null;
  Read((v,id,path,screen,client)=>{
   if(site.id!=path||site.pos!=screen)return false;
   if(Fn<Arrange>(v,14)(v)==1)result=new Carrier(v,id,screen,client);
   return true;
  });
  return result;
 }
 [DllImport("user32.dll")]static extern bool IsWindowVisible(P h);
 static bool ActiveTab(object window){
  var refs=new List<P>();
  try{
   var sp=new Guid("6D5140C1-7436-11CE-8034-00AA006009FA");var sb=new Guid("000214E2-0000-0000-C000-000000000046");var top=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
   P a=Marshal.GetIUnknownForObject(window),b,c,d,h;refs.Add(a);
   Check(Marshal.QueryInterface(a,ref sp,out b));refs.Add(b);
   Check(Fn<Query>(b,3)(b,ref top,ref sb,out c));refs.Add(c);
   Check(Fn<View>(c,15)(c,out d));refs.Add(d);
   return Fn<View>(d,3)(d,out h)==0&&IsWindowVisible(h);
  }finally{refs.Reverse();foreach(var r in refs)if(r!=P.Zero)Marshal.Release(r);}
 }
 public static Dictionary<P,string> Rooms(List<Site> sites){
  var rooms=new Dictionary<P,string>();
  dynamic list=windows;
  int n=list.Count;
  for(int i=0;i<n;i++){
   dynamic win=null;
   try{
    win=list.Item(i);if(win==null)continue;
    Uri url;if(!Uri.TryCreate((string)win.LocationURL,UriKind.Absolute,out url)||!url.IsFile)continue;
    var home=sites.Find(x=>x.home&&string.Equals(x.id,url.LocalPath.TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase));
    if(home!=null&&ActiveTab((object)win))rooms[new P((long)win.HWND)]=home.id;
   }catch(COMException){}catch(Microsoft.CSharp.RuntimeBinder.RuntimeBinderException){}
   finally{if(win!=null&&Marshal.IsComObject(win))Marshal.ReleaseComObject(win);}
  }
  return rooms;
 }
}

partial class World {
 DeskInput porter;
 Site picked;
 void EndPick(){
  picked=null;if(porter==null)return;
  GroundBrush.input=P.Zero;porter.Dispose();porter=null;
 }
 void DeliveryMessage(string s){if(!testing)tray.ShowBalloonTip(2400,"墨灵搬运",s,ToolTipIcon.Info);}
 void PickIcon(){
  if(porter!=null){EndPick();return;}
  if(Editing||paused||hidden||!ready){DeliveryMessage("请先关闭画笔、显示并继续运行。");return;}
  porter=new DeskInput();porter.Cursor=Cursors.Hand;
  porter.MouseDown+=(s,e)=>{
   if(e.Button!=MouseButtons.Left){EndPick();return;}
   var at=Cursor.Position;picked=sites.Values.Where(x=>Near(x.pos,at)).OrderBy(x=>Distance(x.pos,at)).FirstOrDefault();
   if(picked!=null)porter.Capture=true;
  };
  porter.MouseUp+=(s,e)=>{
   var item=picked;var dest=Cursor.Position;EndPick();
   if(item==null||!Sprite.ClearAt(dest)||!Screen.PrimaryScreen.WorkingArea.Contains(dest)||sites.Values.Any(a=>Near(a.pos,dest))||bin!=null&&Near(dest,bin.pos)){
    DeliveryMessage("请从一个图标拖到桌面空白处。");return;}
   if(!QueueCarry(item,dest))DeliveryMessage("这件物品已经在搬运队列中。");
  };
  porter.Show();porter.Place();
  if(!porter.placed){EndPick();DeliveryMessage("暂时找不到桌面。");return;}
  GroundBrush.input=porter.Handle;
  DeliveryMessage("拖一个图标到空白处，右键取消。");
 }
 bool QueueCarry(Site site,Point dest){
  if(orders.Any(x=>x.kind==Craft.Carry&&x.site.id==site.id)||work!=null&&work.kind==Craft.Carry&&work.site.id==site.id)return false;
  orders.Add(new WorkOrder{kind=Craft.Carry,site=site,start=site.pos,end=dest});return true;
 }
 Desktop.Carrier carrier;
 Func<Point,bool> testMove;
 bool CarryStep(WorkOrder o,Point at,double t,bool final){
  if(t<o.notice&&(!final||o.progress>0))return true;
  o.notice=t+.05;
  if(testing)return testMove!=null&&testMove(at);
  try{
   if(carrier==null)carrier=Desktop.Pick(o.site);
   if(carrier!=null&&carrier.Move(at))return true;
  }catch(COMException ex){Program.LogError("carry",ex);}
  DeliveryMessage("图标位置已改变或系统不允许定位，请检查桌面自动排列设置。");return false;
 }
}

partial class Pet {
 public int sleepers;
 public Pet[] tucked;
 public void Tuck(Pet p){
  if(tucked==null)tucked=new Pet[12];
  if(sleepers<tucked.Length)tucked[sleepers]=p;
  sleepers++;
 }
 public double built=1;
 static GraphicsPath Glass(){
  var b=new GraphicsPath();
  b.AddLine(-20,-36,-21,-27);b.AddBezier(-21,-27,-26,-21,-55,-24,-58,-9);
  b.AddLine(-58,-9,-54,34);b.AddBezier(-54,34,-53,42,-41,44,0,44);
  b.AddBezier(0,44,41,44,53,42,54,34);b.AddLine(54,34,58,-9);
  b.AddBezier(58,-9,55,-24,26,-21,21,-27);b.AddLine(21,-27,20,-36);b.CloseFigure();return b;
 }
 public void Bottle(Graphics g,double t){
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var b=new SolidBrush(Color.FromArgb(48,32,60,64)))g.FillEllipse(b,-70,34,140,16);
  if(built<1)g.SetClip(new RectangleF(-80,45-(float)built*102,160,110),CombineMode.Intersect);
  HouseBack(g,t);
  using(var glass=dwelling>0?NewGlass(dwelling):Glass())
  using(var rim=new Pen(Color.FromArgb(43,82,84),2.1f))
  using(var sheen=new Pen(Color.FromArgb(212,255,255,248),2))
  using(var tint=new LinearGradientBrush(new Point(-58,0),new Point(58,0),Color.FromArgb(182,121,192,194),Color.FromArgb(160,140,209,207))){
   tint.InterpolationColors=new ColorBlend{Positions=new float[]{0,.14f,.35f,.68f,.9f,1},Colors=new[]{Color.FromArgb(190,95,158,164),Color.FromArgb(128,202,240,232),Color.FromArgb(60,221,255,248),Color.FromArgb(38,206,250,248),Color.FromArgb(130,150,213,205),Color.FromArgb(210,73,134,146)}};
   g.FillPath(tint,glass);g.DrawPath(rim,glass);
   var inside=g.Save();g.ScaleTransform(.915f,.875f);g.SetClip(glass,CombineMode.Intersect);
   using(var dark=new SolidBrush(Color.FromArgb(19,23,34))){
    int n=Math.Min(12,sleepers);
    if(n>0){
     float y=42-13*Math.Min(n,6);
     if(n>=2){
      float surface=Math.Max(-29,y);
      g.FillRectangle(dark,-60,surface,120,80);
      for(int k=-48;k<58;k+=24)g.FillEllipse(dark,k-18,surface-4+(float)Math.Sin(2*t+k)*1.6f,36,13);
     }
     // Nest the sleepers in staggered layers. Draw all eyes after the ink merges.
     for(int pass=0;pass<2;pass++)for(int j=0;j<n;j++){
      int row=j/4,cols=Math.Min(4,n-4*row);
      float x=(j%4-(cols-1)*.5f)*26+3*(float)Math.Sin(j*8);
      float cy=(n==1?30:n==2?24:n==3?15:n==4?9:26)-row*18;
      cy+=(float)(Math.Sin(t*2+j)*1.4+Math.Sin(j*4.5)*(n==4?10:4));
      var sleeper=tucked==null?null:tucked[j];
      if(sleeper!=null&&sleeper.FullLook){
       if(pass==0){
        var pose=g.Save();g.TranslateTransform(x,cy+2);g.ScaleTransform(.98f,.69f);
        sleeper.MiniLook(g,t,!((nightwatch||visitor||wink>t)&&j==n-1));g.Restore(pose);
       }
       continue;
      }
      if(pass==0)g.FillEllipse(dark,x-19,cy-15,38,32);
      else foreach(int k in new[]{-1,1}){
        if((nightwatch||visitor||wink>t)&&j==n-1){
         float openness=wink>t&&!nightwatch&&!visitor?(float)Math.Min(1,(wink-t)/1.65):1;
         float look=(float)Math.Sin(t*1.8)*2;
         g.FillEllipse(Brushes.White,x+k*4-2+look,cy-3*openness,4,1.5f+5*openness);
        }else g.DrawArc(sheen,x+k*4-2,cy-2,4,3,8,164);
       }
     }
    }
   }
   g.Restore(inside);
   var reflections=g.Save();g.SetClip(glass,CombineMode.Intersect);
   using(var white=new SolidBrush(Color.FromArgb(135,255,255,252))){
    g.FillPolygon(white,Poly(-52,-8,-44,-13,-42,31,-48,28));
    g.FillPolygon(white,Poly(45,-11,50,-6,46,25,44,29));
    g.FillEllipse(white,-39,-17,16,4);
   }
   g.DrawBezier(sheen,-44,35,-27,40,24,40,43,35);
   g.DrawLine(sheen,-17,-28,-12,-31);
   g.Restore(reflections);
   if(dwelling>0)HouseTrim(g,t);
   else using(var cap=new LinearGradientBrush(new Point(-26,0),new Point(26,0),Color.FromArgb(61,82,87),Color.FromArgb(22,31,45))){
    g.FillRectangle(cap,-26,-49,52,16);g.FillEllipse(cap,-26,-54,52,10);g.FillEllipse(cap,-26,-38,52,10);
    for(int j=-23;j<26;j+=4)g.DrawLine(Pens.DarkSlateGray,j,-46,j,-35);
    using(var gold=new Pen(Color.FromArgb(229,182,94),4))g.DrawBezier(gold,-26,-36,-14,-32,14,-32,26,-36);
    g.DrawArc(sheen,-21,-52,42,6,188,93);
   }
  }
  g.Restore(state);NightLight(g,t);
  if(built<1){
   for(int k=0;k<2;k++){
    float x=k==0?-62:62,y=29-6*(float)Math.Abs(Math.Sin(t*4+k));
    g.FillEllipse(Brushes.Black,x-13,y-10,26,21);
    foreach(int d in new[]{-1,1})g.FillEllipse(Brushes.White,x+d*4-2,y-4,4,6);
    g.FillRectangle(Brushes.BurlyWood,x-14,y-13,28,5);
   }
  }
 }
}
partial class World {
 volatile Dictionary<P,string> openRooms=new Dictionary<P,string>();
 readonly Dictionary<P,Pet> bottles=new Dictionary<P,Pet>();
 readonly HashSet<Pet> indoors=new HashSet<Pet>();
 void CloseRooms(bool dispose){
  foreach(var b in bottles.Values)if(dispose)b.win.Dispose();else b.win.Hide();
 }
 double nextVisit;
 void Welcome(string path){
  var house=homes.Find(h=>h.id==path);
  if(house==null||pets.Any(p=>p.homeId==path&&p.job==4&&!p.recycled))return;
  // Only recruit a new resident from a shared household, never evict a lone resident.
  var builder=pets.Where(p=>!p.King&&!p.Little&&p.placed&&!p.held&&!p.invited&&!p.busy&&!p.interrupt&&p!=pressed&&p.island==null&&!p.flying&&!p.playing&&!p.recycled&&p.job!=4&&p.job!=5)
   .Where(p=>p.homeId==path||pets.Count(q=>q.homeId==p.homeId)>1)
   .OrderBy(p=>p.homeId==path?0:1).ThenBy(p=>Distance(p.point,house.pos)).FirstOrDefault();
  if(builder==null)return;
  builder.homeId=path;Begin(builder,4,0,68);builder.reason="给文件夹搭一座墨水瓶小屋。";
  if(!city.bottles.ContainsKey(path))city.bottles[path]=0;
 }
 void RoomsTick(double t,double dt){
  var rooms=openRooms;indoors.Clear();
  if(!paused&&t>=nextVisit){
   nextVisit=t+2;
   foreach(var path in rooms.Values.Distinct()){
    double done;if(!city.bottles.TryGetValue(path,out done)||done<1)Welcome(path);
   }
  }
  foreach(var h in bottles.Keys.Where(h=>!rooms.ContainsKey(h)).ToArray()){bottles[h].win.Dispose();bottles.Remove(h);}
  foreach(var p in pets){
   if(p.job!=4||p.mode!=0||p.held||p.flying||p.playing||p.busy||p.island!=null||p.invited||p.recycled||p==pressed)continue;
   var home=homes.Find(a=>a.id==p.homeId);
   if(home==null||Distance(home.pos,p.point)>48)continue;
   double progress;city.bottles.TryGetValue(home.id,out progress);
   if(progress<1){
    if(!paused)progress=Math.Min(1,progress+dt/7);
    city.bottles[home.id]=progress;p.activity="搭建墨水瓶";p.mode=1;
    if(progress>=1){Remember(p,"和伙伴搭好了墨水瓶");Record((p.index+1)+" 号建好了文件夹里的墨水瓶。");}
   }else{indoors.Add(p);p.activity="挤在墨水瓶里睡觉";p.win.Hide();}
  }
  NightWatch(t);
  foreach(var kv in rooms){
   Pet b;Point at;
   if(!bottles.TryGetValue(kv.Key,out b))bottles[kv.Key]=b=new Pet{particle=6,lake=true,stage=4};
   double progress;
   if(!city.bottles.TryGetValue(kv.Value,out progress)||!Ledge(kv.Key,out at,P.Zero,true)){b.win.Hide();continue;}
   b.dwelling=stash.house;b.built=progress;b.sleepers=0;
   foreach(var resident in indoors)if(resident.homeId==kv.Value)b.Tuck(resident);
   b.nightwatch=onWatch.ContainsKey(kv.Value);b.visitor=greet&&lastAway==0&&t>2;
   HouseKeepsakes(b,kv.Value);
   b.point=at;b.onWindow=kv.Key;b.win.PaintAt(b,t,true);
  }
 }
 void BottleTest(){
  using(var pic=new Bitmap(832,190))using(var g=Graphics.FromImage(pic)){
   g.Clear(Color.FromArgb(229,241,235));
   var b=pets[0];
   for(int i=0;i<4;i++){
    g.ResetTransform();g.TranslateTransform(104+208*i,98);g.ScaleTransform(1.54f,1.54f);
    b.sleepers=new[]{0,1,4,10}[i];b.Bottle(g,2);
   }
   b.sleepers=0;pic.Save("work/Bottles.png");
  }
  var w=new World(true,8);
  w.homes.Add(new Site{id="test",home=true,pos=new Point(240,200)});
  foreach(var p in w.pets)p.placed=true;
  w.Welcome("test");Verify(w.pets.Count(p=>p.homeId=="test"&&p.job==4)==1,"first builder");
  foreach(var p in w.pets.Take(3)){p.homeId="test";p.job=4;p.mode=0;p.point=w.homes[0].pos;}
  for(int j=0;j<90;j++){foreach(var p in w.pets.Take(3))p.mode=0;w.RoomsTick(j,.1);}
  Verify(w.indoors.Count==3&&w.city.bottles["test"]==1,"bottle construction");
  w.pets[0].mode=1;w.RoomsTick(91,.1);Verify(w.indoors.Count==2,"wake");
  w.ExitThreadCore();File.AppendAllText("work/test.txt"," bottles");
 }
}
