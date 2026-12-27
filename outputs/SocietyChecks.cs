using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class World {
 void CheckCommunity(){
  using(var f=File.CreateText("work/social-run.txt")){
   LongRun(f,12,3600);LongRun(f,12,3600,true);
   LongRun(f,30,600);
   LongRun(f,50,600);
  }
  NavigationCheck();BodyCheck();ArchiveCheck();InquiryCheck();SkillCheck();TownCheck();Interactions();
  CommunitySave();
  File.AppendAllText("work/test.txt"," city ledger construction relocation skills lessons forgotten shelf survey prediction letter reply biography replay navigation pressure recovery reserves exchange return votes stories hours saved");
 }
 static void LongRun(StreamWriter f,int count,int seconds,bool drySeason=false){
  var w=NewStory(count);w.poorSeason=drySeason;
  try{
   var kinds=new Dictionary<string,int>();
   int maxQueue=0,elapsed=0;double highest=0;int[] dry=new int[count];
   for(int tick=1;tick<=seconds*25;tick++){
    int serial=w.city.serial;
    w.StoryStep(.04,absent);
    if(w.city.serial>serial)foreach(var note in w.city.facts.AsEnumerable().Reverse().TakeWhile(z=>z.id>serial)){
     var key=note.kind??"日常";if(!kinds.ContainsKey(key))kinds[key]=0;kinds[key]++;
    }
    if(tick%25!=0)continue;
    elapsed++;
    if(!drySeason&&elapsed==20&&count==12)w.PreviewStory("work/Daybook.png");
    if(!drySeason&&elapsed==815&&count==12)w.PreviewStory("work/City.png");
    if(!drySeason&&elapsed==210&&count==12)w.PreviewStory("work/DaybookLater.png");
    maxQueue=Math.Max(maxQueue,w.errands.Count);
    if(!drySeason&&elapsed==815&&count==12)Verify(w.Pumping(),"ink line");
    Verify(w.city.stores.All(bin=>bin.Balanced()),"food mass balance");
    Verify(w.city.facts.Count<=512&&w.city.facts.Select(n=>n.id).Distinct().Count()==w.city.facts.Count,"unique facts");
    for(int k=0;k<2;k++)for(int i=0;i<2;i++)Verify(w.Available(k,i)>=0&&w.reserved[k,i]>=0,"food reservations");
    foreach(var p in w.pets){
     var m=p.mind;
     if(m.hunger>=99)dry[p.index]++;else dry[p.index]=0;
     highest=Math.Max(highest,dry[p.index]);
     Verify(m.notes.Count<=20&&m.ties.Count<=15&&m.notes.All(z=>z.hops<=3&&z.belief<=1),"social bounds");
     Verify(!double.IsNaN(p.scale)&&p.scale>.05&&p.scale<2,"body scale");
     Verify(w.errands.Count(z=>z.a==p||z.b==p)+(w.builder==p?1:0)==(p.busy?1:0),"double booked");
    }
   }
   f.WriteLine("population="+count+" dry="+drySeason+" seconds="+seconds+" max concurrent="+maxQueue+" longest hunger>=99="+highest);
   f.WriteLine(string.Join("  ",kinds.Select(p=>p.Key+" "+p.Value)));
   f.WriteLine(w.PantryReport());f.WriteLine(w.TownText());f.WriteLine(w.PracticeNotes(w.pets[0]));
   if(count==12)Verify(w.city.town.Count>=12&&w.city.town.Any(b=>b.level>=2)&&w.city.inkMade+w.city.returned-w.city.spent==w.city.inkStock,"city growth");
   foreach(var p in w.pets)f.WriteLine(p.Nick+" job="+p.job+" "+p.activity+" ate="+p.mind.meals+" hunger="+(int)p.mind.hunger+" ties="+p.mind.ties.Count+" rep="+(int)p.mind.rep+" busy="+p.busy+" left="+(int)p.left);
   f.Flush();
   Verify(w.pets.All(p=>p.mind.meals>0),"no resident left hungry");
   if(count==12){
    Verify(kinds.ContainsKey("分享")&&kinds.ContainsKey("议事")&&kinds.ContainsKey("交易"),"organic cooperation");
    if(drySeason)Verify(kinds.ContainsKey("拒绝")&&kinds.ContainsKey("和解"),"shortage reactions");
   }
  }finally{w.ExitThreadCore();}
 }
 void PreviewStory(string path){
  using(var view=new Daybook(this))using(var b=new Bitmap(1160,696))using(var g=Graphics.FromImage(b)){
   view.Render(g);b.Save(path);if(path=="work/City.png"){view.season=1;view.Render(g);b.Save("work/Dusk.png");}
  }
 }
 static void Interactions(){
  var w=NewStory(12);
  try{
   var a=w.pets[0];var b=w.pets[4];var c=w.pets[2];
   foreach(var p in w.pets){
    p.point=new Point(380+p.index,300);p.px=p.point.X;p.py=p.point.Y;p.mode=1;
    p.job=3;p.left=0;p.mind.hunger=20;p.mind.bored=0;p.alone=0;p.fatigue=0;
   }
   w.Nearby(1);
   Action run=()=>{
    for(int j=0;j<1200&&w.errands.Count>0;j++)w.AdvanceErrands(10+j*.04,.04);
    Verify(w.errands.Count==0&&w.pets.All(p=>!p.busy&&!p.interrupt&&p.parcel==0),"cleanup visit");
    Verify(w.city.stores.All(bin=>bin.Balanced()),"ledger after encounter");
   };
   Verify(w.Offer(Errand.Swap,a,b,0,1,0)&&w.Available(0,0)==4&&w.Available(1,1)==4,"bilateral reserve");
   Verify(!w.Players(2).Contains(b),"busy courier cannot play billiards");
   Verify(!w.Offer(Errand.Share,c,a,0,2,0),"conflicting assignment");
   b.held=true;run();b.held=false;
   Verify(w.Available(0,0)==5&&w.Available(1,1)==5&&w.city.exchanges==0,"rollback after interrupted trade");
   for(int k=0;k<3;k++){Verify(w.Offer(Errand.Swap,a,b,0,50,0),"swap");run();}
   Verify(w.city.exchanges==3&&w.city.pact&&w.city.stores[0].food[1]==3,"trade pact");
   w.Decline(a,b,80);
   double before=b.mind.Preference(a.index);
   Verify(b.mind.grievance==a.index&&w.city.stores[0].refusals==1,"complaint");
   b.mind.traits[5]=100;
   Verify(w.Offer(Errand.Peace,a,b,0,90,b.mind.grudgeFact),"peace");run();
   Verify(b.mind.grievance<0&&b.mind.Preference(a.index)>before&&w.city.stores[0].settled==1,"peace kept");
   b.mind.hunger=72;
   Verify(w.Offer(Errand.Share,a,b,0,99,0),"send food");run();
   Verify(b.mind.hunger==0&&w.Gratitude(b,a.index)>0&&w.city.stores[0].eaten==1,"help is remembered once");
   Verify(c.mind.ties.Any(z=>z.id==a.index&&z.awe>0),"witness respect");
   b.alone=160;b.mind.traits[1]=100;b.mind.traits[0]=0;
   foreach(var p in w.pets)if(p!=a&&p!=b)p.left=70;
   w.Think(b,true);
   Verify(b.partner==a.index&&b.reason.Contains("报恩")&&w.city.facts.Last().link==b.mind.giftFact,"memory drives invitation");
   b.mind.feelings[1]=45;a.job=b.job=3;
   Verify(w.Offer(Errand.Comfort,a,b,0,108,0),"offer comfort");run();
   Verify(b.mind.feelings[1]<20,"comfort resolves sadness");
   w.city.now+=400;Verify(w.Gratitude(b,a.index)==0,"memory fades");
   a.mind.rep=95;c.mind.rep=0;
   for(int j=0;j<2;j++)w.Council(0,120+j);
   Verify(w.city.stores[0].speaker<0,"no instant leader");w.Council(0,124);
   Verify(a.delegateMark,"representative elected");
   a.mind.rep=0;c.mind.rep=96;
   for(int j=0;j<3;j++)w.Council(0,130+j);
   Verify(!a.delegateMark&&c.delegateMark,"representative replaced");
   w.pets[0].dancing=true;w.pets[0].trialEnd=300;
   w.ObserveReward(a,280);Verify(c.mind.observed==1&&c.mind.tries==0&&c.mind.hits==0,"no secondhand reward");
   var away=new Island();a.island=away;
   int serial=w.city.serial;
   for(int j=0;j<30;j++)w.CopyStyle(b,a,j);
   Verify(w.city.serial==serial,"styles never teleport");a.island=null;away.house.win.Dispose();
   b.mind.hunger=88;w.city.stores[1].eaten+=w.city.stores[1].Total();w.city.stores[1].food=new[]{0,0};
   Verify(w.Offer(Errand.Forage,b,null,0,310,0),"fallback meal");run();
   Verify(b.mind.hunger<15&&w.city.stores[1].gathered==1,"fallback while fields unavailable");
   var item=w.city.facts.First(z=>z.kind=="分享");
   w.FollowFact(item.id);System.Windows.Forms.Application.DoEvents();
   Verify(w.tabs.SelectedIndex==6&&w.chooser.SelectedIndex==item.who&&w.tabs.SelectedTab.Controls[0].Text.Contains("发生经过"),"open history detail");
   w.viewer.Close();
   Verify(w.PantryReport().Contains("已订立")&&w.Ledger().Contains("←"),"readable links");
  }finally{w.ExitThreadCore();}
 }
 static void CommunitySave(){
  var w=new World(true);var restored=new World(true);
  try{
   w.savePath=restored.savePath="work/social-roundtrip.dat";
   var a=w.pets[0];var b=w.pets[5];a.placed=b.placed=true;a.mode=b.mode=1;
   a.mind.hunger=64;a.mind.gratitude=5;w.city.stores[0].speaker=2;
   w.BringHome(a,1,2,"钓鱼");w.Pat(a,.7);a.mind.skills[1].method=1;w.city.town.Add(new Building{kind=1,level=1,x=100,y=300});
   Verify(w.Offer(Errand.Swap,a,b,0,1,0),"save in flight");
   w.testing=false;w.Save(true);
   a.mind.hunger=87;a.mind.skills[1].method=2;w.city.survey.pats[0]++;
   w.saving.Wait();w.Save();w.testing=true;
   byte[] corrupt=File.ReadAllBytes(w.savePath);corrupt[45]^=3;File.WriteAllBytes(w.savePath,corrupt);
   restored.LoadLife();Verify(restored.recovered,"automatic save recovery");
   restored.testing=false;restored.Save();restored.testing=true;Verify(File.Exists(w.savePath+".damaged"),"damaged copy preserved");
   Verify(restored.Has(1)&&restored.pets[0].mind.skills[1].method==1&&restored.city.museum.Any(x=>x.fact.kind=="摸头")&&restored.city.survey.pats.Sum()==1,"city, skills, study and archive restored");
   Verify(restored.city.stores[0].Total()==7&&restored.city.stores.All(x=>x.Balanced())&&restored.FreeFood(0)==7,"restore stock");
   Verify(restored.pets[0].mind.hunger==64&&restored.pets[0].mind.gratitude==5&&restored.pets[2].delegateMark,"restore resident");
   Verify(restored.city.openDeals.Length==0&&restored.city.facts.Last().kind=="中断","no phantom debts");
   if(File.Exists("work/preCommunity/original.dat")){
    var old=new World(true);
    try{
     old.savePath="work/preCommunity/original.dat";old.LoadLife();
     Verify(old.city.stores.All(x=>x.Balanced())&&old.city.minds.Count==old.pets.Length&&old.city.land!=null,"upgrade desktop society");
     old.savePath="work/upgraded.dat";old.testing=false;old.Save();old.testing=true;
     var copy=new World(true);
     try{
      copy.savePath=old.savePath;copy.LoadLife();
      Verify(copy.pets.Length==old.pets.Length&&copy.city.land==old.city.land&&copy.Journal()==old.Journal()&&copy.pets.All(p=>p.mind.home==old.pets[p.index].mind.home&&p.mate==old.pets[p.index].mate),"desktop save intact");
     }finally{copy.ExitThreadCore();}
    }finally{old.ExitThreadCore();}
   }
  }finally{w.ExitThreadCore();restored.ExitThreadCore();}
 }
}

partial class World {
 static void NavigationCheck(){
  var w=NewStory(12);
  try{
   using(var view=new Daybook(w)){
    view.ClickAt(875,34);Verify(w.paused,"pause");
    view.ClickAt(875,34);Verify(!w.paused,"resume");
    view.ClickAt(509,655);Verify(view.season==1,"lighting");
    view.ClickAt(66,655);Verify(w.city.survey.pats.Sum()==1,"pat click");
    view.ClickAt(150,655);Verify(w.city.survey.meals==1,"food click");
    view.ClickAt(605,655);Verify(w.viewer.Visible&&w.tabs.SelectedIndex==7,"open city");w.viewer.Close();
    view.ClickAt(728,655);Verify(w.archive.Visible,"open archive");w.archive.Close();
    view.ClickAt(389,655);Verify(w.writingQuestion,"request letter");
   }
  }finally{w.ExitThreadCore();}
 }
 public static void Marathon(){
  using(var log=File.CreateText("work/marathon.txt")){
   log.AutoFlush=true;
   var w=NewStory(12);
   try{
    for(int i=0;i<6*3600*25;i++){
     if(i%(3600*25)==0)w.poorSeason=!w.poorSeason;
     w.StoryStep(.04,absent);
     if(i%250!=249)continue;
     Verify(w.city.stores.All(b=>b.Balanced()),"food balance");
     Verify(w.city.inkStock==w.city.inkMade+w.city.returned-w.city.spent,"materials");
     Verify(w.city.museum.Count<=96&&w.city.museum.All(ep=>ep.film.Count<=22)&&w.pets.All(p=>p.mind.highlights.Count<=36),"bounded archive");
     if((i+1)%(3600*25)==0)log.WriteLine("hour "+(int)Math.Round(w.city.now/3600)+"   drought "+w.poorSeason+"   events "+w.city.serial+"   museum "+w.city.museum.Count+"   open "+w.city.town.Count(b=>b.Open())+"   ate "+w.pets.Sum(p=>p.mind.meals));
    }
    var sw=System.Diagnostics.Stopwatch.StartNew();
    var copyState=w.CaptureCity();sw.Stop();log.WriteLine("snapshot only ms "+sw.Elapsed.TotalMilliseconds.ToString("F3"));
    Verify(copyState.museum.Count==96,"museum snapshot");sw.Restart();
    using(var bytes=new MemoryStream()){
     var output=new BinaryWriter(bytes);w.StoreCity(output);output.Flush();
     log.WriteLine("full save JSON bytes "+bytes.Length+"   serialize ms "+sw.ElapsedMilliseconds);
     bytes.Position=0;
     var copy=NewStory(12);
     try{copy.ReadCity(new BinaryReader(bytes));Verify(copy.city.museum.Count==96&&copy.city.town.Count==14,"full replay reload");}
     finally{copy.ExitThreadCore();}
    }
   }finally{w.ExitThreadCore();}
   var many=NewStory(1000);
   try{
    for(int i=0;i<15000;i++){
     many.StoryStep(.04,absent);
     if(i%250==0)Verify(many.city.stores.All(b=>b.Balanced()),"crowd");
    }
    log.WriteLine("1000 residents 600 s, meals "+many.pets.Sum(p=>p.mind.meals)+", hungry "+many.pets.Count(p=>p.mind.hunger>=95)+", records "+many.city.serial+", never ate "+many.pets.Count(p=>p.mind.meals==0));
   }finally{many.ExitThreadCore();}
   log.WriteLine("PASS");
  }
 }
}
