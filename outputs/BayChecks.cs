using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
partial class World {
 public static void BayTests(){
  var log=new StringBuilder();
  try{
   Directory.CreateDirectory("work/bay");
   DropCheck(log);RodCheck(log);
   var w=new World(true,12);
   try{
    using(var f=new BayWindow(w,true,new Random(1723)))f.Examine(log);
    w.ShoalCheck(log);
    using(var f=new BayWindow(w,false,new Random(9)))f.VerifyPause(log);
   }finally{w.ExitThreadCore();}
   BayProfile(log);DeliveryCheck(log);
   log.AppendLine("PASS");
  }catch(Exception e){log.AppendLine(e.ToString());Environment.ExitCode=1;}
  File.WriteAllText("work/bay.txt",log.ToString());
 }
 static void DropCheck(StringBuilder log){
  Verify(Loot.Notes.Length==24&&Loot.Notes.All(s=>s.Split('|').Length==2)&&Loot.Names.Distinct().Count()==24,"unique catalog");
  var r=new Random(9331);var c=new Cabinet();
  c.Tick(.2,false,r);c.Tick(3600,true,r);c.Tick(-1,true,r);
  Verify(c.seconds==0&&c.remainder==0,"idle and invalid time");
  for(int i=0;i<1439;i++)c.Tick(.125,true,r);
  Verify(c.Count()==0&&c.remainder==179.875,"not enough time");
  c=c.Copy();c.Tick(.125,true,r);
  Verify(c.seconds==180&&c.remainder==0,"one time roll");
  c.Roll(FindReason.Company,r);c.Roll(FindReason.Game,r);c.seconds+=44;
  for(int i=0;i<2000;i++)Verify(c.Roll(FindReason.Company,r)==-1&&c.Roll(FindReason.Game,r)==-1,"anti-spam");
  c.seconds++;c.Roll(FindReason.Game,r);Verify(c.careAt==270&&c.gameAt==270,"independent cooldowns");
  c.seconds+=45;c.Roll(FindReason.Company,r);Verify(c.careAt==360,"cooldown expires");
  var damaged=new Cabinet{seconds=double.NaN,remainder=double.PositiveInfinity,house=1,bobber=5,latest=8,pond=9,via=null,first=null,found=new[]{1,-2},sender=null,fish=new[]{-3},best=null,unseen=-1};
  damaged.Normalize();
  Verify(damaged.Has(0)&&damaged.found.Length==24&&damaged.sender.Length==24&&damaged.unseen==1&&damaged.pond==-1&&damaged.seconds==0&&damaged.remainder==0&&damaged.house==0&&damaged.bobber==0&&damaged.latest==-1&&damaged.Species()==0,"normalize invalid data");
  const int trials=200000;
  var sample=new int[24];
  foreach(var source in new[]{FindReason.Time,FindReason.Game,FindReason.Company,FindReason.Fishing}){
   c=new Cabinet();int hits=0;
   for(int j=0;j<trials;j++){
    c.seconds=100*j;
    int item=c.Roll(source,r);if(item<0)continue;
    Verify(c.Has(item)&&c.via[item]==(int)source&&c.found[item]==100*j+1&&c.latest==item,"drop metadata");
    c.found[item]=0;hits++;sample[item]++;
   }
   double measured=hits/(double)trials;
   Verify(Math.Abs(measured-Loot.Chance(source))<.0018,"frequency "+source);
   log.AppendLine(source+"  "+hits+" / "+trials+"  "+measured.ToString("P3"));
  }
  double mean=sample.Sum()/(double)Enumerable.Range(0,24).Sum(i=>Loot.Weight(i));
  for(int k=0;k<24;k++)Verify(Math.Abs(sample[k]/(double)Loot.Weight(k)/mean-1)<.32,"weighted selection "+k);
  const int runs=5000;
  foreach(var reason in new[]{FindReason.Time,FindReason.Fishing}){
   int[] first=new int[runs],last=new int[runs];int noLoot=0;
   for(int j=0;j<runs;j++){
    c=new Cabinet();int count=0,tries=0;
    while(count<24&&tries<8000){
     tries++;int item=c.Roll(reason,r);if(item<0)continue;
     if(count++==0)first[j]=tries;
     Verify(c.Count()==count,"no duplicates");
    }
    last[j]=tries;if(first[j]>20)noLoot++;
    Verify(c.Count()==24&&c.unseen==0xffffff&&c.Roll(reason,r)==-1,"complete collection");
   }
   Array.Sort(first);Array.Sort(last);
   int factor=reason==FindReason.Time?3:1;
   log.AppendLine(runs+" "+reason+(factor==3?" (active minutes)":" (landed fish)")+" first P50/P90 "+first[2500]*factor+"/"+first[4500]*factor+", all P50/P90 "+last[2500]*factor+"/"+last[4500]*factor+(factor==3?", zero in 1h "+(noLoot/(double)runs).ToString("P2"):""));
  }
 }
 static void RodCheck(StringBuilder log){
  var r=new Rod(new Random(1982));
  for(int fail=0;fail<4;fail++){
   r.Cast(0,800,10,0);
   Verify(r.x==390&&r.y==426,"cast bounds");
   while(r.phase==Angling.Cast)r.Advance(.1);
   if(fail==0)r.Press();
   else{
    while(r.phase==Angling.Wait)r.Advance(.1);
    if(fail!=1)r.Press();
    if(fail==3)r.Release();
   }
   for(int j=0;j<220;j++)Verify(!r.Advance(.1),"loss never lands");
   Verify(r.phase==Angling.Miss&&r.reason.Contains(new[]{"提早","叼走","太紧","挣开"}[fail]),"miss "+fail);
  }
  var counts=new int[12];
  for(int i=0;i<1200;i++){
   r.Cast(405+i%500,247+i%180,i%24,i%5);
   double dt=new[]{.016,.033,.1}[i%3];int catches=0;
   for(int j=0;j<1700&&r.Active;j++){
    if(r.phase==Angling.Bite&&r.age>.4)r.Press();
    if(r.phase==Angling.Pull){if(r.tension>.75)r.Release();else if(r.tension<.24)r.Press();}
    if(r.Advance(dt))catches++;
   }
   Verify(catches==1&&r.phase==Angling.Caught&&!r.Advance(.25)&&!r.down,"single landed fish "+i);
   Verify(r.mm>0&&r.mm<=Rod.Lengths[r.kind]*1.45,"length");
   counts[r.kind]++;
  }
  Verify(counts.Min()>0,"all species");
  var a=new Random(679);var b=new Random(894);int night=0,day=0,rain=0,clear=0,far=0,near=0;
  for(int j=0;j<50000;j++){
   int x=Rod.Pick(a,23,1,700,265),y=Rod.Pick(b,13,0,700,305);
   if(x==2||x==8||x==11)night++;if(y==2||y==8||y==11)day++;
   if(x==5)rain++;if(y==5)clear++;if(x>=9)far++;if(y>=9)near++;
  }
  Verify(night>1.45*day&&rain>1.4*clear&&far>1.5*near,"time / rain / distance affect encounter");
  log.AppendLine("1200 rods landed at 16/33/100ms steps. Early, late, snapped line, escape, single reward and encounter weights PASS. Fish counts "+string.Join(",",counts));
 }

 sealed partial class BayWindow {
  void Shot(string n){
   using(var bmp=new Bitmap(W,H,PixelFormat.Format32bppPArgb))
   using(var g=Graphics.FromImage(bmp)){
    Render(g);bmp.Save("work/bay/"+n+".png",ImageFormat.Png);
   }
  }
  void ClickAt(int x,int y){ActionAt(new Point(x,y));LetGo();}
  public void Inbox(int id){
   checking=true;
   Go(2);Verify(chosen==id&&book.unseen==0,"unread priority");
   ClickAt(809,229);Verify(reading,"envelope opened");
  }
  public void VerifyPause(StringBuilder log){
   checking=true;world.paused=true;int n=book.casts;
   ClickAt(500,333);Verify(!rod.Active&&book.casts==n,"paused");
   world.paused=false;world.hidden=true;ClickAt(500,333);Verify(!rod.Active&&book.casts==n,"hidden");
   world.hidden=false;ClickAt(500,333);Verify(rod.Active&&book.casts==n+1,"resumed");
   world.paused=true;Step(.05);Verify(rod.age==0,"paused cast");
   world.paused=false;Step(.05);Verify(rod.age>0,"resumed cast");
   Shot("live");log.AppendLine("Paused and hidden states, in-flight freeze/resume PASS");
  }
  public void Examine(StringBuilder log){
   checking=true;previewHour=14;
   Shot("start");previewHour=20;Shot("night");previewHour=17;Shot("eve");
   OnKeyDown(new KeyEventArgs(Keys.D3));
   Verify(page==2&&!world.Dress(0,Target),"locked item");
   ClickAt(754,552);Verify(Target.mind.coat==0,"locked action");
   ClickAt(488,108);Verify(info,"chance panel");Shot("chances");OnKeyDown(new KeyEventArgs(Keys.Escape));Verify(!info,"close chance panel");
   Step(3);Shot("coats");ClickAt(206,154);Shot("homes");ClickAt(389,154);Shot("bobs");
   ClickAt(454,33);Shot("book");
   Verify(page==1,"tab");ClickAt(460,101);Verify(!tank,"empty aquarium");ClickAt(754,552);Verify(book.pond==-1,"undiscovered fish");
   OnKeyDown(new KeyEventArgs(Keys.D1));previewHour=14;
   ClickAt(216,107);Verify(book.guide==1,"new guide");ClickAt(47,108);Verify(book.guide==0,"restore guide");
   OnKeyDown(new KeyEventArgs(Keys.Space));OnKeyDown(new KeyEventArgs(Keys.Space));
   Verify(rod.Active&&book.casts==1,"space no repeat");OnKeyUp(new KeyEventArgs(Keys.Space));
   Go(1);Step(.1);Verify(rod.age==0,"tab pauses");Go(0);
   for(int j=0;j<60&&rod.phase!=Angling.Wait;j++)Step(.05);
   ClickAt(830,580);Verify(rod.phase==Angling.Miss&&book.Species()==0&&book.Count()==0,"early tap");
   int dropped=-1;
   for(int k=0;k<900&&dropped==-1;k++){
    ClickAt(676,316);Verify(rod.x==676&&rod.y==316&&rod.phase==Angling.Cast,"target");
    bool pull=false;
    for(int j=0;j<550&&rod.Active;j++){
     if(rod.phase==Angling.Bite&&rod.age>.26){
      if(k==0)Shot("bite");
      OnKeyDown(new KeyEventArgs(Keys.Space));
     }
     if(rod.phase==Angling.Pull){
      if(!pull&&rod.tension>.6){if(k==0)Shot("pull");pull=true;}
      if(rod.tension>.74)OnKeyUp(new KeyEventArgs(Keys.Space));
      else if(!rod.down&&rod.tension<.24)ActionAt(new Point(790,566));
     }
     Step(.05);
    }
    LetGo();Step(.36);
    Verify(rod.phase==Angling.Caught&&book.fish.Sum()==k+1,"UI landed fish "+k);
    if(k==0)Shot("catch");
    dropped=rod.bonus;
   }
   Verify(dropped>=0&&book.Count()==1&&book.sender[dropped]==Target.Nick&&book.unseen!=0,"genuine drift mail");
   Shot("bottle");ClickAt(546,126);
   Verify(chosen==dropped&&reading&&page==2&&book.unseen==0,"opened note");
   Shot("letter");ClickAt(860,292);Verify(!reading,"flip");
   Shot("owned");
   log.AppendLine("Form replay: 1 early tap, "+book.fish.Sum()+" successful catches, 1 natural drop "+Loot.Names[dropped]+". Tabs, keyboard, aim, release, lock and letter PASS.");
   Verify(world.city.facts.Any(f=>f.text.Contains("玻璃湾第一次钓到")),"memory with companion");
   Go(1);ClickAt(759,550);Verify(book.pond==species,"place in pond");
   ClickAt(759,550);Verify(book.pond==-1,"recall fish");
   int k0=rod.kind,mm=book.best[k0],first=book.first[k0];
   Verify(!book.RecordFish(k0,mm-1)&&book.RecordFish(k0,mm+1)&&book.first[k0]==first&&book.best[k0]==mm+1,"first sight and length");
   for(int i=0;i<12;i++)if(book.fish[i]==0)book.RecordFish(i,Rod.Lengths[i]);
   species=8;Step(3);Shot("fish");
   ClickAt(475,106);Verify(tank&&pool.fish.Count==12,"all in aquarium");
   double t0=t;t=0;Shot("aquarium");t=t0;
   for(int i=0;i<22;i++)ClickAt(253,257);
   Verify(pool.Dust==3,"throttle feed");
   for(int i=0;i<240;i++){
    Step(.033);if(i==55)Shot("tank");
    Verify(pool.fish.All(a=>a.x>=95&&a.x<=905&&a.y>=177&&a.y<=524),"tank bounds");
   }
   Verify(pool.Meals>0,"ink meal");
   var head=pool.fish[0];
   int hit=pool.Hit(new Point((int)head.x,(int)head.y));
   ClickAt((int)head.x,(int)head.y);Verify(!tank&&species==hit,"identify from tank");
   log.AppendLine("Guide selection, first-catch memories, aquarium 0/12 species, feed, hit and navigation PASS.");
   Go(2);
   for(int k=0;k<24;k++){
    book.found[k]=1;book.via[k]=(int)FindReason.Fishing;book.sender[k]=Target.Nick;
    SelectItem(k);ClickAt(772,549);
    Verify((k<12?Target.mind.coat:k<18?book.house:book.bobber)==Loot.Local(k),"equip "+k);
    if(k==6){ClickAt(888,282);Shot("scarf");ClickAt(888,282);}
    if(k==17)Shot("homeOn");
    if(k==23)Shot("floatOn");
    ClickAt(772,599);Verify((k<12?Target.mind.coat:k<18?book.house:book.bobber)==0,"reset "+k);
   }
   SelectItem(6);ClickAt(917,489);ClickAt(772,549);
   Verify(who==1&&Target.mind.coat==7&&world.pets[0].mind.coat==0,"individual wardrobe");
   ClickAt(679,489);Verify(who==0,"change player");
   SelectItem(18);ClickAt(772,549);SelectItem(11);ClickAt(772,549);Go(0);
   previewHour=20;ClickAt(506,293);for(int i=0;i<30;i++)Step(.06);Shot("moon");
   ScreenResizeCheck();
   log.AppendLine("All 24 equips/resets, per-pet isolation, first/best fish, release & recall, window scaling PASS.");
  }
  void ScreenResizeCheck(){
   ClientSize=new Size(782,611);float f=Fit;
   int x=(int)((ClientSize.Width-W*f)*.5f+470*f),y=(int)((ClientSize.Height-H*f)*.5f+34*f);
   var evt=new MouseEventArgs(MouseButtons.Left,1,x,y,0);
   OnMouseDown(evt);OnMouseUp(evt);Verify(page==1,"scaled click");
   using(var b=new Bitmap(ClientSize.Width,ClientSize.Height))
   using(var g=Graphics.FromImage(b))OnPaint(new PaintEventArgs(g,ClientRectangle));
  }
 }

 void ShoalCheck(StringBuilder log){
  land=new Meadow(640,416);Point center=new Point(325,222);
  land.Stamp(center,115,11);Rebuild();stash.pond=4;stash.fish[4]=5;
  SwimBay(1,.03,absent);Verify(shoal.All(a=>a==null||!a.placed),"no fish on blueprint");
  land.Stamp(center,120,1);land.Stamp(new Point(434,176),86,1);land.Stamp(new Point(213,230),87,1);
  land.Stamp(new Point(352,354),52,0);Rebuild();SwimBay(4,.03,absent);
  Verify(shoal.All(a=>a!=null&&a.placed&&a.kind==4),"three fish");
  for(int i=0;i<3;i++){
   shoal[i].x=325-60+i*60;shoal[i].y=216-12*i;shoal[i].heading=i*2;shoal[i].Move(land,4,.01,absent);
  }
  bool curious=false;
  for(int j=0;j<1800;j++){
   SwimBay(4+j*.025,.025,j>420?absent:center);
   foreach(var a in shoal)if(a.placed){
    Verify(BayFish.Wet(land,a.sprite.point.X,a.sprite.point.Y),"fish on land");
    if(a.fond>.65)curious=true;
   }
   if(j==171)PoolShot(4+j*.025);
  }
  Verify(curious,"curious shoal");
  land.Stamp(center,320,0);Rebuild();SwimBay(51,.03,center);
  Verify(shoal.All(a=>!a.placed),"erase clears fish");
  land.Stamp(center,11,1);Rebuild();SwimBay(55,.05,center);
  Verify(shoal.All(a=>!a.placed),"small shore excluded");
  land.Stamp(center,99,1);Rebuild();stash.pond=8;stash.fish[8]=1;SwimBay(60,.05,center);
  Verify(shoal[0].placed&&shoal[0].kind==8&&shoal.Skip(1).All(a=>!a.placed),"restored pool, one fish");
  stash.pond=-1;SwimBay(61,.05,absent);Verify(!shoal[0].placed,"recall");
  log.AppendLine("Desktop pool: actual painted map, pending terrain, 1/3 fish, cursor, shoreline, erasing & rebuilding, recall PASS.");
 }
 void PoolShot(double t){
  using(var b=new Bitmap(640,416))using(var g=Graphics.FromImage(b)){
   g.Clear(Color.FromArgb(251,244,222));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   foreach(var a in terrain.Concat(shoal.Where(s=>s.placed).Select(s=>s.sprite))){
    var mark=g.Save();g.TranslateTransform(a.point.X,a.point.Y);
    if(a.lake)g.SetClip(new Rectangle(-112,-64,224,128));
    a.Draw(g,t);g.Restore(mark);
   }
   b.Save("work/bay/pond.png",ImageFormat.Png);
  }
 }
 static void DeliveryCheck(StringBuilder log){
  var w=new World(true);w.savePath="work/bay-delivery.dat";
  try{
   // Keep the actual timer, file watch and desktop UI off. Exercise the real reward path on a private save.
   w.usingDesk=true;w.nextUse=double.MaxValue;
   w.testing=false;
   try{
    w.paused=true;w.AdvanceCabinet(7,.125);w.hidden=true;w.paused=false;w.AdvanceCabinet(8,.125);
    Verify(w.stash.seconds==0&&w.Lucky(FindReason.Company,w.pets[1])<0,"no inactive drop");
    w.hidden=false;w.AdvanceCabinet(9,.125);Verify(w.stash.seconds==.125,"desktop time");
    w.usingDesk=false;w.AdvanceCabinet(10,.125);Verify(w.stash.seconds==.125,"idle detection");
    w.usingDesk=true;
    int id=-1;
    for(int j=0;j<2500&&id==-1;j++)id=w.Lucky(FindReason.Fishing,w.pets[3]);
    Verify(id>=0&&w.pets[3].delivered>0&&w.stash.sender[id]==w.pets[3].Nick&&w.tray.Text.Contains("有新收藏"),"messenger");
    Verify(w.history.Last().Contains(Loot.Names[id])&&w.city.facts.Last().text.Contains(Loot.Names[id]),"keeper and memory");
    w.saving.Wait();
    using(var f=new BayWindow(w,false,new Random(27)))f.Inbox(id);
    Verify(!w.tray.Text.Contains("有新收藏"),"read flag cleared");
    w.Save();
    var load=new World(true);
    try{
     load.RestoreLife(ReadPayload(w.savePath));
     Verify(load.stash.Has(id)&&load.stash.unseen==0&&load.stash.sender[id]==w.pets[3].Nick,"delivery reload");
    }finally{load.ExitThreadCore();}
   }finally{w.testing=true;}
   log.AppendLine("Isolated production path: desktop accrual, inactive guard, mail carrier, unread badge, chronicle, memory and reload PASS.");
  }finally{w.ExitThreadCore();}
 }
 static void BayProfile(StringBuilder log){
  var a=new World(true);var b=new World(true);
  try{
   string src="work/preFishing/original.dat";bool legacy=File.Exists(src);
   if(legacy){
    a.RestoreLife(ReadPayload(src));
    Verify(a.stash.Count()==0&&a.stash.pond==-1&&a.pets.All(p=>p.mind.coat==0),"old defaults");
   }
   var c=a.stash;int n=a.pets.Length;
   c.seconds=3601.875;c.remainder=1.875;c.gameAt=3645;c.careAt=3690;
   c.found[6]=303;c.via[6]=(int)FindReason.Time;c.sender[6]=a.pets[1].Nick;
   c.found[14]=c.found[22]=3602;c.unseen=1<<14;c.latest=14;
   a.Dress(6,a.pets[2]);a.Dress(14,null);a.Dress(22,null);
   a.pets[1].mind.coat=11;
   c.RecordFish(9,187);c.pond=9;c.casts=3;c.guide=4;
   var shot=new Portrait{ids=new[]{1,2},coats=new[]{0,7},pins=new[]{1,5},keeper=2,sizes=new[]{100,100},styles=new[]{0,1},date="test"};
   a.city.album.Add(shot);
   a.savePath="work/bay-profile.dat";a.testing=false;
   try{
    a.Save(true);
    c.found[6]=0;c.via[6]=0;c.sender[6]="";c.fish[9]=0;c.best[9]=0;c.first[9]=0;shot.coats[1]=0;
    a.pets[2].mind.coat=0;a.saving.Wait();
   }finally{a.testing=true;}
   b.RestoreLife(ReadPayload(a.savePath));c=b.stash;
   Verify(c.Count()==3&&c.found[6]==303&&c.sender[6]==b.pets[1].Nick&&c.via[6]==1&&c.unseen==1<<14&&c.latest==14,"snapshot cabinet");
   Verify(b.pets[2].mind.coat==7&&b.pets[1].mind.coat==0&&c.house==3&&c.bobber==5,"style restoration & locked rejection");
   Verify(c.seconds==3601.875&&c.remainder==1.875&&c.gameAt==3645&&c.careAt==3690,"time and cooldown");
   Verify(c.fish[9]==1&&c.first[9]==3602&&c.best[9]==187&&c.pond==9&&c.casts==3&&c.guide==4,"fish record");
   var photo=b.city.album.Last();Verify(photo.coats[1]==7,"album snapshot");
   using(var frame=b.Develop(photo))Verify(frame.Width>0,"new portrait");
   photo.coats=null;using(var frame=b.Develop(photo))Verify(frame.Width>0,"legacy portrait");
   Verify(b.pets.Length==n&&a.Journal()==b.Journal()&&a.city.land==b.city.land&&a.pets.All(p=>p.birth==b.pets[p.index].birth&&p.mate==b.pets[p.index].mate&&p.mind.toys==b.pets[p.index].mind.toys),"existing society unchanged");
   log.AppendLine((legacy?"Legacy copy":"Test save")+" -> "+n+" pets. Old/new album, locked outfit, cabinet, sender, fish, time, cooldown, deep async snapshot, history, family, terrain and toys PASS.");
  }finally{a.ExitThreadCore();b.ExitThreadCore();}
 }
}
