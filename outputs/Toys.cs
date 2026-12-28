using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

public partial class Society {
 public bool inviteByWave=true,playByThemselves=true;
}
public partial class Mind {
 // Bit set per toy. A shared game records just the outcome, never the mouse trace.
 public int toys,wear,toyWins,ballRecord;
 public string ToysOwned(){
  var names=Enumerable.Range(0,Plaything.Names.Length).Where(i=>(toys&(1<<i))!=0).Select(i=>Plaything.Treasures[i]);
  return string.Join("、",names.ToArray());
 }
}
partial class Pet {
 public bool inCup,quickPaint,bubbleRide;
 public int showToken,photoPin;
 public bool posing;
 public int ChosenPin(double t){
  if(mind!=null&&mind.wear==0&&useToys&&lentFlower>t)return 3;
  int item=mind==null?photoPin:mind.wear>0?mind.wear:tokenUntil>t?showToken:0;
  return item>0&&item<=6&&(mind==null||(mind.toys&(1<<(item-1)))!=0)?item:0;
 }
 public double tokenUntil;
 public void Souvenir(Graphics g,double t){
  if(King||held||flying||shape!=0||mode==0||perched||gesture!=Gesture.None&&!posing||seated>=0||shamUntil>t||
     patUntil>t||loveUntil>t||scared>t||hugEnd>t||mood==Mood.气鼓鼓||immersed>.45||talkEnd>t)return;
  int item=ChosenPin(t);
  if(item==0)return;
  var save=g.Save();
  g.TranslateTransform(-8,(FullLook?-17.8f:-11.5f)+(float)Math.Sin(4*t+index)*.5f);
  g.RotateTransform(-16+(float)Math.Sin(t*3+index)*7);
  g.ScaleTransform(.67f,.67f);
  LittleArt.Token(g,item-1,t);
  g.Restore(save);
 }
}

// A short, horizontal back-and-forth in a small patch of empty desktop.
// Hold extrema and a direction only. Discontinuous input starts a fresh wave.
sealed class Invitation {
 Point start,last,turn;
 int direction,strokes;
 double born,stamp;
 public void Reset(){direction=strokes=0;stamp=-100;}
 public bool Read(Point at,double now,bool allow){
  if(!allow){Reset();return false;}
  if(stamp==0||now-stamp>.24||now<stamp||direction!=0&&now-born>1.65||Math.Abs(at.Y-start.Y)>33||Math.Abs(at.X-start.X)>133||Math.Abs(last.X-at.X)>106){
   start=last=turn=at;born=stamp=now;direction=strokes=0;return false;
  }
  stamp=now;last=at;
  int dx=at.X-turn.X;
  if(direction==0){
   if(Math.Abs(dx)>=33){born=now;direction=Math.Sign(dx);strokes=1;turn=at;}
  }else if(dx*direction>=0)turn=at;
  else if(-dx*direction>=52){
   direction=-direction;strokes++;turn=at;
   if(strokes>=4){Reset();return true;}
  }
  return false;
 }
}
enum ToyKind { Monitor,Ball,Flower,Cups,Firefly,Bubble,Hatch }
abstract class Plaything {
 public static readonly string[] Names={"它在养你","再顶一下","一口春风","躲猫猫","装一罐星星","泡泡旅行"};
 public static readonly string[] Treasures={"光标发夹","彩球别针","小雏菊","折纸船","萤火灯","水泡冠"};
 public static readonly string[] Prompts={"把光标移进小电脑，碰两颗墨果","把鼠标尖送到球的下方，往上托三次","在绒球上来回拂动，吹出一片花田",
  "记住它钻进了哪只纸杯，停在杯子上揭晓","让光点跟着你飞，再把它们带回瓶子","在泡泡圈里停一下，带着泡泡去碰星星"};
 public static readonly string[] Memories={"在小电脑里养了一只光标，今天它肯吃两颗果子了","和你把一颗小彩球顶得好高","借你吹来的风，种出了一片会摇头的花",
  "躲进纸杯，换了好多次位置还是被你找到了","一起装了一瓶星光，刚想留住，它们却飞成了一颗心","坐上你牵的泡泡，碰到了天上的星星"};
 public static Plaything New(ToyKind kind,int seed){
  switch(kind){
   case ToyKind.Monitor:return new PetComputer();
   case ToyKind.Ball:return new BeachBall();
   case ToyKind.Flower:return new Dandelion();
   case ToyKind.Cups:return new PaperCups(seed);
   case ToyKind.Firefly:return new Fireflies();
   case ToyKind.Bubble:return new SoapBubble();
   case ToyKind.Hatch:return new LittleHatch();
   default:throw new ArgumentOutOfRangeException("kind");
  }
 }
 public readonly ToyKind kind;
 public double time,solvedAt=-1;
 public bool Won{get{return solvedAt>=0;}}
 public double Since{get{return Won?time-solvedAt:0;}}
 public virtual bool Done{get{return Won?Since>4.4:time>26;}}
 public virtual int Score{get{return 0;}}
 public Point[] seat={new Point(-74,33),new Point(75,33)};
 public Gesture[] pose={Gesture.Watch,Gesture.Watch};
 public bool hide,hasFriend;
 public Point focus;
 public string hint;
 protected bool here,wasHere;
 protected Point mouse,previous;
 protected Plaything(ToyKind id){kind=id;hint=id==ToyKind.Hatch?"星星醒了":Prompts[(int)id];}
 public void Tick(double dt,Point local,bool present){
  if(dt<=0)return;
  // Interpolate short sweeps, never a move across a missing or occluded window.
  bool input=present&&Math.Abs(local.X)<=115&&Math.Abs(local.Y)<=70;
  bool joined=here&&input&&dt<.16;
  var a=joined?mouse:local;
  int count=Math.Max(1,Math.Min(16,(int)Math.Ceiling(dt/.013)));
  for(int i=1;i<=count;i++){
   wasHere=joined||i>1&&input;
   here=input;previous=wasHere?mouse:local;
   mouse=new Point(a.X+(local.X-a.X)*i/count,a.Y+(local.Y-a.Y)*i/count);
   time+=dt/count;
   Advance(dt/count);
  }
 }
 protected abstract void Advance(double dt);
 public abstract void Draw(Graphics g);
 protected void Win(string text){
  if(Won)return;
  solvedAt=time;hint=text;
 }
 protected void Look(double x,double y){focus=At(x,y);}
 protected static Point At(double x,double y){return new Point((int)Math.Round(x),(int)Math.Round(y));}
 protected static double Clamp(double v,double lo,double hi){return Math.Max(lo,Math.Min(hi,v));}
 protected static double Smooth(double x){x=Clamp(x,0,1);return x*x*(3-2*x);}
 protected static double Len(double x,double y){return Math.Sqrt(x*x+y*y);}
 protected double Near(double x,double y){return here?Len(mouse.X-x,mouse.Y-y):1000;}
 protected static float Sin(double t){return (float)Math.Sin(t);}
 protected static float Cos(double t){return (float)Math.Cos(t);}
 protected void Cheer(){
  pose[0]=Gesture.Grin;pose[1]=Gesture.Wave;
 }
 public void Paint(Graphics g){
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;Draw(g);
  if(Won&&Since<1.7)LittleArt.Burst(g,0,-5,(float)(Since/1.7),77);
  g.Restore(state);
 }
}
partial class World {
 readonly Invitation waveToPlay=new Invitation();
 readonly Pet toyTile=new Pet{lake=true,quickPaint=true};
 Plaything toy;
 int queuedToy=-1,rotationToy,seasonTurn;
 double requestEnd,nextPlay,nextSolo=94,tryToys,unclearSince=-1;
 bool manualToy;
 ToyRoom toyRoom;
 void CloseToy(){
  toyTile.win.Hide();toyTile.paint=null;toy=null;unclearSince=-1;
  if(moment!=null)foreach(var a in moment.cast){a.inCup=a.bubbleRide=false;a.nextPaint=0;}
 }
 void QueueToy(int id,double t,bool manual){
  if(manual){
   if(moment!=null&&moment.kind!=Incident.Sign)EndScene(t);
   askFruit=askPhoto=false;
  }
  queuedToy=id;requestEnd=t+(manual?35:6);manualToy=manual;tryToys=0;
  nextMoment=t;stillSince=t;
 }
 void StartToy(ToyKind id,double t,Point center,Pet[] cast,int seed){
  StartScene(Incident.Toy,t,center,cast);
  toy=Plaything.New(id,seed);toy.hasFriend=cast.Length>1;
  if(id==ToyKind.Ball){
   var ball=(BeachBall)toy;
   ball.leadTop=9+11*(1-cast[0].Growth(DateTime.UtcNow.Ticks));
   if(cast.Length>1)ball.friendTop=9+11*(1-cast[1].Growth(DateTime.UtcNow.Ticks));
  }
  toyTile.point=center;toyTile.paint=(g,now)=>{
   if(moment==null||toy==null)return;
   if(moment.phase!=0){toy.Paint(g);return;}
   for(int i=0;i<3;i++){
    float y=(float)(-3*Math.Sin(now*5+i*1.5));
    LittleArt.Dot(g,LittleArt.milk,i*9-9,y,3.8f);
    LittleArt.Dot(g,LittleArt.ink,i*9-9,y,2.6f);
   }
  };
  toyTile.win.RefreshInk();nextPlay=t+45;nextSolo=t+188+rand.Next(88);
  waveToPlay.Reset();queuedToy=-1;
 }
 bool ToyPatch(Point center,bool checkIcons){
  var r=new Rectangle(center.X-109,center.Y-62,219,125);
  if(!Area.Contains(r)||checkIcons&&!ClearBox(r))return false;
  for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
   var p=Offset(center,x*103,y*57);
   if(!testing&&!Sprite.ClearAt(p))return false;
   if(checkIcons&&land!=null&&land.At(p.X,p.Y)>0)return false;
  }
  return true;
 }
 bool PickPlaySite(Point near,out Point where){
  var c=SafePoint(near,Area,114);
  for(int i=0;i<17;i++){
   int radius=i==0?0:i<=8?126:229;
   var test=SafePoint(Offset(c,(int)(radius*Math.Cos(i*Math.PI/4)),(int)(radius*.7*Math.Sin(i*Math.PI/4))),Area,114);
   if(!ToyPatch(test,true))continue;
   where=test;return true;
  }
  where=near;return false;
 }
 int SuggestToy(){
  if(seasonTurn++%4==1){
   int h=DateTime.Now.Hour;
   return h>=19||h<6?4:weather==5?2:weather==1||weather==4?5:1;
  }
  return rotationToy++%6;
 }
 bool ReadyToPlay(double t,Point cursor,bool desk){
  bool idle=desk&&!hidden&&!paused&&!Editing&&paper==null&&lesson==null&&held==null&&pressed==null&&porter==null&&!observe&&
            !tracingBox&&Control.MouseButtons==MouseButtons.None&&!Shifted&&cardUntil<t;
  bool wave=waveToPlay.Read(cursor,t,idle&&city.inviteByWave&&queuedToy<0&&t>=nextPlay&&
   !askPhoto&&!askFruit&&(moment==null||moment.kind==Incident.Hello||moment.kind==Incident.Touch||moment.kind==Incident.Rub)&&
   !avoid.Any(x=>Near(x,cursor)));
  if(wave){
   if(moment!=null)EndScene(t);
   QueueToy(SuggestToy(),t,false);
  }
  if(queuedToy>=0&&(askPhoto||askFruit))queuedToy=-1;
  if(queuedToy>=0&&t>requestEnd){
   queuedToy=-1;
   if(manualToy&&!testing&&!hidden)tray.ShowBalloonTip(2400,"玩具收起来了","等墨灵有空，在主屏空白处停一会儿再试。",ToolTipIcon.Info);
  }
  bool called=queuedToy>=0;
  if(!idle||moment!=null||t<tryToys)return called;
  if(!called&&(!city.playByThemselves||t<nextSolo||t<nextMoment||askPhoto||askFruit||party>=0||work!=null))return false;
  if(called&&t-stillSince<(manualToy?.48:.15))return true;
  tryToys=t+(called?.48:7);
  var free=pets.Where(a=>FreePet(a,t)&&!indoors.Contains(a)&&a.hugEnd<t).ToArray();
  if(free.Length==0)return called;
  var spot=called?cursor:free.OrderBy(q=>q.mind.visitStamp).First().point;
  Point at;if(!PickPlaySite(spot,out at))return called;
  if(!called&&Distance(at,cursor)>570)return false;
  int index=called?queuedToy:SuggestToy();
  var ordered=free.OrderBy(q=>Distance(at,q.point)+(!called&&q.index%6==index?-155:0)-((q.mind.toys&(1<<index))!=0?30:0)).ToArray();
  var lead=ordered[0];
  if(!called&&Distance(at,lead.point)>365)return false;
  var actor=ordered.Skip(1).Where(a=>Distance(at,a.point)<460).OrderByDescending(a=>lead.mind.Preference(a.index)+(a.Little?7:0)).FirstOrDefault();
  if(index==(int)ToyKind.Bubble&&actor!=null&&actor.Little&&!lead.Little){var tmp=actor;actor=lead;lead=tmp;}
  StartToy((ToyKind)index,t,at,actor==null?new[]{lead}:new[]{lead,actor},rand.Next());
  return true;
 }
 void RewardPlay(SmallScene s,double t){
  if(s.answered){
   if(toy.kind==ToyKind.Ball)foreach(var p in s.cast)p.mind.ballRecord=Math.Max(p.mind.ballRecord,toy.Score);
   return;
  }
  s.answered=true;int k=(int)toy.kind;
  if(toy.kind==ToyKind.Hatch){NewFriend(s,t);return;}
  foreach(var a in s.cast){
   a.joy=t+6;a.loveUntil=t+1.6;
   var m=a.mind;m.toys|=1<<k;m.toyWins=Math.Min(1000000,m.toyWins+1);
   if(k==1)m.ballRecord=Math.Max(m.ballRecord,toy.Score);
   a.showToken=k+1;a.tokenUntil=t+56;
  }
  Pet pal=s.cast.Length>1?s.cast[1]:null;
  if(pal!=null){Change(s.lead,pal,2,1,1);Change(pal,s.lead,2,1,1);}
  Note(s.lead,pal,"玩具",Plaything.Memories[k],0,14,0,true);Lucky(FindReason.Game,s.lead);
 }
 void PlayWithToy(SmallScene s,double t,double dt,Point mouse,bool desk){
  if(toy==null||hidden||Editing||porter!=null||paper!=null){EndScene(t);return;}
  if(!testing&&(!ToyPatch(s.at,false)||!ClearBox(new Rectangle(s.at.X-105,s.at.Y-57,211,115)))){
   toyTile.win.Hide();
   if(unclearSince<0)unclearSince=t;
   if(t-unclearSince>1.6)EndScene(t);
   return;
  }
  unclearSince=-1;
  bool assembled=true;
  if(s.phase>0){
   bool playable=desk&&(testing||Control.MouseButtons==MouseButtons.None&&held==null&&pressed==null);
   toy.Tick(dt,playable?new Point(mouse.X-s.at.X,mouse.Y-s.at.Y):Point.Empty,playable);
   if(toy.Won)RewardPlay(s,t);
   if(toy.Done){
    if(!sandbox&&toy.Won&&!city.starOffered&&SharedToys()==63){
     city.starOffered=true;StartToy(ToyKind.Hatch,t,s.at,s.cast,0);return;
    }
    EndScene(t);return;
   }
  }
  var focus=Offset(s.at,toy.focus.X,toy.focus.Y);
  for(int i=0;i<s.cast.Length;i++){
   var p=s.cast[i];var to=Offset(s.at,toy.seat[i].X,toy.seat[i].Y);
   assembled&=Approach(p,to,focus,dt);
   p.activity=s.phase==0?"去玩「"+(toy.kind==ToyKind.Hatch?"第七件玩具":Plaything.Names[(int)toy.kind])+"」":toy.hint;
   p.inCup=i==0&&toy.hide;
   p.bubbleRide=s.phase>0&&i==0&&toy.kind==ToyKind.Bubble&&(toy.hasFriend||!toy.Won||toy.Since<.75);
   if(s.phase>0)p.Act(toy.pose[i],toy.Won?toy.Since:toy.time,focus);
  }
  if(s.phase==0&&assembled)s.Next(t);
  if(!testing)toyTile.win.PaintAt(toyTile,t,true);
 }
 void PutAway(double now){
  queuedToy=-1;waveToPlay.Reset();
  if(toy!=null)EndScene(now);
  nextSolo=now+200;nextPlay=now+2;
 }
 void ToyMenu(ToolStripMenuItem parent){
  var select=new ToolStripMenuItem("陪我玩");
  parent.DropDownItems.Insert(0,select);
  select.DropDownItems.Add("打开玩具盒 · 放大试玩",null,(s,e)=>ShowToys());
  select.DropDownItems.Add(new ToolStripSeparator());
  select.DropDownItems.Add("选一件，回到桌面空白处停一下").Enabled=false;
  for(int j=0;j<Plaything.Names.Length;j++){
   int id=j;
   var pick=select.DropDownItems.Add(Plaything.Names[j]+"   ·   "+new[]{"小电脑","顶球","蒲公英","换杯子","萤火虫","吹泡泡"}[j],null,(o,e)=>QueueToy(id,clock.Elapsed.TotalSeconds,true));
   pick.ToolTipText=Plaything.Prompts[id];
  }
  BuddyMenu(select);
  select.DropDownItems.Add("收起玩具",null,(o,e)=>PutAway(clock.Elapsed.TotalSeconds));
  var wave=new ToolStripMenuItem("左右晃动光标，邀请墨灵"){CheckOnClick=true,Checked=city.inviteByWave};
  wave.CheckedChanged+=(o,e)=>{city.inviteByWave=wave.Checked;waveToPlay.Reset();};
  var free=new ToolStripMenuItem("墨灵偶尔自己拿出玩具"){CheckOnClick=true,Checked=city.playByThemselves};
  free.CheckedChanged+=(o,e)=>city.playByThemselves=free.Checked;
  select.DropDownItems.Add(new ToolStripSeparator());select.DropDownItems.Add(wave);select.DropDownItems.Add(free);
  var home=new ToolStripMenuItem("把玩具带进日常生活"){CheckOnClick=true,Checked=city.bringToysHome};
  home.CheckedChanged+=(o,e)=>city.bringToysHome=home.Checked;
  select.DropDownItems.Add(home);
  var wardrobe=new ToolStripMenuItem("随身小物");
  parent.DropDownItems.Insert(1,wardrobe);
  wardrobe.DropDownOpening+=(o,e)=>FillPins(wardrobe);
  wardrobe.DropDownItems.Add("还没有小物");
 }
 void FillPins(ToolStripMenuItem menu){
  while(menu.DropDownItems.Count>0)menu.DropDownItems[0].Dispose();
  foreach(var p in pets.Where(a=>a.mind.toys!=0&&!a.recycled)){
   var a=p;
   var row=new ToolStripMenuItem(a.Nick+"    "+a.mind.toyWins+" 次");
   menu.DropDownItems.Add(row);
   for(int i=-1;i<=5;i++){
    int k=i;
    if(k>=0&&(a.mind.toys&(1<<k))==0)continue;
    var item=new ToolStripMenuItem(k<0?"平时不戴":Plaything.Treasures[k]){Checked=a.mind.wear==k+1};
    item.Click+=(s,e)=>{a.mind.wear=k+1;a.tokenUntil=0;a.win.RefreshInk();};row.DropDownItems.Add(item);
   }
   if(city.arrowKeeper>=0&&city.arrowKeeper!=a.index){
    row.DropDownItems.Add("让小光标跟着它",null,(s,e)=>{city.arrowKeeper=a.index;city.cursorBuddy=true;});
   }
  }
  if(menu.DropDownItems.Count==0)menu.DropDownItems.Add("和桌面上的墨灵玩一次，收下它的纪念品").Enabled=false;
 }
}
