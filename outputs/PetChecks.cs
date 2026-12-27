using System;
using System.Drawing;
using System.Linq;
using System.IO;
using P=System.IntPtr;
using System.Windows.Forms;

partial class World {
 public static void RunPetChecks(){
  try{PetChecks();File.WriteAllText("work/petchecks.txt","PASS");}
  catch(Exception ex){File.WriteAllText("work/petchecks.txt",ex.ToString());Environment.ExitCode=1;}
 }
 static void PetChecks(){
  var w=new World(true,12);
  try{
   w.PrepareCast();w.RideChecks();w.LiveEdgeChecks();w.VisitChecks();w.PaperChecks();w.TaleChecks();w.ComparePats();PetRun();ProfileCheck();
  } finally{w.ExitThreadCore();}
 }
 void PrepareCast(){
  foreach(var a in pets){
   PutAt(a,new Point(260+a.index*28,270));a.mode=1;a.job=6;a.left=70;a.fatigue=0;
   a.freeAt=a.point;a.busy=a.interrupt=a.invited=false;a.island=null;
  }
 }
 void RideChecks(){
  var p=pets[2];
  var rect=new Rectangle(-1330,140,1040,610);
  Verify(SideAt(new Point(-1326,324),rect)==-1&&SideAt(new Point(-288,374),rect)==1&&SideAt(new Point(-295,153),rect)==0,"ride edges");
  StartRide(p,new P(42),12,rect,-1,.65,false,2);var r=ride;
  Sit(r,34,false,Point.Empty,false,.05,false);int x=p.point.X;
  Verify(p.perched&&p.busy&&p.point.X<rect.Left,"attach second screen");
  for(int i=0;i<15;i++){
   rect.Offset(4,0);Verify(!RideMotion(r,rect,.02),"slow drag");
   Sit(r,34,false,Point.Empty,false,.02,false);
  }
  Verify(p.point.X==x+60,"rides along");
  r.visible=22;
  for(int i=0;i<30;i++)Sit(r,8,true,p.point,false,.02,false);
  Verify(p.doze&&p.squeeze>.95&&p.dodge>.9&&rect.Contains(p.point),"collapse");
  for(int i=0;i<30;i++)Sit(r,34,false,p.point,true,.02,true);
  Verify(p.paperBall&&p.squeeze<.1&&p.dodge<.01,"resume");
  r.visible=174;
  for(int i=0;i<220;i++)ChangeShift(r,.02,10,true);
  Verify(!p.busy&&r.pet!=p&&r.pet.busy&&r.relief==null,"shift change");
  r.visible=4;
  for(int i=0;i<5;i++){rect.Offset(65,0);RideMotion(r,rect,.02);}
  Verify(RideMotion(r,rect,.02),"hard stop");
  var q=r.pet;BeginFall(11,true);Fall(11.9);Verify(q.shape==8,"parachute");Fall(14);
  Verify(ride==null&&!q.busy&&!q.flying&&Area.Contains(q.point)&&q.mind.slips==1,"recover");
  using(var f=new Form{StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(160,130,420,320),TopMost=true,ShowInTaskbar=false}){
   f.Show();Application.DoEvents();Rectangle b;Verify(Outer(f.Handle,out b),"ride window rect");
   StartRide(p,f.Handle,(uint)own,b,1,.47,true,14);r=ride;
   Sit(r,0,true,Point.Empty,false,.12,false);
   p.win.PaintAt(p,15,true);Application.DoEvents();
   Verify(p.win.Visible&&GetAncestor(Sprite.WindowFromPoint(p.point),2)==f.Handle,"window companion click through");
   p.win.Hide();f.Close();EndRide(16);
  }
  Verify(!p.busy&&!p.perched&&p.onWindow==P.Zero,"dismiss");
  PutAt(p,new Point(385,275));StartRide(p,new P(42),13,new Rectangle(230,90,550,440),1,.5,true,18);
  BeginFall(18.2,true);Fall(18.4);Verify(p.flying&&ride==null,"jerk flies");
  for(int i=0;i<200&&p.flying;i++)Flight(p,.02,18.4+i*.02);
  Verify(p.rebounds>=2&&!p.flying,"jerk rebounds");
 }
}
partial class World {
 void VisitChecks(){
  PrepareCast();var a=pets[7];var b=pets[0];var m=new Point(355,265);
  OfferToPlayer(a,m,20);
  for(int i=0;i<280;i++)StoryBeat(20+.02*i,.02,m,true);
  Verify(moment!=null&&moment.phase>=1&&a.mind.given==1,"offered "+a.point+" phase "+(moment==null?-1:moment.phase)+" g "+a.mind.given+" busy "+a.busy+" held "+a.held);
  StoryBeat(25.7,.02,moment.at,true);
  Verify(moment.answered&&a.mind.thanks==1,"accepted");
  StoryBeat(29,.02,m,true);Verify(!a.busy&&moment==null,"gift released");
  OfferToPlayer(a,m,30);
  bool split=false;
  for(int i=0;i<840;i++){StoryBeat(30+.02*i,.02,m,true);split|=fruitSplit;}
  Verify(split&&moment==null&&a.eatEnd>40&&a.mind.thanks==1,"split and eat");
  OfferToPlayer(a,m,47);StoryBeat(47.1,.01,m,false);
  Verify(moment==null&&!a.busy&&a.mind.thanks==1,"leave without penalty");
  foreach(var who in new[]{a,b}){
   double trust=who.trust;StartScene(who==b?Incident.Touch:Incident.Rub,50,m,who);
   for(int i=0;i<400;i++)StoryBeat(50+.02*i,.02,m,true);
   Verify(!who.busy&&who.trust>trust&&who.mind.approaches==1,"quiet touch");
  }
  a.angry=64;Pat(a,60);a.Pose(61,m);Verify(a.shamUntil>61,"pretend sleep");
  a.Pose(62,Point.Empty);Verify(a.peeking,"peek");a.Pose(63,a.point);Verify(!a.peeking,"caught");
  a.pickedFrom=m;Launch(a,m,680,84,70);for(int i=0;a.flying&&i<400;i++)Flight(a,.015,70+.015*i);
  Verify(!a.flying&&moment!=null&&moment.kind==Incident.Again,"one more time");
  EndScene(76);b.pickedFrom=m;Launch(b,m,710,60,80);for(int i=0;b.flying&&i<400;i++)Flight(b,.015,80+.015*i);
  Verify(!b.flying&&moment!=null&&moment.kind==Incident.Comfort,"shy rebound");
  EndScene(85);
  for(int i=0;i<8;i++){
   var p=pets[i];using(var bmp=new Bitmap(80,80))using(var g=Graphics.FromImage(bmp)){
    foreach(Gesture action in Enum.GetValues(typeof(Gesture))){
     p.Act(action,.73,m);React(p,90,.02,m,false,false);g.ResetTransform();g.TranslateTransform(40,40);p.Draw(g,90);
    }
    p.gesture=Gesture.None;
   }
  }
 }
}
partial class World {
 void PaperChecks(){
  PrepareCast();var a=pets[7];var b=pets[11];b.birth=DateTime.UtcNow.Ticks;
  var center=new Point(455,300);
  var area=new Rectangle(350,212,177,97);
  avoid.Clear();avoid.Add(center);Verify(!ClearBox(area),"skip icon");avoid.Clear();
  Verify(ClearBox(area)&&Arrange(97,area,false),"photo area");
  Verify(moment.cast.Contains(b)&&extra==b.index,"photobomb");
  for(int i=0;i<600;i++)StoryBeat(97+i*.02,.02,Point.Empty,true);
  Verify(moment==null&&lastPic!=null&&lastPic.surprise==11&&proof!=null&&city.album.Count==0,"private photo");
  proof.Save("work/Postcard.png");Keep();Keep();Verify(city.album.Count==1,"keep once");
  var copy=CaptureCity();Verify(copy.album.Count==1&&!ReferenceEquals(copy.album[0].ids,city.album[0].ids),"album snapshot");
  OpenAlbum();Application.DoEvents();Verify(gallery.Visible,"album window");gallery.Close();
  Place(Craft.Paper,new Rectangle(355,249,200,102));
  var z=patches.Last();var locations=Enumerable.Range(0,25).Select(i=>new Point(380+i*6,291+(int)(20*Math.Sin(i*.26)))).ToArray();
  foreach(var p in pets){p.busy=p!=a&&p!=b;p.mode=1;p.job=6;p.cry=p.angry=p.shamUntil=p.eatEnd=0;p.interrupt=false;}
  for(int j=0;j<3;j++){
   double t=120+j*25;
   BeginSign(z,locations[0]);foreach(var dot in locations.Take(j==2?13:25))ExtendSign(dot);
   FinishSign(t);PrepareLesson(t+2,true);
   Verify(moment!=null&&moment.kind==Incident.Sign&&moment.cast.Length==2,"lesson cast");
   if(j==2)Verify(completing&&firstStep>=9&&firstStep<=16,"finish half");
   for(int i=0;i<1000&&moment!=null;i++)StoryBeat(t+2+i*.02,.02,Point.Empty,true);
   Verify(moment==null&&lesson==null&&!a.busy&&!b.busy&&a.mind.secret!=null&&b.mind.secret!=a.mind.secret,"apprentice");
  }
  Verify(a.mind.completions==1&&z.spec.dots.Count>=400,"draw behind you");
  using(var bmp=new Bitmap(448,256))using(var g=Graphics.FromImage(bmp)){
   g.TranslateTransform(224,128);g.ScaleTransform(2,2);z.tile.Draw(g,197);bmp.Save("work/Sign.png");
  }
  BeginSign(z,locations[0]);foreach(var q in locations.Skip(10))ExtendSign(q);
  FinishSign(201);PrepareLesson(202.8,false);
  Verify(completing&&leftDrawing,"left drawing");
  RemovePatch(z);Verify(moment==null&&!a.busy&&paper==null,"cancel paper");
  savePath="work/pet-roundtrip.dat";var q2=new World(true,9);
  try{
   using(var stream=new MemoryStream()){
    using(var wr=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))StoreCity(wr);
    stream.Position=0;q2.GrowTo(pets.Length);
    using(var rd=new BinaryReader(stream))q2.ReadCity(rd);
   }
   Verify(q2.city.album.Count==1&&q2.pets[7].mind.secret==a.mind.secret&&q2.pets[7].mind.thanks==a.mind.thanks,"persistent pet");
  }finally{q2.ExitThreadCore();}
 }
}
partial class World {
 void TaleChecks(){
  PrepareCast();var kid=pets[11];var a=pets[2];var b=pets[7];kid.birth=DateTime.UtcNow.Ticks;
  var group=new[]{kid,a,b};var center=new Point(395,262);
  foreach(var action in new[]{Incident.Mistake,Incident.Cloud,Incident.Glide,Incident.Frame,Incident.Stocking}){
   for(int run=0;run<3;run++){
    double t=250+run*42;bool seen=false;a.frameUntil=t+2;
    Verify(TellAt(action,center,t,group),"story start "+action);
    for(int i=0;i<1420&&moment!=null;i++){
     var pos=run==0?Offset(center,0,-9):Point.Empty;
     if(run==2&&moment.phase>=1){Grab(moment.lead);Verify(moment==null,"interrupt "+action);Drop(center,true);break;}
     StoryBeat(t+.02*i,.02,pos,run==0);
     if(moment!=null)seen|=moment.answered;
    }
    Verify(moment==null&&group.All(x=>!x.busy&&!x.held&&x.gesture==Gesture.None),"story settle "+action);
    if(action==Incident.Stocking)Verify(seen==(run==0),"gift respond");
   }
  }
  Verify(kid.mind.glides==2&&kid.mind.tricks==2,"little memories");
  PrepareCast();a.angry=b.angry=kid.angry=0;kid.cry=a.cry=b.cry=0;
  PutAt(kid,a.point);PutAt(b,Offset(a.point,45,0));
  Grab(a);Verify(moment!=null&&moment.kind==Incident.Carry,"passenger");
  Drop(center,true);
  for(int i=0;i<280;i++)StoryBeat(.02*i,.02,center,true);
  Verify(moment==null&&!kid.busy&&kid.homeId==null,"child independent");
  a.homeId=b.homeId="test";indoors.Add(a);b.fish=true;NightWatch(600);
  Verify(onWatch.ContainsKey("test"),"waiting at night");indoors.Add(b);NightWatch(601);
  Verify(!onWatch.ContainsKey("test"),"home again");indoors.Clear();b.fish=false;
  party=0;underway=true;arena=center;a.seated=0;
  for(int j=0;j<120;j++)Picnic(700+j*.02,.02,Offset(center,37,8),true);
  Verify(a.mind.served==1&&scene.plate>.99,"picnic guest");
  for(int j=0;j<120;j++)Picnic(703+j*.02,.02,Point.Empty,false);
  Verify(scene.plate<.01,"take back plate");Finish(708);
 }
}
partial class World {
 static void PetRun(){
  var w=NewStory(12);var results=new System.Collections.Generic.Dictionary<Incident,int>();
  try{
   var baby=w.pets[11];baby.parentA=7;baby.parentB=1;baby.birth=DateTime.UtcNow.Ticks;
   // Rotate returning to the desktop, keeping still, moving away, and leaving entirely.
   SmallScene prior=null;
   for(int i=0;i<45000;i++){
    double t=i*.04;
    Point mouse=t%210<26?absent:new Point(340+((i/410)%4)*48,245+(i/830)%3*40);
    if(w.moment!=null&&w.moment.kind==Incident.Offer&&w.moment.phase==1&&t%300<150)mouse=w.moment.at;
    if(i%7100==80)w.askFruit=true;
    w.weather=(i/1500)%2==0?1:0;
    w.DesktopLife(t,.04,mouse,mouse!=absent);
    if(prior!=w.moment&&w.moment!=null){
     var k=w.moment.kind;
     if(!results.ContainsKey(k))results[k]=0;
     results[k]++;
    }
    prior=w.moment;
    w.StoryStep(.04,mouse);
    if(i%25!=0)continue;
    foreach(var p in w.pets){
     int member=(w.Acting(p)?1:0)+(w.builder==p?1:0)+w.errands.Count(o=>o.a==p||o.b==p);
     Verify(member==(p.busy?1:0)&&!(p.busy&&p.invited),"overlap "+p.index+" "+p.activity+" at "+t);
     Verify(!double.IsNaN(p.px)&&!double.IsNaN(p.py)&&p.mind.notes.Count<=20&&p.mind.ties.Count<=15,"drift");
    }
    Verify(w.city.stores.All(x=>x.Balanced()),"pet run food");
   }
   Verify(results.ContainsKey(Incident.Offer)&&results.Count>=3&&w.pets.All(p=>p.mind.meals>0),"autonomy");
   File.WriteAllText("work/pet-run.txt","1800 simulated seconds, 12 pets, 45000 steps\r\n"+
    string.Join("   ",results.Select(k=>k.Key+" "+k.Value))+"\r\nno double booking, all ate, food balanced, bounded memories\r\nPASS");
  }finally{w.ExitThreadCore();}
 }
 static void ProfileCheck(){
  var path="work/prePet/original.dat";
  if(!File.Exists(path))return;
  var a=new World(true);var b=new World(true);
  try{
   a.RestoreLife(ReadPayload(path));
   int n=a.pets.Length;
   var p=a.pets[2];int initial=p.mind.thanks;
   p.mind.thanks++;p.mind.company+=32.5;
   a.city.accompany=false;
   a.lastPic=new Portrait{ids=new[]{1,2},styles=new[]{0,1},sizes=new[]{100,100},date="test"};
   a.city.album.Add(a.lastPic);a.savePath="work/profile-upgrade.dat";
   a.testing=false;
   try{a.Save(true);p.mind.thanks++;a.lastPic.ids[1]=5;a.saving.Wait();}
   finally{a.testing=true;}
   b.RestoreLife(ReadPayload(a.savePath));
   Verify(n==b.pets.Length&&b.pets[2].mind.thanks==initial+1&&!b.city.accompany&&b.city.album.Last().ids[1]==2,"snapshot isolation");
   for(int i=0;i<n;i++){
    var q=a.pets[i];var v=b.pets[i];
    Verify(q.birth==v.birth&&q.parentA==v.parentA&&q.parentB==v.parentB&&q.mate==v.mate&&q.trust==v.trust&&q.bonds.SequenceEqual(v.bonds),"profile family");
   }
   Verify(a.city.land==b.city.land&&a.city.plots.Count==b.city.plots.Count&&a.Journal()==b.Journal(),"profile world");
   File.AppendAllText("work/pet-run.txt","\r\n"+n+" residents, family, trust, ground, journal, async album snapshot PASS");
  }finally{a.ExitThreadCore();b.ExitThreadCore();}
 }
}
partial class World {
 void ComparePats(){
  PrepareCast();
  using(var bmp=new Bitmap(1040,435))using(var g=Graphics.FromImage(bmp)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.Clear(Color.FromArgb(255,252,239));
   LabelAt(g,"摸摸头",24,14,25,Color.DarkSlateGray,true);
   LabelAt(g,"同一次轻触，八种回应",134,22,16,Color.Teal,false);
   for(int i=0;i<8;i++){
    var p=pets[i];p.scared=p.angry=p.cry=p.patUntil=p.eatEnd=p.shamUntil=p.shamStart=p.frameUntil=p.land=0;
    p.loveUntil=p.hugEnd=0;p.gesture=Gesture.None;p.mind.feelings=new double[5];p.lookX=p.lookY=0;
    int x=70+i*128;
    Pat(p,42);
    for(int j=0;j<3;j++){
     var state=g.Save();g.TranslateTransform(x,133+j*108);g.ScaleTransform(2.45f,2.45f);
     double t=42+(j==0?.28:j==1?.85:1.29);
     React(p,t,.02,Offset(p.point,0,-15),false,false);p.Draw(g,t);g.Restore(state);
     Verify(p.squish>=-.33&&p.squish<=.34&&p.shape==0,"pat elastic "+i);
    }
    LabelAt(g,Pet.traits[i],x-Pet.traits[i].Length*8,395,16,Color.DarkSlateGray,true);
   }
   bmp.Save("work/Pats.png");
  }
 }
}
partial class World {
 string EdgeState(Ride r) {
  P front=GetForegroundWindow();
  Rectangle b;bool outer=Outer(r.handle,out b);
  return " now "+(front==P.Zero?"no foreground":front==r.handle?"test host":"other window")+" full="+Fullscreen(front)+" minimize="+IsIconic(r.handle)+
   " outer="+outer+" gap="+(outer?Gap(r,b):-3)+" still="+(ride==r)+" concealed="+r.concealed+" falling="+r.freefall;
 }
 void LiveEdgeChecks(){
  var a=pets[6];
  using(var f=new Form{StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(105,113,530,335),TopMost=true,ShowInTaskbar=false})
  using(var cover=new Form{StartPosition=FormStartPosition.Manual,TopMost=true,ShowInTaskbar=false}){
   f.Show();Application.DoEvents();
   Rectangle rect;Verify(Outer(f.Handle,out rect),"test frame");
   StartRide(a,f.Handle,(uint)own,rect,-1,.54,true,1);
   var r=ride;
   // Native geometry and hit-tests stay live. Specify which test window is
   // in front without stealing the user's focus or overriding fullscreen rules.
   var live=GetForegroundWindow();
   if(Fullscreen(live)){
    FollowHost(1.01,.01,Point.Empty,live);Verify(r.concealed,"suppress fullscreen");
   }
   FollowHost(1.02,.02,Point.Empty,f.Handle);
   Verify(r.pet==a&&!r.concealed&&r.anchor!=Point.Empty,"follow native"+EdgeState(r));
   var initial=r.anchor;
   for(int j=0;j<5;j++){
    f.Location=Offset(f.Location,6,3);Application.DoEvents();FollowHost(1.04+j*.02,.02,Point.Empty,f.Handle);
   }
   Verify(!r.concealed&&r.anchor.X-initial.X>=24&&r.anchor.Y-initial.Y>=12,"follow native move "+r.anchor+" from "+initial);
   cover.Bounds=new Rectangle(r.anchor.X-60,r.anchor.Y-80,200,175);
   cover.Show(f);Application.DoEvents();FollowHost(1.18,.02,Point.Empty,cover.Handle);Verify(r.concealed,"occlusion");
   cover.Close();Application.DoEvents();FollowHost(1.2,.02,Point.Empty,f.Handle);
   Verify(!r.concealed,"restore visible"+EdgeState(r));
   ShowWindow(f.Handle,6);Application.DoEvents();FollowHost(1.22,.02,Point.Empty,P.Zero);
   Verify(r.freefall>=0&&a.busy&&!a.perched,"minimize"+EdgeState(r));
   Fall(1.84);Verify(a.shape==8,"umbrella");Fall(3.25);Verify(ride==null&&!a.busy,"land");
   f.Close();
  }
 }
}
