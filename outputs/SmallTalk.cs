using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

public partial class Mind {
 public int approaches,thanks,given,softLandings,guests,lessonFrom=-1;
 public double patStamp=-100,visitStamp=-100;
 public int BondLevel(){
  return Math.Min(4,(int)(Math.Sqrt(pats*.7+thanks*3+approaches*1.4+company/50+guests*2)));
 }
 public string Together(){
  return new[]{"还在偷偷看你","认得你的手","愿意凑过来","记得你的小习惯","习惯了有你在身边"}[BondLevel()];
 }
}
enum Gesture { None,Shy,Rub,Ask,Grin,Duck,Offer,Watch,Shiver,Peek,Wait,Cushion,Bonk,Glide,Shelter,Reach,Wave,Point,Frame,Carry }
enum Incident { Offer,Touch,Rub,Again,Comfort,Hello,Photo,Sign,Mistake,Cloud,Glide,Stocking,Frame,Carry,Toy }
sealed class SmallScene {
 public Incident kind;
 public Pet[] cast;
 public Pet lead{get{return cast[0];}}
 public Point at,start;
 public double born,since,age;
 public int phase;
 public bool answered;
 public double Progress(double t){return Math.Max(0,t-since);}
 public void Next(double t){phase++;since=t;}
}
partial class Pet {
 public Gesture gesture;
 public double poseTime,shamUntil,shamStart;
 public bool peeking;
 public int face=1;
 public Point pickedFrom;
 public bool soft;
 public void Act(Gesture pose,double sec,Point to){
  gesture=pose;poseTime=sec;focus=to;
  if(to.X!=point.X)face=to.X>point.X?1:-1;
 }
 public void Pose(double t,Point mouse){
  if(held||flying||perched||mode==0)return;
  if(t<shamUntil){
   peeking=t-shamStart>.48&&Math.Abs(mouse.X-point.X)+Math.Abs(mouse.Y-point.Y)>65;
   mood=Mood.平静;hop=0;squish=.24+.018*Math.Sin(t*4);shape=0;
   activity=peeking?"睁一只眼偷看":"在装睡";return;
  }
  if(gesture==Gesture.None)return;
  double u=poseTime;
  double spring=Math.Sin(Math.PI*Math.Min(1,u/.55));
  double nod=Math.Sin((3.1+index%3*.47)*u);
  shape=0;hop=0;lookX+=(float)((face*2-lookX)*.32);
  switch(gesture){
   case Gesture.Rub:squish=.06+.09*nod;mood=Mood.开心;lookY=-1.9f;break;
   case Gesture.Shy:squish=-.1*spring+.11*nod;mood=Mood.害羞;break;
   case Gesture.Ask:squish=-.14-.07*nod;hop=3*(1+nod);mood=Mood.好奇;lookY=-1.7f;break;
   case Gesture.Grin:hop=7*spring;squish=.19*Math.Cos(10*u)*Math.Exp(-1.7*u);mood=Mood.开心;break;
   case Gesture.Duck:squish=.27;mood=Mood.害羞;break;
   case Gesture.Offer:squish=-.04+.028*nod;lookY=1.55f;mood=Mood.好奇;break;
   case Gesture.Watch:lookY=1.8f;mood=Mood.好奇;squish=.034*nod;break;
   case Gesture.Shiver:mood=Mood.受惊;break;
   case Gesture.Peek:squish=.18+.08*nod;lookY=-1.8f;break;
   case Gesture.Wait:lookY=-1;mood=Mood.困倦;break;
   case Gesture.Cushion:squish=.31+.02*nod;mood=Mood.开心;break;
   case Gesture.Bonk:squish=.43*Math.Exp(-u*1.7)*Math.Cos(u*6);mood=Mood.受惊;break;
   case Gesture.Glide:shape=4;hop=Math.Max(0,15*(1-u/2));mood=Mood.好奇;break;
   case Gesture.Shelter:shape=8;hop=15;squish=.19;mood=Mood.害羞;break;
   case Gesture.Reach:lookY=1.7f;squish=.15*spring;break;
   case Gesture.Wave:hop=Math.Abs(8*nod);mood=Mood.开心;break;
   case Gesture.Point:shape=2;mood=Mood.平静;break;
   case Gesture.Carry:hop=0;mood=Mood.害羞;break;
   case Gesture.Frame:frameUntil=t+.06;mood=Mood.开心;break;
  }
 }
 public void Tilt(Graphics g,double t){
  if(held||perched||flying)return;
  if(tilt!=0){g.TranslateTransform(0,11);g.RotateTransform((float)tilt);g.TranslateTransform(0,-11);}
  if(gesture==Gesture.None)return;
  double u=poseTime;
  double angle=gesture==Gesture.Rub?Math.Sin(u*5.4)*13:
   gesture==Gesture.Wave?Math.Sin(u*6)*11:
   gesture==Gesture.Peek||gesture==Gesture.Watch?face*8*Math.Sin(u*2):
   gesture==Gesture.Shy||gesture==Gesture.Reach?face*13*Math.Sin(u*2.8):0;
  if(angle==0)return;
  g.TranslateTransform(0,12);g.RotateTransform((float)angle);g.TranslateTransform(0,-12);
 }
 public static void Berry(Graphics g,float x,float y,bool split,bool wrong){
  var state=g.Save();g.TranslateTransform(x,y);if(wrong)g.RotateTransform(180);
  if(!split){
   Crumb(g,0,0,5.1f);g.FillEllipse(Brushes.GhostWhite,-2.8f,-2.7f,2,1.7f);
   g.FillEllipse(Brushes.YellowGreen,0,-7,6,3);g.DrawLine(Pens.DarkOliveGreen,0,-4,2,-6);
  }else{
   Crumb(g,-4,0,3.2f);Crumb(g,4,1,3.1f);g.FillEllipse(Brushes.YellowGreen,-3,-5,4,2);
  }
  g.Restore(state);
 }
 public void HandsFree(Graphics g,double t){
  if(gesture==Gesture.Offer)Berry(g,13*face,7,false,Little);
  if(gesture==Gesture.Ask||gesture==Gesture.Shy||gesture==Gesture.Reach){
   float r=(float)Math.Max(0,Math.Sin(Math.Min(1,poseTime/1.5)*Math.PI));
   var pts=gesture==Gesture.Ask?Poly(-7,-9,0,-16-r*6,6,-9):Poly(12*face,-6,(15+r*11)*face,-4-r*3,14*face,4);
   var apex=pts[1];var l=pts[0];var end=pts[2];
   using(var tip=new GraphicsPath()){
    tip.AddBezier(l,l,new PointF(apex.X*.99f,apex.Y+1),apex);
    tip.AddBezier(apex,new PointF(apex.X,apex.Y+1),end,end);
    using(var edge=new Pen(Color.White,2.1f){LineJoin=LineJoin.Round})
    using(var fill=new SolidBrush(InSuit?dress.Cloth:ink)){g.DrawPath(edge,tip);g.FillPath(fill,tip);}
   }
  }
 }
}
partial class World {
 SmallScene moment;
 Pet hugging;
 readonly Pet berry=new Pet();
 double stillSince,nextMoment=4,nextFruit=6,nextHello=3,lastAway;
 Point stillAt;
 bool askFruit,greet=true,fruitSplit,fruitWrong;
 bool Acting(Pet p){return moment!=null&&Array.IndexOf(moment.cast,p)>=0;}
 bool FreePet(Pet p,double t){
  return CanGo(p,t)&&p.talkEnd<=t&&p.shamUntil<t&&p.angry<=t&&p.cry<=t&&p.mind.hunger<86&&(testing||p.win.Exposed);
 }
 void StartScene(Incident kind,double t,Point at,params Pet[] cast){
  if(moment!=null)EndScene(t);
  moment=new SmallScene{kind=kind,cast=cast,at=at,start=cast[0].point,born=t,since=t};
  foreach(var p in cast){
   StartErrand(p,0,"在桌边玩");p.hugEnd=p.until=0;p.gesture=Gesture.None;p.contactAfter=t+4;
   if(hugging==p)hugging=null;
  }
 }
 void EndScene(double t){
  if(moment==null)return;
  if(moment.kind==Incident.Toy)CloseToy();
  if(moment.kind==Incident.Carry)passenger=null;
  if(moment.kind==Incident.Stocking)stocking.win.Hide();
  if(moment.kind==Incident.Sign){lesson=null;pathToWalk=null;tip=null;}
  foreach(var p in moment.cast){
   ReleaseErrand(p);p.posing=false;p.gesture=Gesture.None;p.contactAfter=t+4;p.shape=0;p.mind.visitStamp=city.now;
   p.win.RefreshInk();
  }
  berry.win.Hide();moment=null;nextMoment=t+9;
 }
 static string Habit(Mind m){
  return m.Together()+"    摸头 "+m.pats+" 次    试探 "+m.approaches+" 次    你收下的墨果 "+m.thanks+" 颗    想再弹 "+m.softLandings+" 次";
 }
 void GentlePat(Pet p,double t){
  if(p.angry>t&&!p.busy&&!p.invited&&p.mode!=0){
   p.shamUntil=t+5.6;p.shamStart=t;p.peeking=false;p.patUntil=0;
   Remember(p,"明明醒着，还假装睡着了");
  }
  if(city.now-p.mind.patStamp>10){
   p.mind.patStamp=city.now;
   if(p.mind.pats>1&&p.mind.pats>pets.Where(q=>q!=p).Max(q=>q.mind.pats))city.preferred=p.index;
  }
 }
 bool Cling(Pet p,double t){
  if(hugging!=null&&hugging!=p&&hugging.hugEnd>t&&!hugging.held&&!hugging.busy)return false;
  if(moment!=null)return false;
  hugging=p;return true;
 }
 void Landed(Pet p,double t){
  if(!p.soft||hidden||paused||moment!=null||sandbox||p.King)return;
  p.soft=false;bool shy=p.index%8==0||p.index%8==4||Reaction(p)<0;
  Point where=p.pickedFrom;
  if(shy){
   var q=pets.Where(a=>a!=p&&!a.held&&!a.flying&&!a.recycled&&a.island==null&&a.mode!=0&&!a.playing&&!a.perched)
    .OrderBy(a=>Distance(a.point,p.point)-a.mind.Preference(p.index)*6).FirstOrDefault();
   if(q==null)return;where=Offset(q.point,-24,0);
  }else{
   if(where.IsEmpty)return;p.mind.softLandings++;p.scared=0;
  }
  StartScene(shy?Incident.Comfort:Incident.Again,t,SafePoint(where,Area),p);
 }
 void OfferToPlayer(Pet p,Point mouse,double t){
  int sign=mouse.X<Area.Left+100?1:mouse.X>Area.Right-100?-1:p.point.X<mouse.X?-1:1;
  var at=SafePoint(Offset(mouse,29*sign,13),Area,18);
  var pupil=pets.Where(q=>q!=p&&q.Little&&FreePet(q,t)&&Distance(q.point,p.point)<380)
    .OrderBy(q=>q.parentA==p.index||q.parentB==p.index?0:1).FirstOrDefault();
  bool teach=p.mind.thanks>0&&pupil!=null&&!p.Little;
  if(teach&&pupil.mind.lessonFrom==p.index)StartScene(Incident.Offer,t,at,pupil,p);
  else StartScene(Incident.Offer,t,at,teach?new[]{p,pupil}:new[]{p});
  moment.start=mouse;fruitSplit=false;fruitWrong=moment.lead.Little;
  berry.paint=(g,sec)=>Pet.Berry(g,0,(float)Math.Sin(sec*3),fruitSplit,fruitWrong);
  berry.point=at;berry.win.RefreshInk();
  nextFruit=t+95;askFruit=false;
 }
 void Gift(SmallScene s,double t,double dt,Point mouse){
  var p=s.lead;var at=s.at;int side=at.X<s.start.X?-1:1;double u=s.Progress(t);
  Point hand=Offset(at,side*14,-7),watch=Offset(hand,side*38,0);
  if(s.cast.Length>1){
   var child=s.cast[1];child.activity=child.Little?"学着把墨果递给光标":"看看小家伙学得怎么样";
   Approach(child,SafePoint(Offset(watch,side*29,9),Area),at,dt);child.Act(Gesture.Watch,u,at);
   if(p.Little&&s.phase==1&&u>1.2&&fruitWrong){fruitWrong=false;berry.win.RefreshInk();child.Act(Gesture.Reach,u-1.2,at);}
  }
  if(s.phase==0){
   p.activity="叼一颗墨果送给你";p.Act(Gesture.Offer,u,at);
   if(Distance(s.start,mouse)>88&&!s.answered){EndScene(t);return;}
   if(Approach(p,hand,at,dt)){s.Next(t);p.mind.given++;}
   return;
  }
  if(!s.answered&&Distance(at,mouse)<12){
   s.answered=true;p.mind.thanks++;Lucky(FindReason.Company,p);p.joy=t+5;p.loveUntil=t+2.6;
   if(s.cast.Length>1&&s.cast[1].Little)s.cast[1].mind.lessonFrom=p.index;
   p.mind.feelings[0]=Limit(p.mind.feelings[0]+7);p.trust=Math.Min(6,p.trust+.2);
   Note(p,null,"回礼",p.Little?"学着大人的样子，第一次喂到光标":fruitSplit?"分成两小颗后，你终于吃了墨果":"递给光标的墨果被收下了",0,12,0,true);
   berry.win.Hide();s.Next(t);s.phase=5;return;
  }
  if(s.answered){
   p.activity="它吃了！";p.Act(Gesture.Grin,u,mouse);
   if(u>2.4)EndScene(t);return;
  }
  if(!testing)berry.win.PaintAt(berry,t,true);
  if(s.phase==1||s.phase==3){
   Approach(p,watch,at,dt);p.activity=fruitSplit?"这回小一点了":"退两步等你尝尝";p.Act(Gesture.Watch,u,at);
   if(u>4.8)s.Next(t);return;
  }
  p.activity=fruitSplit?"自己一口吃掉":"试试把墨果分成两小颗";
  if(!Approach(p,hand,at,dt))return;
  p.Act(Gesture.Reach,u,at);
  if(u<1.05)return;
  if(s.phase==2){fruitSplit=true;berry.win.RefreshInk();s.Next(t);return;}
  EndScene(t);p.eatEnd=t+Pet.Swallow;p.biteFrom=Offset(at,-p.point.X,-p.point.Y);p.joy=t+3;
 }
 void VisitPlayer(SmallScene s,double t,double dt,Point mouse){
  var p=s.lead;double u=s.Progress(t);bool shy=s.kind==Incident.Touch;
  if(Distance(mouse,s.at)>(shy?32:82)){EndScene(t);return;}
  int side=s.start.X<s.at.X?-1:1;
  var to=SafePoint(Offset(mouse,shy?side*24:(int)(Math.Sin(u*5.4)*7),shy?6:14),Area,22);
  if(s.phase==0){
   p.activity=shy?"小心靠近光标":"自己去找光标摸头";
   p.Act(shy?Gesture.Peek:Gesture.Watch,u,mouse);
   if(Approach(p,to,mouse,dt))s.Next(t);return;
  }
  if(s.phase==1){
   p.activity=shy?"只敢用一点墨尖碰你":"左右蹭蹭，自己摸头";
   if(!shy)Approach(p,to,mouse,dt);
   p.Act(shy?Gesture.Shy:Gesture.Rub,u,mouse);
   if(u<(shy?1.5:2.7))return;
   p.mind.approaches++;p.trust=Math.Min(6,p.trust+(shy?.52:.09));p.joy=t+3;
   if(p.mind.approaches==1)Note(p,null,"试探",shy?"第一次敢伸出墨尖碰了碰你":"第一次自己钻到光标下面",0,13,0,true);
   s.Next(t);return;
  }
  if(shy)Approach(p,SafePoint(Offset(mouse,side*59,6),Area),mouse,dt);
  p.Act(shy?Gesture.Peek:Gesture.Grin,u,mouse);
  if(u>1.5)EndScene(t);
 }
 void StoryBeat(double t,double dt,Point mouse,bool desk){
  var s=moment;if(s==null)return;
  if(s.cast.Any(p=>p.recycled||p.held||p.playing||p.flying||!p.busy)||t-s.born>(s.kind==Incident.Toy?55:32)){EndScene(t);return;}
  if(pressed!=null&&Acting(pressed))return;
  s.age=t-s.born;double u=s.Progress(t);var a=s.lead;
  if(s.kind==Incident.Toy){PlayWithToy(s,t,dt,mouse,desk);return;}
  if(s.kind>=Incident.Mistake){PlayTale(s,t,dt,mouse,desk);return;}
  if(s.kind==Incident.Photo){LineUp(s,t,dt);return;}
  if(s.kind==Incident.Sign){CopySign(s,t,dt);return;}
  if(s.kind==Incident.Offer||s.kind==Incident.Rub||s.kind==Incident.Touch){
   if(!desk){EndScene(t);return;}
   if(s.kind==Incident.Offer)Gift(s,t,dt,mouse);else VisitPlayer(s,t,dt,mouse);
   return;
  }
  if(s.kind==Incident.Again||s.kind==Incident.Comfort||s.kind==Incident.Hello){
   bool back=s.kind==Incident.Again,hello=s.kind==Incident.Hello;
   a.activity=back?"跑回被抱起来的地方":hello?"来看看你回来了没有":"找个同伴躲一躲";
   if(s.phase==0){if(Approach(a,s.at,mouse,dt))s.Next(t);return;}
   a.Act(back?Gesture.Ask:hello?Gesture.Wave:Gesture.Duck,u,mouse);
   if(u>3.8)EndScene(t);return;
  }
 }
 void DecideVisit(double t,Point mouse){
  if(askFruit&&t-stillSince<.6)return;
  if(askFruit||t>=nextFruit&&t-stillSince>=2.1){
   var p=pets.Where(a=>FreePet(a,t)&&Reaction(a)>=.5&&(askFruit||Distance(a.point,mouse)<420)&&(!a.Little||a.mind.lessonFrom>=0))
    .OrderBy(a=>Distance(a.point,mouse)-a.mind.BondLevel()*13-(a.index%8==7?58:0)-(a.mind.thanks>0?22:0)).FirstOrDefault();
   if(p!=null){OfferToPlayer(p,mouse,t);return;}
  }
  if(t-stillSince<1.35||askFruit)return;
  var q=pets.Where(a=>FreePet(a,t)&&city.now-a.mind.visitStamp>46&&Distance(a.point,mouse)<177)
   .OrderBy(a=>Distance(a.point,mouse)).FirstOrDefault(a=>Reaction(a)>=1||Reaction(a)<0);
  if(q!=null)StartScene(Reaction(q)<0?Incident.Touch:Incident.Rub,t,mouse,q);
 }
 void DesktopLife(double t,double dt,Point mouse,bool desk){
  if(paused||Editing||porter!=null||paper!=null){waveToPlay.Reset();if(toy!=null){if(!paused)EndScene(t);else if(!testing)toyTile.win.PaintAt(toyTile,t,true);}berry.win.Hide();stocking.win.Hide();return;}
  PrepareLesson(t,desk);
  if(!desk||Distance(stillAt,mouse)>8){stillSince=t;stillAt=mouse;}
  if(!desk){if(lastAway==0)lastAway=t;if(t-lastAway>160){greet=true;nextHello=t;}}
  else lastAway=0;
  bool waiting=ReadyToPlay(t,mouse,desk);
  if(moment!=null){StoryBeat(t,dt,mouse,desk);return;}
  if(waiting||!desk||held!=null||pressed!=null||Control.MouseButtons!=MouseButtons.None||t<nextMoment)return;
  nextMoment=t+.55;
  if(askPhoto){Arrange(t,Area,true);return;}
  if(!askFruit&&greet&&t>nextHello){
   var pet=pets.Where(a=>FreePet(a,t)&&a.mind.BondLevel()>=1&&Distance(a.point,mouse)<600)
    .OrderByDescending(CompanyScore).FirstOrDefault();
   if(pet!=null){
    var kid=pets.FirstOrDefault(q=>q!=pet&&q.Little&&FreePet(q,t)&&Distance(mouse,q.point)<67);
    var greetAt=kid==null?Offset(mouse,Reaction(pet)<0?-110:52,27):Offset(kid.point,-31,0);
    StartScene(Incident.Hello,t,SafePoint(greetAt,Area),pet);
    if(kid!=null){Change(pet,kid,2,1,1);Remember(pet,"你先去看了"+kid.Nick+"，我也想看看它");}
    greet=false;pet.mind.guests++;return;
   }
   if(t>nextHello+8)greet=false;
  }
  RollTale(t);if(moment==null)DecideVisit(t,mouse);
 }
}

// A touch plays against a smooth envelope, so letting go never snaps back to a neutral face.
partial class Pet {
 double caress,tilt,shut;
 public void AnswerPat(double t){
  tilt=shut=caress=0;
  if(t>=patUntil||t<shamUntil||mode==0||held||flying||perched||gesture!=Gesture.None||busy)return;
  double u=Math.Max(0,1-(patUntil-t)/1.65),env=Math.Sin(Math.PI*u);
  caress=env;
  double wave=Math.Sin(u*Math.PI*4);
  switch(index%8){
   case 0:
    squish+=.17*env;shut=.72*env;tilt=-9*env;lookY=-1.8f;break;
   case 1:
    squish+=.15*env*Math.Cos(26*u);tilt=16*env*Math.Sin(17*u);shut=.42*env;break;
   case 2:
    hop=9*env*Math.Abs(Math.Sin(u*Math.PI*2.3));squish+=.13*env*Math.Cos(14*u);break;
   case 3:
    tilt=18*env*(u<.48?-1:1)*Math.Min(1,Math.Abs(.48-u)*11);
    lookY=-2;lookX=(float)(2.5*Math.Sin(7*u));squish-=.13*env;break;
   case 4:
    shut=.86*env;tilt=5*env*wave;squish=.15*env;break;
   case 5:
    lookY=-1;squish-=.16*env;tilt=6*wave*env;break;
   case 6:
    shut=.94*env;tilt=5*env;squish=.26*env;break;
   case 7:
    tilt=12*wave*env;shut=.66*env;squish=.1*env;lookY=-1.5f;break;
  }
 }
 public void PatDetails(Graphics g,double t){
  if(caress<=.1||held)return;
  if(index%8==4){
   float d=(float)caress;
   g.FillEllipse(Brushes.LightSkyBlue,-8,2,4,6*d);g.FillEllipse(Brushes.LightSkyBlue,6,2,4,6*d);
  }
  if(index%8==5){
   float r=(float)caress*2.3f;
   g.FillEllipse(Brushes.White,-r,5-r,r*2,r*2);g.FillEllipse(Brushes.Black,-r*.56f,5-r*.56f,r*1.12f,r*1.12f);
  }
 }
}
