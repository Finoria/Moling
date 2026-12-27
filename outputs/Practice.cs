using System;
using System.Drawing;
using System.Linq;
using System.Text;

public sealed class Technique {
 internal Technique Copy(){var c=(Technique)MemberwiseClone();return c;}
 public double xp,effort,last,mean;
 public int trials,method,teacher=-1,founder=-1,source,taught;
}
public partial class Mind {
 public Technique[] skills=Enumerable.Range(0,5).Select(i=>new Technique()).ToArray();
 public int ideas,lessons;
 public double studyAfter;
}
public partial class Society {
 public int[] shelf=new int[5],by=Enumerable.Repeat(-1,5).ToArray();
 public double schoolAt,fadeAt;
}
partial class Pet {
 public double rolling,seeAfter;
}
partial class World {
 static readonly string[] skills={"赶路","种植","钓鱼","交流","营造"};
 static readonly string[,] methods={{"圆团滚行","椭圆缓刹"},{"分垄播种","轮流浇水"},{"静候浮漂","追随水纹"},{"点头问候","同拍招呼"},{"交错砌墙","叠墨压实"}};
 static string MoveName(int id,Technique s){return s.method==0?"摸索中":methods[id,s.method-1];}
 static double Bonus(Pet p,int id){
  var s=p.mind.skills[id];return Math.Min(.25,s.xp*.001+(s.method==1?.07:s.method==2?.14:0));
 }
 readonly Random experiments=new Random(24179);
 void Rehearse(Pet p,int k,double effort){
  if(land==null||!city.smart||pets.Length>100||p.held||p.flying||p.recycled||effort<=0)return;
  var m=p.mind;var s=m.skills[k];s.effort+=effort;s.last=city.now;
  if(s.effort<(k==0?440:k==4?6:21))return;
  s.effort=0;s.trials++;s.xp=Limit(s.xp+(k==0?3:7));
  double baseline=1+Bonus(p,k);
  double score=baseline*(.92+experiments.NextDouble()*.16);
  bool tryNew=s.method<2&&s.xp>=(s.method==0?12:42)&&experiments.NextDouble()<(Has(8)?.20:.055)+m.traits[7]*.003;
  if(tryNew){
   // Each experiment has a cost and a chance of doing worse than the practiced technique.
   double result=baseline*(.87+experiments.NextDouble()*.29+m.traits[7]*.0006);
   if(result>Math.Max(score,s.mean)+.015){
    s.method++;s.founder=p.index;s.teacher=-1;m.ideas++;p.joy=frameTime+4;
    s.source=Note(p,null,"改良","试出了「"+MoveName(k,s)+"」，比旧办法省力",4,18,s.source,true).id;
    score=result;if(Has(8))Place(8).visits++;
   }else p.fatigue=Limit(p.fatigue+.8);
  }
  s.mean=s.mean==0?score:s.mean*.76+score*.24;
  if(s.method>0&&Has(3)&&city.shelf[k]<s.method){city.shelf[k]=s.method;city.by[k]=s.founder;Place(3).visits++;}
  if(k==0&&s.method>0&&s.trials%4==0&&!p.busy&&!p.invited)p.rolling=frameTime+1.9;
  if(s.method>0&&city.now>=p.seeAfter){
   p.seeAfter=city.now+35;
   var pupil=p.neighbors.FirstOrDefault(q=>q.mode!=0&&!q.busy&&!q.held&&!q.playing&&!q.recycled&&q.island==p.island&&q.mind.skills[k].method<s.method&&q.mind.studyAfter<=city.now&&Distance(q.point,p.point)<68);
   if(pupil!=null&&experiments.Next(100)<pupil.mind.traits[6]*.46)Teach(p,pupil,k,false);
  }
 }
 void Teach(Pet master,Pet pupil,int k,bool lesson){
  var old=master.mind.skills[k];var next=pupil.mind.skills[k];
  if(old.method==0||old.method<=next.method)return;
  next.method=old.method;next.founder=old.founder;next.teacher=master.index;
  next.last=city.now;next.xp=Limit(next.xp+(lesson?19:6));old.taught++;old.last=city.now;
  pupil.mind.studyAfter=city.now+90;
  if(lesson){pupil.mind.lessons++;Change(pupil,master,7,6,10);Reputation(master,3);Place(2).visits++;}
  next.source=Note(pupil,master,lesson?"拜师":"观摩","向"+master.Nick+"学会了「"+MoveName(k,next)+"」",0,12,old.source,lesson).id;
  pupil.bubble="✦";pupil.speak=frameTime+2;
 }
 void School(double t){
  if(land==null||pets.Length>100)return;
  if(city.now>=city.fadeAt){
   city.fadeAt=city.now+60;
   if(!city.town.Any(b=>b.kind==3)){Array.Clear(city.shelf,0,5);}
   foreach(var p in pets)for(int k=0;k<5;k++){
    var s=p.mind.skills[k];
    if(city.now-s.last<(sandbox?650:5400))continue;
    s.xp=Limit(s.xp-6);
    if(s.xp==0&&s.method!=0){
     int former=s.method;s.method=0;s.teacher=-1;
     if(city.shelf[k]<former&&!pets.Any(q=>q.mind.skills[k].method>=former))Note(p,null,"失传","聚落里已经没有谁记得「"+methods[k,former-1]+"」了",1,11,s.source,true);
    }
   }
  }
  if(city.now<city.schoolAt)return;
  city.schoolAt=city.now+18;
  var school=Place(2);if(school==null)return;
  var free=pets.Where(p=>CanGo(p,t)&&p.mind.hunger<58&&p.mind.studyAfter<city.now).ToArray();
  for(int i=0;i<5;i++){
   int k=(i+(int)(city.now/30))%5;
   var teacher=free.Where(p=>p.mind.skills[k].method>0).OrderByDescending(p=>p.mind.skills[k].xp).FirstOrDefault();
   if(teacher==null)continue;
   var student=free.Where(p=>p!=teacher&&p.mind.skills[k].method<teacher.mind.skills[k].method).OrderBy(p=>p.mind.skills[k].xp+(p.Little?-100:0)+(p.mind.clan==teacher.mind.clan?0:12)).FirstOrDefault();
   if(student==null)continue;
   if(Offer(Errand.Lesson,teacher,student,k,t,teacher.mind.skills[k].source)){city.schoolAt=city.now+69;return;}
  }
 }
 void ReadShelf(Pet p){
  for(int i=0;i<5;i++){
   var s=p.mind.skills[i];if(city.shelf[i]<=s.method||city.now<p.mind.studyAfter)continue;
   s.method=city.shelf[i];s.teacher=-1;s.founder=city.by[i];s.last=city.now;s.xp=Limit(s.xp+10);
   p.mind.studyAfter=city.now+180;
   s.source=Note(p,null,"研读","从便签图书馆读到了「"+MoveName(i,s)+"」",4,9,0,false).id;break;
  }
 }
 string PracticeNotes(Pet p){
  var sb=new StringBuilder();var m=p.mind;
  sb.AppendLine(p.Label+"   "+(m.trade<0?"自由居民":posts[m.trade])+"   改良 "+m.ideas+" 次   上课 "+m.lessons+" 次");
  for(int i=0;i<5;i++){
   var s=m.skills[i];sb.AppendLine("\r\n"+skills[i]+"    "+MoveName(i,s)+"    熟练 "+(int)s.xp+" / 100    练习 "+s.trials+" 次    传授 "+s.taught+" 次");
   if(s.method>0)sb.AppendLine("    "+(s.teacher>=0?"师从 "+pets[s.teacher].Nick:s.founder==p.index?"自己试出来的":"来自馆藏")+(s.founder<0?"":"    最初记录 "+pets[s.founder].Nick)+"    #"+s.source);
  }
  sb.AppendLine("\r\n两岸流派    常用技艺与会用的居民数");
  for(int k=0;k<2;k++){
   var people=pets.Where(q=>q.mind.clan==k&&!q.recycled);
   var list=Enumerable.Range(0,5).SelectMany(i=>new[]{1,2}.Select(j=>new{name=methods[i,j-1],count=people.Count(q=>q.mind.skills[i].method==j)})).Where(x=>x.count>0).OrderByDescending(x=>x.count);
   sb.AppendLine(Shore(k)+"   "+string.Join("    ",list.Select(x=>x.name+" "+x.count)));
  }
  sb.AppendLine("馆藏   "+string.Join("、",Enumerable.Range(0,5).Where(i=>city.shelf[i]>0).Select(i=>methods[i,city.shelf[i]-1])));
  return sb.ToString();
 }
 static void SkillCheck(){
  var w=NewStory(12);
  try{
   var a=w.pets[1];var b=w.pets[4];for(int i=0;i<95;i++)w.Rehearse(a,0,510);
   Verify(a.mind.skills[0].method>0&&w.PracticeNotes(a).Contains("自己试出来"),"innovation");
   w.city.town.Add(new Building{kind=2,x=340,y=201,level=1});
   w.Teach(a,b,0,true);Verify(b.mind.skills[0].teacher==a.index&&b.mind.lessons==1&&Bonus(b,0)>0,"lesson");
   w.city.now=1000;foreach(var p in w.pets)p.mind.skills[0].xp=1;
   w.School(1000);Verify(w.city.facts.Last().kind=="失传","lost technique");
   w.city.shelf[0]=1;w.city.by[0]=1;w.ReadShelf(b);Verify(b.mind.skills[0].method==1,"relearn");
  }finally{w.ExitThreadCore();}
 }
}
