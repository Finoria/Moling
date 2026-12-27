using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;
using P=System.IntPtr;
static class LayerChecks {
 [DllImport("user32.dll")] static extern P GetWindow(P h,int cmd);
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(P h);
 [DllImport("user32.dll")] static extern bool GetWindowRect(P h,out Rectangle r);
 [DllImport("user32.dll")] static extern bool ShowWindow(P h,int cmd);
 [DllImport("user32.dll")] static extern bool SetWindowPos(P h,P after,int x,int y,int w,int ht,int flags);
 [DllImport("user32.dll",SetLastError=true,CharSet=CharSet.Unicode)] static extern P CreateDesktop(string name,P device,P mode,int flags,uint access,P security);
 [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(P desk);
 class Surface:Form{
  public Surface(int x,int y,int w,int h){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(x,y,w,h);}
  protected override bool ShowWithoutActivation{get{return true;}}
 }
 static bool Above(P top,P bottom){
  for(P h=GetWindow(bottom,3);h!=P.Zero;h=GetWindow(h,3))if(h==top)return true;
  return false;
 }
 static void Check(bool pass,string msg){if(!pass)throw new Exception(msg);}
 // Separate executable. Choose an isolated desktop before the first HWND,
 // including any COM message windows. Never switch the interactive desktop.
 [MTAThread]static void Main(){
  var report=new StringBuilder();int code=1;
  try{
   SetProcessDpiAwarenessContext(new P(-4));
   P desk=CreateDesktop("MolingTest"+Process.GetCurrentProcess().Id,P.Zero,P.Zero,0,0x1ff,P.Zero);
   if(desk==P.Zero||!SetThreadDesktop(desk))throw new System.ComponentModel.Win32Exception();
   Application.EnableVisualStyles();
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException,true);
   CheckStack(report);CheckFollow(report);World.CheckStillPlots(report);
   Check(Sprite.LayersReleased(),"layer references or native hooks leaked");code=0;
  }catch(Exception e){report.AppendLine(e.ToString());}
  report.AppendLine(code==0?"PASS":"FAIL");File.WriteAllText("work/layers.txt",report.ToString());Environment.ExitCode=code;
 }
 static void CheckStack(StringBuilder report){
   using(var ground=new Surface(40,40,620,402))
   using(var cover=new Surface(398,92,250,250))
   using(var image=new Bitmap(224,128)){
    using(var b=Graphics.FromImage(image))b.Clear(Color.Turquoise);
    ground.Show();GroundBrush.input=ground.Handle;
    cover.Show();Application.DoEvents();
    var tile=new Pet{point=new Point(212,164),lake=true,groundImage=image};
    tile.paint=(g,t)=>g.DrawImageUnscaled(image,-112,-64);
    try{
     var win=tile.win;
     report.AppendLine("fixture: desktop="+Sprite.ClearAt(new Point(110,110))+" covered="+!Sprite.ClearAt(new Point(420,150)));
     if(!Sprite.ClearAt(new Point(110,110))||Sprite.ClearAt(new Point(420,150)))throw new Exception("bad native fixture");
     win.PaintAt(tile,1,true);Application.DoEvents();
     if(!win.Visible||!Above(win.Handle,ground.Handle))throw new Exception("initial tile missing");
     SetWindowPos(cover.Handle,P.Zero,323,227,0,0,17);
     win.PaintAt(tile,1.01,true);
     bool gap=!win.Visible,bleed=!Above(cover.Handle,win.Handle);
     report.AppendLine("one pixel covered: remaining 28671 pixels missing="+gap+" behind foreground="+!bleed);
     SetWindowPos(cover.Handle,P.Zero,398,92,0,0,17);
     win.PaintAt(tile,1.02,true);
     int stale=0,missing=0;
     for(int i=0;i<30;i++){
      int y=208-i%20;
      SetWindowPos(cover.Handle,P.Zero,191,y,0,0,17);
      if(!win.Visible||!Above(cover.Handle,win.Handle))stale++;
      win.PaintAt(tile,1.03+i*.025,true);
      if(!win.Visible||!Above(win.Handle,ground.Handle))missing++;
     }
     report.AppendLine("partial overlap, 30 moves: stale before timer="+stale+", visible strip lost after timer="+missing);
     SetWindowPos(cover.Handle,P.Zero,398,92,0,0,17);
     bool delayed=!win.Visible;
     win.PaintAt(tile,2.5,true);
     report.AppendLine("move away: delayed="+delayed+" eventually shown="+win.Visible);
     Check(!gap&&!bleed&&missing==0&&stale==0&&!delayed&&win.Visible,"edge discontinuity");
     var actor=new Pet{point=tile.point,mode=1,mind=new Mind()};
     var house=new Pet{point=tile.point,lake=true,smallLot=true};
     var fish=new Pet{point=tile.point,quickPaint=true};
     try{
      actor.paint=(g,t)=>g.FillEllipse(Brushes.Black,-14,-14,28,28);
      house.paint=(g,t)=>g.FillRectangle(Brushes.Gold,-25,-25,50,50);
      fish.paint=(g,t)=>g.FillEllipse(Brushes.Salmon,-8,-5,16,10);
      actor.win.PaintAt(actor,2.6,true);fish.win.PaintAt(fish,2.6,true);house.win.PaintAt(house,2.6,true);
      Check(Above(actor.win.Handle,fish.win.Handle)&&Above(fish.win.Handle,house.win.Handle)&&
       Above(house.win.Handle,win.Handle)&&Above(cover.Handle,actor.win.Handle),"stack order");
      actor.win.Hit(true);Check(Sprite.WindowFromPoint(actor.point)==actor.win.Handle,"hit pet");
      actor.win.Hit(false);Check(Sprite.WindowFromPoint(actor.point)==ground.Handle,"click through");
      SetWindowPos(cover.Handle,P.Zero,99,91,0,0,17);
      Check(Sprite.WindowFromPoint(actor.point)==cover.Handle,"mouse belongs to front app");
      actor.held=true;actor.win.PaintAt(actor,3,true);
      Check(Above(actor.win.Handle,cover.Handle),"held pet crosses app");
      actor.held=false;actor.win.PaintAt(actor,3.1,true);
      Check(Above(cover.Handle,actor.win.Handle)&&Above(actor.win.Handle,house.win.Handle),"drop returns to desktop");
      cover.Bounds=new Rectangle(66,65,300,204);Sprite.Frame(3.2,cover.Handle);
      win.PaintAt(tile,3.2,true);
      Check(win.Visible&&!win.Exposed,"covered pixels should be cached");
      ShowWindow(cover.Handle,6);Application.DoEvents();
      Check(win.Visible&&Sprite.WindowFromPoint(tile.point)==ground.Handle,"minimize cover leaves layer");
      ShowWindow(cover.Handle,9);Application.DoEvents();Sprite.Frame(4.1,cover.Handle);
      Check(Above(cover.Handle,actor.win.Handle)&&Sprite.WindowFromPoint(tile.point)==cover.Handle,"restore cover");
      win.Hide();win.PaintAt(tile,4.2,true);
      Check(Above(house.win.Handle,win.Handle)&&Above(win.Handle,ground.Handle),"redraw below buildings");
      // Simulate a shell Z-order change and repair without touching the host.
      SetWindowPos(win.Handle,P.Zero,0,0,0,0,19);
      Sprite.Frame(5.2,cover.Handle);
      Check(Above(house.win.Handle,win.Handle)&&Above(cover.Handle,actor.win.Handle),"desktop order repair");
      report.AppendLine("Background, building, fish, pet, click through, hit, hold, release, minimize, restore and reordering PASS.");
     }finally{actor.win.Dispose();house.win.Dispose();fish.win.Dispose();}
    }finally{tile.win.Dispose();GroundBrush.input=P.Zero;}
   }
 }
 static Point Actual(Sprite s,int x,int y){
  Rectangle r;Check(GetWindowRect(s.Handle,out r),"window geometry");return new Point(r.X+x,r.Y+y);
 }
 static void CheckFollow(StringBuilder report){
  using(var ground=new Surface(10,10,900,660))
  using(var host=new Surface(50,60,490,330))
  using(var over=new Surface(740,52,180,350)){
   ground.Show();GroundBrush.input=ground.Handle;host.Show();over.Show();Application.DoEvents();
   var w=new World(true,9);var p=w.LayerTestActor;var h=host.Handle;
   try{
    var cottage=w.LayerIsland(h);
    p.onWindow=h;p.perched=true;p.point=new Point(host.Left+10,host.Top+137);p.win.PaintAt(p,10,true);
    Check(Above(p.win.Handle,cottage.win.Handle)&&Above(cottage.win.Handle,h)&&Above(over.Handle,p.win.Handle),"order on moving host");
    int worst=0,before=0;
    for(int i=1;i<=90;i++){
     int dx=i<=45?5*i:450-5*i;
     SetWindowPos(h,P.Zero,50+dx,60+i,0,0,21);Application.DoEvents();
     Point target=new Point(50+dx+490-108,60+i+330-72);
     var now=Actual(cottage.win,112,64);
     if(now!=target)before++;
     w.MoveLayerIsland(10+i/60.0);p.point=new Point(60+dx,60+i+137);p.win.PaintAt(p,10+i/60.0,true);
     now=Actual(cottage.win,112,64);
     worst=Math.Max(worst,Math.Max(Math.Abs(now.X-target.X),Math.Abs(now.Y-target.Y)));
     Check(Actual(p.win,40,40)==p.point,"perch drift");
    }
    report.AppendLine("90 host moves. Errors before timer "+before+", max deviation after timer "+worst+"px.");
    Check(worst==0&&before<5,"moving island detached");
    var ctr=Actual(cottage.win,112,64);
    over.Bounds=new Rectangle(ctr.X-10,ctr.Y-10,200,160);w.MoveLayerIsland(13);
    Check(cottage.win.Visible&&Above(over.Handle,cottage.win.Handle)&&Above(cottage.win.Handle,h),"foreground clips island");
    ShowWindow(h,6);Application.DoEvents();w.MoveLayerIsland(14);
    Check(!cottage.win.Visible,"minimized host leaves no island");
    ShowWindow(h,9);Application.DoEvents();w.MoveLayerIsland(15);
    Check(cottage.win.Visible&&Above(cottage.win.Handle,h),"restore island");
    report.AppendLine("Multiple overlapping windows, window companion, hidden host and island restoration PASS.");
   }finally{GroundBrush.input=P.Zero;w.ExitThread();}
  }
 }
}
partial class Sprite {
 internal static bool LayersReleased(){return layers.Count==0&&watches.Count==0;}
}
partial class World {
 internal Pet LayerTestActor{get{return pets[0];}}
 internal Pet LayerIsland(P h){
  Point pt;uint pid;GetWindowThreadProcessId(h,out pid);Verify(Ledge(h,out pt),"initial ledge");
  var i=new Island{handle=h,pid=pid,label="test",flag=true,built=true,ready=100000,ledge=pt};
  city.islands=true;islands.Add(i);SkyTowns(10,.016);return i.house;
 }
 internal void MoveLayerIsland(double t){SkyTowns(t,1.0/60);}
 internal static void CheckStillPlots(StringBuilder log){
  var w=new World(true,9);
  try{
   w.land=new Meadow(672,384);
   var plant=new Point(115,72);w.land.Stamp(plant,70,3);
   w.land.Stamp(new Point(338,191),57,1);w.Rebuild();
   var root=w.terrain.Find(a=>a.point==new Point(112,64));
   var water=w.terrain.Find(a=>a.point==new Point(336,192));
   int crops=0,waves=0;var field=root.paint;var pond=water.paint;
   root.paint=(g,t)=>{crops++;field(g,t);};water.paint=(g,t)=>{waves++;pond(g,t);};
   for(int i=1;i<=20;i++){root.win.PaintAt(root,i*.1,true);water.win.PaintAt(water,i*.1,true);}
   Verify(crops==1&&waves>=10,"dry tile cache and water motion");
   var worker=w.pets[1];worker.plotGoal=plant;w.city.grow[3]=14.99;
   w.Farm(worker,2.1,.1);root.win.PaintAt(root,2.1,true);
   Verify(crops==2,"crop growth refresh");
   w.city.grow[3]=59.99;w.Farm(worker,2.2,.1);root.win.PaintAt(root,2.2,true);
   Verify(crops==3,"harvest refresh");
   log.AppendLine("Static plant cache, crop stages, harvest and animated water PASS.");
  }finally{w.ExitThreadCore();}
 }
}
