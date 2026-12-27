using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using A=LittleArt;

public partial class Society {
 public bool bringToysHome=true;
}
public partial class Mind {
 public int sprigs;
}

// Little things learned at play. All drawings stay inside the existing resident or bottle sprite.
partial class Pet {
 public bool useToys,twilight;
 public int houseToys;
 public double lentFlower,seekFlower,sprigStart;
 public int passing;
 public bool Knows(ToyKind kind){
  return useToys&&mind!=null&&(mind.toys&(1<<(int)kind))!=0;
 }
 static float Wave(double k){return (float)Math.Sin(k);}
 static void Thought(Graphics g,float x,float y,float size,double time){
  if(size<.001f)return;
  var state=g.Save();
  g.TranslateTransform(x,y+1.6f*Wave(time*2.9));g.ScaleTransform(size,size);
  A.Dot(g,A.cream,-12,12,1.3f);A.Dot(g,A.cream,-8,8,2.3f);
  A.Box(g,A.milk,-15,-10,30,17,8);A.Dot(g,A.milk,1,-6,6);
  A.Pointer(g,-5+Wave(time*3)*2,-7,.59f,true,time%3<.23);
  A.Heart(g,A.rose,8,-4+Wave(time*3),2.4f);
  g.Restore(state);
 }
 static void Lamp(Graphics g,float x,float y,float size,double t){
  var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size,size);
  g.RotateTransform(Wave(t*3)*9);
  A.Glow(g,A.gold,0,0,4.2f+.42f*Wave(t*4));
  A.Token(g,(int)ToyKind.Firefly,t);
  g.Restore(save);
 }
 public void NightLight(Graphics g,double t){
  if(built<1||sleepers==0||houseToys==0)return;
  if((houseToys&16)!=0&&(twilight||nightwatch)){
   A.Curve(g,A.cream,1.8f,23,-37,49,-33,48,-24,61,-16);
   Lamp(g,62,-6,1.26f,t);
  }
  if((houseToys&1)!=0&&!nightwatch){
   double u=t%20;
   if(u<7)Thought(g,-56,-38,1.12f*Envelope(u,7),t);
  }
 }
 static float Envelope(double time,double period){
  return (float)Math.Max(0,Math.Min(1,Math.Min(time,period-time)*2.3));
 }
 public bool Juggle(Graphics g,double t){
  if(!Knows(ToyKind.Ball))return false;
  float x=12*Wave(t*2.6),jump=Math.Abs(Wave(t*4.1));
  A.Ball(g,x,11-4*jump,4.7f,(float)(t*104%360));return true;
 }
 public void HomePlay(Graphics g,double t){
  if(!useToys||mind==null||mind.toys==0&&passing==0||held||busy||perched||invited||scared>t||angry>t||
     cry>t||patUntil>t||seated>=0||posing||talkEnd>t||mode!=0&&shape!=0&&!flying)return;
  double phase=t+index*8.73;
  if(flying){
   if(soft&&Knows(ToyKind.Ball))A.Ball(g,20,-6+11*Wave(phase*15),5.8f,(float)(t*364%360));
   return;
  }
  if(mode==0){
   if(Knows(ToyKind.Monitor)&&phase%24<6.5)Thought(g,-17,-22,Envelope(phase%24,6.5),t);
   return;
  }
  if(fish&&Knows(ToyKind.Cups)){
   float x=-25+2.3f*Wave(phase*1.6),y=immersed>.5?1:10;
   A.Oval(g,Color.FromArgb(116,A.milk),x,y+5,24,3.3f);
   var s=g.Save();g.TranslateTransform(x,y+.7f*Wave(phase*3));
   g.RotateTransform(10*Wave(phase*2));g.ScaleTransform(.85f,.85f);A.Boat(g);g.Restore(s);return;
  }
  if(bath&&Knows(ToyKind.Bubble)){
   double u=phase%10;
   if(u<4.5){
    float f=(float)Math.Min(1,u/3.8);
    float x=-21+4*Wave(phase*2),y=-2-22*f;
    if(u<3.8){
     float r=8.6f*Envelope(u,4.2);A.Bubble(g,x,y,r,t);
     if(r>5){
      A.Dot(g,A.ink,x,y+1,4.7f);A.Oval(g,A.milk,x-1.65f,y+1,1.65f,2.7f);A.Oval(g,A.milk,x+1.65f,y+1,1.65f,2.7f);
     }
    }else A.Burst(g,x,y,(float)((u-3.8)/.7),11);
   }
   return;
  }
  if(tending&&Knows(ToyKind.Flower)){
   float h=Envelope(phase%11,6);
   if(h>0){
    A.Line(g,A.leaf,1.7f,-19,11,-22,11-12*h);
    A.Oval(g,A.sea,-19,7,7*h,3*h);
    A.Daisy(g,-22,11-12*h,6.5f*h,t*.5);
   }
   return;
  }
  if(job==4&&twilight&&Knows(ToyKind.Firefly)){
   A.Line(g,A.cream,1,10,1,20,-4);Lamp(g,21,2,.82f,t);return;
  }
  if(passing!=0&&friend!=null&&t>=sprigStart&&t-sprigStart<1.8){
   float u=(float)((t-sprigStart)/1.8),arc=Wave(u*Math.PI);
   float dx=friend.point.X-point.X,dy=friend.point.Y-point.Y;
   float x=dx*u-6,y=dy*u-11-17*arc;
   // The second sprite takes over the flower for the second half of the arc.
   if(passing<0){x=dx*(1-u)-6;y=dy*(1-u)-11-17*arc;}
   if(passing>0?u<.5f:u>=.5f)A.Daisy(g,x,y,6,-.2+t*.28);
  }
 }
}

partial class World {
 static bool AfterDark(int hour){return hour>=19||hour<6;}
 Pet flowerFrom,flowerTo;
 void OfferFlower(Pet a,Pet b,double t,double dt){
  if(!city.bringToysHome||flowerFrom!=null||a==null||b==null||a==b)return;
  if(a.meetTime<=4.5&&a.meetTime+dt>4.5&&(a.mind.toys&4)!=0&&t>=a.seekFlower&&t>=b.lentFlower&&b.mind.wear==0&&b.tokenUntil<t&&
     a.mind.Preference(b.index)>=0&&Distance(a.point,b.point)<52){
   flowerFrom=a;flowerTo=b;a.sprigStart=b.sprigStart=t;
   a.passing=1;b.passing=-1;
  }
 }
 void PassFlower(double t){
  var a=flowerFrom;var b=flowerTo;if(a==null)return;
  bool valid=city.bringToysHome&&a.friend==b&&b.friend==a&&!a.busy&&!b.busy&&!a.held&&!b.held&&Distance(a.point,b.point)<54;
  if(valid&&t-a.sprigStart<1.8)return;
  flowerFrom=flowerTo=null;a.passing=b.passing=0;
  if(!valid)return;
  b.lentFlower=t+45;a.seekFlower=t+180;
  b.mind.sprigs++;Change(b,a,2,1,0);
  if(b.mind.sprigs==1)Note(b,a,"小雏菊","聊天时，"+a.Nick+"把一朵花别在了我的头上",0,11,0,true);
 }
 void HouseKeepsakes(Pet bottle,string home){
  bottle.houseToys=0;
  if(!city.bringToysHome||bottle.sleepers==0)return;
  bottle.twilight=AfterDark(DateTime.Now.Hour);
  foreach(var p in indoors)if(p.homeId==home)bottle.houseToys|=p.mind.toys;
 }
}
