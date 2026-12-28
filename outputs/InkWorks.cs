using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public enum Craft { Pond,Field,Paper,Monument,Feast,Carry,Letters,Hello }
public class Blueprint {
 internal Blueprint Copy(){var c=(Blueprint)MemberwiseClone();c.dots=dots.ToList();return c;}
 public Craft kind;
 public int x,y,w,h,seed;
 public double done,growth;
 public List<int> dots=new List<int>();
}
partial class Pet {
 public Pet extra;
 public bool busy;
 public Action<Graphics,double> paint;
 public double bounce;public bool chewing,hauling;
}
class Builder:Form {
 readonly Action<Rectangle> place;
 Point anchor;bool drag;string title;
 public Builder(string name,Action<Rectangle> callback){
  place=callback;title=name;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;Bounds=Screen.PrimaryScreen.WorkingArea;
  BackColor=Color.MidnightBlue;Opacity=.45;DoubleBuffered=true;Cursor=Cursors.Cross;
 }
 Rectangle Box(){
  var now=PointToClient(Cursor.Position);
  int w=drag?Math.Max(78,Math.Min(206,Math.Abs(now.X-anchor.X))):190;
  int h=drag?Math.Max(54,Math.Min(106,Math.Abs(now.Y-anchor.Y))):96;
  int x=drag?anchor.X+(now.X<anchor.X?-w:0):now.X-w/2;
  int y=drag?anchor.Y+(now.Y<anchor.Y?-h:0):now.Y-h/2;
  return new Rectangle(Math.Max(115-w/2,Math.Min(Width-115-w/2,x)),Math.Max(66-h/2,Math.Min(Height-66-h/2,y)),w,h);
 }
 protected override void OnMouseMove(MouseEventArgs e){if(drag||e.Button==MouseButtons.None)Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){if(e.Button!=MouseButtons.Left){Close();return;}anchor=e.Location;drag=true;Capture=true;}
 protected override void OnMouseUp(MouseEventArgs e){
  if(!drag)return;
  if(Math.Abs(e.X-anchor.X)+Math.Abs(e.Y-anchor.Y)<8)drag=false;
  Rectangle r=RectangleToScreen(Box());Close();place(r);
 }
 protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;var r=Box();g.FillRectangle(Brushes.Turquoise,r);g.DrawRectangle(Pens.White,r);
  using(var f=new Font("Microsoft YaHei UI",15,FontStyle.Bold))
   g.DrawString(title+"    单击放置 / 拖动框选    右键或 Esc 取消",f,Brushes.White,30,25);
 }
}
class Patch {
 public List<Point> sketch;
 public Blueprint spec;
 public Pet tile=new Pet{lake=true};
 public Dictionary<int,Point> previous=new Dictionary<int,Point>();
 public Patch(Blueprint b){
  spec=b;tile.point=new Point(b.x,b.y);tile.farm=b.kind==Craft.Field;tile.growth=b.growth;tile.stage=(int)(b.growth/15);
  tile.Reshape(new Random(b.seed));
  for(int i=0;i<20;i++){var v=tile.edge[i];tile.edge[i]=new PointF(v.X*b.w/204f,v.Y*b.h/104f);}
  tile.paint=Draw;
 }
 public void Trace(Pet p){
  int x=p.point.X-spec.x,y=p.point.Y+12-spec.y;
  Point last;var at=new Point(x,y);
  if(Math.Abs(x)>spec.w/2-5||Math.Abs(y)>spec.h/2-5||p.gesture!=Gesture.None||p.perched||p.flying||p.held||p.recycled||p.playing||p.island!=null){previous.Remove(p.index);return;}
  if(!previous.TryGetValue(p.index,out last)){previous[p.index]=at;return;}
  double d=Math.Sqrt((x-last.X)*(x-last.X)+(y-last.Y)*(y-last.Y));
  if(d<3)return;previous[p.index]=at;if(d>25)return;
  var dots=spec.dots;
  dots.Add(last.X);dots.Add(last.Y);dots.Add(x);dots.Add(y);dots.Add(p.mind.dye);
  if(dots.Count>2500)dots.RemoveRange(0,250);
 }
 void Draw(Graphics g,double t){
  var b=spec;
  if(b.kind==Craft.Paper){
   g.DrawImage(Pet.Spring("Paper"),-b.w/2,-b.h/2,b.w,b.h);
   var dots=b.dots;
   using(var pen=new Pen(Color.Black,6){StartCap=LineCap.Round,EndCap=LineCap.Round})
    for(int i=0;i+4<dots.Count;i+=5){pen.Color=Color.FromArgb(185,Pet.Colors[dots[i+4]]);g.DrawLine(pen,dots[i],dots[i+1],dots[i+2],dots[i+3]);}
   if(sketch!=null&&sketch.Count>1)using(var pen=new Pen(Pet.Colors[0],4){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
     g.DrawLines(pen,sketch.ToArray());
   return;
  }
  var state=g.Save();
  if(b.done<1){
   using(var path=Plan())using(var pen=new Pen(Color.White,2){DashStyle=DashStyle.Dash})g.DrawPath(pen,path);
   for(int i=-1;i<=1;i+=2){g.FillRectangle(Brushes.SaddleBrown,i*(b.w/2-6),0,4,17);g.FillRectangle(Brushes.Coral,i*(b.w/2-6),0,12,6);}
   g.SetClip(new Rectangle(-110,b.h/2-(int)(b.h*b.done),220,128));
  }
  if(b.kind==Craft.Monument){
   int size=Math.Min(b.h,b.w);
   g.DrawImage(Pet.Spring("Monument"),-size/2,-size/2,size,size);
   if(b.done>=1){float y=-25+(float)Math.Sin(t*3)*3;g.DrawLine(Pens.Gold,20,y-6,20,y+6);g.DrawLine(Pens.Gold,14,y,26,y);}
  }else tile.Water(g,t);
  g.Restore(state);
  if(b.done<1){g.FillRectangle(Brushes.MidnightBlue,-31,54,62,5);g.FillRectangle(Brushes.Gold,-30,55,(int)(60*b.done),3);}
 }
 GraphicsPath Plan(){if(spec.kind!=Craft.Monument)return tile.Border();var p=new GraphicsPath();p.AddRectangle(new Rectangle(-35,-43,70,82));return p;}
}
class WorkOrder {
 public bool earth;
 public Craft kind;
 public Patch build;
 public Point start,end;
 public Site site;
 public Bitmap image;
 public string letter;
 public double age,progress,notice;
 public int phase,stroke;
 public List<Pet> team=new List<Pet>();
 public List<Point> seats=new List<Point>();
}
partial class World {
 readonly List<Patch> patches=new List<Patch>();
 readonly List<WorkOrder> orders=new List<WorkOrder>();
 readonly Pet actionLayer=new Pet{particle=3};
 readonly Pet noteLayer=new Pet{lake=true};
 readonly List<Point> writing=new List<Point>();
 double fadeAt,nextNatural=38;
 WorkOrder work;
 Builder planner;
 static readonly string[] tasksInk={"挖水池","开垦田地","铺纸","建鼠标神像","咬碎文件","合力搬运","拼字母","想让你看看它"};
 void SetupWorks(ToolStripMenuItem plan){
  plan.DropDownItems.Add("地形画笔 · 水池",null,(s,e)=>OpenBrush(1)).Name="water";
  plan.DropDownItems.Add("地形画笔 · 田地",null,(s,e)=>OpenBrush(2)).Name="plant";
  plan.DropDownItems.Add("橡皮擦",null,(s,e)=>OpenBrush(0)).Name="eraser";
  foreach(var k in new[]{Craft.Paper,Craft.Monument}){
   var kind=k;plan.DropDownItems.Add(kind==Craft.Paper?"铺纸 · 按住 Shift 在纸上教暗号":tasksInk[(int)kind]+"…",null,(s,e)=>PlanCraft(kind)).Name=kind==Craft.Paper?"paper":"statue";
  }
  plan.DropDownItems.Add(new ToolStripSeparator());
  plan.DropDownItems.Add("撤销最后一次放置",null,(s,e)=>{if(patches.Count>0)RemovePatch(patches.Last());}).Name="undo";
  plan.DropDownItems.Add("擦净纸张",null,(s,e)=>{foreach(var z in patches){CancelLesson(z);z.spec.dots.Clear();z.tile.win.RefreshInk();}}).Name="wipe";
  plan.DropDownItems.Add(new ToolStripSeparator());
  plan.DropDownItems.Add("墨灵搬运 · 拖一个桌面图标",null,(s,e)=>PickIcon()).Name="move";
  foreach(var k in new[]{Craft.Letters,Craft.Hello}){
   var kind=k;groupMenu.DropDownItems.Add(kind==Craft.Letters?"排队拼字母":"招手和写字",null,(s,e)=>{Finish(clock.Elapsed.TotalSeconds);Request(kind);});
  }
  if(testing)return;
  actionLayer.paint=DrawAction;noteLayer.paint=DrawWord;
  foreach(var b in city.plots.ToArray())if(b.kind>Craft.Field)AddPatch(b);
 }
 void PlanCraft(Craft kind){
  if(planner!=null&&!planner.IsDisposed)return;
  planner=new Builder(tasksInk[(int)kind],r=>Place(kind,r));planner.Show();planner.Activate();
 }
 void RemovePatch(Patch z){
  CancelLesson(z);
  if(work!=null&&work.build==z)StopWork();
  orders.RemoveAll(o=>o.build==z);
  foreach(var p in pets)if(p.extra==z.tile){p.extra=null;p.job=-1;}
  city.plots.Remove(z.spec);patches.Remove(z);z.tile.win.Dispose();Save();
 }
 void AddPatch(Blueprint b){
  var z=new Patch(b);patches.Add(z);if(b.kind==Craft.Paper)WirePaper(z);
  if(b.done<1)orders.Add(new WorkOrder{kind=b.kind,start=z.tile.point,build=z});
 }
 void Place(Craft kind,Rectangle rect){
  var at=new Point(rect.X+rect.Width/2,rect.Y+rect.Height/2);
  if(patches.Count>=20||patches.Exists(z=>Math.Abs(z.spec.x-at.X)<(z.spec.w+rect.Width)/2&&Math.Abs(z.spec.y-at.Y)<(z.spec.h+rect.Height)/2)){
   if(!testing)tray.ShowBalloonTip(2000,"此处无法放置","请避开已有规划，最多保留 20 处。",ToolTipIcon.Info);return;
  }
  var b=new Blueprint{kind=kind,x=at.X,y=at.Y,w=rect.Width,h=rect.Height,seed=rand.Next(),done=kind==Craft.Paper?1:0};
  city.plots.Add(b);AddPatch(b);Save();
 }
 void Request(Craft kind){
  if(orders.Any(o=>o.kind==kind))return;
  var b=Screen.PrimaryScreen.WorkingArea;
  Point at=new Point(b.Width/2,b.Height/2);
  for(int k=0;k<45;k++){
   var q=new Point(rand.Next(145,b.Width-145),rand.Next(125,b.Height-125));
   if(ponds.Any(z=>Distance(z.point,q)<155)||patches.Any(z=>Distance(z.tile.point,q)<160)||sites.Values.Any(z=>Distance(z.pos,q)<95))continue;
   if(!testing&&(!Sprite.ClearAt(q)||!Sprite.ClearAt(Offset(q,90,50))||!Sprite.ClearAt(Offset(q,-90,-50))))continue;at=q;break;
  }
  if(kind==Craft.Monument){Place(kind,new Rectangle(at.X-48,at.Y-48,96,96));return;}
  orders.Insert(0,new WorkOrder{kind=kind,start=at});
 }

 readonly List<FileSystemWatcher> watchers=new List<FileSystemWatcher>();
 readonly Dictionary<string,DateTime> deleted=new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,Site> sites=new Dictionary<string,Site>(StringComparer.OrdinalIgnoreCase);
 Point dragOrigin;bool dragDown;string binItem;double droppedAt=-50;
 FileSystemWatcher ObserveFolder(string path){
  var fs=new FileSystemWatcher(path){NotifyFilter=NotifyFilters.FileName};
  fs.Deleted+=(s,e)=>{lock(deleted){if(deleted.Count>1024)deleted.Clear();deleted[e.FullPath]=DateTime.UtcNow;}};
  return fs;
 }
 void WatchFiles(){
  foreach(var folder in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.CommonDesktopDirectory}){
   string path=Environment.GetFolderPath(folder);
   if(!Directory.Exists(path)||watchers.Any(x=>x.Path==path))continue;
   try{
    var fs=ObserveFolder(path);

    watchers.Add(fs);fs.EnableRaisingEvents=true;
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
 void TrackDrag(Point mouse,bool down,double t){
  if(down&&!dragDown)dragOrigin=mouse;
  if(!down&&dragDown&&bin!=null&&Distance(dragOrigin,mouse)>7&&Distance(mouse,bin.pos)<Math.Max(65,Desktop.size*1.2)){
   droppedAt=t;var item=sites.Values.OrderBy(a=>Distance(a.pos,dragOrigin)).FirstOrDefault();
   binItem=item!=null&&Distance(item.pos,dragOrigin)<Desktop.size?item.id:null;
  }
  dragDown=down;
 }
 void Changes(List<Site> all,double t){
  var next=new Dictionary<string,Site>(StringComparer.OrdinalIgnoreCase);
  foreach(var s in all)if(!s.bin)next[s.id]=s;
  lock(deleted){
   foreach(var s in sites.Values){
    Site to;DateTime stamp;
    if(!next.TryGetValue(s.id,out to)){
     if(!s.home&&deleted.TryGetValue(s.id,out stamp)&&(DateTime.UtcNow-stamp).TotalSeconds<8&&t-droppedAt>3.8&&!(s.id==binItem&&t-droppedAt<60)&&orders.Count<100){
      orders.Insert(0,new WorkOrder{kind=Craft.Feast,start=s.pos,site=s,image=s.picture});
     }
     deleted.Remove(s.id);if(s.id==binItem)binItem=null;
    }
   }
   foreach(var key in deleted.Where(a=>(DateTime.UtcNow-a.Value).TotalSeconds>8).Select(a=>a.Key).ToArray())deleted.Remove(key);
  }
  orders.RemoveAll(o=>o.kind==Craft.Carry&&!next.ContainsKey(o.site.id));
  if(work!=null&&work.kind==Craft.Carry&&!next.ContainsKey(work.site.id))StopWork();
  sites=next;
 }
 void CancelCrew(){
  var o=work;
  if(o.earth)orders.Add(new WorkOrder{kind=o.kind,earth=true,start=o.start});
  if(o.build!=null)orders.Add(new WorkOrder{kind=o.kind,build=o.build,start=o.start});
  StopWork();
 }
 void StopWork(){
  foreach(var p in work.team){p.busy=p.interrupt=p.chewing=p.hauling=false;p.bounce=0;p.speak=0;}
  if(carrier!=null){carrier.Dispose();carrier=null;}
  actionLayer.win.Hide();work=null;
 }
 static Point Offset(Point q,int x,int y){return new Point(q.X+x,q.Y+y);}
 static Point LimitPoint(Point p,int dx,int dy){
  var r=Screen.PrimaryScreen.WorkingArea;
  return new Point(Math.Max(dx,Math.Min(r.Right-dx,p.X)),Math.Max(dy,Math.Min(r.Bottom-dy,p.Y)));
 }
 void StartWork(double t){
  var o=orders[0];bool sign=o.kind==Craft.Letters;
  var pool=pets.Where(p=>!p.busy&&!p.held&&p!=pressed&&p.placed&&!p.invited&&!p.flying&&!p.recycled&&!p.playing&&p.island==null&&p.eatEnd<=t&&p.job!=5&&p.runEnd<=t)
   .OrderBy(p=>(p.mode==0?1800:0)+(o.kind==Craft.Hello&&!p.win.Exposed?2200:0)+Distance(o.start,p.point)).ToList();
  int count=o.kind==Craft.Hello?1:sign?7:o.kind==Craft.Carry?2:3;
  if(pool.Count<(sign?5:Math.Min(count,2)))return;
  count=Math.Min(count,pool.Count);
  orders.RemoveAt(0);work=o;o.team=pool.Take(count).ToList();
  if(o.kind==Craft.Hello&&pool[0].win.Exposed){
   var here=LimitPoint(pool[0].point,130,85);
   if(Sprite.ClearAt(Offset(here,-95,-50))&&Sprite.ClearAt(Offset(here,95,50)))o.start=here;
  }
  if(sign){
   o.letter=count<7?"I":new[]{"H","L","V","T"}[rand.Next(4)];
   int[] xy=o.letter=="I"?new[]{0,-2,0,-1,0,0,0,1,0,2}:
    o.letter=="H"?new[]{-1,-1,-1,0,-1,1,0,0,1,-1,1,0,1,1}:
    o.letter=="L"?new[]{-1,-2,-1,-1,-1,0,-1,1,0,1,1,1,2,1}:
    o.letter=="T"?new[]{-2,-1,-1,-1,0,-1,1,-1,2,-1,0,0,0,1}:
    new[]{-3,-1,-2,0,-1,1,0,2,1,1,2,0,3,-1};
   count=xy.Length/2;o.team=pool.Take(count).ToList();
   for(int i=0;i<count;i++)o.seats.Add(Offset(o.start,xy[2*i]*36,xy[2*i+1]*32));
  }
  for(int i=0;i<count;i++){
   var p=o.team[i];p.busy=p.interrupt=true;p.friend=null;p.dancing=false;p.trialEnd=0;
   if(sign)continue;
   double a=i*Math.PI*2/count;
   int rx=o.build==null?(o.kind==Craft.Carry?21:32):o.build.spec.w/2,ry=o.build==null?26:o.build.spec.h/2;
   o.seats.Add(o.kind==Craft.Hello?o.start:LimitPoint(Offset(o.start,(int)(rx*Math.Cos(a)),(int)(ry*Math.Sin(a))+(o.kind==Craft.Carry?20:10)),21,30));
  }
 }
 static readonly Point[] hi={new Point(-56,-26),new Point(-56,24),new Point(-56,0),new Point(-13,0),new Point(-13,-26),new Point(-13,24),Point.Empty,new Point(16,-26),new Point(54,-26),new Point(35,-26),new Point(35,24),new Point(16,24),new Point(54,24)};
 void Crew(double t,double dt,Point mouse,bool desk){
  if(paused)return;
  if(work==null){
   if(t>=nextNatural&&party<0&&orders.Count==0&&desk){
    nextNatural=t+rand.Next(100,160);
    Request(t>120&&!patches.Exists(z=>z.spec.kind==Craft.Monument)&&familiarity>=30?Craft.Monument:rand.Next(2)==0?Craft.Hello:Craft.Letters);
   }
   if(orders.Count>0)StartWork(t);if(work==null)return;
  }
  var o=work;o.age+=dt;
  if(o.team.Any(p=>p.held||p.playing||p.recycled||p.flying)||o.age>100){
   CancelCrew();return;
  }
  bool arrived=true;
  for(int i=0;i<o.team.Count;i++){
   var p=o.team[i];p.interrupt=true;p.shape=0;p.mode=1;p.scale=1;p.bath=p.fish=p.tending=p.meeting=false;p.poolTarget=Point.Empty;
   p.activity=tasksInk[(int)o.kind];p.focus=o.start;p.bounce=0;
   if(p==pressed){arrived=false;continue;}
   p.point=p.target=o.seats[i];
   p.hauling=o.kind==Craft.Carry&&o.phase==1;
   p.chewing=o.kind==Craft.Feast&&o.progress>0&&o.phase==0;
   if(p.chewing){
    double lunge=.28*Math.Max(0,Math.Sin(9*t+i*2));
    p.point=Offset(p.target,(int)((o.start.X-p.target.X)*lunge),(int)((o.start.Y-p.target.Y)*lunge));}
   Walk(p,dt);
   if(!p.chewing&&Distance(p.point,p.target)>3)arrived=false;
  }
  var first=o.team[0];
  if(o.kind==Craft.Carry&&o.phase==1){
   Point center=Offset(new Point((first.point.X+o.team[1].point.X)/2,(first.point.Y+o.team[1].point.Y)/2),0,-20);
   if(!CarryStep(o,arrived?o.end:center,t,arrived)){StopWork();return;}
  }else actionLayer.point=o.start;
  if(!arrived)return;
  o.progress+=dt;
  if(o.earth){
   foreach(var p in o.team)p.bounce=4*Math.Abs(Math.Sin(t*5+p.index));
   if(o.progress>=9){
    for(int i=0;i<land.cells.Length;i++)if(land.cells[i]>10&&(land.cells[i]==11)==(o.kind==Craft.Pond))land.cells[i]-=10;
    Event(first,o.kind==Craft.Pond?"挖好了水池":"完成了开垦",4,20);
    StopWork();Rebuild();Save();}
   return;
  }
  if(o.build!=null){
   var b=o.build.spec;b.done=Math.Min(1,b.done+dt/(o.kind==Craft.Monument?19:13));
   foreach(var p in o.team)p.bounce=4*Math.Abs(Math.Sin(t*5+p.index));
   if(b.done<1)return;
   string note="建成了"+(o.kind==Craft.Monument?"鼠标神像":o.kind==Craft.Field?"新田地":"新水池");
   Record(first.index+1+" 号和同伴"+note+"。");Event(first,note,4,25);
   foreach(var p in o.team){p.mind.pride=0;p.joy=t+6;}
   StopWork();return;
  }
  if(o.kind==Craft.Carry){
   if(o.phase==0){
    o.phase=1;o.progress=0;
    for(int j=0;j<2;j++)o.seats[j]=LimitPoint(Offset(o.end,j==0?21:-21,20),21,30);
   }else if(o.progress>.35){foreach(var p in o.team)p.joy=t+4;StopWork();}
  }else if(o.kind==Craft.Feast){
   foreach(var p in o.team){
    p.bounce=5*Math.Abs(Math.Sin(t*7+p.index));
    if(o.progress<.45){p.speak=t+.2;p.bubble="✦";}
   }
   if(o.progress>=2.4&&o.phase==0){
    o.phase=1;
    foreach(var p in o.team){
     p.biteFrom=new Point(o.start.X-p.point.X,o.start.Y-p.point.Y);p.eatEnd=t+Pet.Swallow;p.bites++;p.joy=t+8;Remember(p,"分吃了文件碎片");
    }
    Event(first,"与同伴分吃了文件碎片",0,18);
   }
   if(o.progress>3.3)StopWork();
  }else if(o.kind==Craft.Letters){
   foreach(var p in o.team)p.activity="拼出 "+o.letter;
   if(o.progress>10){Record(o.team.Count+" 只墨灵拼出了字母 "+o.letter+"。");StopWork();}
  }else if(o.phase==0){
   first.bounce=14*Math.Abs(Math.Sin(t*5));first.speak=t+.25;first.bubble="!";
   if(desk&&Distance(mouse,first.point)<85)o.notice+=dt;else o.notice=0;
   if(o.notice>.6||first.patUntil>t){
    o.phase=1;o.progress=0;writing.Clear();noteLayer.point=o.start;fadeAt=t+40;
    o.seats[0]=Offset(o.start,hi[0].X,hi[0].Y-12);
   }else if(o.progress>24)StopWork();
  }else{
   writing.Add(hi[o.stroke++]);if(o.stroke==6){writing.Add(Point.Empty);o.stroke++;}
   if(o.stroke>=hi.Length){fadeAt=t+18;Event(first,"发现你在看它，写下 HI",0,20);first.joy=t+5;StopWork();}
   else o.seats[0]=Offset(o.start,hi[o.stroke].X,hi[o.stroke].Y-12);
  }
 }

 void DrawWord(Graphics g,double t){
  using(var outline=new Pen(Color.FromArgb(180,Color.White),8){StartCap=LineCap.Round,EndCap=LineCap.Round})
  using(var ink=new Pen(Pet.Colors[0],5){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   var points=new List<Point>(writing);
   if(work!=null&&work.kind==Craft.Hello&&work.phase==1&&points.Count>0){
    var p=work.team[0];points.Add(new Point(p.point.X-noteLayer.point.X,p.point.Y+12-noteLayer.point.Y));
   }
   foreach(var pen in new[]{outline,ink})for(int i=1;i<points.Count;i++)if(!points[i].IsEmpty&&!points[i-1].IsEmpty)g.DrawLine(pen,points[i-1],points[i]);
  }
 }
 void DrawAction(Graphics g,double t){
  var o=work;if(o==null)return;
  bool chew=o.kind==Craft.Feast;
  if(chew&&o.phase==1)return;
  if(chew&&o.progress>0)g.RotateTransform((float)Math.Sin(t*18)*8);
  var image=o.image;
  for(int i=0;i<16;i++){
   int x=i%4,y=i/4;double a=Math.Atan2(y-1.5,x-1.5);
   double u=chew?Math.Max(0,Math.Min(1,(o.progress-.35-(i*7%16)*.055)/1.15)):0;
   if(u>=1)continue;
   int size=(int)(12-8*u),dx=x*12-24+(int)(Math.Cos(a)*20*u),dy=y*12-24+(int)(Math.Sin(a)*18*u-10*Math.Sin(u*Math.PI));
   if(image!=null)g.DrawImage(image,new Rectangle(dx,dy,size,size),x*image.Width/4,y*image.Height/4,image.Width/4,image.Height/4,GraphicsUnit.Pixel);
   else g.FillRectangle(i%3==0?Brushes.LightSteelBlue:Brushes.WhiteSmoke,dx,dy,size,size);
  }
  if(chew&&o.progress>.35){
   for(int i=0;i<3;i++){
    double a=i*2*Math.PI/3;
    float r=(float)(12+9*Math.Min(1,o.progress/2));
    Pet.Crumb(g,(float)Math.Cos(a)*r,5+(float)Math.Sin(a)*r,3);
    using(var pen=new Pen(Color.FromArgb(37,25,35),2)){
     float x=(float)Math.Cos(a)*25,y=(float)Math.Sin(a)*20+6;
     g.DrawArc(pen,x-6,y-3,12,6,0,180);
    }
   }
  }
 }
 void PaintWorks(double t){
  foreach(var z in patches){
   if(z.spec.kind==Craft.Paper&&!paused)foreach(var p in pets)z.Trace(p);
   z.tile.win.PaintAt(z.tile,t,true);
  }
  if(work!=null&&work.kind==Craft.Feast)actionLayer.win.PaintAt(actionLayer,t,true);else actionLayer.win.Hide();
  if(t<fadeAt&&writing.Count>0)noteLayer.win.PaintAt(noteLayer,t,true);else noteLayer.win.Hide();
 }
 void CleanWorks(bool dispose){
  foreach(var z in patches)if(dispose)z.tile.win.Dispose();else z.tile.win.Hide();
  foreach(var a in new[]{actionLayer,noteLayer})if(dispose)a.win.Dispose();else a.win.Hide();
  if(dispose){foreach(var fs in watchers)fs.Dispose();if(planner!=null&&!planner.IsDisposed)planner.Close();}
 }
}
