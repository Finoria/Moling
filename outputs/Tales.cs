using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Linq;

public partial class Mind {
 public int glides,tricks,blankets,served;
}
partial class Pet {
 public double plate,wink;
 public bool nightwatch,visitor;
 public void SavedSeat(Graphics g,double t){
  float u=(float)plate;
  float x=24+u*10,y=12-u*4;
  g.FillEllipse(Brushes.Ivory,x-11,y-6,22,12);
  g.DrawEllipse(Pens.Teal,x-11,y-6,22,12);
  Berry(g,x,y-2,false,false);
  using(var pen=new Pen(Color.White,1.75f){DashStyle=DashStyle.Dot}){
   if(u<.3)g.DrawEllipse(pen,29,5,18,15);
  }
 }
 public static void Stocking(Graphics g,double t,float phase,float sparkle){
  var state=g.Save();
  g.TranslateTransform(0,7+1.6f*(float)Math.Sin(4*t));
  g.RotateTransform(-9+(float)Math.Sin(3*t)*6);
  if(phase<1){
   for(int i=0;i<14;i++){
    float angle=i*2.399f;float r=5+34*(1-phase);
    Crumb(g,(float)Math.Cos(angle)*r+(i<6?7:-2),(float)Math.Sin(angle)*r*.6f+(i<6?7:-8),3.2f);
   }
   g.Restore(state);return;
  }
  using(var ink=new GraphicsPath()){
   ink.AddLine(-12,-14,9,-14);ink.AddLine(9,-14,9,1);
   ink.AddBezier(9,1,33,-5,29,16,16,16);ink.AddLine(16,16,0,16);
   ink.AddBezier(0,16,-10,16,-11,10,-11,4);ink.CloseFigure();
   using(var p=new Pen(Color.White,3))g.DrawPath(p,ink);
   g.FillPath(Brushes.MidnightBlue,ink);
  }
  g.FillRectangle(Brushes.LightCoral,-14,-18,26,7);
  g.FillEllipse(Brushes.Cornsilk,-15,-20,27,5);
  g.FillEllipse(Brushes.Black,-12,-19,22,3);
  g.DrawLine(Pens.LightCoral,-4,-8,-4,1);g.DrawLine(Pens.LightCoral,-9,-3,1,-3);
  if(sparkle>0&&sparkle<1){
   for(int j=0;j<19;j++){
    double a=j*2.4;float r=(32+j%4*11)*sparkle;
    float x=(float)Math.Cos(a)*r,y=(float)Math.Sin(a)*r*.66f-17+24*sparkle*sparkle;
    float len=(float)Math.Sin(Math.PI*sparkle)*(j%3+2);
    using(var pen=new Pen(j%2==0?Color.Gold:Color.LightPink,2)){
     g.DrawLine(pen,x-len,y,x+len,y);g.DrawLine(pen,x,y-len,x,y+len);
    }
   }
  }
  g.Restore(state);
 }
}

partial class World {
 readonly Pet stocking=new Pet{lake=true};
 double nextTale=32,stitch,stars,nextCling;
 int storyChoice;
 bool invitedGuest;
 Pet passenger;
 double lastHomeCheck;
 readonly Dictionary<string,int> onWatch=new Dictionary<string,int>();
 void Picnic(double t,double dt,Point mouse,bool desk){
  if(!underway||party!=0||paused||hidden){scene.plate=0;invitedGuest=false;return;}
  var to=Offset(arena,35,9);
  bool near=desk&&held==null&&Distance(mouse,to)<23;
  scene.plate+=((near?1:0)-scene.plate)*(1-Math.Exp(-dt*5));
  if(near&&scene.plate>.83&&!invitedGuest){
   invitedGuest=true;
   var pet=pets.Where(p=>p.seated==0).OrderBy(p=>Distance(p.point,to)).FirstOrDefault();
   if(pet!=null){
    pet.loveUntil=t+2.7;pet.mind.served++;pet.joy=t+6;
    Note(pet,null,"留位","野餐时给光标留了个位置，你真的来了",0,16,meetingId,true);
   }
  }
 }
 // A single watcher stays awake until the outside resident comes home.
 void NightWatch(double t){
  if(t<lastHomeCheck||paused||sandbox)return;
  lastHomeCheck=t+.75;
  foreach(var id in onWatch.Keys.ToArray()){
   int who=onWatch[id];
   if(!indoors.Any(p=>p.homeId==id)){onWatch.Remove(id);continue;}
   var b=pets[who];
   if(b.homeId!=id||b.recycled){onWatch.Remove(id);continue;}
   if(indoors.Contains(b)){
    var a=indoors.FirstOrDefault(p=>p!=b&&p.homeId==id);
    if(a!=null){
     Note(a,b,"等门","等到"+b.Nick+"回到瓶屋，让出一点位置才肯闭眼",0,10,0,false);
     Change(a,b,1,2,1);
     foreach(var kv in bottles){Pet v=kv.Value;string name;if(openRooms.TryGetValue(kv.Key,out name)&&id==name)v.wink=t+1.9;}
    }
    onWatch.Remove(id);
   }
  }
  foreach(var p in indoors){
   if(p.homeId==null||onWatch.ContainsKey(p.homeId))continue;
   var late=pets.Where(q=>q.homeId==p.homeId&&q!=p&&!q.playing&&!q.held&&!q.recycled&&q.island==null&&!indoors.Contains(q)&&(q.fish||q.job==4))
    .OrderByDescending(q=>p.mind.Preference(q.index)+(q.mate==p.index?20:0)).FirstOrDefault();
   if(late!=null)onWatch[p.homeId]=late.index;
  }
 }
 void Piggyback(Pet a,double t){
  if(a.Little||moment!=null||t<nextCling||a.perched)return;
  var baby=pets.Where(q=>q.Little&&q!=a&&!q.busy&&!q.playing&&!q.recycled&&!q.invited&&!q.held&&q.island==null&&!q.flying&&!indoors.Contains(q)&&q.placed&&Distance(a.point,q.point)<38)
   .OrderBy(q=>q.mode==0?0:1).FirstOrDefault();
  if(baby==null)return;
  var minder=pets.Where(q=>q!=a&&!q.Little&&FreePet(q,t)&&Distance(a.point,q.point)<236)
   .OrderBy(q=>Distance(q.point,baby.point)).FirstOrDefault();
  if(minder==null)return;
  StartScene(Incident.Carry,t,a.point,baby,minder);passenger=a;nextCling=t+90;
 }
 void CatchBaby(SmallScene s,double t,double dt){
  double u=s.Progress(t);var small=s.lead;var adult=s.cast[1];
  if(s.phase==0){
   if(passenger==null||!passenger.held||u>.62||Distance(passenger.point,s.start)>104||!Area.Contains(passenger.point)){
    s.at=SafePoint(Offset(small.point,0,38),Area,45);s.Next(t);
   }else{
    small.activity="还黏在一起";small.Act(Gesture.Carry,u,passenger.point);
    PutAt(small,Offset(passenger.point,6,9+(int)(15*u)));adult.Act(Gesture.Watch,u,small.point);return;
   }
  }
  adult.activity="摊开身体接住小家伙";adult.Act(Gesture.Cushion,u,small.point);
  bool ready=Approach(adult,Offset(s.at,0,7),small.point,dt);
  if(s.phase==1){
   small.Act(Gesture.Glide,u,adult.point);
   if(Approach(small,Offset(s.at,0,-9),adult.point,dt)&&ready){
    small.land=t;Change(adult,small,2,1,1);small.loveUntil=t+2;
    Note(adult,small,"接住","接住了从同伴身上滑下来的"+small.Nick,0,12,0,false);
    s.Next(t);
   }
  }else if(u>1.7)EndScene(t);
 }
 bool TellAt(Incident kind,Point center,double t,Pet[] free){
  var kids=free.Where(p=>p.Little).OrderBy(a=>Distance(a.point,center)).ToList();
  var adults=free.Where(p=>!p.Little).OrderBy(a=>Distance(a.point,center)).ToList();
  Point at=SafePoint(center,Area,128);
  if(!testing&&(!Sprite.ClearAt(at)||!Sprite.ClearAt(Offset(at,-92,0))||!Sprite.ClearAt(Offset(at,85,0))))return false;
  if(kind==Incident.Mistake&&kids.Count>0&&adults.Count>0){
   var a=adults.OrderBy(Reaction).First();var kid=kids[0];kid.learned|=4;
   StartScene(kind,t,at,kid,a);return true;
  }
  if(kind==Incident.Glide&&kids.Count>0&&adults.Count>=2){
   StartScene(kind,t,at,kids.OrderBy(p=>p.mind.glides).First(),adults[0],adults[1]);return true;
  }
  if(kind==Incident.Cloud&&adults.Count>=2){
   var a=adults.OrderByDescending(x=>adults.Any(y=>y.index==x.mind.grievance)).First();
   var b=adults.Where(q=>q!=a).OrderBy(q=>q.index==a.mind.grievance?-500:a.mind.Preference(q.index)).First();
   StartScene(kind,t,at,a,b);return true;
  }
  if(kind==Incident.Stocking&&free.Length>=3){
   StartScene(kind,t,at,free.Take(3).ToArray());stocking.point=at;
   stitch=stars=0;stocking.paint=(g,sec)=>Pet.Stocking(g,sec,(float)stitch,(float)stars);return true;
  }
  if(kind==Incident.Frame&&kids.Count>0&&adults.Any(a=>a.frameUntil>t)){
   StartScene(kind,t,at,adults.First(a=>a.frameUntil>t),kids[0]);return true;
  }
  return false;
 }
 void RollTale(double t){
  if(party>=0||work!=null||askFruit||askPhoto||t<nextTale&&!pets.Any(q=>q.frameUntil>t))return;
  nextTale=t+4;
  var free=pets.Where(a=>FreePet(a,t)).OrderBy(a=>a.mind.visitStamp).ToArray();
  if(free.Length<2)return;
  var souvenir=free.FirstOrDefault(p=>p.frameUntil>t);
  var kid=free.FirstOrDefault(p=>p.Little);
  bool wet=weather==1||weather==4;
  bool winter=DateTime.Now.Month==12||DateTime.Now.Month==1;
  var list=new List<Incident>();
  if(souvenir!=null&&kid!=null)list.Add(Incident.Frame);
  if(wet)list.Add(Incident.Cloud);
  if(winter&&(storyChoice%3==0||kid==null))list.Add(Incident.Stocking);
  if(kid!=null){
   list.Add(storyChoice%2==0?Incident.Mistake:Incident.Glide);
   list.Add(storyChoice%2==0?Incident.Glide:Incident.Mistake);
  }
  foreach(var k in list){
   var mid=(k==Incident.Frame?souvenir:k==Incident.Cloud||k==Incident.Stocking?free[0]:kid).point;
   if(!TellAt(k,mid,t,free))continue;
   storyChoice++;nextTale=t+108+rand.Next(55);return;
  }
 }
 bool TakePlaces(SmallScene s,double dt,params int[] offsets){
  bool all=true;
  for(int i=0;i<s.cast.Length;i++){
   var a=s.cast[i];a.activity="凑过来玩";
   all&=Approach(a,Offset(s.at,offsets[2*i],offsets[2*i+1]),s.at,dt);
  }
  return all;
 }
 void PlayTale(SmallScene s,double t,double dt,Point mouse,bool desk){
  if(s.kind==Incident.Carry){CatchBaby(s,t,dt);return;}
  var a=s.lead;var b=s.cast[1];double u=s.Progress(t);
  if(s.phase==0){
   bool all=s.kind==Incident.Stocking?TakePlaces(s,dt,-44,13,40,15,6,-35):
     s.kind==Incident.Glide?TakePlaces(s,dt,-72,-19,4,14,34,14):
     s.kind==Incident.Mistake?TakePlaces(s,dt,-19,0,19,0):
     s.kind==Incident.Cloud?TakePlaces(s,dt,-25,0,24,0):TakePlaces(s,dt,-18,0,16,0);
   if(all)s.Next(t);return;
  }
  switch(s.kind){
   case Incident.Mistake:
    a.activity="模仿一只会眨眼的鼠标";b.activity="好像认错了";
    if(s.phase==1){
     a.Act(Gesture.Point,u,b.point);b.Act(Gesture.Shiver,u,a.point);
     if(u>.7)Approach(b,Offset(s.at,80,3),a.point,dt);
     if(u>2.1)s.Next(t);
    }else if(s.phase==2){
     a.Act(Gesture.Point,u,b.point);b.Act(Gesture.Watch,u,a.point);
     if(u>1.1&&Approach(b,Offset(a.point,12,0),a.point,dt))s.Next(t);
    }else{
     a.Act(Gesture.Bonk,u,b.point);b.Act(u<.4?Gesture.Reach:Gesture.Grin,u,a.point);
     if(u>.6)Approach(b,Offset(s.at,20,0),a.point,dt);
     if(u>2.4){
      a.mind.tricks++;b.joy=t+4;
      Note(b,a,"认错","躲开一支鼠标箭头，发现是会眨眼的"+a.Nick,0,11,0,true);
      Change(a,b,2,1,1);EndScene(t);
     }
    }break;
   case Incident.Cloud:
    a.activity="悄悄挪过去挡雨";b.activity="假装没发现";
    if(u<2){
     a.Act(Gesture.Peek,u,Offset(a.point,-35,0));b.Act(Gesture.Peek,u,Offset(b.point,35,0));
    }else{
     a.Act(Gesture.Shelter,u-2,u<5?b.point:Offset(a.point,-54,-60));
     Approach(a,Offset(b.point,-10,-8),a.focus,dt);
     b.Act(u<5?Gesture.Wait:Gesture.Shy,u-5,u<5?Offset(b.point,34,0):a.point);
     if(u>5.4)b.loveUntil=t+.8;
    }
    if(u>8.3){
     a.mind.blankets++;Change(a,b,4,1,1);Change(b,a,5,3,1);
     Note(b,a,"躲雨","嘴上还在赌气，"+a.Nick+"却把自己撑开替我挡雨",0,16,0,true);EndScene(t);
    }break;
   case Incident.Glide:
    var c=s.cast[2];a.activity="练习第一次滑翔";b.activity=c.activity="变成软垫";
    b.Act(Gesture.Cushion,u,a.point);c.Act(Gesture.Cushion,u,a.point);
    if(s.phase==1){
     a.Act(u<.8?Gesture.Ask:Gesture.Glide,Math.Max(0,u-.8),b.point);
     if(u>.8&&Approach(a,Offset(s.at,18,-6),s.at,dt*.57)){
      a.land=t;a.mind.glides++;s.Next(t);a.loveUntil=t+2;
      Note(a,b,"滑翔","落到了"+b.Nick+"和"+c.Nick+"变成的软垫上",0,15,0,true);
     }
    }else{
     a.Act(Gesture.Grin,u,mouse);
     if(u>1.1){
      b.Act(Gesture.Peek,u,Offset(b.point,-45,0));c.Act(Gesture.Peek,u,Offset(c.point,42,0));
      Approach(b,Offset(s.at,-32,14),b.focus,dt);Approach(c,Offset(s.at,68,14),c.focus,dt);
     }
     if(u>3)EndScene(t);
    }break;
   case Incident.Stocking:
    stitch=s.answered?1:Math.Min(1,u/2.2);
    foreach(var who in s.cast){who.activity="给光标缝一只小袜子";who.Act(s.answered?Gesture.Grin:stitch<1?Gesture.Reach:Gesture.Watch,u,s.at);}
    if(s.phase==1&&stitch>=1&&desk&&Distance(mouse,Offset(s.at,0,-10))<21){
     s.answered=true;Note(a,null,"冬天","光标钻进了大家缝的小袜子，抖出一把星星",0,20,0,true);s.Next(t);
    }
    stars=s.answered?s.Progress(t)/1.7:0;
    if(!testing)stocking.win.PaintAt(stocking,t,true);
    if(s.answered?stars>1.3:u>15)EndScene(t);
    break;
   case Incident.Frame:
    a.Act(Gesture.Frame,u,b.point);b.Act(Gesture.Watch,u,a.point);
    a.activity="带回一小片模拟窗框";b.activity="让我也钻进去试试";
    if(u>1.4&&Approach(b,Offset(a.point,0,8),a.point,dt))b.Act(Gesture.Grin,u-1.4,mouse);
    if(u>4){
     Note(b,a,"窗框","把"+a.Nick+"带回的窗框当作相框",0,10,0,false);EndScene(t);
    }break;
  }
 }
}
