using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using A=LittleArt;

public partial class Mind { public int coat; }
public partial class Society { public Cabinet cabinet=new Cabinet(); }
enum FindReason { None,Time,Fishing,Game,Company }
static class Loot {
 public const int Count=24,FishCount=12;
 public static readonly string[] Names={
  "星屑","樱桃奶盖","橘子狸","薄荷波纹","熊猫团","小蜜蜂",
  "红围巾","晚安兔","荷叶雨衣","北极光","火山苏打","月宫来客",
  "林间蘑菇","柠檬汽水","鲸鱼旅舍","萤火灯笼","夜樱小亭","月轨天文台",
  "小黄鸭","草莓糖","纸风车","小夜灯","打盹海豹","口袋行星"
 };
 public static readonly string[] Categories={"墨灵皮肤","瓶屋","浮漂"};
 public static readonly string[] Via={"","一起度过的时间","玩家钓鱼","桌面玩具","与墨灵互动"};
 public static readonly string[] Notes={
  "刚刚有颗星星落在我脑袋上。|我没敢动，等你回来数。",
  "他们说奶盖要先搅匀。|可这朵小花还没拍照呢。",
  "我试着学了一声猫叫。|你猜怎么着，橘子滚过来了。",
  "我把池子里最凉快的那圈水纹|偷偷缝在了身上。",
  "我躲在白纸上。|忘记把两只黑耳朵藏好了。",
  "今天我飞过了三朵花。|有一朵是你鼠标指过的。",
  "我织得有点长。|另一头，正好留给你。",
  "睡着的时候耳朵会竖起来。|这样就能听见你回来啦。",
  "下次下雨，靠我近一点。|这片叶子够我们两个躲。",
  "天快亮的时候，我抓住了|最后一缕没来得及走的光。",
  "别摇我。|上回我打了半个钟头的嗝。",
  "月亮借我一个小角。|等它变圆那天就得还。",
  "下雨时屋顶会咚咚响。|我数到第十七声就睡着了。",
  "我们表决过了。|最大的那颗泡泡归你。",
  "屋子刚刚打了个喷嚏。|我们全被喷到了窗边。",
  "我在门廊留了一盏小灯。|你忙完了再来就好。",
  "昨晚飘进来一片花瓣。|小的那只拿它当了被子。",
  "大家挤在一起看星星。|最亮的那颗会跟着你走。",
  "这只小鸭不听指挥。|每次都是它先看到鱼。",
  "我只咬了一小口。|另一边的牙印真的不是我的。",
  "风车刚才转了十七圈。|第十八圈是我偷偷吹的。",
  "如果今晚没钓到鱼，|我们就坐在这里看一会儿灯。",
  "它说帮我们盯着浮漂。|话没说完就睡着了。",
  "有条小鱼绕它游了一圈。|它也有自己的小月亮了。"
 };
 public static readonly string[] Ranks={"稀有","珍贵","传说"};
 public static readonly int[] Tiers={0,0,0,0,1,1,0,1,1,2,1,2,0,0,1,1,2,2,0,0,0,1,1,2};
 public static int Weight(int id){return Tiers[id]==0?8:Tiers[id]==1?4:1;}
 public static int Category(int id){return id<12?0:id<18?1:2;}
 public static int Start(int category){return category==0?0:category==1?12:18;}
 public static int Local(int id){return id-Start(Category(id))+1;}
 public static double Chance(FindReason why){
  switch(why){
   case FindReason.Time:return .04;
   case FindReason.Fishing:return .02;
   case FindReason.Game:return .025;
   case FindReason.Company:return .015;
   default:return 0;
  }
 }
}
public sealed class Cabinet {
 // Found values are active seconds + 1; zero means the object is still at sea.
 public int[] found=new int[24],via=new int[24],fish=new int[12],best=new int[12],first=new int[12];
 public string[] sender=new string[24];
 public double seconds,remainder,gameAt,careAt;
 public int unseen,house,bobber,pond=-1,casts,latest=-1,guide;
 internal Cabinet Copy(){
  var c=(Cabinet)MemberwiseClone();
  c.sender=sender.ToArray();c.found=found.ToArray();c.via=via.ToArray();c.fish=fish.ToArray();c.best=best.ToArray();c.first=first.ToArray();return c;
 }
 static int[] Fit(int[] a,int n){if(a==null)a=new int[n];else if(a.Length!=n)Array.Resize(ref a,n);return a;}
 internal void Normalize(){
  Array.Resize(ref sender,24);found=Fit(found,24);via=Fit(via,24);fish=Fit(fish,12);best=Fit(best,12);first=Fit(first,12);
  seconds=Interval(seconds,0,2100000000);remainder=Interval(remainder,0,179.999);
  gameAt=Interval(gameAt,0,seconds+60);careAt=Interval(careAt,0,seconds+90);
  unseen&=0xffffff;
  for(int i=0;i<24;i++){
   if(found[i]<=0){sender[i]=null;found[i]=0;via[i]=0;unseen&=~(1<<i);}
   if(via[i]<0||via[i]>=Loot.Via.Length)via[i]=0;
   if(i>=12)continue;
   fish[i]=Math.Max(0,fish[i]);best[i]=Math.Max(0,best[i]);first[i]=Math.Max(0,first[i]);
  }
  if(house<1||house>6||!Has(11+house))house=0;
  if(bobber<1||bobber>6||!Has(17+bobber))bobber=0;
  if(pond<0||pond>=12||fish[pond]<=0)pond=-1;
  if(!Has(latest))latest=-1;
  if(guide<0||guide>1023)guide=0;
 }
 static double Interval(double x,double lo,double hi){return double.IsNaN(x)||double.IsInfinity(x)?lo:Math.Min(hi,Math.Max(lo,x));}
 internal bool Has(int id){return id>=0&&id<24&&found[id]>0;}
 internal int Count(){return found.Count(n=>n>0);}
 internal int Species(){return fish.Count(n=>n>0);}
 internal string TimeLabel(){return ((int)seconds/3600)+" 小时 "+((int)seconds/60%60)+" 分";}
 internal int Roll(FindReason why,Random random,Pet finder=null){
  if(why==FindReason.None)return -1;
  if(why==FindReason.Game){if(seconds<gameAt)return -1;gameAt=seconds+45;}
  if(why==FindReason.Company){if(seconds<careAt)return -1;careAt=seconds+90;}
  if(random.NextDouble()>=Loot.Chance(why))return -1;
  int total=0;
  for(int i=0;i<24;i++)if(!Has(i))total+=Loot.Weight(i);
  if(total==0)return -1;
  int draw=random.Next(total);
  for(int i=0;i<24;i++){
   if(Has(i))continue;
   draw-=Loot.Weight(i);
   if(draw>=0)continue;
   sender[i]=finder==null?null:finder.Nick;found[i]=1+(int)seconds;via[i]=(int)why;latest=i;unseen|=1<<i;return i;
  }
  return -1;
 }
 internal int Tick(double delta,bool active,Random rng){
  if(!active||delta<=0||delta>.25)return -1;
  seconds=Math.Min(2100000000,seconds+delta);remainder+=delta;
  if(remainder<180)return -1;
  remainder-=180;return Roll(FindReason.Time,rng);
 }
 internal bool RecordFish(int id,int mm){
  if(id<0||id>=12||mm<=0)throw new ArgumentOutOfRangeException();
  if(fish[id]==0)first[id]=1+(int)seconds;
  fish[id]=Math.Min(fish[id],1000000000)+1;
  bool bigger=best[id]<mm;if(bigger)best[id]=mm;
  return bigger;
 }
}

enum Angling { Ready,Cast,Wait,Bite,Pull,Caught,Miss }
sealed class Rod {
 public static readonly string[] Fish={"饭团鱼","橘子鲫","薄荷灯","铅笔鳗","草莓鲤","雨点河豚","柠檬蝶","纸船鲷","星砂鳐","铃兰水母","窗影鲸","月牙龙"};
 public static readonly string[] Lore={
  "躲在碎石里，最容易被当成一粒饭。","晒过太阳，鳞片就和橘子瓣一样亮。","常在水草里排成一串绿色的小灯。",
  "游得飞快，身后像画出了一条铅笔线。","一群围在一起，很像一碗草莓。","听见雨声就鼓起来。","尾巴像一对沾了花粉的翅膀。",
  "据说它学会游泳之前，只会顺水漂。","背上的星点会跟着它的呼吸闪烁。","铃铛一样的小伞，水下盛开的花。",
  "在空岛的影子下睡觉，只在换气时露头。","它用弯弯的尾巴，把水里的月亮捞起来。"
 };
 public static readonly int[] Lengths={80,165,73,365,230,142,110,180,460,186,850,602};
 static readonly int[] weights={26,23,21,18,12,11,9,7,5,4,2,1};
 public Angling phase;
 public double age,time,wait,nibble,window,progress,tension,effort;
 public int kind,mm,x=633,y=330,bonus=-1;
 public bool down,record,newSpecies;
 public string reason="";
 readonly Random rng;
 public Rod(Random source){rng=source;}
 public static int Pick(Random r,int hour,int weather,int x,int y){
  bool dark=hour>=19||hour<6;
  int n=0,result=0;
  for(int j=0;j<12;j++){
   int w=weights[j];
   if(dark&&(j==2||j==8||j==11)||!dark&&(j==1||j==6)||weather==1&&j==5||weather==4&&j==10||weather==3&&j==9)w+=weights[j];
   if(y<288&&(j==9||j==10||j==11)||x>775&&(j==3||j==7)||y>388&&(j==4||j==5))w+=weights[j];
   n+=w;if(r.Next(n)<w)result=j;
  }
  return result;
 }
 public void Change(Angling state){phase=state;age=0;}
 public bool Ended{get{return phase==Angling.Caught||phase==Angling.Miss;}}
 public bool Active{get{return phase==Angling.Cast||phase==Angling.Wait||phase==Angling.Bite||phase==Angling.Pull;}}
 public void Cast(int px,int py,int hour,int sky){
  if(Active)return;
  x=Math.Max(390,Math.Min(928,px));y=Math.Max(247,Math.Min(426,py));
  kind=Pick(rng,hour,sky,x,y);mm=(int)(Lengths[kind]*(.66+rng.NextDouble()*.79));
  wait=2.3+2.8*rng.NextDouble();nibble=wait*(.29+.27*rng.NextDouble());window=1.56-.033*kind;
  progress=tension=effort=0;bonus=-1;newSpecies=record=down=false;Change(Angling.Cast);
 }
 public void Press(){
  if(phase==Angling.Wait){Miss("提早啦，刚才只是在试探");return;}
  if(phase==Angling.Bite){Change(Angling.Pull);tension=.19;progress=.14;}
  if(phase==Angling.Pull)down=true;
 }
 public void Release(){down=false;}
 void Miss(string why){reason=why;down=false;Change(Angling.Miss);}
 public double Dip(){
  if(phase==Angling.Bite)return 13+Math.Sin(age*20)*3;
  if(phase!=Angling.Wait)return 0;
  double u=age-nibble;
  return u<0||u>.55?0:5*Math.Sin(u/.55*Math.PI);
 }
 // A landed fish is emitted on exactly one transition. Pausing cannot replay the catch.
 public bool Advance(double dt){
  if(dt<=0)return false;
  int n=(int)Math.Ceiling(Math.Min(.25,dt)/.012);
  for(int i=0;i<n;i++){
   double h=Math.Min(.25,dt)/n;
   age+=h;time+=h;
   switch(phase){
    case Angling.Cast:if(age>.54)Change(Angling.Wait);break;
    case Angling.Wait:if(age>wait)Change(Angling.Bite);break;
    case Angling.Bite:if(age>window)Miss("它叼走了饵，下次见到叹号就提竿");break;
    case Angling.Pull:
     effort=.5+.5*Math.Sin(age*(3.7+kind*.17)+kind*1.5);
     tension=Math.Max(0,tension+h*(down?.36+effort*.41+kind*.011:-.79+effort*.18));
     progress=Math.Max(.015,progress+h*(down?.38-effort*.089-kind*.0055:-.065));
     if(tension>=1){Miss("鱼线太紧了，下次记得松一松");break;}
     if(age>17){Miss("它挣开了，按住一会儿就能收线");break;}
     if(progress>=1){progress=1;down=false;Change(Angling.Caught);return true;}
     break;
   }
  }
  return false;
 }
}

partial class World {
 readonly Random fortune=new Random(Guid.NewGuid().GetHashCode());
 Cabinet stash{get{return city.cabinet;}}
 BayWindow bay;
 double nextUse;
 bool usingDesk;
 int announced=-1;
 double sparkleEnd;
 void AddBay(ToolStripMenuItem games,ToolStripMenuItem journal){
  var play=new ToolStripMenuItem("墨灵钓鱼");play.Click+=(s,e)=>ShowBay(0);
  var collection=new ToolStripMenuItem("玩家收藏柜");collection.Click+=(s,e)=>ShowBay(2);
  play.Name="fish";collection.Name="case";games.DropDownItems.Add(play);journal.DropDownItems.Add(collection);
  journal.DropDownOpening+=(s,e)=>collection.Text="玩家收藏柜  "+stash.Count()+" / 24"+(stash.unseen!=0?"   ·   有新收藏":"");
 }
 void ShowBay(int page){
  if(bay==null||bay.IsDisposed)bay=new BayWindow(this,false);
  if(bay.WindowState==FormWindowState.Minimized)bay.WindowState=FormWindowState.Normal;
  bay.Go(page);bay.Show();bay.Activate();
 }
 public static void PracticeBay(){
  var w=new World(true,12);
  try{using(var f=new BayWindow(w,true))Application.Run(f);}finally{w.ExitThreadCore();}
 }
 void BayStep(double t,double dt){
  if(Program.OpenFishing.WaitOne(0))ShowBay(0);
  AdvanceCabinet(t,dt);
 }
 void AdvanceCabinet(double t,double dt){
  if(paused||hidden||testing||lab!=0||!ready)return;
  if(t>=nextUse){usingDesk=Working();nextUse=t+.85;}
  int item=stash.Tick(dt,usingDesk,fortune);
  if(item>=0)Found(item,t);
 }
 int Lucky(FindReason reason,Pet finder){
  if(testing||lab!=0||paused||hidden)return -1;
  int item=stash.Roll(reason,fortune,finder);
  if(item>=0)Found(item,clock.Elapsed.TotalSeconds,finder);
  return item;
 }
 void Found(int item,double t,Pet finder=null){
  announced=item;sparkleEnd=t+16;
  var messenger=finder??pets.Where(p=>p.win.Visible&&p.win.Exposed&&!p.held&&!p.busy&&p.mode!=0&&!p.recycled).OrderBy(p=>fortune.Next()).FirstOrDefault();
  if(messenger==null)messenger=pets.Where(p=>!p.recycled).OrderBy(p=>fortune.Next()).FirstOrDefault();
  Status();
  if(messenger!=null){
   stash.sender[item]=messenger.Nick;
   messenger.delivered=t+8;
   Event(messenger,"把漂流瓶里的「"+Loot.Names[item]+"」送给了屏幕那边的人",0,12);
  }
  Record((stash.sender[item]??"墨灵们")+"捡到一只漂流瓶，收藏柜里多了「"+Loot.Names[item]+"」。");
  Save(true);
 }
 bool Dress(int id,Pet p){
  if(!stash.Has(id))return false;
  int style=Loot.Local(id);
  switch(Loot.Category(id)){
   case 0:if(p==null||p.recycled)return false;UseBaseCoat(p);p.mind.coat=style;p.win.RefreshInk();break;
   case 1:stash.house=style;foreach(var b in bottles.Values)b.win.RefreshInk();break;
   case 2:stash.bobber=style;break;
  }
  return true;
 }
 void ResetDress(int category,Pet p){
  if(category==0){UseBaseCoat(p);p.mind.coat=0;p.win.RefreshInk();}
  else if(category==1){stash.house=0;foreach(var b in bottles.Values)b.win.RefreshInk();}
  else stash.bobber=0;
 }
 void CloseBay(){
  if(bay!=null&&!bay.IsDisposed)bay.Close();
  foreach(var s in shoal)if(s!=null)s.sprite.win.Dispose();
 }
}
