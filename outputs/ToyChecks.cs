using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;

partial class World {
 [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr process,uint flags);
 public static void TestToys(){
  var report=new StringBuilder();
  try{
   Directory.CreateDirectory("work/toys");
   TestWave(report);
   var w=new World(true,12);
   try{w.PartyGames(report);w.DesktopToys(report);w.HatchCheck(report);w.RecallCheck(report);}finally{w.ExitThreadCore();}
   CheckToyProfile(report);
   using(var f=new ToyRoom())f.TestViews(report);
   report.AppendLine("PASS");
  }catch(Exception err){report.AppendLine(err.ToString());Environment.ExitCode=1;}
  File.WriteAllText("work/toys.txt",report.ToString());
 }
 static void TestWave(StringBuilder log){
  var wave=new Invitation();int replies=0;
  for(int i=0;i<180;i++)if(wave.Read(new Point(550+i*3,275),i*.02,true))replies++;
  Verify(replies==0,"straight line triggers");
  for(int i=0;i<300;i++)if(wave.Read(new Point(400+(int)(13*Math.Sin(i*.48)),300),6+i*.02,true))replies++;
  Verify(replies==0,"shaky hand");
  for(int i=0;i<300;i++)if(wave.Read(new Point(400+(int)(48*Math.Sin(i*.48)),300),14+i*.02,false))replies++;
  Verify(replies==0,"outside desktop");
  for(int i=0;i<80;i++)if(wave.Read(new Point(400+(int)(43*Math.Sin(i*.189)),300),24+i*.02,true))replies++;
  Verify(replies==1,"two strokes "+replies);
  log.AppendLine("Wave recognizer: deliberate gesture once, straight line, jitter and blocked input ignored.");
 }
 // Feed only screen positions to play the games. No score, time or state shortcuts.
 static Point Demonstrate(Plaything a){
  const int off=-999;
  if(a.Won||a.time<.72)return new Point(off,off);
  if(a.kind==ToyKind.Hatch)return a.time<2.35?absent:Point.Empty;
  var monitor=a as PetComputer;
  if(monitor!=null)return a.time<1.7?new Point(-22,-9):new Point(22,-21);
  var ball=a as BeachBall;
  if(ball!=null)return new Point((int)Math.Round(ball.x),(int)Math.Round(ball.y+18));
  var pod=a as Dandelion;
  if(pod!=null)return new Point((int)(36*Math.Sin((a.time-.72)*6)),-16);
  var c=a as PaperCups;
  if(c!=null)return a.time>c.Finish+.25?new Point(c.cups[c.hiding].X,14):new Point(off,off);
  if(a.kind==ToyKind.Firefly){
   double travel=a.time-.72;
   if(travel<2.95)return new Point((int)(95*Math.Sin(travel*4-1.56)),-25+(int)(16*Math.Sin(travel*12)));
   if(travel<3.8)return new Point(0,5);
   var f=(Fireflies)a;
   return f.caught==0?Point.Round(f.lights[f.delivered]):Fireflies.Door;
  }
  double u=Math.Min(1,Math.Max(0,(a.time-1.88)/2.1));
  return new Point((int)(-53+u*114),(int)(17-u*40));
 }
 void PartyGames(StringBuilder log){
  sandbox=true;PrepareCast();avoid.Clear();
  var at=new Point(400,246);
  var a=pets[2];var b=pets[7];var mid=new[]{a,b};
  double time=8;int played=0;
  for(int game=0;game<6;game++){
   for(int test=0;test<6;test++){
    bool participate=test<3;
    double dt=new[]{.015,.033,.085,.04,.021,.032}[test];
    var cast=test==1||test==3?new[]{a}:mid;
    int before=a.mind.toyWins;
    StartToy((ToyKind)game,time,at,cast,game+test*9);
    var chosen=toy;
    bool stopped=false;
    for(int i=0;i<4200&&toy!=null;i++){
     time+=dt;var pt=participate?Demonstrate(toy):absent;
     var start=a.point;
     StoryBeat(time,dt,Offset(at,pt.X,pt.Y),pt!=absent);
     Verify(Distance(start,a.point)<=dt*117+1.5,"walk cap "+game);
     if(test==4&&chosen.time>3.1){
      Grab(b);Verify(toy==null&&!a.busy&&!a.inCup&&!a.bubbleRide,"hold partner "+game);Drop(at,true);stopped=true;break;
     }
     if(test==5&&chosen.time>3.1){
      Grab(a);Verify(toy==null&&!b.busy&&!a.inCup&&!a.bubbleRide,"hold lead "+game);Drop(at,true);stopped=true;break;
     }
    }
    Verify(stopped==(test>=4)&&toy==null&&moment==null&&mid.All(p=>!p.busy&&!p.inCup&&!p.bubbleRide&&!p.held),"cleanup "+game+" "+test);
    Verify(chosen.Won==participate&&a.mind.toyWins-before==(participate?1:0),"toy result "+game+" run "+test+" ended "+chosen.time+" "+chosen.hint);
    if(participate)played++;
   }
  }
  Verify(a.mind.toys==63&&b.mind.toys==63&&a.mind.ballRecord==3&&b.mind.toyWins==12,"collection");
  for(int seed=0;seed<120;seed++){
   var cups=new PaperCups(seed);
   for(int j=0;j<240&&cups.time<cups.Finish+.1;j++)cups.Tick(.04,Point.Empty,false);
   Verify(cups.cups.Select(p=>p.X).Distinct().Count()==3,"unique cup landing");
   Point wrong=cups.cups[(cups.hiding+2)%3];
   for(int i=0;i<22;i++)cups.Tick(.04,wrong,true);
   Verify(!cups.Won&&cups.opened!=0,"wrong cup");
   Point right=cups.cups[cups.hiding];
   for(int i=0;i<22;i++)cups.Tick(.04,right,true);
   Verify(cups.Won&&cups.Score==1,"retry cup");
  }
  var pc=new PetComputer();for(int j=0;j<110;j++)pc.Tick(.04,Point.Empty,false);
  Verify(pc.pause>3.1&&pc.eaten==0,"mini cursor asleep");
  var sea=new BeachBall();for(int j=0;j<202;j++)sea.Tick(.04,Point.Empty,false);
  Verify(sea.passes>=3&&sea.hits==0,"bounce back "+sea.passes);
  for(int j=0;j<231;j++)sea.Tick(.03,new Point((int)sea.x,(int)sea.y+18),true);
  Verify(sea.hits>4&&sea.Won&&!sea.Done,"extended streak");
  for(int j=0;j<156;j++)sea.Tick(.03,absent,false);
  Verify(sea.Done,"finish long streak");
  var bb=new SoapBubble();bb.Tick(.04,new Point(-53,17),true);
  bb.Tick(.13,Point.Empty,false);Verify(!bb.flying,"no accidental flight");
  log.AppendLine(played+" successful rounds at 15/33/85 ms, 6 unattended, 12 interrupted, 120 cup shuffles + retries. Capped walk, no stray roles, one reward.");
 }
 void DesktopToys(StringBuilder log){
  PrepareCast();foreach(var a in pets){a.angry=a.cry=a.hugEnd=a.eatEnd=a.scared=a.shamUntil=0;}
  avoid.Clear();var p=new Point(407,278);city.playByThemselves=false;
  avoid.Add(p);Verify(!ToyPatch(p,true),"site overlaps icon");avoid.Clear();
  Verify(ToyPatch(p,true)&&!ToyPatch(new Point(25,60),true),"safe site");
  // DesktopLife is called by the real WinForms loop, including the tray request path.
  greet=false;nextMoment=1500;lastAway=0;QueueToy(3,1100,true);
  for(int i=0;i<25;i++)DesktopLife(1100+i*.04,.04,p,true);
  Verify(toy!=null&&toy.kind==ToyKind.Cups,"manual tray start");
  var old=toy;paused=true;double start=old.time;
  DesktopLife(1101,.04,p,true);Verify(toy==old&&old.time==start,"pause");
  paused=false;PutAway(1102);Verify(moment==null&&pets.All(q=>!q.busy),"put away");
  city.inviteByWave=false;nextMoment=1500;
  for(int i=0;i<80;i++)DesktopLife(1110+i*.02,.02,Offset(p,(int)(44*Math.Sin(i*.19)),0),true);
  Verify(toy==null&&queuedToy<0,"disable wave");city.inviteByWave=true;
  for(int i=0;i<80;i++)DesktopLife(1120+i*.02,.02,Offset(p,(int)(44*Math.Sin(i*.19)),0),true);
  for(int i=0;i<24;i++)DesktopLife(1122+i*.02,.02,p,true);
  Verify(toy!=null,"gesture live dispatch");PutAway(1125);
  using(var menu=new ToolStripMenuItem()){
   for(int i=0;i<5;i++)FillPins(menu);
   Verify(menu.DropDownItems.Count==2,"wardrobe");
   var row=menu.DropDownItems[0] as ToolStripMenuItem;
   Verify(row.DropDownItems.Count==7,"pins");row.DropDownItems[4].PerformClick();
   Verify(pets[2].mind.wear==4,"wear");
   row.DropDownItems[0].PerformClick();Verify(pets[2].mind.wear==0,"unequip");
  }
  // A native layered prop over a test form must leave the window underneath clickable.
  using(var host=new Form{StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(104,120,448,267),TopMost=true,ShowInTaskbar=false}){
   host.Show();Application.DoEvents();
   var center=new Point(292,252);
   var game=new PetComputer();toyTile.paint=(g,t)=>game.Paint(g);toyTile.point=center;
   toyTile.onWindow=host.Handle;toyTile.win.RefreshInk();toyTile.win.PaintAt(toyTile,1300,true);
   Application.DoEvents();
   Verify(toyTile.win.Visible&&GetAncestor(Sprite.WindowFromPoint(center),2)==host.Handle,"native click-through");
   toyTile.win.Hide();toyTile.onWindow=IntPtr.Zero;toyTile.paint=null;host.Close();
  }
  log.AppendLine("Desktop: tray request, wave on/off, icon exclusion, pause, dismiss, wear/unwear, native layered sprite click-through.");
 }
 void HatchCheck(StringBuilder log){
  int picks=0;
  for(int i=0;i<16;i++)picks|=1<<SuggestToy();
  Verify(picks==63,"all toys available in rotation");
  sandbox=false;PrepareCast();
  var lead=pets[2];var partner=pets[7];double t=1600;
  lead.mind.toys=11;partner.mind.toys=20;city.starOffered=false;
  Verify(SharedToys()==31&&city.arrowKeeper<0,"shared toy count");
  var center=new Point(446,290);
  StartToy(ToyKind.Bubble,t,center,new[]{lead,partner},9);
  for(int i=0;i<990&&moment!=null;i++){
   Point p=Demonstrate(toy);t+=.023;
   StoryBeat(t,.023,Offset(center,p.X,p.Y),p!=absent&&p.X!=-999);
  }
  Verify(moment==null&&SharedToys()==63&&city.starOffered&&city.arrowKeeper==lead.index,"secret encounter automatically follows collection");
  lead.mind.wear=1;partner.mind.wear=5;lead.loveUntil=partner.loveUntil=0;
  React(lead,t,.02,lead.point,false,true);
  Verify(lead.hasArrow,"pocket");
  var view=new Rectangle(120,100,540,314);
  foreach(var a in pets)if(a!=lead&&a!=partner)a.placed=false;
  Verify(Arrange(t,view,false),"photo with toys");
  for(int i=0;i<350&&moment!=null;i++){t+=.03;StoryBeat(t,.03,absent,true);}
  Verify(lastPic!=null&&lastPic.pins.Contains(1)&&lastPic.pins.Contains(5)&&lastPic.keeper==lead.index,"album memento");
  var old=lastPic.Copy();lastPic.pins[0]=0;city.cursorBuddy=false;lead.mind.wear=2;
  Verify(old.pins[0]!=0&&old.keeper==lead.index,"frozen accessories");
  using(var card=Develop(old))card.Save("work/toys/kept.png",ImageFormat.Png);
  old.pins=null;old.keeper=-1;using(var card=Develop(old))Verify(card.Width==640,"legacy photo");
  React(lead,t,.02,lead.point,false,true);Verify(!lead.hasArrow,"hide pocket");
  log.AppendLine("6 shared tokens -> 7th encounter -> adopted companion. Disable, posed accessories, album snapshot and legacy photo PASS.");
 }
 static void CheckToyProfile(StringBuilder log){
  var a=new World(true);var b=new World(true);
  try{
   string filename="work/preToys/original.dat";bool old=File.Exists(filename);
   if(old){
    a.RestoreLife(ReadPayload(filename));
    Verify(a.city.inviteByWave&&a.city.playByThemselves&&a.pets.All(p=>p.mind.toys==0),"default old profile");
   }
   int n=a.pets.Length;
   a.city.cursorBuddy=false;a.city.bringToysHome=false;a.city.arrowKeeper=2;a.city.starOffered=true;
   a.city.album.Add(new Portrait{ids=new[]{1,2},pins=new[]{1,5},keeper=2,sizes=new[]{100,100},styles=new[]{0,1},date="test"});
   a.city.inviteByWave=a.city.playByThemselves=false;var m=a.pets[2].mind;m.toys=47;m.wear=2;m.toyWins=16;m.ballRecord=3;
   a.savePath="work/toy-roundtrip.dat";a.testing=false;
   try{a.Save(true);a.city.album.Last().pins[1]=3;m.toys=0;m.wear=0;a.saving.Wait();}
   finally{a.testing=true;}
   b.RestoreLife(ReadPayload(a.savePath));var restored=b.pets[2].mind;
   Verify(n==b.pets.Length&&!b.city.playByThemselves&&!b.city.inviteByWave&&restored.toys==47&&restored.wear==2&&restored.toyWins==16&&restored.ballRecord==3,"save new toy fields");
   Verify(b.city.arrowKeeper==2&&b.city.starOffered&&!b.city.cursorBuddy&&!b.city.bringToysHome&&b.city.album.Last().pins[1]==5&&b.city.album.Last().keeper==2,"pocket + wardrobe persistence");
   Verify(a.Journal()==b.Journal()&&a.city.land==b.city.land&&a.pets.All(p=>p.birth==b.pets[p.index].birth&&p.mate==b.pets[p.index].mate),"unrelated history");
   log.AppendLine((old?"Legacy save copy":"Dummy save")+" -> "+n+" pets, defaults, wardrobe, switches and concurrent snapshot isolation.");
  }finally{a.ExitThreadCore();b.ExitThreadCore();}
 }
 sealed partial class ToyRoom {
  public void TestViews(StringBuilder log){
   recording=true;
   using(var bmp=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
   using(var g=Graphics.FromImage(bmp)){
    for(int i=0;i<7;i++){
     SelectToy(i);
     for(int j=0;j<50;j++)Step(.02);
     DrawRoom(g,false);bmp.Save("work/toys/room"+i+".png",ImageFormat.Png);
     for(int j=0;j<850&&lab.toy!=null;j++){
      var pt=Demonstrate(lab.toy);
      cursor=pt.X<-200?absent:Offset(origin,(int)(pt.X*Zoom),(int)(pt.Y*Zoom));
      Step(.02);
      if(lab.toy!=null&&lab.toy.Since>2.8){
       DrawRoom(g,false);bmp.Save("work/toys/won"+i+".png",ImageFormat.Png);break;
      }
     }
     Verify(result!=null,"actual toy room "+page);
     cursor=absent;
    }
    Verify(wonMask==63&&lab.pets[2].mind.toys==63&&lab.city.arrowKeeper==2,"room rewards");
    for(int j=0;j<158;j++){Step(.02);}
    DrawRoom(g,false);bmp.Save("work/toys/epilogue.png",ImageFormat.Png);
    Verify(lab.pets[2].hasArrow,"arrow joins");
    OnKeyDown(new KeyEventArgs(Keys.D3));Verify(page==2,"keyboard tab");OnKeyDown(new KeyEventArgs(Keys.Right));Verify(page==3,"right key");
    OnKeyDown(new KeyEventArgs(Keys.Space));Verify(page==3&&lab.toy.time<.02,"replay");
    Verify(ButtonAt(new Point(74,562))==0&&ButtonAt(new Point(871,492))==6,"room controls");
    SelectToy(4);
    var proc=Process.GetCurrentProcess();DrawRoom(g,false);uint handles=GetGuiResources(proc.Handle,0);
    var clock=Stopwatch.StartNew();
    for(int j=0;j<200;j++){Step(.02);DrawRoom(g,false);}
    var end=GetGuiResources(proc.Handle,0);
    Verify(end<=handles+4,"GDI leak "+handles+" -> "+end);
    log.AppendLine("Room pointer replay 7/7. 200 full 960x624 renders in "+clock.ElapsedMilliseconds+"ms, GDI "+handles+" -> "+end+".");
   }
  }
 }
}


partial class World {
 void RecallCheck(StringBuilder log){
  PrepareCast();
  var a=pets[0];var b=pets[1];var room=pets[5];double t=105;
  PutAt(a,new Point(307,251));PutAt(b,new Point(355,251));
  a.useToys=b.useToys=true;a.mind.toys=63;b.mind.toys=0;
  a.friend=b;b.friend=a;a.meetTime=4.49;OfferFlower(a,b,t,.03);PassFlower(t+1);
  Verify(flowerTo==b&&a.passing==1&&b.passing==-1,"flower on its way");
  b.friend=null;PassFlower(t+1.9);Verify(flowerFrom==null&&a.passing==0&&b.passing==0&&b.mind.sprigs==0,"flower interrupted");
  b.friend=a;OfferFlower(a,b,t+4,.03);PassFlower(t+6.1);
  Verify(b.lentFlower>t+6&&b.ChosenPin(t+7)==3&&b.ChosenPin(t+54)==0&&b.mind.sprigs==1&&b.mind.toys==0,"a gift, no permanent unlock");
  a.friend=b.friend=null;a.meetTime=0;city.bringToysHome=false;
  a.homeId="practice";indoors.Add(a);room.sleepers=4;HouseKeepsakes(room,a.homeId);
  Verify(room.houseToys==0&&!AfterDark(11)&&AfterDark(0)&&AfterDark(19),"night controls");
  city.bringToysHome=true;HouseKeepsakes(room,a.homeId);room.twilight=true;
  Verify(room.houseToys==63,"bottle with toys");indoors.Clear();
  using(var sheet=new Bitmap(996,576,PixelFormat.Format32bppPArgb))
  using(var g=Graphics.FromImage(sheet)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   var main=LittleArt.C(0x214545);
   g.Clear(LittleArt.C(0xfffbef));
   LabelAt(g,"玩过以后",25,17,27,main,true);LabelAt(g,"墨灵把玩具带回了生活里",175,27,16,LittleArt.C(0x54756c),false);
   for(int j=0;j<6;j++){
    int x=j%3*324+14,y=j/3*245+69;
    Color paint=LittleArt.C(new[]{0x536382,0xb7e1d3,0xf5d6a6,0x8bd5d6,0x404d6b,0x9bcde5}[j]);
    LittleArt.Box(g,paint,x,y,316,233,20);
    var save=g.Save();g.TranslateTransform(x+158,y+117);
    float zoom=j==4?1.42f:j==2?2.91f:j==0?3.01f:3.35f;g.ScaleTransform(zoom,zoom);
    if(j==3||j==5){
     for(int r=0;r<11;r++)LittleArt.Line(g,Color.FromArgb(123,Color.White),.85f,(17*r)%73-39,6+(7*r)%12,(17*r)%73-30,6+(7*r)%12);
    }
    a.mode=1;a.immersed=0;a.shape=0;a.bath=a.fish=a.tending=a.perched=a.paperBall=false;
    a.shamUntil=a.loveUntil=a.joy=a.frameUntil=a.scared=a.angry=a.cry=a.patUntil=a.talkEnd=0;
    a.mood=Mood.开心;a.showToken=a.mind.wear=0;a.gesture=Gesture.None;a.hop=a.squish=0;
    a.lookX=-1;a.lookY=-1;a.scale=1;
    if(j==0)a.mode=0;
    if(j==1){
     LittleArt.Box(g,LittleArt.cream,-8,-26,51,49,4);
     LittleArt.Box(g,LittleArt.sea,-8,-26,51,9,3);
     for(int k=0;k<4;k++)LittleArt.Line(g,LittleArt.C(0xb4d3c6),1.6f,12,-8+4*k,28+k%2*6,-8+4*k);
     g.TranslateTransform(-17,0);a.perched=a.paperBall=true;a.arrival=4;
    }
    if(j==2){
     g.TranslateTransform(-23,0);a.lookX=1;a.Draw(g,2.1);g.TranslateTransform(46,0);
     b.lentFlower=56;b.mode=1;b.mood=Mood.害羞;b.lookX=-1.4f;
     b.patUntil=b.angry=b.shamUntil=b.scared=b.loveUntil=b.talkEnd=b.hugEnd=0;
     b.gesture=Gesture.None;b.shape=0;b.Draw(g,2.1);
    }
    if(j==3){a.fish=true;a.immersed=1;}
    if(j==5){a.bath=true;a.immersed=1;}
    if(j==4)room.Bottle(g,8.6);else if(j!=2)a.Draw(g,j==1?3.2:j==5?2.73:1.9);
    g.Restore(save);
    string label=new[]{"梦到那只小光标","陪班时自己顶球","聊天时送你一朵花","把纸船放进池塘","归家时留一盏灯","泡泡里也有一双眼睛"}[j];
    LabelAt(g,label,x+(316-label.Length*18)/2,y+188,18,j==0||j==4?LittleArt.cream:main,true);
   }
   sheet.Save("work/toys/after.png",ImageFormat.Png);
  }
  log.AppendLine("Six home habits, interrupted and successful flower handoff, temporary gift, day/night, house inventory and opt-out.");
 }
}
