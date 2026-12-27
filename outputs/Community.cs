using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.IO;

// Balances include goods promised but not yet handed over. Only a completed
// handoff changes the ledger. Each active errand owns its own reservation.
public class Pantry {
 internal Pantry Copy(){var c=(Pantry)MemberwiseClone();c.food=food.ToArray();c.popular=popular.ToArray();c.origin=origin.ToArray();c.samples=samples.ToArray();c.trending=trending.ToArray();return c;}
 public int[] food={3,2};
 public int harvested,caught,gathered,eaten,incoming,outgoing,latest;
 public int speaker=-1,nominee=-1,streak,support,term;
 public int gifts,comforts,trades,refusals,settled,kept,ballots;
 public double kindness,barter,selfReliance;
 public int helpWindow,dealWindow,denyWindow;
 public int[] popular={-1,-1,-1},origin={-1,-1,-1};
 public int[] samples=new int[3];
 public int[] trending={-1,-1,-1};
 public int Total(){return food[0]+food[1];}
 public bool Balanced(){return Total()==5+harvested+caught+gathered+incoming-outgoing-eaten;}
}
public partial class Society {
 public Pantry[] stores={new Pantry(),new Pantry()};
 public double accord=42;
 public bool pact;
 public int exchanges,treatyFact;
 public int[] openDeals=new int[0];

 public int[] firstStyle=Enumerable.Repeat(-1,24).ToArray();
 public double councilAt,marketAt;
}
public partial class Mind {
 public double hunger=-1,helpAfter,settleAfter,wantAfter;
 public int missing=-1,absenceFact,plea;
 public double pleaAfter;
 public int grievance=-1,grudgeFact,gratitude=-1,giftFact,needsFact,learnedFrom=-1;
 public double thankfulUntil;
 public int meals,helps,turnedAway;
 public int[] mentors={-1,-1,-1};
 public double[] changedAt={-1,-1,-1};
 public double guess;
 public int observed;
 public int vote=-1;
}
partial class Pet {
 public int parcel;
 public bool delegateMark;
 public double reactionUntil;
 public Mood socialMood;
 static readonly string[] first={"墨","小","阿","团","豆","乌","点","圆","夜","松","栗","青","米","星","花","云"};
 static readonly string[] nickTail={"团","白","梨","砚","桃","糖","七","圆","墨","露","枝","麦","豆","苔","米","星"};
 public string Nick{get{return first[index%16]+nickTail[(index%16+index/16)%16]+(index>=256?"儿":"");}}
 public string Label{get{return Nick+"（"+(index+1)+"号）";}}
 public void ShowParcel(Graphics g,double t){
  if(delegateMark&&mode!=0&&!King){
   g.FillEllipse(Brushes.White,-16,1,10,10);
   using(var b=new SolidBrush(mind.clan==0?Color.MediumPurple:Color.DarkCyan))g.FillEllipse(b,-15,2,8,8);
   g.FillEllipse(Brushes.Gold,-13,4,4,4);
  }
  if(parcel==0)return;
  var s=g.Save();g.TranslateTransform(0,-20+(float)Math.Sin(t*5)*1.4f);
  if(parcel==1){
   g.FillEllipse(Brushes.White,-8,-8,16,15);g.FillEllipse(Brushes.Coral,-7,-7,14,13);
   g.FillEllipse(Brushes.PaleGreen,0,-10,7,4);g.FillEllipse(Brushes.White,-4,-5,3,3);
  }else if(parcel==2){
   g.FillPolygon(Brushes.SteelBlue,Poly(-5,0,-12,-6,-12,6));
   g.FillEllipse(Brushes.White,-8,-6,18,12);g.FillEllipse(Brushes.SkyBlue,-7,-5,16,10);
   g.FillEllipse(Brushes.MidnightBlue,3,-2,3,3);
  }else{
   g.FillEllipse(Brushes.White,-9,-7,18,15);
   g.FillEllipse(Brushes.Pink,-6,-4,7,7);g.FillEllipse(Brushes.Pink,-1,-4,7,7);
   g.FillPolygon(Brushes.Pink,Poly(-6,0,6,0,0,6));
  }
  g.Restore(s);
 }
}
enum Errand { Meal, Forage, Share, Comfort, Peace, Swap, Aid, Lesson }
class Promise {
 public Pet a,b;
 public Errand kind;
 public int item,receipt;
 public double age,together;
 public Point meet;
 public bool CanFinish{get{return a!=null&&!a.held&&!a.flying&&!a.recycled&&!a.playing&&a.island==null;}}
}
partial class World {
 static string Shore(int k){return k==0?"紫岸":"青岸";}
 static string Dish(int k){return k==0?"果蔬":"鲜鱼";}
 static string Purpose(Errand kind){
  switch(kind){
   case Errand.Meal:return "回家吃饭";
   case Errand.Forage:return "在家附近觅食";
   case Errand.Share:return "给伙伴送饭";
   case Errand.Comfort:return "去安慰伙伴";
   case Errand.Peace:return "去道歉";
   case Errand.Swap:return "两岸换粮";
   case Errand.Lesson:return "到羽毛笔学校上课";
   default:return "给邻岸送粮";
  }
 }
 readonly List<Promise> errands=new List<Promise>();
 readonly int[,] reserved=new int[2,2];
 double nextCare,nextNeeds;
 bool sandbox,poorSeason;
 Rectangle Area{get{return sandbox?new Rectangle(0,0,814,546):Screen.PrimaryScreen.WorkingArea;}}
 int Available(int clan,int food){return city.stores[clan].food[food]-reserved[clan,food];}
 int FreeFood(int clan){return Available(clan,0)+Available(clan,1);}
 int BestDish(int clan){return Available(clan,1)>Available(clan,0)?1:0;}
 Point Door(Pet p){
  Site site=homes.Find(h=>h.id==p.homeId);
  return site==null?new Point(Area.Width*(1+2*p.mind.clan)/4,Area.Height*3/4):Inside(Offset(site.pos,39,29));
 }
 Point Inside(Point pt){
  var area=Area;
  return new Point(Math.Max(50,Math.Min(area.Right-50,pt.X)),Math.Max(50,Math.Min(area.Bottom-50,pt.Y)));
 }
 static bool Eligible(Pet p){
  return p.placed&&!p.busy&&!p.interrupt&&!p.playing&&!p.recycled&&!p.held&&!p.flying&&!p.invited&&p.island==null&&p.mode!=0&&p.job!=4&&p.job!=5&&!p.descent;
 }
 bool CanGo(Pet p,double t){
  return Eligible(p)&&p!=pressed&&p.eatEnd<=t&&p.runEnd<=t&&p.scared<=t&&!p.King&&p.fatigue<86;
 }
 Fact Note(Pet a,Pet b,string kind,string text,int feeling,int amount,int cause,bool important){
  var f=Event(a,text,feeling,amount,b==null?-1:b.index,cause);
  f.kind=kind;
  if((important||kind=="拜师"||kind=="改良"||kind=="拒绝"||kind=="流会"||kind=="出生"||kind=="结伴")&&kind!="出发")Preserve(f);
  if(b!=null)Learn(b,f,66,1,0,(b.index+1).ToString(),null);
  if(important){

   Record("#"+f.id+"  "+a.Label+" "+text);
  }
  return f;
 }
 void Reputation(Pet p,double amount){
  p.mind.rep=Limit(p.mind.rep+(amount>0?amount/(1+p.mind.rep/28):amount));
 }
 Tie Change(Pet p,Pet other,double like,double trust,double awe){
  var r=p.mind.Link(other.index,city.now);
  r.like=Math.Max(-100,Math.Min(100,r.like+like));r.trust=Limit(r.trust+trust);
  r.known=Limit(r.known+6);r.awe=Limit(r.awe+awe);return r;
 }
 void Witness(Pet a,Pet b,Fact fact,bool helpful){
  foreach(var q in a.neighbors){
   if(q==b||q.mode==0||q.recycled||q.playing||q.held||q.island!=a.island||Distance(q.point,a.point)>95)continue;
   Learn(q,fact,42,1,0,(q.index+1).ToString(),null);
   if(helpful)Change(q,a,1,1,4);
   else if(q.mind.Preference(b.index)>3)Change(q,a,-3,0,0);
  }
 }
 void BringHome(Pet p,int item,int count,string text){
  var m=p.mind;var bin=city.stores[m.clan];
  if(poorSeason){
   if(rand.Next(4)!=0)return;
   count=1;
  }
  int room=Math.Max(0,Math.Max(20,pets.Length*2)-bin.Total());
  count=Math.Min(count,room);
  if(count<1)return;
  bin.food[item]+=count;if(item==0)bin.harvested+=count;else bin.caught+=count;
  var f=Note(p,null,"收成",text+"，给"+Shore(m.clan)+"带回 "+count+" 份"+Dish(item),0,10,0,false);
  if(bin.Total()==count){Reputation(p,4);Remember(p,"给空粮仓带回了食物");}
  bin.latest=f.id;
 }
 void Eat(Pet p,double t,Point from){
  p.mind.plea=0;p.mind.hunger=Limit(p.mind.hunger-76);p.mind.meals++;p.joy=t+7;
  p.biteFrom=from;p.eatEnd=t+Pet.Swallow;p.happy=Limit(p.happy+3);p.mind.wantAfter=city.now+24;
 }
 void Reserve(Promise e,int delta){
  switch(e.kind){
   case Errand.Swap:reserved[e.b.mind.clan,1-e.item]+=delta;goto case Errand.Share;
   case Errand.Meal:case Errand.Share:case Errand.Aid:reserved[e.a.mind.clan,e.item]+=delta;break;
  }
 }
 bool Offer(Errand type,Pet a,Pet b,int item,double t,int cause){
  bool pair=type!=Errand.Meal&&type!=Errand.Forage;
  if(pair!=(b!=null)||type==Errand.Lesson&&!Has(2))return false;
  if(pair){
   if(!CanGo(a,t)||!CanGo(b,t)||a==b)return false;
  }else if(a.busy||a.island!=null||a==pressed||a.held||a.flying||a.invited||a.recycled||a.playing||a.eatEnd>t||a.runEnd>t||a.scared>t||!a.placed)return false;
  bool cross=pair&&a.mind.clan!=b.mind.clan;
  if((type==Errand.Swap||type==Errand.Aid)&&!cross)return false;
  bool food=type==Errand.Meal||type==Errand.Share||type==Errand.Swap||type==Errand.Aid;
  if(food&&Available(a.mind.clan,item)<=0||type==Errand.Swap&&Available(b.mind.clan,1-item)<=0)return false;
  var e=new Promise{kind=type,a=a,b=b,item=item,meet=pair?Inside(b.point):Door(a)};
  if(type==Errand.Swap||type==Errand.Aid)e.meet=Inside(new Point((a.point.X+b.point.X)/2,(a.point.Y+b.point.Y)/2));
  if((type==Errand.Swap||type==Errand.Aid)&&Has(4))e.meet=Offset(Place(4).At(),0,25);
  if(type==Errand.Lesson)e.meet=Offset(Place(2).At(),0,23);
  if(type==Errand.Forage)e.meet=Inside(Offset(e.meet,56,24));
  if(pair){
   string what=type==Errand.Lesson?"约"+b.Nick+"去学校练习"+skills[item]:type==Errand.Swap?"约"+b.Nick+"用"+Dish(item)+"换"+Dish(1-item):type==Errand.Aid?"答应帮"+b.Nick+"补充粮仓":type==Errand.Peace?"动身去向"+b.Nick+"道歉":type==Errand.Share?"准备给"+b.Nick+"送"+Dish(item):"动身去安慰"+b.Nick;
   var sent=Note(a,null,"出发",what,4,3,cause,false);sent.other=b.index;e.receipt=sent.id;
  }
  Reserve(e,1);errands.Add(e);
  StartErrand(a,food?item+1:3,Purpose(type));
  if(pair)StartErrand(b,type==Errand.Swap?2-item:0,"等"+a.Nick+"过来");
  if(type==Errand.Meal||type==Errand.Forage)a.parcel=0;
  if(type==Errand.Lesson)a.parcel=b.parcel=0;
  return true;
 }
 void StartErrand(Pet p,int parcel,string text){
  p.busy=p.interrupt=true;p.parcel=parcel;p.bounce=0;p.friend=null;p.mode=1;p.shape=0;
  p.bath=p.fish=p.tending=p.meeting=false;p.poolTarget=Point.Empty;p.activity=text;
  p.trialEnd=0;p.dancing=false;p.reason=text;
 }
 void EndErrand(Promise e,bool success){
  if(!errands.Remove(e))return;
  Reserve(e,-1);
  if(!success&&e.receipt>0)Note(e.a,null,"中断","没能与"+e.b.Nick+"碰面，计划取消",1,4,e.receipt,false);
  ReleaseErrand(e.a);if(e.b!=null)ReleaseErrand(e.b);
 }
 void ReleaseErrand(Pet p){
  p.interrupt=p.busy=false;p.parcel=0;p.bounce=0;p.mind.helpAfter=city.now+32;
 }
 void EndAllErrands(){
  for(int i=errands.Count-1;i>=0;i--)EndErrand(errands[i],false);
 }
 bool Approach(Pet p,Point where,Point look,double dt){
  p.focus=look;p.point=p.target=where;p.interrupt=true;
  Walk(p,dt);return Distance(p.point,where)<=4;
 }
 void AdvanceErrands(double t,double dt){
  for(int i=errands.Count-1;i>=0;i--){
   var e=errands[i];var a=e.a;var b=e.b;e.age+=dt;
   if(e.kind==Errand.Lesson&&!Has(2)||e.age>75||!e.CanFinish||b!=null&&(b.held||b.recycled||b.flying||b.playing||b.island!=null)){EndErrand(e,false);continue;}
   if(a==pressed||b!=null&&b==pressed)continue;
   bool here=Approach(a,b==null?e.meet:Offset(e.meet,-19,0),b==null?e.meet:b.point,dt);
   if(b!=null)here&=Approach(b,Offset(e.meet,19,0),a.point,dt);
   if(!here)continue;
   e.together+=dt;a.bounce=3*Math.Abs(Math.Sin(t*4));
   if(b!=null){
    b.bounce=2*Math.Abs(Math.Cos(t*4));a.speak=b.speak=t+.55;
    a.bubble=e.kind==Errand.Lesson?"✦":e.kind==Errand.Peace?"…":e.kind==Errand.Comfort?"♡":"●";
    b.bubble=e.together<2?"?":"♡";
   }
   if(e.together<(b==null?e.kind==Errand.Forage?11:2.5:5))continue;
   CompleteErrand(e,t);EndErrand(e,true);
  }
 }


 void CompleteErrand(Promise e,double t){
  var a=e.a;var b=e.b;var m=a.mind;var from=city.stores[m.clan];int food=e.item;
  if(e.kind==Errand.Lesson){Teach(a,b,food,true);return;}
  if(b==null){
   if(e.kind==Errand.Forage){from.gathered++;from.food[food]++;}
   from.food[food]--;from.eaten++;Eat(a,t,new Point(9,7));
   Note(a,null,"用餐",e.kind==Errand.Forage?"粮仓见底，在家附近找到了野果":"回家吃了一份"+Dish(food),0,9,e.kind==Errand.Forage?0:from.latest,false);
   return;
  }
  var n=b.mind;var to=city.stores[n.clan];bool cross=m.clan!=n.clan;
  bool exchange=e.kind==Errand.Swap||e.kind==Errand.Aid;
  Fact f;
  if(exchange){
   from.food[food]--;to.food[food]++;from.outgoing++;to.incoming++;
   if(e.kind==Errand.Swap){
    from.food[1-food]++;to.food[1-food]--;from.incoming++;to.outgoing++;
    f=Note(a,b,"交易","用一份"+Dish(food)+"向"+b.Nick+"换了一份"+Dish(1-food),0,14,e.receipt,true);
   }else f=Note(a,b,"援助","把一份"+Dish(food)+"送到"+b.Nick+"的粮仓",0,20,e.receipt,true);
   from.trades++;to.trades++;from.dealWindow++;to.dealWindow++;city.exchanges++;
   Change(a,b,4,7,1);Change(b,a,e.kind==Errand.Aid?12:5,8,3);Reputation(b,3);
  }else if(e.kind==Errand.Peace){
   bool accepted=n.traits[5]+n.Preference(a.index)+m.rep*.2>=n.feelings[2]*.6+22;
   f=Note(a,b,accepted?"和解":"道歉","向"+b.Nick+"道歉，"+(accepted?"两只靠在一起和好了":"对方还在生气"),accepted?0:1,18,e.receipt,true);
   n.settleAfter=city.now+120;
   if(!accepted){b.bubble="…";b.speak=t+3;return;}
   n.grievance=-1;n.grudgeFact=0;n.feelings[2]=0;b.angry=0;
   from.settled++;Change(b,a,14,6,0);Change(a,b,5,2,0);
  }else{
   if(e.kind==Errand.Share){
    from.food[food]--;from.eaten++;from.gifts++;Eat(b,t,new Point(-17,3));
    f=Note(a,b,"分享","把"+Dish(food)+"分给饿着的"+b.Nick,0,17,e.receipt,true);
   }else{
    from.comforts++;b.cry=b.angry=b.scared=0;n.feelings[1]*=.25;n.feelings[3]*=.45;n.feelings[2]*=.5;
    f=Note(a,b,"安慰","陪"+b.Nick+"待了一会儿，它慢慢平静下来",0,15,e.receipt,true);
   }
   m.helps++;from.helpWindow++;n.gratitude=a.index;n.giftFact=f.id;n.thankfulUntil=city.now+360;
   Change(b,a,14,10,4);Change(a,b,2,1,0);Witness(a,b,f,true);
   Remember(b,a.Nick+"在我需要时赶来了");
  }
  from.kept++;a.alone=b.alone=0;a.joy=b.joy=t+8;b.mind.feelings[0]=Limit(n.feelings[0]+14);
  a.bonds[b.index]++;b.bonds[a.index]++;a.loveUntil=b.loveUntil=t+3;
  Reputation(a,exchange?4:6+from.kindness*.02);
  if(cross)Accord(a,b,exchange?9:3,f);
  Tell(a,b,t);Tell(b,a,t);CopyStyle(b,a,t);
 }
 void Accord(Pet a,Pet b,double change,Fact source){
  city.accord=Limit(city.accord+change);
  if(!city.pact&&source.kind!="拒绝"&&city.exchanges>=3&&city.accord>=67){
   city.pact=true;city.treatyFact=Note(a,b,"互助约定","和"+b.Nick+"订下两岸互助约定，缺粮时优先送粮",4,20,source.id,true).id;
  }else if(city.pact&&city.accord<38){
   city.pact=false;city.treatyFact=Note(a,b,"暂停互助","与"+b.Nick+"的分歧让两岸暂停了互助约定",1,20,source.id,true).id;
  }
 }
 void Decline(Pet a,Pet b,double t){
  var n=b.mind;var bin=city.stores[a.mind.clan];
  var f=Note(a,b,"拒绝","想留住最后几份粮，拒绝了"+b.Nick+"的求助",4,2,n.plea,true);
  n.grievance=a.index;n.grudgeFact=f.id;n.settleAfter=city.now+45;n.turnedAway++;
  bin.refusals++;bin.denyWindow++;Change(b,a,-12,-5,0);
  n.feelings[2]=Limit(n.feelings[2]+20+n.traits[4]*.28);
  a.bubble="…";b.bubble=n.traits[4]>=55?"!":"?";a.speak=b.speak=t+3;
  if(n.traits[4]>=55)b.angry=t+8;else b.cry=t+7;
  Witness(a,b,f,false);
  if(a.mind.clan!=n.clan)Accord(a,b,-9,f);
  n.helpAfter=city.now+24;
 }
 double Gratitude(Pet p,int id){
  var m=p.mind;
  return id>=0&&m.gratitude==id&&m.thankfulUntil>city.now&&m.notes.Exists(s=>s.id==m.giftFact)?
   12*Math.Min(1,(m.thankfulUntil-city.now)/160):0;
 }
 double CareScore(Pet a,Pet b){
  var m=a.mind;var bin=city.stores[m.clan];
  return m.traits[5]*.63+m.Preference(b.index)+Gratitude(a,b.index)+bin.kindness*.1+
   (b.parentA==a.index||b.parentB==a.index||a.mate==b.index?22:0)+
   (m.clan!=b.mind.clan&&city.pact?12:0)-a.fatigue*.18-Distance(a.point,b.point)/65;
 }
 void Care(double t){
  var free=pets.Where(p=>CanGo(p,t)&&p.mind.helpAfter<=city.now).ToList();
  if(free.Count==0)return;
  foreach(var b in free.OrderByDescending(p=>p.mind.hunger+Math.Max(p.mind.feelings[1],p.mind.feelings[3])).Take(pets.Length>100?12:pets.Length)){
   var n=b.mind;
   if(n.grievance>=0&&n.settleAfter<=city.now){
    var culprit=free.Find(p=>p.index==n.grievance);
    if(culprit!=null&&CareScore(culprit,b)>15&&Offer(Errand.Peace,culprit,b,0,t,n.grudgeFact))return;
   }
   bool sad=n.feelings[1]>=28||n.feelings[3]>=32||b.cry>t;
   if(!sad&&n.hunger<61)continue;
   if(!sad&&(n.plea==0||n.pleaAfter<=city.now)){
    n.plea=Note(b,null,"求助","肚子饿了，问伙伴有没有多余的食物",4,2,0,false).id;
    n.pleaAfter=city.now+55;b.speak=t+3;b.bubble="●";
   }
   var a=free.Where(p=>p!=b&&!p.Little&&p.index!=n.grievance&&(sad||p.mind.hunger<60&&FreeFood(p.mind.clan)>0))
    .OrderByDescending(p=>CareScore(p,b)*.28+Math.Min(25,n.Preference(p.index))+
     (p.mind.clan==n.clan?6:0)-Distance(p.point,b.point)/16).FirstOrDefault();
   if(a==null)continue;
   double value=CareScore(a,b);
   if(sad){
    if(value>=18&&Offer(Errand.Comfort,a,b,0,t,n.needsFact))return;
   }else{
    int k=a.mind.clan;
    bool scarce=FreeFood(k)<=Math.Max(2,pets.Length/6);
    if(scarce&&value<a.mind.traits[3]*.68+city.stores[k].selfReliance*.1){
     if(Distance(a.point,b.point)<138){Decline(a,b,t);return;}
     continue;
    }
    if(value>=25+(scarce?12:0)&&Offer(Errand.Share,a,b,BestDish(k),t,n.plea))return;
   }
  }
 }
 void Market(double t){
  int k=FreeFood(0)>FreeFood(1)?0:1;
  int item=BestDish(k);bool aid=FreeFood(1-k)<=2&&FreeFood(k)>=(city.pact?3:5);
  if(!aid){
   k=Available(0,0)-Available(0,1)>Available(1,0)-Available(1,1)?0:1;item=0;
   if(Available(k,0)<=Available(k,1)||Available(1-k,1)<=Available(1-k,0))return;
  }
  Func<int,Pet> envoy=clan=>pets.Where(p=>p.mind.clan==clan&&!p.Little&&CanGo(p,t)&&p.mind.hunger<66&&p.mind.helpAfter<=city.now)
    .OrderByDescending(p=>p.mind.rep+p.mind.traits[1]*.25-p.fatigue*.25+(p.delegateMark?20:0)).FirstOrDefault();
  var a=envoy(k);var b=envoy(1-k);
  if(a==null||b==null)return;
  if(aid&&!city.pact&&CareScore(a,b)<23)return;
  if(b.mind.Preference(a.index)<-8&&city.accord<45)return;
  if(Offer(aid?Errand.Aid:Errand.Swap,a,b,item,t,city.treatyFact))city.marketAt=city.now+(Has(4)?54:72)-Math.Min(18,(city.stores[k].barter+city.stores[1-k].barter)*.3);
 }
 void CommunityTick(double t,double dt){
  if(paused)return;
  if(!city.smart){if(errands.Count>0)EndAllErrands();return;}
  AdvanceErrands(t,dt);School(t);
  if(city.now<nextNeeds)return;
  double span=nextNeeds==0?0:Math.Min(3,city.now-nextNeeds+1);
  nextNeeds=city.now+1;
  foreach(var p in pets){
   var m=p.mind;
   if(m.hunger<0)m.hunger=12+p.index*17%44;
   if(p.recycled||p.playing||p.island!=null)continue;
   m.hunger=Limit(m.hunger+span*(p.mode==0?.07:.235));
   if(m.grievance>=0&&!m.notes.Exists(n=>n.id==m.grudgeFact)){m.grievance=-1;m.grudgeFact=0;}
   if(m.missing<0&&p.alone>65&&m.ties.Count>0){
    var dear=m.ties.Where(z=>z.like>=12&&(pets[z.id].island!=null||pets[z.id].recycled)).OrderByDescending(z=>z.like).FirstOrDefault();
    if(dear!=null){
     m.missing=dear.id;
     m.absenceFact=Note(p,null,"牵挂","想见"+pets[dear.id].Nick+"，它暂时不在桌面上",1,18,0,false).id;
    }
   }
   if(p.King&&m.hunger>=64&&!p.busy&&p.mode!=0&&!p.held&&!p.flying&&!p.invited){
    // The king eats on patrol under the same accounting rules.
    if(!p.interrupt&&p!=pressed&&p.placed&&p.eatEnd<t)SeekMeal(p,t);
   }
  }
  if(city.now>=nextCare){nextCare=city.now+6;Care(t);}
  if(city.now>=city.marketAt){city.marketAt=city.now+12;Market(t);}
  foreach(var p in pets)if(p.mind.hunger>=82&&p.mind.wantAfter<=city.now&&CanGo(p,t))SeekMeal(p,t);
  if(city.councilAt<=0)city.councilAt=city.now+60;
  if(city.now>=city.councilAt){city.councilAt=city.now+60;Council(0,t);Council(1,t);}
 }
 void SeekMeal(Pet p,double t){
  int k=p.mind.clan;
  Offer(FreeFood(k)>0?Errand.Meal:Errand.Forage,p,null,BestDish(k),t,p.mind.needsFact);
 }


 int Style(Mind m,int k){return k==0?m.dye:k==1?m.form:m.greet;}
 string StyleName(int k,int v){
  if(v<0)return "尚无主流";
  return k==0?new[]{"墨黑","紫罗兰","青绿","玫红","湖蓝","橘色"}[v]:k==1?names[v]:"问候 "+(v+1);
 }
 void Fashions(int k,Pet[] people){
  if(people.Length<3)return;
  var bin=city.stores[k];
  for(int slot=0;slot<3;slot++){
   var top=people.GroupBy(p=>Style(p.mind,slot)).OrderByDescending(g=>g.Count()).First();
   bool common=top.Count()*2>people.Length;
   int val=common?top.Key:-1;
   if(bin.popular[slot]==val){bin.samples[slot]=0;continue;}
   if(bin.trending[slot]!=val){bin.trending[slot]=val;bin.samples[slot]=0;}
   if(++bin.samples[slot]<3)continue;
   var first=top.OrderBy(p=>p.mind.changedAt[slot]).ThenBy(p=>p.index).First();
   string name=StyleName(slot,common?val:bin.popular[slot]);
   bin.popular[slot]=val;bin.samples[slot]=0;
   bin.origin[slot]=common?city.firstStyle[slot*8+val]:-1;
   Note(first,null,"风尚","所在的"+Shore(k)+(common?"最近流行":"渐渐不再流行")+name,4,6,0,true);
  }
 }

 void Council(int k,double t){
  var bin=city.stores[k];
  var people=pets.Where(p=>p.mind.clan==k&&!p.recycled&&!p.playing&&p.island==null&&!p.King).ToArray();
  if(people.Length==0)return;
  Fashions(k,people);
  double unit=100.0/people.Length;
  bin.kindness=.95*bin.kindness+.05*Math.Min(100,bin.helpWindow*unit);
  bin.barter=.95*bin.barter+.05*Math.Min(100,bin.dealWindow*unit);
  bin.selfReliance=.95*bin.selfReliance+.05*Math.Min(100,bin.denyWindow*unit);
  bin.helpWindow=bin.dealWindow=bin.denyWindow=0;
  var choices=people.Where(p=>!p.Little&&p.mind.rep>=3).OrderByDescending(p=>p.mind.rep).Take(8).ToList();
  var tally=new Dictionary<int,int>();
  foreach(var p in people){
   p.mind.vote=-1;
   double best=1;
   foreach(var a in choices){
    if(p==a)continue;
    double score=a.mind.rep*.5+p.mind.Preference(a.index)+Gratitude(p,a.index)+(p.mind.grievance==a.index?-20:0);
    if(score>best){best=score;p.mind.vote=a.index;}
   }
   int id=p.mind.vote;if(!tally.ContainsKey(id))tally[id]=0;tally[id]++;
  }
  bin.ballots=people.Length;
  var win=tally.OrderByDescending(z=>z.Value).ThenBy(z=>z.Key).First();
  int winner=win.Value*2>=people.Length&&win.Value>=2?win.Key:-1;
  bin.support=winner<0?0:win.Value;
  if(bin.nominee==winner)bin.streak++;else{bin.streak=1;bin.nominee=winner;}
  if(bin.streak>=3&&winner!=bin.speaker){
   int old=bin.speaker;bin.speaker=winner;bin.term++;
   if(winner>=0){
    var a=pets[winner];a.bubble="★";a.speak=t+4;
    Note(a,null,"议事","连续三次得到支持，成为"+Shore(k)+"代表"+(old>=0?"，接替"+pets[old].Nick:""),0,25,0,true);
   }else if(old>=0)Note(pets[old],null,"议事","不再担任"+Shore(k)+"代表，暂时无人接任",1,14,0,true);
  }
  foreach(var p in people)p.mind.rep*=.994;
  SetBadges();
 }
 void SetBadges(){
  foreach(var p in pets)p.delegateMark=city.stores[p.mind.clan].speaker==p.index;
 }
 void ObserveReward(Pet eater,double t){
  Touch(eater,true);var m=eater.mind;m.hunger=Limit(m.hunger-42);
  if(eater.trialEnd<t||!eater.dancing)return;
  foreach(var q in eater.neighbors){
   if(q.mode==0||q.recycled||q.playing||Distance(eater.point,q.point)>95)continue;
   q.mind.observed++;q.mind.guess=Math.Min(.12,q.mind.guess+.02);q.mind.learnedFrom=eater.index;
   q.bubble="?";q.speak=t+2;
  }
 }
 void SocialRestore(){
  foreach(var p in pets)if(p.mind.hunger<0)p.mind.hunger=12+p.index*17%44;
  SetBadges();
  foreach(int id in city.openDeals){
   var f=city.facts.Find(x=>x.id==id);
   if(f!=null)Note(pets[f.who],null,"中断","上次离开时约定尚未完成，已取消",1,0,id,false);
  }
  city.openDeals=new int[0];
 }
 string PantryReport(){
  var sb=new System.Text.StringBuilder();
  for(int i=0;i<2;i++){
   var k=i;var bin=city.stores[k];var c=city.towns[k];
   sb.AppendLine(Shore(k)+"    "+pets.Count(p=>!p.recycled&&p.mind.clan==k)+" 位居民    "+(bin.speaker<0?"暂未选出代表":"代表 "+pets[bin.speaker].Label));
   sb.AppendLine("果蔬 "+bin.food[0]+"    鲜鱼 "+bin.food[1]+"    已预留 "+(bin.Total()-FreeFood(k))+"    已消耗 "+bin.eaten);
   sb.AppendLine("收获 "+bin.harvested+"    钓获 "+bin.caught+"    采集 "+bin.gathered+"    净调入 "+(bin.incoming-bin.outgoing));
   sb.AppendLine("送饭 "+bin.gifts+"    安慰 "+bin.comforts+"    拒绝 "+bin.refusals+"    和解 "+bin.settled+"    两岸往来 "+bin.trades);
   sb.AppendLine("友善 "+(int)c.friendly+"    探索 "+(int)c.curious+"    享乐 "+(int)c.festive+"    互助 "+(int)bin.kindness+"    商贸 "+(int)bin.barter);
   sb.AppendLine("最近表决    "+(bin.nominee<0?"尚无共识":pets[bin.nominee].Nick+"    "+bin.support+"/"+bin.ballots+" 票    已连续 "+bin.streak+" 轮"));
   string trend=string.Join("、",Enumerable.Range(0,3).Where(j=>bin.popular[j]>=0).Select(j=>StyleName(j,bin.popular[j])+(bin.origin[j]>=0?"（最早见于"+pets[bin.origin[j]].Nick+"）":"")));
   sb.AppendLine("风尚    "+(trend.Length>0?trend:"大家各有所好"));sb.AppendLine();
  }
  sb.AppendLine("两岸信任 "+(int)city.accord+"    "+(city.pact?"已订立互助约定":"自由往来")+"    成交 "+city.exchanges+" 次");
  sb.AppendLine("正在进行");
  if(errands.Count==0)sb.AppendLine("暂时没有待兑现的约定。");
  foreach(var e in errands)sb.AppendLine(e.a.Nick+(e.b==null?"":" → "+e.b.Nick)+"    "+Purpose(e.kind)+"    "+(e.together>0?"已到达":"在路上")+(e.receipt>0?"    #"+e.receipt:""));
  return sb.ToString();
 }
 string SelfReport(Pet p){
  var m=p.mind;var list=new List<string>();
  var tie=m.ties.OrderByDescending(a=>a.like).FirstOrDefault();
  if(m.missing>=0){
   Pet friend=pets[m.missing];list.Add(friend.Nick+(friend.island!=null||friend.recycled?"还没回来，好想见它。":"回来了，想去打个招呼。"));
  }
  if(m.grievance>=0)list.Add("还记得"+pets[m.grievance].Nick+"不肯分粮的那次。  #"+m.grudgeFact);
  if(Gratitude(p,m.gratitude)>0)list.Add("上次"+pets[m.gratitude].Nick+"来帮过我，想去看看它。  #"+m.giftFact);
  if(m.hunger>58)list.Add(FreeFood(m.clan)>0?"肚子饿了，想回去吃点东西。":"粮仓快空了，我可以自己去找野果。");
  if(p.fatigue>68)list.Add("想钻进墨水瓶里睡一会儿。");
  if(p.alone>100&&tie!=null&&tie.like>5)list.Add("很久没见到"+pets[tie.id].Nick+"了。");
  if(p.caution>city.now)list.Add("听说鼠标有点危险。  #"+p.warning);
  if(m.vote>=0)list.Add("上次议事我支持"+pets[m.vote].Nick+"。");
  if(p.delegateMark)list.Add("大家推举了我，下次可以召集伙伴。");
  if(m.observed>0&&m.learnedFrom>=0)list.Add("看见"+pets[m.learnedFrom].Nick+"跳舞时吃到了灰，也想试试看。");
  list.Add(p.boredText());list.Add("我的家在"+Shore(m.clan)+"。");
  list.Add(p.mode==0?"让我再睡一会儿。":"正在"+p.activity+"。");
  return string.Join(Environment.NewLine,list.Take(3).Select(s=>" · "+s));
 }
 string Ledger(){
  var sb=new System.Text.StringBuilder();
  sb.AppendLine("双击记录可追溯原事件、后续行动和传播路径。");sb.AppendLine();
  foreach(var f in city.facts.AsEnumerable().Reverse().Where(x=>!string.IsNullOrEmpty(x.kind)&&x.kind!="用餐"&&x.kind!="收成"&&x.kind!="出发").Take(42)){
   sb.AppendLine("#"+f.id+"   "+f.kind+"    "+pets[f.who].Label+" "+f.text);
   int id=f.link;
   for(int j=0;j<4&&id>0;j++){
    var prev=city.facts.Find(x=>x.id==id);
    sb.AppendLine("      ← #"+id+"    "+(prev==null?"早期记录已归档":pets[prev.who].Nick+" "+prev.text));
    id=prev==null?0:prev.link;
   }
   var heard=pets.Where(p=>p.mind.notes.Exists(n=>n.id==f.id&&n.hops>0)).ToList();
   if(heard.Count>0)sb.AppendLine("      听说过的伙伴    "+string.Join("、",heard.Take(8).Select(p=>p.Nick)));
   sb.AppendLine();
  }
  return sb.ToString();
 }
}

partial class World {
 int tracedEvent;
 string TraceEvent(int id){
  var anchor=city.facts.Find(z=>z.id==id);
  if(anchor==null)return "在「世界事实」或「因果手记」双击带有事件编号的行，即可追溯。";
  var lines=new System.Text.StringBuilder();
  lines.AppendLine("正在追溯 #"+id+"    双击带编号的行可查看对应事件");
  lines.AppendLine();
  var chain=new List<Fact>();var item=anchor;
  while(item!=null&&chain.Count<12){
   chain.Insert(0,item);int prev=item.link;
   item=prev==0?null:city.facts.Find(z=>z.id==prev);
  }
  lines.AppendLine("发生经过");
  if(chain[0].link!=0)lines.AppendLine("更早的经过已归档。");
  Action<Fact> show=f=>lines.AppendLine((f.id==id?" ▸ ":"    ")+"#"+f.id+"    "+(int)f.time+" 秒    "+pets[f.who].Label+"  "+f.text);
  foreach(var note in chain)show(note);
  var next=city.facts.Where(z=>z.link==id).ToArray();
  if(next.Length>0){
   lines.AppendLine();lines.AppendLine("后来的事");
   foreach(var note in next)show(note);
  }
  lines.AppendLine();lines.AppendLine("谁还记得这件事");
  int count=0;
  foreach(var p in pets){
   var n=p.mind.notes.Find(a=>a.id==id);if(n==null)continue;
   count++;
   lines.AppendLine("    "+p.Label+"    "+(n.hops==0?"亲历或目击":"听说    "+n.path)+"    可信度 "+(int)(n.belief*100)+"%    印象 "+(int)n.strength);
   if(n.variant!=null)lines.AppendLine("      转述中的说法    "+n.variant);
  }
  if(count==0)lines.AppendLine("这件事只留在史官的记录里了。");
  lines.AppendLine();lines.AppendLine("发生地点    "+anchor.x+"，"+anchor.y+"     当事者当前正在"+pets[anchor.who].activity);
  return lines.ToString();
 }
 void FollowFact(int id){
  var item=city.facts.Find(f=>f.id==id);if(item==null){var ep=city.museum.Find(v=>v.fact.id==id);if(ep!=null)Museum(pets[ep.fact.who],id);return;}
  tracedEvent=id;Inspect(pets[item.who]);tabs.SelectedIndex=6;RefreshReport();
 }
 void FollowLine(object sender,MouseEventArgs e){
  var box=(RichTextBox)sender;
  int pos=box.GetCharIndexFromPosition(e.Location);
  var text=box.Text;
  if(pos<0||pos>=text.Length)return;
  int startLine=text.LastIndexOf('\n',pos)+1;
  var row=text.Substring(startLine).Split('\n')[0];
  if(row.Length==0)return;
  int start=row.LastIndexOf('#',Math.Min(row.Length-1,pos-startLine));
  if(start<0)start=row.IndexOf('#');if(start<0)return;
  int id;if(int.TryParse(new string(row.Skip(start+1).TakeWhile(char.IsDigit).ToArray()),out id))FollowFact(id);
 }
}
