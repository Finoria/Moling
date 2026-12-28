using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;

// The optional file only selects bounded, built-in movements. No scripts,
// assemblies, paths, links or desktop operations come from a costume.
sealed class Ensemble {
 public int version {get;set;} public int springForm {get;set;} public int radius {get;set;}
 public double delay {get;set;}
 public string title {get;set;} public string shockColor {get;set;}
 public string[] wear {get;set;} public string[] responses {get;set;} public string[] notes {get;set;} public string[] captions {get;set;}
 public Act[] acts {get;set;}
 public CultureSpec culture {get;set;}
 public sealed class CultureSpec {
  public string title {get;set;} public string build {get;set;} public string encore {get;set;}
  public string[] members {get;set;} public string[] names {get;set;} public string[] stages {get;set;}
  public string[] traits {get;set;} public string[] skills {get;set;} public string[] headlines {get;set;}
  public int[] costs {get;set;} public int minutes {get;set;} public int chance {get;set;}
  static bool Valid(string[] labels,int n,int limit){
   return Lines(labels)&&labels.Length==n&&labels.All(x=>x.Length<=limit);
  }
  internal bool Check(){
   return Valid(new[]{title,build,encore},3,12)&&Valid(members,5,8)&&Valid(names,4,8)&&Valid(stages,3,8)&&
    Valid(traits,3,8)&&Valid(skills,3,20)&&Valid(headlines,4,36)&&minutes>=2&&minutes<=60&&chance>=1&&chance<=20&&
    costs!=null&&costs.Length==3&&costs[0]>0&&costs[0]<costs[1]&&costs[1]<costs[2]&&costs[2]<=999;
  }
 }
 public sealed class Act {
  public string name {get;set;} public string formation {get;set;} public string motion {get;set;}
  public int min {get;set;} public int max {get;set;}
  public double seconds {get;set;} public double beat {get;set;}
  public int[] forms {get;set;}
 }
 [ScriptIgnore] internal Color Shock;
 internal static readonly Ensemble Local=Load(Path.GetFullPath(Path.Combine(Application.StartupPath,"..","packs","local","ensemble.mlplay")));
 internal bool Fits(DressPattern d){return d!=null&&d.Kind!=CelKind.None&&wear.Contains(d.id);}
 static bool Text(string s){return !string.IsNullOrWhiteSpace(s)&&s.Length<=60&&!s.Any(char.IsControl);}
 static bool Lines(string[] a){return a!=null&&a.Length>=1&&a.Length<=24&&a.All(Text);}
 internal static Ensemble Load(string path){
  if(!File.Exists(path))return null;
  try{
   var json=new JavaScriptSerializer{RecursionLimit=8,MaxJsonLength=16384};
   var b=json.Deserialize<Ensemble>(DressBook.ReadBounded(path,16384));
   string[] moves={"stay/watch","stay/laugh","stay/copy","line/wave","line/dance","chase/run","pile/spring","ring/debate"};
   string[] roles={"flee","bump","laugh","watch","referee","write"};
   if(b==null||b.version!=1||!Text(b.title)||b.title.Length>12||!Lines(b.wear)||!Lines(b.responses)||
      b.responses.Length!=10||b.responses.Any(r=>!roles.Contains(r))||!Lines(b.notes)||!Lines(b.captions)||
      b.captions.Any(c=>c.Length>18)||b.springForm<1||b.springForm>5||b.radius<40||b.radius>350||
      !(b.delay>=.15&&b.delay<=.75)||b.acts==null||b.acts.Length<1||b.acts.Length>12||
      !System.Text.RegularExpressions.Regex.IsMatch(b.shockColor??"",@"\A#[0-9A-Fa-f]{6}\z"))return null;
   foreach(var a in b.acts)if(a==null||!Text(a.name)||a.name.Length>16||!moves.Contains(a.formation+"/"+a.motion)||
    !(a.seconds>=3&&a.seconds<=30&&a.beat>=.12&&a.beat<=3)||a.min<1||a.max<a.min||a.max>48||
    a.formation=="chase"&&a.min<2||a.formation=="pile"&&(a.min<2||a.max>4)||a.forms!=null&&(a.forms.Length<1||a.forms.Length>48||a.forms.Any(v=>v<1||v>5)))return null;
   if(b.culture!=null&&!b.culture.Check())b.culture=null;
   b.Shock=ColorTranslator.FromHtml(b.shockColor);return b;
  }catch(Exception){return null;}
 }
}

partial class Pet {
 internal bool inEnsemble;
 internal bool SpringLook{get{return inEnsemble&&(int)Member==Ensemble.Local.springForm;}}
 internal CelKind stageForm;
 internal bool stacked;
 internal string response;
 internal double answerAt,answerEnd;
 internal Point soundSource;
 internal void ClearCue(){
  stageForm=CelKind.None;stacked=false;response=null;answerAt=answerEnd=0;
 }
 internal void Express(double angle,double height,double press,Mood feeling,bool eyesClosed=false){
  tilt=angle;hop=height;squish=press;mood=feeling;shut=eyesClosed?1:0;
 }
 internal void LookAt(Point target){
  double dx=target.X-point.X,dy=target.Y-point.Y;
  double length=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
  lookX=(float)(dx*2.8/length);lookY=(float)(dy*2.1/length);
 }
 internal void CostumeAct(double t){
  if(!inEnsemble||mode==0||Giggle(t)>0)return;
  if(SpringLook){
   if(held){
    double hang=1-Math.Exp(-9*Math.Max(0,t-lastGrab));
    squish=-.13*hang;lookY=-2;lookX=0;
   }else if(!flying&&t>=land&&t-land<1.35){
    double age=t-land;
    tilt+=29*Math.Exp(-2.7*age)*Math.Sin(17*age);
   }else if(!flying&&t<patUntil){
    double age=Math.Max(0,1.65+t-patUntil);
    squish=.31*Math.Exp(-3.6*age)*Math.Cos(17*age);
   }else if(!flying&&immersed>.2)hop=immersed*(1.4+1.4*Math.Sin(3*t+index));
  }
  if(response==null||t<answerAt||t>=answerEnd||held||flying||busy||invited)return;
  double u=t-answerAt;
  LookAt(soundSource);
  switch(response){
   case "flee":Express(0,4*Math.Abs(Math.Sin(u*12)),.08*Math.Sin(u*20),Mood.受惊);break;
   case "bump":Express(lookX*4,3*Math.Abs(Math.Sin(u*8)),.06*Math.Cos(u*16),Mood.气鼓鼓);break;
   case "referee":Express(0,4*Math.Abs(Math.Sin(u*5)),.05*Math.Cos(u*10),Mood.气鼓鼓);break;
   case "watch":Express(lookX*4,0,.06*Math.Sin(u*5),Mood.好奇);break;
   case "tumble":Express(Math.Sign(soundSource.X)*53*Math.Sin(7*u)*Math.Exp(-2*u),
     10*Math.Max(0,Math.Sin(8*u))*Math.Exp(-2*u),.18*Math.Cos(15*u)*Math.Exp(-2*u),Mood.受惊);break;
  }
 }
}

partial class World {
 double nextReport;
 bool CanPerform(Pet p){
  return p.inEnsemble&&p.mode!=0&&p.placed&&!p.recycled&&!p.held&&!p.flying&&!p.busy&&!p.invited&&!p.playing&&
   !p.perched&&!p.inCup&&p.island==null&&!indoors.Contains(p)&&p!=pressed;
 }
 int CostumeRipple(Pet lead,double now){
  var pack=Ensemble.Local;
  var heard=new HashSet<Pet>{lead};var wave=new Queue<Pet>();
  wave.Enqueue(lead);int laughing=1;
  lead.laughAt=now;lead.response=null;lead.win.RefreshInk();
  while(wave.Count>0&&heard.Count<48){
   var from=wave.Dequeue();
   foreach(var p in pets){
    if(heard.Contains(p)||!CanPerform(p)||p.cry>now||p.angry>now||p.scared>now||p.eatEnd>now||
     now-p.laughAt<p.LaughDelay||p.answerEnd>now||Distance(p.point,from.point)>pack.radius||!testing&&!p.win.Exposed)continue;
    heard.Add(p);
    double at=from.laughAt+pack.delay+.028*(p.index%4);
    string role=pack.responses[p.scribe?9:p.King?8:p.index%8];
    if(role=="laugh"){
     p.laughAt=at;p.response=null;wave.Enqueue(p);laughing++;
    }else{
     p.answerAt=at;p.answerEnd=at+(role=="flee"?1.5:2.6);
     p.response=role;p.soundSource=from.point;
     if(role=="write")p.writing=p.answerEnd;
    }
    p.win.RefreshInk();if(heard.Count==48)break;
   }
  }
  if(heard.Count>=3&&now>=nextReport){
   nextReport=now+45;
   Record(pack.notes[history.Count%pack.notes.Length].Replace("{n}",heard.Count.ToString()));
  }
  return laughing;
 }
 bool AnswerSound(Pet p,double now){
  if(p.response==null||now<p.answerAt||now>=p.answerEnd||!CanPerform(p)||p.eatEnd>now||p.hugEnd>now)return false;
  Point here=new Point((int)p.px,(int)p.py);
  var dest=p.soundSource;
  double dx=here.X-dest.X,dy=here.Y-dest.Y,d=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
  double spacing;
  switch(p.response){
   case "flee":spacing=d+95;break;
   case "referee":spacing=39;break;
   case "bump":spacing=now-p.answerAt<1.5?21:54;break;
   case "tumble":case "write":case "watch":p.point=here;p.interrupt=true;return true;
   default:return false;
  }
  if(dx==0&&dy==0)dx=p.index%2==0?1:-1;
  p.point=SafePoint(new Point(dest.X+(int)(dx*spacing/d),dest.Y+(int)(dy*spacing/d)),Area);
  p.interrupt=true;return true;
 }
 void BumpCast(Pet ball,double now){
  if(!ball.SpringLook||ball.height>20||Math.Abs(ball.vx)<75)return;
  var at=new Point((int)ball.px,(int)ball.py);
  foreach(var p in pets){
   if(p==ball||!CanPerform(p)||p.answerEnd>now||p.eatEnd>now||now-p.laughAt<p.LaughDelay||Distance(p.point,at)>29)continue;
   p.response="tumble";p.answerAt=now;p.answerEnd=now+1.15;p.soundSource=new Point(Math.Sign(ball.vx),0);
   p.win.RefreshInk();
  }
 }
}

partial class World {
 // Reserve the same residents as normal errands. Movement still goes through
 // Approach/Walk and the ordinary window layers. No duplicate desktop pets.
 sealed class Take {
  internal Ensemble.Act act;
  internal Pet[] team;
  internal Point center;
  internal double called,start;
  internal CelKind example;
  internal int Slot(Pet p){return Array.IndexOf(team,p);}
  internal Point Place(int i,double age,Rectangle area){
   int count=team.Length;
   double side=(i%2==0?1:-1),phase=2*Math.PI*i/count;
   double x=0,y=0;
   switch(act.formation){
    case "stay":return team[i].point;
    case "line":
     int cols=Math.Max(1,Math.Min(count,Math.Min(10,(area.Width-74)/45)));
     x=(i%cols-(Math.Min(cols,count-i/cols*cols)-1)*.5)*45;
     y=(i/cols-(Math.Ceiling(count/(double)cols)-1)*.5)*53;break;
    case "ring":
     x=Math.Sin(phase)*Math.Max(82,9*count);y=-Math.Cos(phase)*Math.Max(53,7.8*count);break;
    case "chase":
     double angle=age*.79-i*.42;
     x=124*Math.Sin(angle);y=72*Math.Cos(angle);break;
    case "pile":
     if(i==0)break;
     double climb=Clamp01((age-(i-1)*act.beat-.5)/.72);
     double scatter=Clamp01((age-act.seconds*.63)/1.15);
     x=side*((1-climb)*(42+22*i)+scatter*(65+19*i));
     double height=(21.5+28*(i-1))*climb;
     double arc=4*scatter*(1-scatter);
     y=-height*(1-scatter)-arc*(33+5*i)+scatter*(i-2)*28;
     break;
   }
   return SafePoint(new Point(center.X+(int)Math.Round(x),center.Y+(int)Math.Round(y)),area,39);
  }
  static double Clamp01(double f){return Math.Max(0,Math.Min(1,f));}
  internal void Pose(Pet p,int i,double t,Point mouse){
   double age=Math.Max(0,t-start),phase=age*2*Math.PI/act.beat;
   p.shape=0;
   if(t<start)return;
   p.LookAt(center);
   switch(act.motion){
    case "watch":p.LookAt(mouse);p.Express(p.lookX*3.2,0,.03*Math.Sin(phase),Mood.好奇);break;
    case "wave":
     double wave=Math.Max(0,Math.Sin((age/act.beat-i)*1.45));
     p.LookAt(mouse);p.Express(5*wave,10*wave*wave,.13*Math.Cos((age/act.beat-i)*2.9),Mood.开心);break;
    case "dance":
     p.lookX=(float)(2*Math.Sin(phase*.5));p.lookY=-1;
     p.Express(13*Math.Sin(phase*.5),8*Math.Max(0,Math.Sin(phase)),.14*Math.Cos(phase),Mood.开心);break;
    case "run":
     p.LookAt(team[i==0?1:i-1].point);
     p.Express(5*Math.Sin(phase+i),4*Math.Abs(Math.Sin(phase+i)),.07*Math.Cos(2*(phase+i)),i==0?Mood.受惊:Mood.开心);break;
    case "copy":
     p.LookAt(team[0].point);
     double u=age-Math.Min(4,i*act.beat);
     if(u>=0){
      bool missed=i!=0&&(team[0].index+i)%7==0&&u<1.55;
      // Even a uniform cast can play. The leader changes twice and the
      // wave settles on its own previous silhouette before the curtain.
      int turn=u<2.1?1:u<4.3?3:0;
      p.stageForm=(CelKind)(1+((int)example-1+turn)%5);
      double bounce=u<2.1?u:u<4.3?u-2.1:u-4.3;
      p.Express(missed?11*Math.Sin(10*u):0,7*Math.Max(0,Math.Sin(bounce*6))*Math.Exp(-bounce),
       missed?-.26:.19*Math.Cos(8*bounce)*Math.Exp(-bounce),missed?Mood.受惊:Mood.开心);
     }
     break;
    case "spring":
     double pop=age-act.seconds*.63;
     if(i==0){
      double press=pop<0?.13+Math.Min(.16,age*.05):-.24*Math.Cos(16*pop)*Math.Exp(-3*pop);
      p.Express(Math.Abs(pop)<.46?6*Math.Sin(age*34):0,0,press,pop<-.53?Mood.困倦:Mood.气鼓鼓,pop<-.53);
     }else{
      double jump=pop<0?Clamp01((age-(i-1)*act.beat-.5)/.72):Clamp01(pop/1.18);
      double arc=Math.Sin(Math.PI*jump);
      p.stacked=jump>.04&&pop<0||pop>=0&&jump<.98;
      p.Express(arc*(i%2==0?1:-1)*(pop<0?11:38),arc*10,.08*Math.Cos(phase),pop<0?Mood.好奇:Mood.受惊);
     }
     break;
    case "build":
     double tap=Math.Max(0,Math.Sin(phase+i*1.3));
     p.Express(p.lookX*4*tap,5*tap*tap,.13*Math.Cos(phase+i*1.3),Mood.开心);
     break;
    case "debate":
     int speaker=(int)(age/act.beat)%team.Length;
     p.LookAt(i==speaker?center:team[speaker].point);
     p.Express(i==speaker?Math.Sin(phase*2)*9:0,i==speaker?5*Math.Abs(Math.Sin(phase)):0,.05*Math.Sin(phase),i==speaker?Mood.开心:Mood.好奇);
     if(i==speaker)p.talkEnd=t+.08;
     break;
   }
  }
 }
 Take take;
 void StopAct(){
  if(take==null)return;
  foreach(var p in take.team){
   if(take.act.motion=="laugh")p.laughAt=-50;
   p.stageForm=CelKind.None;p.stacked=false;
   if(p.busy)ReleaseErrand(p);
   p.win.RefreshInk();
  }
  take=null;
 }
 string CallAct(Ensemble.Act act,Pet selected,double now){
  if(paused||hidden||presenting||capturing||Editing)return "请先显示桌宠并继续运行。";
  StopAct();
  var free=pets.Where(p=>CanPerform(p)&&p.eatEnd<=now&&p.runEnd<=now&&p.scared<=now&&
    p.angry<=now&&p.cry<=now&&p.shamUntil<=now&&p.talkEnd<=now&&(testing||p.win.Exposed||p==selected||act.formation!="stay")).ToArray();
  if(free.Length<act.min)return "需要至少 "+act.min+" 只穿好这组装扮、醒着且空闲的桌面墨灵。当前有 "+free.Length+" 只。";
  if(selected!=null&&!free.Contains(selected))return "这只暂时无法领队，请检查装扮，或等它回到桌面并空闲下来。";
  var lead=selected??free.FirstOrDefault(p=>p.win.Exposed)??free[0];
  var team=free.OrderBy(p=>p==lead?-1:Distance(lead.point,p.point)).Take(act.max).ToArray();
  var b=Area;
  Point center=SafePoint(lead.point,b,act.formation=="line"?Math.Min(254,Math.Min(b.Width,b.Height)/2):169);
  take=new Take{team=team,act=act,called=now,start=act.formation=="stay"?now:double.PositiveInfinity,center=center,example=lead.Member};
  for(int i=0;i<team.Length;i++){
   var p=team[i];
   StartErrand(p,0,act.name);p.ClearCue();p.patUntil=p.hugEnd=p.until=0;
   p.laughAt=act.motion=="laugh"?now:-50;
   p.stageForm=act.forms==null?p.Member:(CelKind)act.forms[i%act.forms.Length];
   p.win.RefreshInk();
  }
  return null;
 }
 void AdvanceAct(double t,double dt){
  if(take==null)return;
  var scene=take;
  if(t-scene.called>scene.act.seconds+32){StopAct();return;}
  bool ready=true;
  var area=Area;
  for(int i=0;i<scene.team.Length;i++){
   var p=scene.team[i];
   if(!p.busy||!p.inEnsemble||p.held||p.recycled||p.flying||p.invited||p.playing||p.island!=null||p.mode==0||p.inCup){
    StopAct();return;
   }
   Point target=scene.Place(i,Math.Max(0,t-scene.start),area);
   ready&=Approach(p,target,scene.center,dt);
  }
  if(ready&&double.IsPositiveInfinity(scene.start))scene.start=t;
  if(t>=scene.start+scene.act.seconds){
   StopAct();
   if(club!=null)club.Finished(scene,t);
  }
 }
 void ActPose(Pet p,double t,Point mouse){
  if(take==null)return;
  int slot=take.Slot(p);
  if(slot>=0)take.Pose(p,slot,t,mouse);
 }
}

partial class World {
 internal void FillActMenu(ToolStripItemCollection rows,Pet target){
  while(rows.Count>0)rows[0].Dispose();
  var pack=Ensemble.Local;
  if(pack==null)return;
  if(target!=null)rows.Add("领队  ·  "+target.Label).Enabled=false;
  if(club!=null){
   rows.Add(club.spec.title+"  ·  奶伴与收藏…",null,(s,e)=>club.Open(target)).Name="culture";
   rows.Add(new ToolStripSeparator());
  }
  foreach(var entry in pack.acts){
   var act=entry;
   rows.Add(new ToolStripMenuItem(act.name,null,(s,e)=>{
    string error=CallAct(act,target,clock.Elapsed.TotalSeconds);
    if(error!=null)MessageBox.Show(error,pack.title,MessageBoxButtons.OK,MessageBoxIcon.Information);
    else if(target!=null&&closet!=null&&!closet.IsDisposed)closet.Hide();
   }){Checked=take!=null&&take.act==act});
  }
  rows.Add(new ToolStripSeparator());
  rows.Add("结束整活",null,(s,e)=>StopAct()).Enabled=take!=null;
  rows.Add("制作表情包…",null,(s,e)=>{
   var actor=target??pets.FirstOrDefault(p=>p.inEnsemble&&!p.recycled&&p.win.Exposed)??pets.FirstOrDefault(p=>p.inEnsemble&&!p.recycled);
   if(actor==null||!actor.inEnsemble||actor.recycled)return;
   using(var editor=new StickerMaker(actor,clock.Elapsed.TotalSeconds))editor.ShowDialog();
  });
 }
}
