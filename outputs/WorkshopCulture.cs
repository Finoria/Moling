using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Web.Script.Serialization;

// Extension progress has no references to simulation objects or wardrobe data.
sealed class CultureProgress {
 public int version {get;set;}
 public int round {get;set;}
 public int form {get;set;}
 public double age {get;set;}
 public int foil {get;set;}
 public int level {get;set;}
 public int x {get;set;} public int y {get;set;}
 public bool stored {get;set;} public bool quiet {get;set;}
 public string buddy {get;set;}
 public int found {get;set;}
 public string report {get;set;}
 public List<string> students {get;set;}
 public CultureProgress(){
  version=1;round=1;form=1;students=new List<string>();report="穿上装扮的居民正在观察彼此。";
 }
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=32768,RecursionLimit=5};}
 internal static CultureProgress Read(string file){
  if(!File.Exists(file))return new CultureProgress();
  string raw=DressBook.ReadBounded(file,32768);
  var fields=Json().Deserialize<Dictionary<string,object>>(raw);
  if(fields==null||typeof(CultureProgress).GetProperties().Any(f=>!fields.ContainsKey(f.Name)))
   throw new InvalidDataException("扩展记录缺少字段。");
  var p=Json().Deserialize<CultureProgress>(raw);
  if(p==null||p.version!=1||p.round<1||p.round>10000000||p.form<1||p.form>5||!(p.age>=0&&p.age<=3600)||
    p.foil<0||p.foil>100000000||p.level<0||p.level>3||p.found<0||p.found>15||p.report==null||p.report.Length>120||
    p.students==null||p.students.Count>64||p.students.Any(k=>k==null||k.Length>48)||p.buddy!=null&&p.buddy.Length>48)
   throw new InvalidDataException("扩展进度不完整。");
  return p;
 }
 internal void Write(string file){
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(tmp,Json().Serialize(this));
   if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}

partial class Pet {
 internal CelKind trendForm;
 internal double trendUntil,danceUntil,foilUntil;
 int novelty;
 internal int Variant{get{return stageForm==CelKind.None?novelty:0;}}
 internal bool CanLearn(double t){return t>=manualUntil&&t>=trendUntil&&t>=laughAt+LaughDelay&&t>=answerEnd;}
 internal void EndTrend(){trendForm=CelKind.None;trendUntil=0;novelty=0;}
 internal void ShowTrend(int form,int variant,double until){
  trendForm=variant>0?CelKind.Egg:(CelKind)form;
  trendUntil=until;novelty=variant;win.RefreshInk();
 }
 internal void ShowFoil(Graphics g,double t){
  double u=1-(foilUntil-t)/1.5;
  if(u<0||u>=1||held||mode==0||flying||stageForm!=CelKind.None)return;
  var saved=g.Save();
  float pulse=(float)Math.Sin(Math.PI*u);
  g.TranslateTransform(19+(float)Math.Sin(9*u)*2,-7-(float)u*20);
  g.RotateTransform((float)u*60-23);g.ScaleTransform(.5f+.5f*pulse,.5f+.5f*pulse);
  g.FillRectangle(Brushes.Gold,-4,-5,8,10);g.DrawRectangle(Pens.SaddleBrown,-4,-5,8,10);
  Spark(g,-2,-3,4*pulse,Brushes.White);Spark(g,8,4,2.5f*pulse,Brushes.Gold);g.Restore(saved);
 }
 static PointF[] noodle,fried;
 static PointF[] VariantShape(int variant){
  if(variant==1){
   if(noodle==null)using(var p=Curve(0,-25,7,-25,8,-15,8,-3,8,7,10,13,0,13,-10,13,-8,7,-8,-3,-8,-15,-7,-25,0,-25))noodle=Sample(p);
   return noodle;
  }
  if(variant==2){
   if(fried==null)using(var p=Curve(0,-15,10,-15,9,-10,15,-9,24,-7,17,0,21,5,24,12,13,13,6,12,-1,11,-4,15,-12,12,-26,10,-16,5,-21,0,-26,-9,-12,-7,-10,-11,-7,-14,-5,-15,0,-15))fried=Sample(p);
   return fried;
  }
  return EggSilhouette();
 }
 internal static void Spark(Graphics g,float x,float y,float r,Brush b){
  g.FillPolygon(b,Poly(x,y-r,x+r*.26f,y-r*.21f,x+r*.79f,y,x+r*.26f,y+r*.21f,x,y+r,x-r*.26f,y+r*.21f,x-r*.79f,y,x-r*.26f,y-r*.21f));
 }
 static void PaintVariant(Graphics g,int kind,double t,float f){
  var save=g.Save();
  float grow=Math.Max(.01f,f);
  g.ScaleTransform(grow,grow);
  if(kind==1){
   using(var pen=new Pen(Color.FromArgb(222,91,51),1.65f)){
    g.DrawArc(pen,-8,-11,16,6,3,174);g.DrawLine(pen,3,-6,5,-1);
   }
  }else if(kind==2){
   g.FillEllipse(Brushes.Goldenrod,-10,-11,20,19);g.FillEllipse(Brushes.Gold,-9.7f,-11,19,17);
   g.FillEllipse(Brushes.LemonChiffon,-5,-10,5,1.6f);
   g.FillEllipse(Brushes.Peru,13,3,2,1.6f);g.FillEllipse(Brushes.Peru,-16,6,1.2f,1);
  }else if(kind==3){
   var root=g.Save();g.TranslateTransform(0,-18);g.RotateTransform(12*(float)Math.Sin(4*t));
   using(var stem=new Pen(Color.SeaGreen,1.4f))g.DrawLine(stem,0,0,0,-6);
   using(var leaves=Curve(0,-5,-9,-5,-8,-10,-10,-11,-5,-12,-1,-11,0,-5,2,-12,7,-10,9,-11,9,-6,5,-4,0,-5)){
    g.FillPath(Brushes.YellowGreen,leaves);g.DrawPath(Pens.SeaGreen,leaves);
   }
   g.Restore(root);
   g.FillEllipse(Brushes.LightCoral,-10,-9,4,2);g.FillEllipse(Brushes.LightCoral,6,-9,4,2);
  }else{
   g.FillEllipse(Brushes.Khaki,-6,-4,10,10);g.FillEllipse(Brushes.SlateBlue,-3.5f,-5,9,9);
   for(int i=0;i<6;i++)Spark(g,-9+i*3.6f, i%2==0?7-i:-6+i,1.5f+.5f*(float)Math.Sin(4*t+i),Brushes.Cornsilk);
  }
  g.Restore(save);
 }
}

partial class World {
 CultureClub club;
 sealed partial class CultureClub:IDisposable {
  readonly World w;
  internal readonly Ensemble.CultureSpec spec;
  internal readonly CultureProgress state;
  readonly string file;
  readonly Random random=new Random();
  internal Pet partner;
  internal Pet monument;
  internal bool locked,active;
  bool dirty;
  double sampleAt,saveAt,followUntil,followAfter,danceAfter,shineUntil;
  internal int Role(Pet p){return p.index%3;}
  internal int Phase{get{return state.age<spec.minutes*9?0:state.age<spec.minutes*28?1:state.age<spec.minutes*47?2:3;}}
  internal CultureClub(World owner,Ensemble.CultureSpec rules,string path){
   w=owner;spec=rules;file=path;
   try{state=CultureProgress.Read(file);}
   catch(Exception ex){state=new CultureProgress();locked=true;if(!w.testing)Program.LogError("扩展进度",ex);}
   Sync();
  }
  internal void Sync(){
   partner=null;active=false;
   foreach(var p in w.pets)if(p.inEnsemble&&!p.recycled){
    active=true;
    if(state.buddy!=null&&DressBook.Key(p)==state.buddy)partner=p;
   }
   if(!active){Hide();Save();if(panel!=null&&!panel.IsDisposed)panel.Close();}
   else if(panel!=null&&!panel.IsDisposed)panel.RefreshRow();
  }
  internal void Save(){
   if(locked||!dirty)return;
   try{state.Write(file);dirty=false;}
   catch(Exception ex){locked=true;if(!w.testing)Program.LogError("扩展进度",ex);}
  }
  internal void Hide(){if(monument!=null&&monument.win.Visible)monument.win.Hide();}
  public void Dispose(){
   if(panel!=null&&!panel.IsDisposed)panel.Dispose();
   Save();if(monument!=null)monument.win.Dispose();
  }
  bool Free(Pet p,double t){
   return w.CanPerform(p)&&p.eatEnd<=t&&p.scared<=t&&p.angry<=t&&p.cry<=t&&p.talkEnd<=t&&p.shamUntil<=t&&p.runEnd<=t;
  }
  internal void Select(Pet p){
   if(p!=null&&(!p.inEnsemble||p.recycled))return;
   partner=p;state.buddy=p==null?null:DressBook.Key(p);
   followUntil=followAfter=0;dirty=true;Save();
  }
  internal void Greet(Pet p,double t){
   if(partner!=p||Role(p)!=1||t<danceAfter||!Free(p,t))return;
   danceAfter=t+8;p.danceUntil=t+3;
   foreach(var q in p.neighbors)if(Free(q,t))q.danceUntil=t+3;
  }
  internal bool Accompany(Pet p,double t,bool desk,Point mouse){
   if(partner!=p||Role(p)!=0||!desk||!Free(p,t)||w.Reaction(p)<0||t-w.stillSince<2||
    p.fish||p.tending||p.bath||p.meeting||p.hugEnd>t||p.job==4||p.job==5)return false;
   if(t>=followAfter){
    followAfter=t+135;followUntil=t+18;
   }
   if(t>=followUntil)return false;
   p.point=SafePoint(Offset(mouse,mouse.X>w.Area.Right-100?-55:55,22),w.Area);
   p.interrupt=true;p.poolTarget=Point.Empty;p.activity=spec.traits[0];return true;
  }
  internal void Pose(Pet p,double t,Point mouse){
   if(p==partner&&followUntil>t&&!p.busy&&p.activity==spec.traits[0])p.LookAt(mouse);
   if(p.danceUntil>t&&!p.busy&&!p.held&&!p.flying&&p.mode!=0)
    p.Express(10*Math.Sin(t*8),7*Math.Abs(Math.Sin(t*6)),.1*Math.Cos(t*12),Mood.开心);
  }
  internal void Advance(double t,double dt){
   if(w.Editing||w.hidden||w.presenting||w.capturing||w.paused)return;
   if(t>=sampleAt){
    sampleAt=t+3;
    Sync();
    if(active&&!locked&&!state.quiet&&w.take==null)Observe(t);
    if(dirty&&t>=saveAt){Save();saveAt=t+45;}
   }
   if(!active)return;
   if(!locked&&!state.quiet&&w.take==null){state.age+=dt;dirty=true;}
   PaintSite(t);
  }
  void Observe(double t){
   if(state.age>=spec.minutes*60){
    state.age=0;state.round++;state.students.Clear();
    state.form=1+(state.form+random.Next(4))%5;
    state.report="第 "+state.round+" 期开始了，大家在研究"+spec.members[state.form-1]+"。";
    dirty=true;
   }
   if(Phase==3)return;
   var free=w.pets.Where(p=>Free(p,t)&&p.CanLearn(t)&&(w.testing||p.win.Exposed)).ToArray();
   if(free.Length==0)return;
   if(state.students.Count==0){
    Pet pioneer=free[random.Next(free.Length)];
    state.students.Add(DressBook.Key(pioneer));pioneer.ShowTrend(state.form,0,t+18);
    state.report=pioneer.Nick+" 在练习变成"+spec.members[state.form-1]+"。";
    dirty=true;return;
   }
   var sources=w.pets.Where(p=>Free(p,t)&&(w.testing||p.win.Exposed)&&state.students.Contains(DressBook.Key(p))).ToArray();
   if(sources.Length==0){
    if(!w.pets.Any(p=>p.inEnsemble&&!p.recycled&&state.students.Contains(DressBook.Key(p)))&&state.students.Count<64){
     state.students.Add(DressBook.Key(free[0]));free[0].ShowTrend(state.form,0,t+18);dirty=true;
    }
    return;
   }
   var teacher=sources[random.Next(sources.Length)];
   var student=teacher.neighbors.Where(p=>Free(p,t)&&p.CanLearn(t)&&(w.testing||p.win.Exposed)&&
     !state.students.Contains(DressBook.Key(p))&&Distance(p.point,teacher.point)<Ensemble.Local.radius)
    .OrderBy(p=>Distance(p.point,teacher.point)).FirstOrDefault();
   if(student==null||random.Next(100)>=(Phase==0?18:Phase==1?45:68))return;
   if(teacher.CanLearn(t))teacher.ShowTrend(state.form,0,t+8);
   Learn(student,t,random.Next(100));
  }
  internal void Learn(Pet p,double t,int roll,bool fromStage=false){
   string k=DressBook.Key(p);
   if(locked||!p.inEnsemble||p.recycled||state.students.Count>=64||state.students.Contains(k))return;
   state.students.Add(k);state.foil++;dirty=true;p.foilUntil=t+1.5;
   int variant=0;
   int odds=spec.chance*(partner!=null&&Role(partner)==2&&Free(partner,t)?2:1);
   if(roll<odds&&state.found!=15){
    var choices=Enumerable.Range(1,4).Where(i=>(state.found&(1<<(i-1)))==0).ToArray();
    variant=choices[random.Next(choices.Length)];state.found|=1<<(variant-1);
    state.report=p.Nick+" 学歪了！收藏了「"+spec.names[variant-1]+"」。";
    w.Record(state.report);Save();
   }else state.report=p.Nick+" 学会了"+spec.members[state.form-1]+"，带回一片金箔。";
   if((!fromStage||variant!=0)&&p.CanLearn(t))p.ShowTrend(state.form,variant,t+(variant==0?11:30));
  }
  internal void Finished(Take scene,double t){
   if(locked)return;
   if(scene.act.motion=="copy"){
    foreach(var p in scene.team.Skip(1))Learn(p,t,random.Next(100),true);
    Save();
   }else if(scene.act.motion=="build"){
    state.x=scene.center.X;state.y=scene.center.Y;state.stored=false;
    if(state.level<3){
     state.level++;state.report="大家建好了「"+spec.stages[state.level-1]+"」。";w.Record(state.report);
    }
    shineUntil=t+5;dirty=true;Save();
   }
  }
  internal string Build(double t){
   if(locked)return "扩展进度暂时只读。";
   if(state.level<3&&state.foil<spec.costs[state.level])return "再集齐 "+(spec.costs[state.level]-state.foil)+" 片金箔就可以开工。";
   var act=new Ensemble.Act{name=state.level==3?spec.encore:spec.build,formation="ring",motion="build",min=2,max=8,beat=.68,seconds=7};
   string result=w.CallAct(act,null,t);
   if(result==null&&state.level>0)w.take.center=SafePoint(new Point(state.x,state.y),w.Area,120);
   return result;
  }
 }
}

partial class World {
 sealed partial class CultureClub {
  internal void PaintSite(double t){
   var scene=w.take;
   bool making=scene!=null&&scene.act.motion=="build"&&t>=scene.start;
   if(!making&&(state.stored||state.level==0)){Hide();return;}
   if(monument==null){
    monument=new Pet{lake=true,smallLot=true};
    monument.paint=(g,time)=>{
     var current=w.take;
     bool work=current!=null&&current.act.motion=="build"&&time>=current.start;
     double fraction=work?Math.Min(1,(time-current.start)/current.act.seconds):0;
     SiteArt(g,time,state.level,work,fraction,time<shineUntil);
    };
   }
   monument.point=making?scene.center:SafePoint(new Point(state.x,state.y),w.Area,70);
   if(!w.testing)monument.win.PaintAt(monument,t,true);
  }
  internal static void SiteArt(Graphics g,double t,int level,bool building,double progress,bool glint){
   var save=g.Save();
   g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var shadow=new SolidBrush(Color.FromArgb(54,52,48,28)))g.FillEllipse(shadow,-48,25,96,17);
   if(level==3){
    var rays=g.Save();g.TranslateTransform(0,-7);g.RotateTransform((float)(t*3%360));
    using(var beam=new Pen(Color.FromArgb(210,255,216,99),2){StartCap=LineCap.Round,EndCap=LineCap.Round})
     for(int j=0;j<18;j++){g.DrawLine(beam,0,-38,0,j%2==0?-46:-41);g.RotateTransform(20);}
    g.Restore(rays);
   }
   for(int side=-1;side<=1;side+=2){
    var branch=g.Save();g.ScaleTransform(side,1);
    using(var stem=new Pen(Color.FromArgb(58,111,81),1.8f))
    using(var leaf=new SolidBrush(Color.SeaGreen)){
     g.DrawBezier(stem,17,32,33,24,43,13,45,0);
     for(int i=0;i<5;i++){
      var a=g.Save();g.TranslateTransform(24+5*i,27-5*i-i*i*.36f);g.RotateTransform(15+5*i);
      leaf.Color=i%2==0?Color.FromArgb(80,161,110):Color.FromArgb(143,193,92);
      g.FillEllipse(leaf,-4,-10,6,12);g.RotateTransform(51);g.FillEllipse(leaf,-2,-10,6,12);
      g.Restore(a);
     }
    }
    g.Restore(branch);
   }
   using(var edge=new Pen(Color.FromArgb(127,77,38),1.35f){LineJoin=LineJoin.Round}){
    var bottom=new[]{new Point(-32,18),new Point(32,18),new Point(39,29),new Point(33,36),new Point(-33,36),new Point(-39,29)};
    g.FillPolygon(Brushes.Peru,bottom);g.DrawPolygon(edge,bottom);
    g.FillRectangle(Brushes.DarkSlateGray,-31,18,62,13);
    g.FillRectangle(Brushes.CadetBlue,-30,20,60,8);
    g.FillEllipse(Brushes.Goldenrod,-36,10,72,15);g.DrawEllipse(edge,-36,10,72,15);
    g.FillEllipse(Brushes.LemonChiffon,-35,9,70,13);
    g.FillEllipse(Brushes.SandyBrown,-31,11,62,9);
    g.FillEllipse(Brushes.Gold,-8,20,16,15);g.DrawEllipse(edge,-8,20,16,15);
    g.FillEllipse(Brushes.Teal,-5,22.5f,10,10);Pet.Spark(g,0,27,3.5f,Brushes.LightCyan);
    for(int s=-1;s<=1;s+=2)g.FillRectangle(Brushes.PaleGoldenrod,s*21-7,25,14,2);
    if(level>=2){
     using(var oval=new GraphicsPath()){
      oval.AddBezier(0,-37,14,-37,26,-13,24,0);
      oval.AddBezier(24,0,22,20,6,19,0,19);
      oval.AddBezier(0,19,-22,19,-24,9,-24,-2);
      oval.AddBezier(-24,-2,-24,-16,-12,-37,0,-37);
      using(var gold=new LinearGradientBrush(new Point(-22,-30),new Point(20,14),Color.Gold,Color.OrangeRed)){
       gold.InterpolationColors=new ColorBlend{Positions=new[]{0f,.19f,.36f,.66f,.84f,1f},
        Colors=new[]{Color.Orange,Color.LemonChiffon,Color.FromArgb(255,222,94),Color.FromArgb(246,166,30),Color.FromArgb(228,125,30),Color.Gold}};
       g.FillPath(gold,oval);g.DrawPath(edge,oval);
      }
     }
     g.FillEllipse(Brushes.FloralWhite,-10,-29,7,3);g.FillEllipse(Brushes.Cornsilk,-14,-24,2,2);
     for(int s=-1;s<=1;s+=2){
      g.FillEllipse(Brushes.DarkOliveGreen,s*8-3.4f,-19,6.8f,8);
      g.FillEllipse(Brushes.Ivory,s*8-2,-18,2,2);
     }
     g.DrawArc(edge,-4,-12,8,4,10,160);
     if(level==3){
      var crown=new[]{new Point(-13,-35),new Point(-16,-48),new Point(-7,-43),new Point(0,-53),new Point(7,-43),new Point(16,-48),new Point(13,-35)};
      g.FillPolygon(Brushes.Gold,crown);g.DrawPolygon(edge,crown);g.FillEllipse(Brushes.Coral,-3,-44,6,6);
      g.FillRectangle(Brushes.LemonChiffon,-11,-38,22,2);
      Pet.Spark(g,15,-6,3+(float)Math.Sin(t*3),Brushes.White);
     }
    }
   }
   if(building||level==2){
    using(var stick=new Pen(Color.Sienna,3)){
     g.DrawLine(stick,-31,-24,-31,17);g.DrawLine(stick,-22,-24,-22,17);
     for(int j=0;j<6;j++)g.DrawLine(stick,-31,-21+j*7,-22,-21+j*7);
    }
   }
   if(building||glint){
    for(int i=0;i<14;i++){
     double u=(t*1.2+i*.233)%1;float x=(float)((i%2==0?1:-1)*(65-49*u));
     Pet.Spark(g,x,(float)(18-22*u-45*Math.Sin(Math.PI*u)),(float)(1.4+2*Math.Sin(Math.PI*u)),i%2==0?Brushes.Gold:Brushes.White);
    }
    if(building){
     g.FillRectangle(Brushes.DarkSlateGray,-33,44,66,7);
     g.FillRectangle(Brushes.Gold,-32,45,(float)(64*progress),5);
    }
   }
   g.Restore(save);
  }
 }
}

partial class World {
 sealed partial class CultureClub {
  internal Gazette panel;
  internal void Open(Pet target){
   if(panel==null||panel.IsDisposed)panel=new Gazette(this);
   panel.Choose(target??partner);
   if(!panel.Visible)panel.Show();
   panel.WindowState=FormWindowState.Normal;panel.Activate();
  }
  internal sealed class Gazette:Form {
   readonly CultureClub club;
   readonly Ensemble.CultureSpec rules;
   readonly CultureProgress book;
   readonly Timer pulse=new Timer{Interval=140};
   readonly Color ink=Color.FromArgb(39,73,63),mint=Color.FromArgb(30,121,96),sub=Color.FromArgb(90,110,91);
   readonly Color paper=Color.FromArgb(255,250,232),honey=Color.FromArgb(255,217,106);
   readonly Font mast,head,normal,small;
   readonly float scale;
   readonly Button build,store,auto,page,remove,copy;
   readonly Button[] seats=new Button[3],cabinet=new Button[4];
   readonly Pet[] samples={new Pet{mode=1},new Pet{mode=1},new Pet{mode=1}};
   readonly Pet[] row=new Pet[3];
   Pet focus;
   int offset;
   string note;
   double noteUntil;
   double Now{get{return club.w.clock.Elapsed.TotalSeconds;}}
   int Px(int n){return (int)Math.Round(n*scale);}
   public Gazette(CultureClub owner){
    club=owner;rules=owner.spec;book=owner.state;
    Text=rules.title+"   ·   "+Ensemble.Local.title;Icon=Program.Badge;
    AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
    var room=Screen.FromPoint(Cursor.Position).WorkingArea;
    using(var g=CreateGraphics())scale=Math.Max(.65f,Math.Min(g.DpiX/96,Math.Min((room.Height-78)/598f,(room.Width-22)/688f)));
    ClientSize=new Size(Px(688),Px(598));BackColor=paper;DoubleBuffered=true;
    FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;KeyPreview=true;
    mast=Face(26,true);head=Face(16,true);normal=Face(14,false);small=Face(12,false);
    Font=Face(13*scale,false);
    auto=Add(552,16,112,32,()=>{book.quiet=!book.quiet;Changed();});
    copy=Add(40,176,130,33,()=>Run(false));
    build=Add(393,176,132,33,()=>Run(true));
    store=Add(534,176,111,33,()=>{
     if(book.level==0||club.w.take!=null)return;
     book.stored=!book.stored;if(book.stored)club.Hide();Changed();
    });
    remove=Add(457,236,96,28,()=>{club.Select(null);Choose(null);});
    remove.Text="结束陪伴";
    page=Add(561,236,103,28,()=>{offset+=3;RefreshRow();});page.Text="换一组";
    for(int i=0;i<3;i++){
     int slot=i;seats[i]=Add(41+i*216,372,174,30,()=>{
      var p=row[slot];if(p==null||!p.inEnsemble||p.recycled){RefreshRow();return;}
      club.Select(p);Choose(p);Tell(p.Nick+" 被选作"+rules.traits[club.Role(p)]+"。");
     });
    }
    for(int i=0;i<4;i++){
     int slot=i;cabinet[i]=Add(42+i*162,514,118,30,()=>TryOn(slot));
    }
    copy.Text="发起模仿接力";
    KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
    pulse.Tick+=(s,e)=>{if(WindowState!=FormWindowState.Minimized)RefreshControls();};
    VisibleChanged+=(s,e)=>pulse.Enabled=Visible;
   }
   static Font Face(float size,bool bold){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
   Button Add(int x,int y,int width,int height,Action click){
    var b=new RoundDressButton{Bounds=new Rectangle(Px(x),Px(y),Px(width),Px(height)),ForeColor=mint,BackColor=Color.White,
     FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,UseMnemonic=false,TabStop=true};
    b.FlatAppearance.BorderColor=Color.FromArgb(210,219,190);
    if(y==176)b.canvas=Color.FromArgb(216,239,216);
    b.Click+=(s,e)=>click();Controls.Add(b);return b;
   }
   internal void Choose(Pet p){focus=p;offset=0;RefreshRow();}
   internal void RefreshRow(){
    var options=club.w.pets.Where(p=>p.inEnsemble&&!p.recycled).OrderBy(p=>p==focus?0:1).ToArray();
    if(offset>=options.Length)offset=0;
    for(int i=0;i<row.Length;i++)row[i]=i+offset<options.Length?options[i+offset]:null;
    page.Enabled=options.Length>3;RefreshControls();
   }
   void Changed(){club.dirty=true;club.Save();RefreshControls();}
   void Tell(string text){note=text;noteUntil=Now+7;Invalidate();}
   internal void TryOn(int i){
    if((book.found&(1<<i))==0)return;
    var who=club.partner??focus??row[0];
    if(who==null||!club.Free(who,Now)||!who.CanLearn(Now)&&who.Variant==0){
     Tell("请等这只墨灵回到桌面并结束当前动作。");return;
    }
    who.ShowTrend(1,i+1,Now+60);Tell(who.Nick+" 正在试穿「"+rules.names[i]+"」，一分钟后恢复。");
   }
   void Run(bool site){
    var w=club.w;
    var act=Ensemble.Local.acts.FirstOrDefault(x=>x.motion=="copy");
    string error=site?club.Build(Now):act==null?"当前扩展没有模仿动作。":w.CallAct(act,null,Now);
    if(error!=null){Tell(error);return;}
    if(w.closet!=null&&!w.closet.IsDisposed)w.closet.Hide();
    Close();
   }
   void RefreshControls(){
    bool locked=club.locked;
    auto.Text=book.quiet?"恢复自发模仿":"暂停自发模仿";
    auto.Enabled=!locked;
    remove.Enabled=club.partner!=null&&!locked;
    copy.BackColor=mint;copy.ForeColor=Color.White;
    build.Text=book.level==3?rules.encore:rules.build;
    build.Enabled=!locked&&(book.level==3||book.foil>=rules.costs[book.level]);
    build.BackColor=build.Enabled?honey:Color.White;build.ForeColor=ink;
    store.Enabled=book.level>0&&club.w.take==null&&!locked;
    store.Text=book.stored?"摆回桌面":"收起神像";
    for(int i=0;i<3;i++){
     var p=row[i];var b=seats[i];b.Visible=p!=null;
     if(p==null)continue;
     bool chosen=club.partner==p;
     var pill=(RoundDressButton)b;
     var behind=chosen?Color.FromArgb(255,236,172):Color.FromArgb(255,254,248);
     if(behind!=pill.canvas){pill.canvas=behind;pill.Invalidate();}
     b.BackColor=chosen?honey:Color.White;b.ForeColor=chosen?ink:mint;
     b.Text=chosen?"正在陪伴":"选 "+p.Nick;
     b.Enabled=!locked&&p.inEnsemble&&!p.recycled;
    }
    for(int i=0;i<4;i++){
     bool owned=(book.found&(1<<i))!=0;
     cabinet[i].Text=owned?rules.names[i]+"  ·  试穿":"尚未发现";
     cabinet[i].Enabled=owned;
    }
    Invalidate();
   }
   void Say(Graphics g,string words,Font font,Color color,int x,int y,int width,int height,bool center=false){
    using(var brush=new SolidBrush(color))
    using(var style=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
     g.DrawString(words,font,brush,new RectangleF(x,y,width,height),style);
   }
   static void Box(Graphics g,Color color,int x,int y,int width,int height,int r){
    using(var b=new SolidBrush(color))using(var shape=new GraphicsPath()){
     int d=2*r;shape.AddArc(x,y,d,d,180,90);shape.AddArc(x+width-d,y,d,d,270,90);
     shape.AddArc(x+width-d,y+height-d,d,d,0,90);shape.AddArc(x,y+height-d,d,d,90,90);
     shape.CloseFigure();g.FillPath(b,shape);
    }
   }
   protected override void OnPaint(PaintEventArgs e){
    base.OnPaint(e);var g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    double now=Now;
    Say(g,rules.title,mast,ink,24,10,149,42);
    Say(g,"第 "+book.round.ToString("D2")+" 期    /    "+(book.quiet?"已暂停":new[]{"初见","围观","风靡","退潮"}[club.Phase]),normal,mint,169,16,240,33);
    Box(g,Color.FromArgb(216,239,216),24,61,640,163,21);
    Say(g,"流行中   ·   "+rules.members[book.form-1],head,ink,40,71,228,30);
    int left=(int)Math.Ceiling(Math.Max(0,rules.minutes*60-book.age));
    Say(g,"本期 "+book.students.Count+" 只参与    "+(left/60)+" 分 "+(left%60).ToString("D2")+" 秒后换期",normal,mint,40,102,273,26);
    Say(g,rules.headlines[club.Phase],small,ink,40,128,339,25);
    Say(g,"每期首次跟学可带回一片金箔",small,sub,177,176,202,33);
    var art=g.Save();g.TranslateTransform(590,127);g.ScaleTransform(1.06f,1.06f);
    SiteArt(g,now,book.level==0?3:book.level,false,0,false);g.Restore(art);
    Say(g,book.level==0?"金蛋神像  ·  预览":rules.stages[book.level-1],head,ink,393,71,165,30);
    int total=rules.costs[Math.Min(book.level,2)];
    Say(g,"金箔  "+book.foil+(book.level==3?"   已竣工":" / "+total),normal,mint,393,104,153,26);
    Box(g,Color.White,393,139,123,10,5);int span=(int)(123*Math.Min(1,book.foil/(double)total));
    if(span>1)Box(g,Color.Goldenrod,393,139,span,10,Math.Min(5,span/2));
    Say(g,"选择奶伴",head,ink,24,234,96,32);
    Say(g,club.partner==null?"挑一只，保留它原来的作息":club.partner.Label+"   ·   "+rules.traits[club.Role(club.partner)],normal,mint,120,234,325,32);
    for(int i=0;i<3;i++){
     int x=24+216*i;var p=row[i];
     Box(g,p!=null&&p==club.partner?Color.FromArgb(255,236,172):Color.FromArgb(255,254,248),x,272,208,143,17);
     if(p==null){Say(g,"等待更多伙伴",normal,sub,x,295,208,76,true);continue;}
     var model=samples[i];model.index=p.index;model.dress=p.dress;model.RestoreMember((int)p.Member);
     model.lookX=(float)Math.Sin(now*2+i);
     var pose=g.Save();g.TranslateTransform(x+40,312);g.ScaleTransform(1.45f,1.45f);
     if(model.FullLook)model.MiniLook(g,now,false);g.Restore(pose);
     Say(g,p.Label,head,ink,x+73,282,132,28);
     Say(g,rules.traits[club.Role(p)],normal,mint,x+73,309,126,22);
     Say(g,rules.skills[club.Role(p)],small,sub,x+4,336,200,28,true);
    }
    int count=Enumerable.Range(0,4).Count(i=>(book.found&(1<<i))!=0);
    Say(g,"稀有变形   "+count+" / 4",head,ink,24,419,168,32);
    Say(g,"跟学时有机会学歪，点已收藏的造型让奶伴试穿一分钟",small,sub,197,419,464,32);
    for(int i=0;i<4;i++){
     bool known=(book.found&(1<<i))!=0;
     var slot=g.Save();g.TranslateTransform(101+i*162,486);g.ScaleTransform(1.36f,1.36f);
     Pet.DrawSpecimen(g,i+1,known,now);g.Restore(slot);
    }
    Say(g,club.locked?"扩展进度无法读写，原记录已保留。":now<noteUntil?note:book.report,normal,mint,24,553,640,32,true);
   }
   protected override void Dispose(bool disposing){
    if(disposing){pulse.Dispose();foreach(var p in samples)p.win.Dispose();mast.Dispose();head.Dispose();normal.Dispose();small.Dispose();}
    base.Dispose(disposing);
   }
  }
 }
}

partial class Pet {
 internal static void DrawSpecimen(Graphics g,int index,bool known,double t){
  var outline=VariantShape(index);
  using(var fill=new SolidBrush(!known?Color.FromArgb(189,203,181):index==4?Color.SlateBlue:index==2?Color.Ivory:Color.FromArgb(255,209,106)))
  using(var line=new Pen(known?Color.Peru:Color.FromArgb(150,176,147),1)){
   g.FillPolygon(fill,outline);g.DrawPolygon(line,outline);
  }
  if(!known){
   using(var q=new Pen(Color.Ivory,2.4f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
    g.DrawArc(q,-3,-7,6,6,180,225);g.DrawLine(q,2,-2,0,0);g.FillEllipse(Brushes.Ivory,-1,2,2,2);
   }
   return;
  }
  PaintVariant(g,index,t,1);
  float y=index==2?-4:index==1?-18:-13;
  for(int s=-1;s<=1;s+=2)g.FillEllipse(Brushes.Black,s*3.5f-1.3f,y-1.4f,2.6f,3);
 }
}
