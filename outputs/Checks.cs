using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;

partial class World {
 static void Verify(bool result,string title){if(!result)throw new Exception(title);}
 void CheckSociety(){
  PetChecks();
  CheckCommunity();
  var w=new World(true);w.savePath="work/society-test.dat";
  w.WindowCheck();w.TownTest();if(File.Exists("work/v11-life.dat"))w.Migration();w.Scenarios();w.ExitThreadCore();var ink=new World(true);ink.InkTest();ink.ExitThreadCore();Bench();
 }
 void Scenarios(){
  var a=pets[0];var b=pets[1];var c=pets[2];
  foreach(var p in pets){p.point=new Point(400,300);p.placed=true;p.px=400;p.py=300;p.mode=1;p.job=0;p.left=0;}
  var f=Event(a,"被鼠标举起",3,20);
  Tell(a,b,10);Tell(b,c,11);Tell(c,a,12);
  Verify(city.facts.Count==1&&a.mind.notes.Single().belief==1&&b.mind.notes.Single().belief>c.mind.notes.Single().belief&&c.mind.notes.Single().hops==2,"story loop");
  Verify(b.mind.Preference(0)>0&&a.mind.Preference(1)==0,"asymmetry");
  a.mind.traits[1]=100;a.mind.traits[0]=0;a.alone=160;a.mind.bored=100;Think(a,false);
  Verify(a.scores.StartsWith("聊天"),"chat scores "+a.scores);
  a.mind.traits[1]=0;a.mind.traits[0]=100;Think(a,false);Verify(a.scores.StartsWith("探索"),"explore scores");
  Verify(Call(3,20,true),"dance");var leader=host;leader.invited=false;Gather(21,.1);
  Verify(party<0&&pets.All(x=>!x.invited)&&leader.mind.rep==0,"cancel");
  foreach(var p in pets){p.mind.bored=90;p.alone=100;}
  Verify(Call(3,30,true),"second dance");foreach(var p in pets)if(p.invited)p.point=p.seat;
  var guests=pets.Where(x=>x.invited).ToArray();Verify(guests.Length>1,"attendance");
  for(int i=0;i<560;i++)Gather(30+i*.1,.1);
  Verify(party<0&&guests[0].bonds[guests[1].index]==1&&guests[0].mind.bored==35,"dance settlement");
  var island=new Island{label="试验岛",ledge=new Point(410,260)};islands.Add(island);
  Dispatch(island,99);var scout=island.worker;Verify(scout!=null,"dispatch");
  island.supply=new Point(360,150);
  for(int i=0;i<2500&&!scout.carrying;i++)Build(island,100+i*.04,.04);
  Verify(scout.carrying&&city.stock==2,"load");
  for(int j=0;j<10;j++){
   MoveIsland(island,false,Point.Empty);Build(island,300,1);
   Verify(scout.carrying&&island.goods==0&&island.worker==scout,"freeze");
   MoveIsland(island,true,new Point(410+j,260));
  }
  for(int j=0;j<2200&&!island.built;j++){
   Build(island,400+j*.04,.04);
   Verify(island.goods+city.stock+(scout.carrying?1:0)==city.produced,"conservation");
  }
  Verify(island.goods==3&&island.built,"finish house");
  Build(island,600,.04);MoveIsland(island,true,new Point(600,350));Build(island,601,.04);
  Verify(scout.point==new Point(552,360),"move house");
  Retire(island,true);Verify(city.stock==3&&scout.island==null&&pets.All(x=>!x.carrying),"recall");
  for(int j=0;j<600;j++)Event(a,"容量测试",0,1);
  Verify(city.facts.Count==512&&a.mind.notes.Count==20,"limits");
  for(int k=0;k<4;k++)Verify(Report(a,k).Length>0,"report");
  testing=false;Save();testing=true;var reload=new World(true);reload.savePath=savePath;reload.LoadLife();
  Verify(reload.city.serial==city.serial&&reload.pets[0].mind.notes.Count==20&&reload.pets[1].mind.Preference(0)>0,"persist");reload.ExitThreadCore();
  var trial=new Mind{tries=10,hits=8,baseN=10,baseHits=2};double first=trial.Faith();trial.tries=60;Verify(first>.4&&trial.Faith()==0,"baseline");
  var culture=city.towns[0];culture.active=600;culture.chats=20;culture.Update();Verify(culture.friendly==5,"inertia");
  File.AppendAllText("work/test.txt"," stories scores asymmetric cancel dance freeze10 move stock memory save belief culture");
  using(var bmp=new Bitmap(800,210))using(var g=Graphics.FromImage(bmp)){
   g.Clear(Color.FromArgb(244,241,233));for(int j=0;j<4;j++){
    g.ResetTransform();g.TranslateTransform(100+200*j,114);g.ScaleTransform(2.3f,2.3f);
    if(j<2){g.ScaleTransform(.44f,.44f);a.stage=j==0?2:4;a.Cottage(g,2);}else{a.ink=Pet.Colors[0];a.scale=1;a.mode=1;a.carrying=j==2;a.seated=j==3?3:-1;a.Draw(g,903);}
   }bmp.Save("work/settlement.png");}
  File.WriteAllText("work/society-bench.txt","population,decisions,elapsed_ms,cpu_ms,working_set_MB\n");
  using(var proc=Process.GetCurrentProcess())foreach(int n in new[]{8,30,50,100}){
   if(n>pets.Length)GrowTo(n);
   var cpu0=proc.TotalProcessorTime;var sw=Stopwatch.StartNew();decisions=0;
   for(int i=0;i<25;i++)for(int j=0;j<n;j++)Think(pets[j],false);
   sw.Stop();proc.Refresh();File.AppendAllText("work/society-bench.txt",n+","+decisions+","+sw.ElapsedMilliseconds+","+(proc.TotalProcessorTime-cpu0).TotalMilliseconds+","+(proc.WorkingSet64/1048576)+"\n");
  }
 }
}
partial class World {
 void WindowCheck(){
  using(var backdrop=new System.Windows.Forms.Form{StartPosition=System.Windows.Forms.FormStartPosition.Manual,Bounds=new Rectangle(100,100,640,360),ShowInTaskbar=false,TopMost=true})
  using(var sample=new System.Windows.Forms.Form{StartPosition=System.Windows.Forms.FormStartPosition.Manual,Bounds=new Rectangle(175,190,360,240),ShowInTaskbar=false,TopMost=true}){
   backdrop.Show();sample.Show(backdrop);System.Windows.Forms.Application.DoEvents();
   Point pt;
   bool found=Ledge(sample.Handle,out pt,backdrop.Handle);
   File.AppendAllText("work/test.txt"," native="+found+" "+pt);
   Verify(found&&sample.Bounds.Contains(pt),"window geometry "+pt+" "+sample.Bounds);
   var art=new Pet{lake=true,particle=6,onWindow=sample.Handle,point=pt,stage=4};
   art.win.PaintAt(art,1,true);System.Windows.Forms.Application.DoEvents();
   Verify(art.win.Visible&&GetAncestor(Sprite.WindowFromPoint(pt),2)==sample.Handle,"interior click through");
   art.win.Dispose();sample.Close();backdrop.Close();
  }
  Inspect(pets[2]);for(int j=0;j<4;j++){tabs.SelectedIndex=j;RefreshReport();Verify(tabs.SelectedTab.Controls[0].Text.Length>0,"empty tab");}
  viewer.WindowState=System.Windows.Forms.FormWindowState.Minimized;Inspect(pets[1]);Verify(viewer.Visible&&viewer.WindowState!=System.Windows.Forms.FormWindowState.Minimized&&chooser.SelectedIndex==1,"restore");viewer.Close();Inspect(pets[0]);Verify(viewer.Visible,"reopen");viewer.Close();File.AppendAllText("work/test.txt"," tabs");
 }
}

partial class World {
 void Bench(){
  File.WriteAllText("work/frames.csv","pets,frames,mean_ms,p95_ms,cpu_ms,working_MB,decisions\n");
  foreach(int n in new[]{8,30,50,100}){
   var sample=new World(true,n);sample.Frames();sample.ExitThreadCore();
  }
 }
 void Frames(){
  using(var proc=Process.GetCurrentProcess()){
   var cpu0=proc.TotalProcessorTime;var durations=new double[240];var sw=new Stopwatch();
   for(int j=0;j<durations.Length;j++){
    double t=j/30.0;sw.Restart();Nearby(t);Minds(t,1.0/30,false,Point.Empty);
    LifeStep(t,1.0/30,false,Point.Empty);
    Social(t,1.0/30);
    foreach(var p in pets){React(p,t,1.0/30,Point.Empty,false,false);p.win.PaintAt(p,t,false);}
    sw.Stop();durations[j]=sw.Elapsed.TotalMilliseconds;
   }
   Array.Sort(durations);proc.Refresh();
   File.AppendAllText("work/frames.csv",pets.Length+","+durations.Length+","+durations.Average().ToString("0.00")+","+durations[228].ToString("0.00")+","+(proc.TotalProcessorTime-cpu0).TotalMilliseconds+","+(proc.WorkingSet64/1048576)+","+decisions+"\n");
  }
 }
}


partial class World {
 void Migration(){
  var old=new World(true);old.savePath="work/v11-life.dat";old.LoadLife();
  var copy=new World(true);copy.savePath="work/v12-life.dat";old.savePath=copy.savePath;
  old.testing=false;old.Save();old.testing=true;copy.LoadLife();
  Verify(old.history.Count>0&&old.Journal()==copy.Journal()&&old.pets.Length==copy.pets.Length&&old.familiarity==copy.familiarity,"old journal");
  foreach(var p in old.pets){
   var q=copy.pets[p.index];Verify(p.harvest==q.harvest&&p.birth==q.birth&&p.mate==q.mate&&p.bonds.SequenceEqual(q.bonds)&&p.trust==q.trust,"migration");
  }
  File.AppendAllText("work/test.txt"," migration="+copy.pets.Length+" journal="+copy.history.Count);
  old.ExitThreadCore();copy.ExitThreadCore();
 }
}
partial class World {
 void InkTest(){
  nextNatural=double.MaxValue;savePath="work/ink-test.dat";
  foreach(var p in pets){p.point=new Point(400,300);p.placed=true;p.px=400;p.py=300;p.mode=1;p.job=0;}
  double time=10;
  Action run=()=>{
   for(int i=0;i<3000&&(work!=null||orders.Count>0);i++){
    time+=.04;Crew(time,.04,work==null?Point.Empty:work.start,true);
    if(work!=null)foreach(var p in work.team)React(p,time,.04,Point.Empty,false,false);
   }
   Verify(orders.Count==0&&work==null&&pets.All(a=>!a.busy),"release workers");};
  bin=new Site{bin=true,pos=new Point(500,250)};
  var files=new System.Collections.Generic.List<Site>{new Site{id="one",pos=new Point(300,330)},new Site{id="two",pos=new Point(400,390)}};
  Changes(files,1);TrackDrag(files[0].pos,true,2);TrackDrag(bin.pos,false,3);
  deleted["one"]=DateTime.UtcNow;Changes(files.Skip(1).ToList(),4);Verify(orders.Count==0,"drag bin");
  string testFolder=Path.GetFullPath("work");
  using(var fs=ObserveFolder(testFolder)){
   string temp=Path.Combine(testFolder,"ink-"+Guid.NewGuid().ToString("N")+".tmp");
   using(File.Open(temp,FileMode.CreateNew)){}
   files[1].id=temp;sites.Clear();Changes(files.Skip(1).ToList(),8);
   fs.EnableRaisingEvents=true;File.Delete(temp);
   Verify(System.Threading.SpinWait.SpinUntil(()=>{lock(deleted)return deleted.ContainsKey(temp);},3000),"file event");
   Changes(new System.Collections.Generic.List<Site>(),9);
  }
  Verify(orders.Count==1&&orders[0].kind==Craft.Feast,"delete");run();Verify(pets.Sum(p=>p.bites)==3,"shared meal");
  Changes(files,10);Changes(files.Select(f=>new Site{id=f.id,pos=Offset(f.pos,230,-70)}).ToList(),11);
  Verify(orders.Count==0,"no duplicate image after native drag");
  var path=new System.Collections.Generic.List<Point>();testMove=pt=>{path.Add(pt);return true;};
  foreach(var file in files)Verify(QueueCarry(sites[file.id],file.pos),"queue icon");
  run();Verify(path.Count>20&&path.Last()==files.Last().pos,"move icon positions");testMove=null;
  BottleTest();
  Request(Craft.Letters);run();Verify(Journal().Contains("拼出了字母"),"letter");
  Request(Craft.Hello);run();Verify(writing.Count==hi.Length&&city.facts.Last().text.Contains("HI"),"ink");
  for(int i=0;i<4;i++)Place((Craft)i,new Rectangle(120+230*(i%2),90+150*(i/2),190,96));
  run();Verify(patches.Count==4&&patches.All(z=>z.spec.done==1),"build");
  var sheet=patches[2];var actor=pets[0];actor.point=Offset(sheet.tile.point,-65,-20);
  for(int j=0;j<32;j++){actor.point=Offset(actor.point,4,j%2);sheet.Trace(actor);}
  Verify(sheet.spec.dots.Count>0,"paint");
  using(var bm=new Bitmap(920,260))using(var g=Graphics.FromImage(bm)){
   g.Clear(Color.FromArgb(217,226,236));for(int j=0;j<4;j++){
    g.ResetTransform();g.TranslateTransform(115+230*j,72);patches[j].tile.Draw(g,time);}
   g.ResetTransform();g.TranslateTransform(460,190);DrawWord(g,time);bm.Save("work/InkPreview.png");
  }
  testing=false;Save();testing=true;
  var copy=new World(true);copy.savePath=savePath;copy.LoadLife();
  Verify(copy.city.plots.Count==4&&copy.city.plots[2].dots.Count==sheet.spec.dots.Count,"load paper");copy.ExitThreadCore();
  File.AppendAllText("work/test.txt"," bin-skip watcher feast carry letters HI build traces reload");
 }
}
partial class World {
 void BrushScaleTest(){
  var p=pets[2];p.busy=true;p.mode=1;p.birth=DateTime.UtcNow.Ticks;
  // Editing pauses Crew and busy pets skip Step, while React and Draw keep running.
  using(var bm=new Bitmap(80,80))using(var g=Graphics.FromImage(bm)){
   for(int i=0;i<360;i++){
    double t=10+i/60.0;
    React(p,t,1.0/60,Point.Empty,false,false);
    g.ResetTransform();g.TranslateTransform(40,40);
    try{p.Draw(g,t);}catch(ArgumentException ex){throw new Exception("busy child frame="+i+" scale="+p.scale,ex);}
   }
   Verify(Math.Abs(p.scale-.53)<.001,"stable child scale");
   p.birth=0;p.scared=40;
   for(int i=0;i<180;i++)React(p,20+i/60.0,1.0/60,Point.Empty,false,false);
   Verify(Math.Abs(p.scale-.8)<.001,"stable startled adult");
   React(p,41,.016,Point.Empty,false,false);Verify(p.scale==1,"adult recovers");
  }
  File.AppendAllText("work/test.txt"," brush-scale");
 }
 void TownTest(){
  var w=new World(true,8);w.land=new Meadow(896,384);w.Rebuild();
  var copy=new Meadow(896,384);
  using(var tool=new GroundBrush(copy,1,()=>{})){
   w.brush=tool;tool.preview=w.PreviewGround;
   Point free=Point.Empty;var area=System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
   for(int y=180;y<area.Bottom-20&&free.IsEmpty;y+=40)for(int x=20;x<area.Right-20;x+=40)if(Sprite.ClearAt(new Point(x,y))){free=new Point(x,y);break;}
   tool.Open();System.Windows.Forms.Application.DoEvents();
   Verify(tool.InputReady,"desktop z order "+tool.TraceOrder);File.AppendAllText("work/test.txt"," desk-order");if(!free.IsEmpty){Verify(Sprite.WindowFromPoint(free)==GroundBrush.input,"desktop brush input");File.AppendAllText("work/test.txt"," brush-input");}tool.BeginStroke(new Point(100,140),false);tool.Stroke(new Point(380,140),true);
   Verify(copy.At(225,140)==1&&w.terrain.Count>=2,"live paint");
   tool.BeginStroke(new Point(226,140),true);tool.Stroke(new Point(226,140),true);Verify(copy.At(225,140)==0,"erase");
   tool.Undo();Verify(copy.At(225,140)==1,"undo");
   using(var pic=new Bitmap(tool.Width,tool.Height)){tool.DrawToBitmap(pic,tool.ClientRectangle);pic.Save("work/Toolbar.png");}
  }
  w.hidden=true;w.OpenBrush(1);System.Windows.Forms.Application.DoEvents();
  Verify(!w.hidden&&w.Editing,"open from hidden");
  w.BrushScaleTest();
  var current=w.brush;
  current.BeginStroke(new Point(120,130),false);current.Stroke(new Point(180,130),true);
  current.WindowState=System.Windows.Forms.FormWindowState.Minimized;
  System.Windows.Forms.Application.DoEvents();
  Verify(w.Editing&&current.WindowState==System.Windows.Forms.FormWindowState.Normal&&current.map.At(150,130)==1,"minimize preserves draft");
  w.OpenBrush(1);Verify(w.brush==current,"single brush");
  current.Close();Verify(!w.Editing&&GroundBrush.input==IntPtr.Zero&&w.land.At(150,130)==0,"cancel draft");
  File.AppendAllText("work/test.txt"," restore-draft");
  w.land=copy;
  var pet=w.pets[1];pet.point=new Point(210,140);
  for(int i=0;i<12;i++)w.Immerse(pet,.02);
  Verify(pet.immersed>.96,"swim");pet.point=new Point(12,21);
  w.Immerse(pet,.5);Verify(pet.immersed<.01,"leave water");
  using(var bm=new Bitmap(920,242))using(var g=Graphics.FromImage(bm)){
   g.Clear(Color.FromArgb(231,242,225));g.FillRectangle(Brushes.MediumTurquoise,220,0,220,242);
   for(int j=0;j<4;j++){
    g.ResetTransform();g.TranslateTransform(67+110*j,120);g.ScaleTransform(2.5f,2.5f);
    pet.mode=1;pet.scale=j%2==1?.53:1;pet.ink=Pet.Colors[0];pet.immersed=j>=2?1:0;pet.Draw(g,1);
   }
   g.ResetTransform();g.TranslateTransform(680,120);g.ScaleTransform(2.45f,2.45f);pet.stage=4;pet.Cottage(g,1);
   bm.Save("work/Town.png");
  }
  w.ExitThreadCore();File.AppendAllText("work/test.txt"," toolbar paint erase undo swim village");
 }
}
