using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;

public class Fact {
 public int id,who,other,x,y,link;
 public double time;
 public string text,kind;
}
public class Story {
 internal Story Copy(){var c=(Story)MemberwiseClone();return c;}
 public int id,hops;
 public string path,variant;
 public double strength,belief;
}
public class Tie {
 internal Tie Copy(){var c=(Tie)MemberwiseClone();return c;}
 public int id;
 public double like,trust=45,known,awe,last;
}
public partial class Mind {
 public string home;
 public int[] traits;
 public double bored=36,pride=24,rep,lonely,tired;
 public double[] feelings=new double[5];
 public List<Story> notes=new List<Story>();
 public List<Tie> ties=new List<Tie>();
 public int dye,form,greet,source=-1,tries,hits,baseN,baseHits,clan;
 public double adopted=-500;
 public Tie Link(int id,double now){
  var r=ties.Find(a=>a.id==id);
  if(r==null){if(ties.Count>=15)ties.Remove(ties.OrderBy(a=>a.last+a.known*5).First());ties.Add(r=new Tie{id=id});}
  r.last=now;return r;
 }
 public double Preference(int id){
  var r=ties.Find(a=>a.id==id);
  return r==null?0:Math.Max(-20,Math.Min(20,r.like*.25+r.known*.06+(r.trust-45)*.1-(r.like<0?r.awe*.14:0)));
 }
 public double Faith(){return tries<3||baseN<3?0:Math.Max(0,(hits+1.0)/(tries+2)-(baseHits+1.0)/(baseN+2));}
}
public class Culture {
 internal Culture Copy(){var c=(Culture)MemberwiseClone();return c;}
 public double friendly,curious,festive,active;
 public int chats,finds,dances;
 public void Update(){
  if(active<100)return;
  friendly=.95*friendly+.05*Math.Min(100,6000*chats/active);
  curious=.95*curious+.05*Math.Min(100,6000*finds/active);
  festive=.95*festive+.05*Math.Min(100,6000*dances/active);
  active=chats=finds=dances=0;
 }
}
public partial class Society {
 public string land;
 public Dictionary<string,double> bottles=new Dictionary<string,double>();
 public double[] grow=new double[7];
 public bool listen=true;
 public double dust;
 public List<Blueprint> plots=new List<Blueprint>();
 public double now;
 public int serial,stock=3,produced=3;
 public List<Fact> facts=new List<Fact>();
 public List<Mind> minds=new List<Mind>();
 public Culture[] towns={new Culture(),new Culture()};
 public bool islands=true,smart=true;
}
partial class Pet {
 public Mind mind;
 public string scores="",reason="",bubble="";
 public double speak,think,trialEnd,nextTrial;
 public bool dancing,paid,carrying;
 public double caution;
 public int warning;
 public Point target;
 public Island island;
 public void ExtrasInk(Graphics g,double t){
  ShowParcel(g,t);
  if(carrying){g.FillRectangle(Brushes.SaddleBrown,-14,-23,28,8);g.FillEllipse(Brushes.BurlyWood,7,-23,8,8);}
  if(t<speak||seated==3||seated==4){
   g.FillEllipse(Brushes.White,-11,-37,22,17);
   g.DrawEllipse(Pens.SlateGray,-11,-37,22,17);
   string symbol=t<speak?bubble:seated==3?"♪":"↗";
   using(var font=new Font("Segoe UI Symbol",10,FontStyle.Bold))
   g.DrawString(symbol,font,Brushes.MidnightBlue,-g.MeasureString(symbol,font).Width/2,-37);
  }
 }
}
partial class World {
 Society city=new Society();
 readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16777216};
 double nextSense,nextFade,nextCulture,nextLinks;
 Pet host;
 int decisions;
 static double Limit(double v){return Math.Max(0,Math.Min(100,v));}
 void InitMind(Pet p){
  int i=p.index;var rng=new Random(171+i*71);
  var m=p.mind=new Mind{traits=Enumerable.Range(0,8).Select(k=>rng.Next(27,85)).ToArray(),clan=(i/4)%2,dye=1+i%5,form=new[]{1,3,6,2}[i%4],greet=i%3};
  for(int j=0;j<3;j++){
   int key=8*j+Style(m,j);if(city.firstStyle[key]<0)city.firstStyle[key]=i;
  }
  m.traits[new[]{2,4,1,0,5,3,6,5}[i%8]]=i%8==0?8:96;
 }
 void StoreCity(BinaryWriter writer){writer.Write(json.Serialize(CaptureCity()));}
 Society CaptureCity(){
  foreach(var p in pets){p.mind.home=p.homeId;p.mind.lonely=p.alone;p.mind.tired=p.fatigue;}
  city.openDeals=errands.Where(e=>e.receipt>0).Select(e=>e.receipt).ToArray();
  city.dust=travel;foreach(var z in patches)z.spec.growth=z.tile.growth;
  city.minds=pets.Select(p=>p.mind).ToList();
  return city.Copy();
 }
 void ReadCity(BinaryReader reader){
  if(reader.BaseStream.Position>=reader.BaseStream.Length)return;
  var data=json.Deserialize<Society>(reader.ReadString());
  if(data==null||data.minds.Count!=pets.Length||data.stores.Length!=2||data.facts.Any(f=>f.who<0||f.who>=pets.Length))throw new InvalidDataException("world");
  if(data.cabinet==null)data.cabinet=new Cabinet();
  data.cabinet.Normalize();
  if(data.album==null)data.album=new List<Portrait>();
  data.album.RemoveAll(a=>a==null||a.ids==null||a.styles==null||a.sizes==null||a.ids.Length<2||a.ids.Length>7||a.styles.Length!=a.ids.Length||a.sizes.Length!=a.ids.Length||a.ids.Any(id=>id<0||id>=pets.Length)||a.sizes.Any(v=>v<40||v>110)||a.date==null);
  if(data.arrowKeeper<0||data.arrowKeeper>=pets.Length)data.arrowKeeper=-1;
  foreach(var m in data.minds){
   if(m.coat<1||m.coat>12||!data.cabinet.Has(m.coat-1))m.coat=0;
   m.toys&=63;
   if(m.wear<0||m.wear>6||m.wear>0&&(m.toys&(1<<(m.wear-1)))==0)m.wear=0;
  }
  city=data;travel=city.dust;foreach(var p in pets){p.mind=city.minds[p.index];p.homeId=p.mind.home;p.fatigue=p.mind.tired;p.alone=p.mind.lonely;}SocialRestore();
 }
 void Learn(Pet p,Fact f,double weight,double belief,int hops,string path,string variant){
  var list=p.mind.notes;
  var old=list.Find(a=>a.id==f.id);
  if(old!=null){if(old.belief>=belief)return;list.Remove(old);}
  if(list.Count>=20)list.Remove(list.OrderBy(a=>a.strength*(a.hops==0?1.3:1)+10.0/(1+Math.Max(0,city.serial-a.id))).First());
  list.Add(new Story{id=f.id,strength=weight,belief=belief,hops=hops,path=path,variant=variant});
 }
 Fact Event(Pet p,string text,int feeling,int amount,int other=-1,int link=0){
  var f=new Fact{id=++city.serial,who=p.index,other=other,time=city.now,text=text,x=p.point.X,y=p.point.Y,link=link};
  city.facts.Add(f);
  if(city.facts.Count>512){
   int id=city.facts[0].id;city.facts.RemoveAt(0);
   if(pets.Length<=100)foreach(var a in pets)a.mind.notes.RemoveAll(z=>z.id==id);
  }
  Learn(p,f,Math.Min(100,40+amount),1,0,(p.index+1).ToString(),null);
  var m=p.mind;m.feelings[feeling]=Limit(m.feelings[feeling]+amount*(feeling==3?1.3-m.traits[2]*.008:1));
  return f;
 }
 void Tell(Pet a,Pet b,double t){
  if(a.island!=b.island||a.recycled||b.recycled||Distance(a.point,b.point)>110)return;
  var r=b.mind.Link(a.index,city.now);
  if(r.known==0)r.trust=Limit(45+Math.Min(10,a.mind.rep*.18));
  r.known=Limit(r.known+4);r.like=Math.Min(100,r.like+1+b.mind.traits[5]*.035);
  var story=a.mind.notes.Where(s=>s.id>city.serial-512&&s.hops<3&&!b.mind.notes.Exists(u=>u.id==s.id)).OrderByDescending(s=>s.strength*s.belief).FirstOrDefault();
  if(story==null)return;
  Fact f=city.facts.Find(x=>x.id==story.id);if(f==null)return;
  double credibility=story.belief*.85*(.5+r.trust/200);
  string variant=story.variant;
  if(f.text.Contains("举起")&&credibility<.5&&rand.NextDouble()<.25)variant="鼠标把它抓走了？";
  Learn(b,f,story.strength*.84,credibility,story.hops+1,story.path+" → "+(b.index+1),variant);
  if(f.text.Contains("甩")||variant!=null){b.caution=Math.Max(b.caution,city.now+60*credibility);b.warning=f.id;}
  if((f.kind=="分享"||f.kind=="安慰")&&f.who!=b.index&&credibility>.38)Change(b,pets[f.who],credibility*2,0,credibility*3);
  if(f.text.Contains("探索"))b.mind.feelings[4]=Limit(b.mind.feelings[4]+25*credibility);
  if(f.text.Contains("摸了摸"))b.mind.feelings[3]=Limit(b.mind.feelings[3]-10*credibility);
  a.speak=t+2;b.speak=t+3;a.bubble=f.text.Contains("灰")||f.kind=="分享"||f.kind=="收成"?"●":f.text.Contains("鼠标")||f.kind=="拒绝"?"!":f.kind=="邀请"?"♪":f.kind=="议事"?"★":"♡";b.bubble=credibility>.5?"✓":"?";
  city.towns[a.mind.clan].chats++;
 }
 void CopyStyle(Pet p,Pet q,double t){
  var m=p.mind;var n=q.mind;
  if(p.island!=q.island||Distance(p.point,q.point)>110||city.now-m.adopted<120||rand.Next(100)>m.traits[6]*.65+m.Preference(q.index)+n.rep*.1)return;
  int k=rand.Next(3);bool novel=rand.Next(100)<3;
  int before=k==0?m.dye:k==1?m.form:m.greet;
  int value=k==0?n.dye:k==1?n.form:n.greet;
  if(novel)value=k==0?value%5+1:k==1?(value==6?1:6):(value+1)%3;
  if(before==value)return;
  if(k==0)m.dye=value;else if(k==1)m.form=value;else m.greet=value;
  m.source=q.index;m.adopted=city.now;m.mentors[k]=q.index;m.changedAt[k]=city.now;
  if(city.firstStyle[k*8+value]<0)city.firstStyle[k*8+value]=novel?p.index:q.index;
  string what=(novel?"改编了":"学会了")+(q.index+1)+" 号的"+new[]{"颜色","造型","招呼动作"}[k];
  Note(p,null,novel?"创新":"模仿",what+" · "+StyleName(k,value),4,16,0,true).other=q.index;p.joy=t+4;
 }
 void Think(Pet p,bool commit){
  decisions++;
  var m=p.mind;var h=m.traits;var c=city.towns[m.clan];var options=new List<Tuple<double,int,int,Pet,string>>();
  Action<int,int,Pet,double,double,double> add=(job,slot,q,need,personal,culture)=>{
   Point goal=q!=null?q.point:job==3&&apps.Count>0?apps[(p.index+p.cycle+1)%apps.Count].pos:job==4||job==9?Door(p):ponds[slot].point;
   double memory=q==null?0:Gratitude(p,q.index);
   if(q!=null&&m.missing==q.index)personal+=14;
   if(q!=null)personal=Math.Max(-20,Math.Min(20,personal+memory-(m.grievance==q.index?12:0)));
   double cost=Distance(goal,p.point)/155+(job==3?m.feelings[3]*(100-h[2])*.005:0);
   double score=need+personal+culture-cost+(job==p.job?8:0)+rand.NextDouble()*6-3;
   options.Add(Tuple.Create(score,job,slot,q,new[]{"泡澡","钓鱼","种田","探索","休息","聊天","闲逛","巡视","跟随","吃饭"}[job]+(q==null?"":" · "+(q.index+1)+" 号")+"  "+score.ToString("0.0")+"   需求 "+(int)need+"  偏好 "+(int)personal+"  文化 "+(int)culture+"  成本 "+(int)cost+(memory>0?"  含报恩 #"+m.giftFact:"")));
  };
  int supply=FreeFood(m.clan);
  double shortage=Math.Max(0,5-supply)*4;
  if(m.hunger>=38)add(9,0,null,m.hunger*1.2,supply>0?6:-9,0);
  for(int i=0;i<4;i++)if(!ponds[i].point.IsEmpty){
   double pref=Math.Min(10,p.likes[i]*.35);
   if(i<2){add(0,i,null,13+p.fatigue*.38,pref+m.feelings[1]*.12,c.festive*.08);add(1,i,null,10+m.bored*.38+shortage,pref+h[3]*.15+(Available(m.clan,1)==0?9:0),c.festive*.08);}
   else add(2,i,null,m.pride*.63+shortage,h[7]*.25+pref+(Available(m.clan,0)==0?9:0),city.stores[m.clan].kindness*.08);
  }
  add(3,0,null,m.bored*h[0]/100,9+m.feelings[4]*.16,c.curious*.1);
  add(4,0,null,p.fatigue*1.1,m.feelings[3]*.15,0);
  IEnumerable<Pet> candidates=pets.Length<=20?(IEnumerable<Pet>)pets:p.neighbors.Concat(m.ties.Select(z=>pets[z.id])).Distinct().Take(20);
  foreach(var q in candidates)if(q!=p&&!q.King&&!q.busy&&q.island==null&&!q.interrupt&&!q.playing&&!q.invited&&!q.held&&!q.recycled&&!q.flying&&q.job!=4&&q.job!=5&&(q.left<=12||(m.missing==q.index||Gratitude(p,q.index)>0)&&q.left<32)&&q.fatigue<77)
   add(5,Best(p.likes),q,Limit(p.alone*.72)*h[1]/100,Math.Min(20,m.Preference(q.index)+(p.mate==q.index?12:0)+Math.Min(6,p.bonds[q.index])),c.friendly*.1);
  var sorted=options.OrderByDescending(a=>a.Item1).ToList();
  p.scores=string.Join("\r\n",sorted.Take(3).Select(a=>a.Item5));
  if(!commit)return;p.reason="上次选择    "+sorted.First().Item5;
  var best=sorted.First();int j=best.Item2;var buddy=best.Item4;
  if(j==9){
   if(Offer(supply>0?Errand.Meal:Errand.Forage,p,null,BestDish(m.clan),frameTime,m.needsFact))return;
   best=sorted.First(z=>z.Item2!=9);j=best.Item2;buddy=best.Item4;p.reason="暂时无法进食，先"+best.Item5;
  }
  Begin(p,j,best.Item3,j==5?50:rand.Next(54,87));
  if(buddy!=null){
   if(Gratitude(p,buddy.index)>0)Note(p,null,"邀约","想起上次的帮助，约"+buddy.Nick+"见面",4,9,m.giftFact,false);
   Begin(buddy,5,p.slot,50);buddy.partner=p.index;p.partner=buddy.index;}
 }
 void Trial(Pet p,double t,bool near){
  var m=p.mind;
  if(!city.watch){p.trialEnd=0;p.dancing=false;return;}
  if(p.trialEnd>0&&t>=p.trialEnd){
   if(p.dancing){m.tries++;if(p.paid)m.hits++;}
   else{m.baseN++;if(p.paid)m.baseHits++;}
   p.trialEnd=0;p.dancing=false;
  }
  if(city.watch&&p.trialEnd==0&&near&&(sandbox||p.win.Exposed)&&t>=p.nextTrial&&p.mode!=0&&!p.invited&&!p.interrupt&&!p.held&&!p.flying&&Reaction(p)>=0){
   p.dancing=rand.NextDouble()<(m.outlook==1?.58:m.outlook==2?.23:.36)+.38*m.Faith()+m.guess;p.paid=false;p.trialEnd=t+5;p.nextTrial=t+18;
  }
 }
 void Minds(double t,double dt,bool desk,Point mouse){
  if(paused)return;city.now+=dt;frameTime=t;
  if(t<nextSense||paused)return;
  double span=Math.Min(2,t-nextSense+.65);nextSense=t+.65;
  foreach(var p in pets){
   if(p.recycled||p.playing||p.island!=null){p.trialEnd=0;p.dancing=false;continue;}
   foreach(var story in p.mind.notes)if(story.variant!=null){
    var fact=city.facts.Find(a=>a.id==story.id);
    if(fact!=null){var who=pets[fact.who];if(!who.recycled&&!who.held&&!who.playing&&who.island==null&&Distance(p.point,who.point)<90){
     story.variant=null;story.belief=Math.Min(story.belief,.5);p.reason="见到 "+(who.index+1)+" 号平安回来，澄清了传闻 #"+story.id;if(p.warning==story.id)p.caution=0;}}
   }
   var m=p.mind;var c=city.towns[m.clan];c.active+=span;m.guess*=.998;
   m.bored=Limit(m.bored+span*.39);m.pride=Limit(m.pride+span*.26);
   for(int i=0;i<5;i++)m.feelings[i]=Limit(m.feelings[i]-span*.63);
   if(t<p.cry)m.feelings[1]=Math.Max(30,m.feelings[1]);
   if(t<p.angry)m.feelings[2]=Math.Max(35,m.feelings[2]);
   if(t<p.scared)m.feelings[3]=Math.Max(38,m.feelings[3]);
   if(p.think==0)p.think=t+(p.index%4)*.45;
   if(pets.Length<=100&&t>=p.think&&city.smart&&!p.busy&&p.island==null&&!p.King&&!p.invited&&!p.held){Think(p,false);p.think=t+1.5+(p.index%5)*.21;}
   Trial(p,t,desk&&Distance(p.point,mouse)<100);
   if(t>=nextFade){foreach(var s in m.notes)s.strength*=s.strength>60?.997:.987;m.notes.RemoveAll(s=>s.strength<5);}
   if(t>=nextLinks)foreach(var r in m.ties)if(city.now-r.last>90){r.known*=.993;r.like*=.998;}
  }
  if(t>=nextFade)nextFade=t+10;if(t>=nextLinks)nextLinks=t+30;
  if(t>=nextCulture){foreach(var c in city.towns)c.Update();nextCulture=t+60;}
 }

 Form viewer;ComboBox chooser;TabControl tabs;bool observe;
 string Report(Pet p,int page){
  var m=p.mind;var sb=new System.Text.StringBuilder();
  Action<string> line=s=>sb.AppendLine(s);
  if(page==0){
   line(p.Label+"    "+p.Trait+"    "+p.mood+"    "+(p.birth==0?"成年":(int)TimeSpan.FromTicks(DateTime.UtcNow.Ticks-p.birth).TotalDays+" 天")+"    "+(m.clan==0?"紫岸":"青岸"));
   line((p.recycled?"暂离聚落":p.activity)+"    目标 "+p.target+"    "+(p.perched?"窗沿":p.island==null?"桌面":p.island.label+(p.island.frozen?" · 暂停":" · 运抵 "+p.island.goods+"/3")));
   if(!sandbox){line(Habit(m));if(m.toys!=0)line("随身小物    "+m.ToysOwned()+"    一起玩过 "+m.toyWins+" 次"+(m.ballRecord>0?"    连续托球 "+m.ballRecord+" 次":""));if(m.secret!=null)line("纸上暗号    临摹 "+m.practices+" 次    补画 "+m.completions+" 次");}
   if(!sandbox&&m.sprigs>0)line("朋友送过我 "+m.sprigs+" 朵小雏菊");
   if(!sandbox&&city.arrowKeeper==p.index)line(city.cursorBuddy?"小光标住在我身边":"小光标暂时回到电脑里睡着了");
   if(!sandbox)line("陪班 "+m.rides+" 次    共 "+(int)(m.company/60)+" 分钟    掉下来 "+m.slips+" 次");
   if(!sandbox)line("音乐  "+(audio.enabled?audio.status:"已关闭")+"    鼠标积灰  "+(int)(travel/5000)+" 颗 · 下一颗 "+(travel>=30000?"已满":((int)(travel%5000/50))+"%"));
   line("饥饿 "+(int)Math.Max(0,m.hunger)+"    疲劳 "+(int)p.fatigue+"    孤独 "+(int)Limit(p.alone*.72)+"    无聊 "+(int)m.bored+"    成就需求 "+(int)m.pride);
   line(string.Join("   ",new[]{"快乐","悲伤","愤怒","恐惧","兴奋"}.Select((s,i)=>s+" "+(int)m.feelings[i])));
   line("\r\n心里话");
   line(SelfReport(p));
   line(p.reason.Length>0?p.reason:"最近的经历    "+p.last);
   if(p.caution>city.now)line("听说鼠标有点危险，先躲一躲。  #"+p.warning);
   else if(m.notes.Count==0)line("还没有特别难忘的事。");
   else{var s=m.notes.Last();var f=city.facts.Find(x=>x.id==s.id);if(f!=null)line((s.hops==0?"记得自己":"听说 "+(f.who+1)+" 号")+(s.variant??f.text)+"    #"+s.id);}
   line("\r\n下一次选择的估分    ·    当前任务到达安全节点后再切换");line(p.King?"墨灵王按巡视安排出发。":!city.smart?"已切换到原作息。":p.scores);
   line("\r\n"+string.Join("   ",new[]{"好奇","社交","胆量","囤积","攻击","同理","从众","创造"}.Select((s,i)=>s+" "+m.traits[i])));
   line("声望 "+(int)m.rep+"    招呼时用 "+names[m.form]+"    色号 "+m.dye+"    动作 "+(m.greet+1)+(m.source<0?"":"    最近师从 "+(m.source+1)+" 号"));
  }else if(page==1){
   line(p.Nick+"    从它看别人    ·    好感 / 信任 / 熟悉 / 敬畏");
   foreach(var r in m.ties.OrderByDescending(z=>z.like))line(pets[r.id].Label+"     "+(int)r.like+" / "+(int)r.trust+" / "+(int)r.known+" / "+(int)r.awe);
   line("\r\n亲历与传闻    ·    按事件编号可核对事实");
   foreach(var s in m.notes.AsEnumerable().Reverse()){
    var f=city.facts.Find(z=>z.id==s.id);if(f!=null)line("#"+s.id+"  "+(s.hops==0?"亲历":"听说")+"  "+(s.variant??f.text)+"\r\n      "+s.path+"    可信 "+(int)(s.belief*100)+"%    印象 "+(int)s.strength);
   }
  }else if(page==2){
   line("双击带编号的行可以追溯当事者与后续行动。");if(city.facts.Count==0)line("这里将记录墨灵亲历的事情。");foreach(var f in city.facts.AsEnumerable().Reverse().Take(100))line("#"+f.id+"    "+(int)f.time+" 秒    "+(f.who+1)+" 号    "+f.text+(f.link==0?"":"    ← #"+f.link));
  }else if(page==6)return TraceEvent(tracedEvent);
  else if(page==10)return Biography(p);
  else if(page==9)return StudyNotes(p);
  else if(page==8)return PracticeNotes(p);
  else if(page==7)return TownText();
  else if(page==4)return PantryReport();
  else if(page==5)return Ledger();
  else{
   line("空岛建材 "+city.stock+"    在途 "+pets.Count(a=>a.carrying)+"    累计采集 "+city.produced);
   foreach(var i in islands)line(i.label+"   "+(i.frozen?"暂停":i.built?"已建房":i.flag?"已插旗":"待登陆")+"   到货 "+i.goods+"/3   "+(i.worker==null?"空闲":(i.worker.index+1)+" 号值班"));
   line(party<0?"暂无集体活动":events[party]+"    报名 "+pets.Count(z=>z.invited)+"    到场 "+pets.Count(z=>z.seated>=0));
   for(int k=0;k<2;k++){var c=city.towns[k];line("\r\n"+(k==0?"紫岸":"青岸")+"    友善 "+(int)c.friendly+"    探索 "+(int)c.curious+"    享乐 "+(int)c.festive);}
   line("招呼时的造型");foreach(var g in pets.GroupBy(z=>z.mind.form))line(names[g.Key]+"   "+g.Count()+" 只");
   line("\r\n它的猜想    ·    在鼠标旁跳舞会得到灰吗？");
   line("五秒内吃到灰    跳舞 "+m.hits+"/"+m.tries+"    没跳 "+m.baseHits+"/"+m.baseN);
   line("旁观伙伴跳舞后吃到灰 "+m.observed+" 次，单独计数。");
   line(m.Faith()>.15?"它打算多跳几次试试。":"它还没有把握。");
  }
  return sb.ToString();
 }
 void Inspect(Pet p){
  if(viewer==null||viewer.IsDisposed){
   viewer=new Form{Text="墨灵观察册",Icon=Program.Badge,ClientSize=new Size(934,646),MinimumSize=new Size(560,460),Font=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel),StartPosition=FormStartPosition.CenterScreen};
   chooser=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
   tabs=new TabControl{Dock=DockStyle.Fill};
   foreach(string name in new[]{"此刻","关系","事实","聚落","议事","手记","追溯","文具城","技艺","鼠标研究","生平"}){
    var tab=new TabPage(name);tab.Controls.Add(new RichTextBox{Dock=DockStyle.Fill,BackColor=Color.FromArgb(255,254,247),ForeColor=Color.FromArgb(35,68,66),ReadOnly=true,BorderStyle=BorderStyle.None,DetectUrls=false});tab.Padding=new Padding(18);tab.BackColor=Color.FromArgb(255,254,247);tab.Controls[0].MouseDoubleClick+=FollowLine;tabs.TabPages.Add(tab);}
   var visit=new Button{Text="进入博物馆    ·    家谱、传说与历史回放",Dock=DockStyle.Bottom,Height=42,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(32,124,107),ForeColor=Color.White};
   visit.Click+=(s,e)=>Museum(pets[Math.Max(0,chooser.SelectedIndex)],tabs.SelectedIndex==6?tracedEvent:0);
   viewer.Controls.Add(tabs);viewer.Controls.Add(visit);HeaderDesign();
   var pulse=new Timer{Interval=1200};pulse.Tick+=(s,e)=>RefreshReport();pulse.Start();
   chooser.SelectedIndexChanged+=(s,e)=>RefreshReport();tabs.SelectedIndexChanged+=(s,e)=>RefreshReport();
   viewer.FormClosed+=(s,e)=>{pulse.Dispose();observe=false;};
  }
  if(viewer.WindowState==FormWindowState.Minimized)viewer.WindowState=FormWindowState.Normal;
  if(!Screen.AllScreens.Any(d=>d.WorkingArea.IntersectsWith(viewer.Bounds)))viewer.Location=new Point(60,70);
  if(!viewer.Visible)viewer.Show();
  ShowWindow(viewer.Handle,9);viewer.TopMost=true;viewer.BringToFront();viewer.Activate();
  viewer.BeginInvoke(new Action(()=>{if(viewer!=null&&!viewer.IsDisposed){viewer.Activate();viewer.TopMost=false;}}));chooser.SelectedIndex=-1;RefreshReport();chooser.SelectedIndex=p.index;RefreshReport();
 }
 void RefreshReport(){
  while(chooser.Items.Count<pets.Length){var a=pets[chooser.Items.Count];chooser.Items.Add(a.Label+" · "+a.Trait+" · "+Shore(a.mind.clan));}
  if(chooser.SelectedIndex<0||tabs.SelectedIndex<0)return;
  bookHead.Invalidate();
  var box=(RichTextBox)tabs.SelectedTab.Controls[0];
  bool same=chooser.SelectedIndex.Equals(box.Tag);
  if(box.Focused&&box.SelectionLength>0&&same&&tabs.SelectedIndex!=6)return;
  box.Tag=chooser.SelectedIndex;
  string next=Report(pets[chooser.SelectedIndex],tabs.SelectedIndex).Replace("\r\n","\n");
  if(next!=box.Text){
   int pos=same&&tabs.SelectedIndex!=6?box.GetCharIndexFromPosition(new Point(2,2)):0;
   box.Text=next;
   if(pos>1){box.Select(Math.Min(pos,box.TextLength),0);box.ScrollToCaret();}
  }
 }
 void SocietyMenu(ToolStripMenuItem journal,ToolStripMenuItem games,ToolStripMenuItem prefs){
  journal.DropDownItems.Add("两岸议事与因果手记",null,(s,e)=>{Inspect(pets[0]);tabs.SelectedIndex=4;}).Name="notes";
  journal.DropDownItems.Add("博物馆 · 家谱与历史回放",null,(s,e)=>Museum(pets[0])).Name="museum";
  games.DropDownItems.Add("给屏幕外写信",null,(s,e)=>{if(!CallQuestion(frameTime))tray.ShowBalloonTip(2400,"先等一下","需要开启鼠标研究、至少三只空闲居民，并等待集会结束。",ToolTipIcon.Info);}).Name="letter";
  games.DropDownItems.Add(new ToolStripSeparator());
  var labMenu=new ToolStripMenuItem("独立沙盘"){Name="sandbox"};games.DropDownItems.Add(labMenu);
  labMenu.DropDownItems.Add("社会沙盘 · 独立试玩",null,(s,e)=>System.Diagnostics.Process.Start(Application.ExecutablePath,"story"));
  labMenu.DropDownItems.Add("千灵原野 · 千只压力测试",null,(s,e)=>System.Diagnostics.Process.Start(Application.ExecutablePath,"crowd"));
  var options=prefs.DropDownItems;
  var music=new ToolStripMenuItem("跟随系统音乐"){Checked=city.listen,CheckOnClick=true};
  audio.enabled=city.listen;if(!testing)audio.Start();
  music.CheckedChanged+=(s,e)=>{audio.enabled=city.listen=music.Checked;};
  options.Add(music);prefs.DropDownOpening+=(s,e)=>music.Text="跟随系统音乐 · "+audio.status;
  var watch=new ToolStripMenuItem("观察模式 · 单击查看"){CheckOnClick=true};watch.CheckedChanged+=(s,e)=>observe=watch.Checked;prefs.DropDownOpening+=(s,e)=>watch.Checked=observe;options.Add(watch);
  options.Add(new ToolStripSeparator());
  var toggle=new ToolStripMenuItem("空岛建设"){CheckOnClick=true,Checked=city.islands};
  toggle.CheckedChanged+=(s,e)=>{city.islands=toggle.Checked;if(!city.islands)foreach(var i in islands.ToArray())Retire(i,false);};options.Add(toggle);
  var study=new ToolStripMenuItem("鼠标研究 · 本地统计"){CheckOnClick=true,Checked=city.watch};
  study.CheckedChanged+=(s,e)=>{city.watch=study.Checked;if(!city.watch){if(writingQuestion)Finish(frameTime);modelUntil=0;previousSample=absent;}};
  options.Add(study);
  var builds=new ToolStripMenuItem("文具城 · 自主建设"){CheckOnClick=true,Checked=city.urban};
  builds.CheckedChanged+=(s,e)=>{city.urban=builds.Checked;if(!city.urban){StopConstruction();CloseStreets(false);}};options.Add(builds);
  var smart=new ToolStripMenuItem("自主评分作息"){CheckOnClick=true,Checked=city.smart};smart.CheckedChanged+=(s,e)=>city.smart=smart.Checked;options.Add(smart);
 }
}
partial class Pet {
 public string boredText(){return mind.bored>60?"想找点新鲜事。":mind.pride>65?"想亲手做点什么。":"暂时不急着换件事做。";}
}
partial class World {
 readonly Dictionary<int,List<Pet>> cells=new Dictionary<int,List<Pet>>();
 double nextGrid;
 void Nearby(double t){
  if(t<nextGrid)return;nextGrid=t+.55;
  foreach(var set in cells.Values)set.Clear();
  foreach(var p in pets)if(!p.playing&&!p.recycled){
   int key=p.point.X/160+10000*(p.point.Y/160);
   List<Pet> set;if(!cells.TryGetValue(key,out set))cells[key]=set=new List<Pet>();set.Add(p);
  }
  foreach(var p in pets){
   p.neighbors.Clear();int key=p.point.X/160+10000*(p.point.Y/160);
   for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){
    List<Pet> set;if(cells.TryGetValue(key+x+10000*y,out set))
     for(int i=0;i<set.Count;i++){
      if(pets.Length>100&&p.neighbors.Count>=24)break;
      var q=set[pets.Length>100?(i+p.index*13+(int)t)%set.Count:i];
      if(q!=p&&q.island==p.island&&Distance(q.point,p.point)<210)p.neighbors.Add(q);
     }
   }
  }
 }
 void CompleteGathering(Pet[] arrived){
  var f=Note(host,null,"集会","组织了"+events[party]+"，"+arrived.Length+" 只到场",4,20,meetingId,true);
  foreach(var a in arrived){
   if(a!=host){Learn(a,f,60,1,0,(a.index+1).ToString(),null);a.mind.feelings[4]=Limit(a.mind.feelings[4]+20);}
   a.alone=0;a.mind.bored=Limit(a.mind.bored-55);
   var local=city.towns[a.mind.clan];if(party==4)local.finds++;else local.dances++;
   foreach(var b in arrived)if(b!=a){
    a.bonds[b.index]++;
    var rel=a.mind.Link(b.index,city.now);rel.known=Limit(rel.known+5);rel.trust=Limit(rel.trust+2);rel.like=Math.Min(100,rel.like+2);
    if(b==host)rel.awe=Limit(rel.awe+3);
   }
  }
 }
 void IslandLanding(Pet p,Island i){
  p.freeAt=new Point(p.point.X,Math.Min(Screen.PrimaryScreen.WorkingArea.Bottom-28,p.point.Y+142));
  Begin(p,6,0,5);p.descent=true;p.cry=clock.Elapsed.TotalSeconds+4;
  Event(p,i.label+"消失，离岛缓降",1,40,-1,i.landing);
 }
 void Visit(Pet p,double t){
  if(party==4&&topic!=null){
   p.focus=topic.pos;
   if(topic.study!=null&&(elapsed+p.index*2)%16<3){p.icon=topic.study.edge;p.iconColor=topic.study.dye;p.shape=11;}
  }
  if(party!=3||elapsed<2||elapsed>=3||p.sharedDance)return;
  p.sharedDance=true;
  var q=pets.Where(a=>a!=p&&a.seated==3&&(sandbox||a.win.Exposed&&p.win.Exposed)).OrderBy(a=>Distance(p.point,a.point)).FirstOrDefault();
  if(q!=null){Tell(p,q,t);CopyStyle(p,q,t);}
 }
}
partial class Pet {
 public List<Pet> neighbors=new List<Pet>();
 public bool descent,sharedDance;
}
