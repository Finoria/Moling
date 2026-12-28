using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public sealed class Building {
 internal Building Copy(){var c=(Building)MemberwiseClone();return c;}
 public int kind,clan,x,y,level,loads,visits,author=-1,origin;
 public double started,work,wear,lastUse;
 public bool clearing,upgrade;
 public Point At(){return new Point(x,y);}
 public bool Open(){return level>0&&!clearing&&wear<100;}
 public int Cost(){return kind==1?1:upgrade?3:2;}
}
public partial class Society {
 public bool urban=true;
 public List<Building> town=new List<Building>();
 public int inkStock=5,inkMade=5,spent,returned,demolitions;
 public double produceAt,planAt,serviceAt;
}
public partial class Mind {
 public int trade=-1,projects,shifts;
}
partial class World {
 static readonly string[] districts={"瓶屋街","墨水工厂","羽毛笔学校","便签图书馆","农贸市场","滴管医院","尺子游乐场","笔尖博物馆","研究所","鼠标神殿","天文台","铅笔议会","输墨泵站","纪念碑"};
 static readonly string[] posts={"管家","制墨师","老师","馆员","商贩","医师","游艺师","讲解员","研究员","祭司","观星员","议员","管道工","刻碑师"};
 static readonly string[] benefits={"就近休息，缓解疲劳","定时制墨","师徒同堂，传授技巧","保存和重学技艺","交易在市场碰面，缩短等待","安抚惊吓和悲伤","解闷，给伙伴打气","典藏生平和重要事件","提高试验机会","向鼠标祈愿","观察鼠标出现的规律","促进两岸互信","就近取墨，加快施工","纪念城市的建设者"};
 static Bitmap atlas;
 static Bitmap Atlas(){
  if(atlas==null)using(var stream=typeof(World).Assembly.GetManifestResourceStream("Stationery.png"))
   using(var image=new Bitmap(stream))atlas=new Bitmap(image);
  return atlas;
 }
 static void Facade(Graphics g,int id,float cx,float cy,float size){
  Bitmap sheet=Atlas();int[] cols={0,318,619,926,1254},rows={0,319,630,929,1254};int x=id%4,y=id/4;
  g.DrawImage(sheet,new RectangleF(cx-size/2,cy-size/2,size,size),new RectangleF(cols[x],rows[y],cols[x+1]-cols[x],rows[y+1]-rows[y]),GraphicsUnit.Pixel);
 }
 Building Place(int kind){return !city.urban?null:city.town.Find(b=>b.kind==kind&&b.Open());}
 bool Has(int kind){return Place(kind)!=null;}
 Building project;
 Pet builder;
 bool fetched;
 double checkSite,dispatch,tripStart;
 readonly Dictionary<Building,Pet> street=new Dictionary<Building,Pet>();
 readonly List<Point> avoid=new List<Point>();
 bool ClearLot(Point pt,Building self){
  var a=Area;
  if(pt.X<62||pt.Y<56||pt.X>a.Right-62||pt.Y>a.Bottom-58)return false;
  if(avoid.Any(x=>Math.Abs(x.X-pt.X)<77&&Math.Abs(x.Y-pt.Y)<74))return false;
  if(homes.Any(x=>Math.Abs(x.pos.X-pt.X)<(sandbox?124:85)&&pt.Y>x.pos.Y-84&&pt.Y<x.pos.Y+(sandbox?144:86)))return false;
  if(apps.Any(x=>Distance(x.pos,pt)<90)||patches.Any(x=>Math.Abs(x.spec.x-pt.X)<x.spec.w/2+38&&Math.Abs(x.spec.y-pt.Y)<x.spec.h/2+40))return false;
  if(city.town.Any(x=>x!=self&&Math.Abs(x.x-pt.X)<86&&Math.Abs(x.y-pt.Y)<80))return false;
  for(int x=-36;x<=36;x+=6)for(int y=-30;y<=36;y+=6)if(land.At(pt.X+x,pt.Y+y)>0)return false;
  return true;
 }
 void Plan(){
  var list=city.town;
  if(list.Any(x=>x.level==0||x.clearing||x.upgrade||x.wear>=100))return;
  int k=list.Count%2;
  var people=pets.Where(p=>p.mind.clan==k&&!p.recycled).ToList();
  if(people.Count==0)people=pets.ToList();
  var sponsor=people.OrderByDescending(p=>p.mind.rep+p.mind.traits[7]*.1).First();
  // Shortages, isolation and fear can bring a public service ahead of its turn.
  var scores=new[]{32,82,66,39,51,37,36,28,41,24,27,31,42,12};
  if(workshopDistrict>=0)scores[workshopDistrict]+=16;
  if(FreeFood(k)<3)scores[4]+=25;
  if(people.Any(p=>p.mind.feelings[3]>24||p.mind.feelings[1]>36))scores[5]+=27;
  if(people.Average(p=>p.alone)>90)scores[6]+=19;
  if(homes.Count==0)scores[0]+=39;
  if(familiarity>50)scores[9]+=29;
  if(city.accord<34)scores[11]+=27;
  int what=Enumerable.Range(0,scores.Length).Where(j=>!list.Exists(z=>z.kind==j)).OrderByDescending(j=>scores[j]).DefaultIfEmpty(-1).First();
  var old=list.Where(x=>x.level==1&&x.visits>=6).OrderByDescending(x=>x.visits).FirstOrDefault();
  if(old!=null&&(what<0||list.Count%4==0)){old.upgrade=true;old.work=0;old.loads=0;old.started=city.now;return;}
  if(what<0)return;
  var centre=Door(sponsor);if(what==4)centre=new Point(Area.Width/2,Area.Height/2);
  Point best=Point.Empty;double cost=double.MaxValue;
  var area=Area;
  for(int x=72;x<area.Right-58;x+=22)for(int y=60;y<area.Bottom-54;y+=21){
   var at=new Point(x,y);double d=Distance(at,centre);
   if(d>=cost||!ClearLot(at,null))continue;
   cost=d;best=at;
  }
  if(best.IsEmpty)return;
  var site=new Building{clan=k,x=best.X,y=best.Y,kind=what,started=city.now};
  list.Add(site);
  site.origin=Note(sponsor,null,"规划","选定了"+Shore(k)+"的"+districts[what]+"用地",4,5,0,false).id;
 }
 void StopConstruction(){
  if(builder!=null){builder.carrying=false;ReleaseErrand(builder);}
  project=null;builder=null;fetched=false;
 }
 Point Depot(Pet p){
  var depot=Place(12)??Place(1);
  return depot==null?Door(p):Offset(depot.At(),0,24);
 }
 void TownLife(double t,double dt){
  if(paused||land==null||pets.Length>100)return;
  if(!city.smart||!city.urban){StopConstruction();return;}
  if(city.now>=checkSite){
   checkSite=city.now+4;
   foreach(var b in city.town)if(!ClearLot(b.At(),b))b.clearing=true;
  }
  if(city.now>=city.produceAt){
   var mill=Place(1);
   city.produceAt=city.now+(mill==null?51:26);
   int added=Math.Min(30-city.inkStock,mill==null?1:1+mill.level);
   city.inkStock+=added;city.inkMade+=added;
   if(mill!=null)mill.visits++;
  }
  if(city.now>=city.planAt){
   Plan();city.planAt=city.now+(sandbox?21:75);
  }
  if(city.now>=city.serviceAt){Services(t);city.serviceAt=city.now+8;}
  if(builder!=null&&(builder.held||builder.recycled||builder.island!=null||builder.flying||builder.playing||builder.mind.hunger>86||t-tripStart>80))StopConstruction();
  if(builder==null){
   if(t<dispatch)return;dispatch=t+2;
   var target=city.town.OrderByDescending(x=>x.clearing).FirstOrDefault(x=>x.clearing||x.wear>=100||x.level==0||x.upgrade);
   if(target==null||(!target.clearing&&target.loads<target.Cost()&&city.inkStock==0))return;
   var p=pets.Where(a=>CanGo(a,t)&&!a.Little&&a.mind.hunger<66).OrderBy(a=>Distance(a.point,target.At())-a.mind.traits[7]*2+(a.mind.clan==target.clan?0:130)).FirstOrDefault();
   if(p==null)return;
   builder=p;project=target;tripStart=t;StartErrand(p,0,"前往工地");
  }
  if(builder==pressed)return;
  var site=project;var worker=builder;
  if(!site.clearing&&site.loads<site.Cost()&&!fetched){
   Point from=Depot(worker);worker.activity="去取墨料";
   if(Approach(worker,from,from,dt)){worker.carrying=true;fetched=true;}
   return;
  }
  worker.activity=(site.clearing?"拆除":worker.carrying?"运料到":site.upgrade?"扩建":site.wear>=100?"维修":"搭建")+districts[site.kind];
  if(!Approach(worker,Offset(site.At(),-19,25),site.At(),dt))return;
  if(fetched&&!site.clearing){
   if(city.inkStock<1){StopConstruction();return;}
   city.inkStock--;city.spent++;site.loads++;worker.carrying=fetched=false;
   if(site.loads<site.Cost()&&!Pumping())return;
   if(Pumping()&&site.loads<site.Cost()&&city.inkStock>0){city.inkStock--;city.spent++;site.loads++;Place(12).visits++;}
   if(site.loads<site.Cost())return;
  }
  Rehearse(worker,4,dt);site.work+=dt*(1+Bonus(worker,4))*(Pumping()?1.35:1);worker.bounce=4*Math.Abs(Math.Sin(t*4));
  if(site.work<(site.clearing?4:site.upgrade?13:9))return;
  if(site.clearing){
   city.town.Remove(site);city.demolitions++;
   int salvage=Math.Min(30-city.inkStock,site.loads+(site.level>0?1:0));city.inkStock+=salvage;city.returned+=salvage;
   Note(worker,null,"拆迁","为新地形或图标腾地，拆下"+districts[site.kind]+"，回收 "+salvage+" 份墨料",1,2,site.origin,true);
   RetireFacade(site);
  }else{
   bool repair=site.wear>=100;
   if(!repair)site.level++;site.loads=0;site.work=0;site.upgrade=false;site.wear=0;
   worker.mind.projects++;worker.joy=t+4;Reputation(worker,3);
   if(site.author<0)site.author=worker.index;
   site.origin=Note(worker,null,repair?"修复":site.level==1?"落成":"扩建","完成了"+districts[site.kind]+"的"+(repair?"修复":site.level==1?"建造":"扩建"),0,19,site.origin,true).id;
   if(worker.mind.trade<0)worker.mind.trade=site.kind;
  }
  StopConstruction();
 }
 void Services(double t){
  foreach(var b in city.town){
   if(!b.Open())continue;
   b.wear+=sandbox?.34:.055;
   var guest=pets.Where(p=>!p.held&&!p.recycled&&!p.playing&&p.island==null&&!p.busy&&Distance(p.point,b.At())<76+22*b.level).OrderBy(p=>Distance(p.point,b.At())).FirstOrDefault();
   if(guest==null)continue;
   b.visits++;b.lastUse=city.now;
   if(b.kind==3)ReadShelf(guest);
   if(b.kind==5){guest.mind.feelings[3]=Limit(guest.mind.feelings[3]-11*b.level);guest.mind.feelings[1]=Limit(guest.mind.feelings[1]-9*b.level);guest.cry=Math.Min(guest.cry,t+1);}
   if(b.kind==6){guest.alone=Math.Max(0,guest.alone-14);guest.joy=t+3;guest.mind.bored=Limit(guest.mind.bored-8*b.level);}
   if(b.kind==0)guest.fatigue=Limit(guest.fatigue-6*b.level);
   if(b.kind==11&&guest.delegateMark)city.accord=Limit(city.accord+.3*b.level);
   if(b.kind==13)guest.mind.feelings[4]=Limit(guest.mind.feelings[4]+2);
   if(guest.mind.trade==b.kind)guest.mind.shifts++;
   else if(guest.mind.trade<0&&!guest.King&&!guest.Little&&guest.mind.traits[b.kind%8]>55)guest.mind.trade=b.kind;
  }
 }
 void DrawStreet(Graphics g,Building b,double t){
  var s=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  using(var shade=new SolidBrush(Color.FromArgb(48,47,89,66)))g.FillEllipse(shade,-31,16,62,13);
  float size=b.level>=2?89:78;
  if(b.clearing)g.ScaleTransform(1,(float)Math.Max(.12,1-b.work/4));
  if(b.level==0){
   Facade(g,14,0,-3,65);
   float h=(float)(b.loads*.11+.72*b.work/9);
   var cut=g.Save();g.SetClip(new RectangleF(-45,31-74*h,90,75),CombineMode.Intersect);Facade(g,b.kind,0,-4,size);g.Restore(cut);
  }else{
   if(b.wear>=100)g.RotateTransform(7+(float)Math.Sin(t*3));
   Facade(g,b.kind,0,-4,size);
   Glow(g,b,t,Dusk);
   if(b.wear>=100||b.upgrade)Facade(g,14,22,8,42);
  }
  if(b==project||b.level==0){
   if(project==b&&b.work>0)for(int j=0;j<6;j++){
    float u=(float)((j*.39+t*1.2)%1);
    using(var motes=new SolidBrush(Color.FromArgb((int)((1-u)*235),255,244,199)))g.FillEllipse(motes,(j%2==0?-1:1)*(18+u*14),16-30*u,3+u*3,3+u*3);
   }
   g.FillRectangle(Brushes.Ivory,-24,29,48,5);
   g.FillRectangle(Brushes.Teal,-23,30,(float)(46*Math.Min(1,(b.loads+b.work/9)/(1+b.Cost()))),3);
  }
  g.Restore(s);
 }
 void RetireFacade(Building b){
  Pet image;if(!street.TryGetValue(b,out image))return;
  image.win.Dispose();street.Remove(b);
 }
 void Streets(double t){
  Pipes(t);
  foreach(var b in city.town){
   Pet image;if(!street.TryGetValue(b,out image)){
    var place=b;street[b]=image=new Pet{lake=true,smallLot=true,point=b.At(),paint=(g,time)=>DrawStreet(g,place,time)};
   }
   if(city.urban)image.win.PaintAt(image,t,true);else image.win.Hide();
  }
 }
 void CloseStreets(bool dispose){
  if(dispose)ClearPipe();else foreach(var pipe in conduit)pipe.win.Hide();
  foreach(var image in street.Values)if(dispose)image.win.Dispose();else image.win.Hide();
  if(dispose)street.Clear();
 }
 string TownText(){
  var sb=new System.Text.StringBuilder();
  sb.AppendLine("文具城    可用墨料 "+city.inkStock+"   累计生产 "+city.inkMade+"   投入 "+city.spent+"   回收 "+city.returned);
  if(Has(12))sb.AppendLine(Pumping()?"工厂与泵站连通，管道可追加一份墨料。":"泵站正在等待工厂恢复。");
  sb.AppendLine(builder==null?"工班休息中":builder.Nick+"正在"+builder.activity);
  sb.AppendLine();
  foreach(var b in city.town)sb.AppendLine(districts[b.kind]+"    "+Shore(b.clan)+"    "+(b.clearing?"腾地中":b.upgrade?"扩建中":b.wear>=100?"等待维修":b.level==0?"运料 "+b.loads+"/"+b.Cost():"等级 "+b.level+"    使用 "+b.visits+" 次")+"    "+(b.author<0?"":"建造者 "+pets[b.author].Nick)+"\r\n    "+benefits[b.kind]);
  sb.AppendLine("\r\n未来的街坊    "+string.Join("、",Enumerable.Range(0,districts.Length).Where(x=>!city.town.Any(b=>b.kind==x)).Select(x=>districts[x])));
  return sb.ToString();
 }
}
partial class World {
 static void TownCheck(){
  var w=NewStory(12);
  try{
   for(int j=0;j<500&&!w.fetched;j++)w.StoryStep(.04,absent);
   Verify(w.fetched,"builder arrived at depot");int supply=w.city.inkStock;
   var a=w.builder;var b=w.project;a.held=true;w.TownLife(w.storySecond,.04);a.held=false;
   Verify(!a.busy&&!a.carrying&&supply==w.city.inkStock,"interrupted load");
   for(int j=0;j<2600&&!b.Open();j++)w.StoryStep(.04,absent);
   Verify(b.Open(),"opening");
   w.land.Stamp(b.At(),23,1);
   for(int j=0;j<2600&&w.city.town.Contains(b);j++)w.StoryStep(.04,absent);
   Verify(!w.city.town.Contains(b)&&w.city.returned==1,"land takes priority");
  }finally{w.ExitThreadCore();}
 }
}

// The factory and pump are two ends of the same line. Split the desktop
// drawing into small sections to preserve ordinary windows' occlusion.
partial class World {
 readonly List<Pet> conduit=new List<Pet>();
 Point intake,outlet;
 bool Pumping(){return Has(12)&&Has(1);}
 void ClearPipe(){
  foreach(var p in conduit)p.win.Dispose();
  conduit.Clear();intake=outlet=Point.Empty;
 }
 void Pipe(Graphics g,double t,Point a,Point b){
  float x=a.X,y=a.Y,v=b.X,u=b.Y;
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=new GraphicsPath()){
   path.AddBezier(x,y,(x+v)*.5f,y,(x+v)*.5f,u,v,u);
   using(var line=new Pen(Color.FromArgb(143,93,104,78),8))g.DrawPath(line,path);
   using(var line=new Pen(Color.FromArgb(241,213,160),6))g.DrawPath(line,path);
   using(var line=new Pen(Color.FromArgb(137,111,77),3))g.DrawPath(line,path);
   using(var ink=new Pen(Color.FromArgb(44,91,99),3){DashPattern=new float[]{5,4},DashOffset=-(float)((t*5)%9)})g.DrawPath(ink,path);
   var mid=new PointF((x+v)/2,(y+u)/2);
   g.FillEllipse(Brushes.DarkGoldenrod,mid.X-5,mid.Y-5,10,10);
   g.FillEllipse(Brushes.LemonChiffon,mid.X-3,mid.Y-3,6,6);
  }
  g.Restore(state);
 }
 void Pipes(double t){
  if(!Pumping()){if(conduit.Count>0)ClearPipe();return;}
  var a=Offset(Place(1).At(),0,18);var b=Offset(Place(12).At(),0,18);
  if(intake!=a||outlet!=b){
   ClearPipe();intake=a;outlet=b;
   int n=1+Math.Max(Math.Abs(a.X-b.X)/126,Math.Abs(a.Y-b.Y)/70);
   for(int i=0;i<n;i++){
    var from=new Point(a.X+(b.X-a.X)*i/n,a.Y+(b.Y-a.Y)*i/n);
    var to=new Point(a.X+(b.X-a.X)*(i+1)/n,a.Y+(b.Y-a.Y)*(i+1)/n);
    var centre=new Point((from.X+to.X)/2,(from.Y+to.Y)/2);
    if(avoid.Any(pt=>Distance(centre,pt)<70))continue;
    var c=Offset(from,-centre.X,-centre.Y);var d=Offset(to,-centre.X,-centre.Y);
    conduit.Add(new Pet{point=centre,lake=true,paint=(g,now)=>Pipe(g,now,c,d)});
   }
  }
  foreach(var p in conduit)p.win.PaintAt(p,t,true);
 }
}
