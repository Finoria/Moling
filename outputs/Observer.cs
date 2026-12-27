using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Windows.Forms;

// Local aggregates only. Pointer samples exist for one tick, never in Society.
public sealed class SurveyBook {
 internal SurveyBook Copy(){var c=(SurveyBook)MemberwiseClone();c.motion=motion.ToArray();c.pats=pats.ToArray();c.visits=visits.ToArray();return c;}
 public int[] visits=new int[24],pats=new int[6],motion=new int[3];
 public int meals,forecasts,correct,models,letters,answered;
 public double lastMeal=-1,interval,due=-1,cooldown;
 public int question,rounds;
}
public partial class Society {
 public SurveyBook survey=new SurveyBook();
 public bool watch=true;
}
public partial class Mind { public int outlook,pats; }
partial class World {
 static readonly string[] outlooks={"还在观察","祈愿派","自然派","屏外派"};
 static readonly string[] dyes={"墨黑","紫罗兰","青绿","玫红","湖蓝","橘色"};
 readonly Pet board=new Pet{lake=true};
 Point previousSample=absent;
 double sampleAt,visitAt,modelUntil,forecastAt;
 bool writingQuestion,letterShown,reply;
 double lastNear=-90;
 void Touch(Pet p,bool meal){
  if(!city.watch)return;
  var r=city.survey;
  if(meal){
   if(r.lastMeal>=0&&city.now-r.lastMeal<3)return;
   if(r.lastMeal>=0){
    double gap=city.now-r.lastMeal;
    if(r.due>=0){
     r.forecasts++;bool ok=Math.Abs(r.due-city.now)<=Math.Max(5,r.interval*.25);
     if(ok)r.correct++;
     Note(p,null,"预报",ok?"这次等到了预报里的鼠标灰":"落灰时间和猜想不符，重新估算间隔",4,6,0,false);
    }
    r.interval=r.interval==0?gap:r.interval*.62+gap*.38;
   }
   r.meals++;r.lastMeal=city.now;r.due=r.meals>=3?city.now+r.interval:-1;forecastAt=0;
  }else{
   int closest=0;double min=double.MaxValue;
   for(int i=0;i<6;i++){
    var c=Pet.Colors[i];double d=Math.Abs(p.ink.R-c.R)+Math.Abs(p.ink.G-c.G)+Math.Abs(p.ink.B-c.B);
    if(d<min){min=d;closest=i;}
   }
   p.mind.pats++;r.pats[closest]++;
  }
  if(letterShown&&!reply)Answer(p);
 }
 void Answer(Pet p){
  var r=city.survey;reply=true;r.answered++;
  Note(p,null,"回应","收到了屏幕外的回应，把它记在信的背面",0,26,r.question,true);
  foreach(var a in pets)if(a.invited){a.joy=frameTime+12;a.loveUntil=frameTime+6;Change(a,p,1,2,0);}
 }
 void ChangeBelief(Pet p){
  var r=city.survey;var m=p.mind;
  if(r.meals+r.pats.Sum()<3&&m.tries+m.baseN<4)return;
  double faith=m.traits[6]*.34+Math.Max(m.Faith()*110,m.observed*2)+(Has(9)?7:0);
  double science=m.traits[0]*.31+Math.Min(12,m.baseN+m.tries)+Math.Min(8,r.correct*2)+(Has(10)?5:0);
  double far=m.traits[7]*.3+Math.Min(17,m.pats*4)+Math.Min(8,r.answered*2);
  int guess=faith>Math.Max(far,science)?1:science>far?2:3;
  if(m.outlook==guess)return;
  m.outlook=guess;
  Note(p,null,"学说",guess==1?"相信跳舞能召来赐食的鼠标神":guess==2?"猜测落灰像下雨一样有规律":"猜想屏幕外有谁在回应它",4,7,0,false);
 }
 bool CallQuestion(double t){
  if(!city.watch||party>=0||paused||hidden||!city.smart)return false;
  if(pets.Count(p=>CanGo(p,t))<3||!Call(3,t,true))return false;
  var writers=pets.Where(p=>p.invited).ToList();
  if(writers.Count<3){Finish(t);return false;}
  writingQuestion=true;letterShown=reply=false;
  arena=new Point(Area.Width/2,Area.Height/2);
  if(!sandbox&&Sprite.ClearAt(previousSample)&&Area.Contains(previousSample))
   arena=LimitPoint(previousSample,141,98);
  int j=0;
  foreach(var a in writers){a.seat=Offset(arena,(2*j-writers.Count+1)*17,29+6*(j%2));j++;}
  board.point=arena;board.paint=DrawLetter;
  groupMenu.Text="给屏幕外写信 · 集合中";
  return true;
 }
 void StudyPlayer(double t,bool near,Point pt){
  if(paused||!city.watch||pets.Length>100||land==null)return;
  var r=city.survey;
  if(near&&city.now>=sampleAt){
   sampleAt=city.now+.2;
   if(previousSample!=absent&&city.now-lastNear<1){
    double speed=Distance(pt,previousSample)/Math.Max(.01,city.now-lastNear);
    if(speed>=2)r.motion[speed<90?0:speed<420?1:2]++;
   }
   if((previousSample==absent||city.now-lastNear>8)&&city.now>=visitAt){r.visits[DateTime.Now.Hour]++;visitAt=city.now+40;}
   lastNear=city.now;previousSample=pt;
  }
  if(!near&&city.now-lastNear>8)previousSample=absent;
  if(!city.smart)return;
  if(letterShown&&city.now>=r.cooldown&&writingQuestion)r.cooldown=city.now+450;
  if(r.due>=0&&forecastAt!=r.due&&city.now>=r.due-Math.Min(14,r.interval*.22)&&city.now<=r.due+5){
   var a=pets.FirstOrDefault(p=>CanGo(p,t)&&p.mind.outlook!=0);
   if(a!=null){
    forecastAt=r.due;a.bubble="●";a.speak=t+5;a.reason="快到猜想中的落灰时刻了。";
    if(near){a.freeAt=Inside(Offset(pt,-28,20));Begin(a,6,0,8);}
    Note(a,null,"等候","估计很快就会落灰，先在这里等一等",4,6,0,false);
   }
  }
  if(near&&party<0&&r.meals+r.pats.Sum()>=6&&city.now>=r.cooldown&&r.models>0){
   if(CallQuestion(t))r.cooldown=city.now+(sandbox?360:1800);
   else r.cooldown=city.now+8;
  }
  if(city.now<nextInquiry)return;nextInquiry=city.now+17;
  foreach(var p in pets)if(!p.recycled&&!p.playing)ChangeBelief(p);
  var baseCamp=Place(10)??Place(8);
  if(!writingQuestion&&baseCamp!=null&&city.now>=nextModel&&r.meals+r.pats.Sum()>=3&&near){
   var student=pets.Where(p=>CanGo(p,t)&&p.mind.outlook!=0).OrderBy(p=>Distance(p.point,baseCamp.At())).FirstOrDefault();
   if(student==null)return;
   nextModel=city.now+150;modelUntil=t+15;r.models++;
   board.point=Inside(Offset(baseCamp.At(),0,16));board.paint=DrawLetter;
   student.freeAt=Inside(Offset(board.point,30,10));Begin(student,6,0,11);
   Note(student,null,"实验","用纸做了一只假鼠标，试着重演它的运动",4,11,0,true);
  }
 }
 double nextInquiry,nextModel;
 void QuestionStep(double t,int here){
  if(!writingQuestion||!underway)return;
  foreach(var p in pets)if(p.invited&&p.seated==3){p.activity="给你写信";p.bounce=2;}
  if(here>=3&&elapsed>4&&!letterShown){
   letterShown=true;
   city.survey.letters++;city.survey.question=Note(host,null,"来信","大家一起写下「你能看见我们吗？」",4,27,meetingId,true).id;
  }
  if(elapsed>29||reply&&elapsed>12)Finish(t);
 }
 void DrawLetter(Graphics g,double t){
  if(writingQuestion){
   if(!underway)return;
   const string question="你能看见我们吗？";
   using(var b=new SolidBrush(Color.FromArgb(245,255,251,225)))g.FillRectangle(b,-91,-41,182,41);
   using(var f=new Font("Microsoft YaHei UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var brush=new SolidBrush(Color.FromArgb(34,59,68))){
    int n=Math.Min(question.Length,(int)(elapsed*2));
    g.DrawString(reply?"它真的看见了！":question.Substring(0,n),f,brush,-78,-33);
    if(n<8)g.FillEllipse(brush,-74+18*n,-14,5,4);
   }
  }else if(t<modelUntil){
   double s=15-(modelUntil-t);
   g.TranslateTransform((float)(38*Math.Sin(s*(Best(city.survey.motion)+1))),-24+(float)(6*Math.Cos(4*s)));
   Point[] arrow={new Point(-10,-14),new Point(-9,11),new Point(-3,6),new Point(2,16),new Point(7,13),new Point(2,3),new Point(11,2)};
   g.FillPolygon(Brushes.LemonChiffon,arrow);g.DrawPolygon(Pens.DarkSlateGray,arrow);
  }
 }
 void ShowLetter(double t){
  if(writingQuestion&&underway||!writingQuestion&&t<modelUntil)board.win.PaintAt(board,t,true);else board.win.Hide();
 }
 string StudyNotes(Pet a){
  if(!city.watch)return "已暂停鼠标研究。";
  var r=city.survey;var sb=new StringBuilder();
  sb.AppendLine("屏幕外的来客    /    "+a.Nick+" · "+outlooks[a.mind.outlook]);
  sb.AppendLine("只累计互动样本，出现时段取本机小时。猜想会随新观察改变。\r\n");
  sb.AppendLine("出现 "+r.visits.Sum()+" 次    "+(r.visits.Sum()>1?"最常见 "+Best(r.visits)+" 点前后":"还不知道什么时候来"));
  sb.AppendLine("慢移 "+r.motion[0]+"    普通 "+r.motion[1]+"    掠过 "+r.motion[2]+"    纸鼠实验 "+r.models+" 次");
  sb.AppendLine("摸头时的体色    "+string.Join("    ",dyes.Select((x,i)=>x+" "+r.pats[i])));
  sb.AppendLine("收到灰 "+r.meals+" 次    预报命中 "+r.correct+"/"+r.forecasts+"    "+(r.due<0?"至少观察三次再猜":r.due<city.now?"还在等待，看来这次猜早了":"约 "+(int)(r.due-city.now)+" 秒后再落灰"));
  sb.AppendLine("寄出 "+r.letters+" 封信    获得 "+r.answered+" 次回应\r\n");
  sb.AppendLine("祈愿派把鼠标当作神明，自然派寻找规律，屏外派认为你会回应。");
  foreach(var g in pets.GroupBy(p=>p.mind.outlook))sb.AppendLine(outlooks[g.Key]+"    "+string.Join("、",g.Select(p=>p.Nick)));
  sb.AppendLine("\r\n"+a.Nick+"的对照试验    跳舞后吃到灰 "+a.mind.hits+"/"+a.mind.tries+"    安静等候 "+a.mind.baseHits+"/"+a.mind.baseN);
  sb.AppendLine("集体写信时，摸摸头或投喂就能回应。");
  return sb.ToString();
 }
 static void InquiryCheck(){
  var w=NewStory(12);var a=w.pets[2];var r=w.city.survey;
  try{
   for(int i=0;i<4;i++){w.city.now=i*25;w.Touch(a,true);w.Touch(a,false);}
   Verify(r.correct==1&&r.meals==4&&r.pats[0]==4,"interval predictions and color");
   w.ChangeBelief(a);Verify(a.mind.outlook>0,"hypothesis");
   w.city.now=140;w.Touch(a,true);Verify(r.forecasts==2&&r.correct==1&&r.interval>25,"prediction revised");
   w.city.town.Add(new Building{kind=10,x=316,y=82,level=1});
   w.StudyPlayer(1,true,new Point(337,114));Verify(r.models==1,"model");
   for(int i=0;i<550&&!w.letterShown;i++)w.StoryStep(.04,new Point(370,200));
   Verify(w.letterShown&&r.letters==1,"collective question");w.PreviewStory("work/Letter.png");
   w.Pat(a,w.storySecond);Verify(w.reply&&r.answered==1,"answer");
   w.city.watch=false;w.Touch(a,true);Verify(r.meals==5,"research disabled");
  }finally{w.ExitThreadCore();}
 }
}
