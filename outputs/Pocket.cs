using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using A=LittleArt;

public partial class Society {
 public int arrowKeeper=-1;
 public bool cursorBuddy=true,starOffered;
}

// The seventh toy is an extra resident of the keeper's existing sprite.
// It is never an OS cursor or a window of its own.
partial class Pet {
 public bool hasArrow;
 double arrowX=21,arrowY=-17,answer,nearAgo=-12;
 public void LittleFriend(Point mouse,double t,double dt,bool desk){
  if(!hasArrow)return;
  double dx=mouse.X-point.X,dy=mouse.Y-point.Y,d=Math.Sqrt(dx*dx+dy*dy);
  double host=Little?.75:1;
  bool reaching=desk&&d<62&&mode!=0&&patUntil<t;
  bool sleep=mode==0||perched&&doze;
  double tx=21+3*Math.Sin(t*1.8),ty=-16+2.3*Math.Cos(t*3.6);
  if(sleep){tx=15;ty=7;}
  else if(patUntil>t){tx=18;ty=-14-6*Math.Abs(Math.Sin(t*6.3));}
  else if(reaching){
   tx=Math.Min(27,Math.Max(15,dx*.55));ty=Math.Max(-23,Math.Min(9,dy*.61-5));
   if(d<33&&t-nearAgo>6){answer=t+1.3;nearAgo=t;}
  }else if(pace>.6){tx=25;ty=-8-3*Math.Cos(stride*.65);}
  double f=1-Math.Exp(-dt*9);
  arrowX+=(tx*host-arrowX)*f;arrowY+=(ty*host-arrowY)*f;
 }
 public void DrawFriend(Graphics g,double t){
  if(!hasArrow||held||flying||inCup||seated>=0||scared>t||immersed>.6||mode!=0&&busy&&!posing||
    !posing&&gesture!=Gesture.None||talkEnd>t||frameUntil>t)return;
  var state=g.Save();
  float x=(float)arrowX,y=(float)arrowY;
  g.TranslateTransform(x,y);
  float size=Little?.48f:.58f;g.ScaleTransform(size,size);
  LittleHatch.Pipit(g,t,mode==0,t<answer||patUntil>t);
  g.Restore(state);
 }
}

sealed class LittleHatch:Plaything {
 public double fill;
 public LittleHatch():base(ToyKind.Hatch){
  hint="六件小物凑在一起，好像有什么醒了";
  seat[0]=new Point(-55,32);seat[1]=new Point(54,32);
 }
 protected override void Advance(double dt){
  if(!Won){
   Look(0,0);pose[0]=Gesture.Watch;pose[1]=Gesture.Peek;
   if(time<1.65)return;
   hint="把光标停在屏幕里的星星上，等一等";
   if(Near(0,0)<23)fill=Math.Min(1,fill+dt*.84);
   else fill=Math.Max(0,fill-dt*.25);
   if(fill>=1)Win("一只小光标从电脑里钻了出来");
   return;
  }
  pose[0]=Since<1?Gesture.Bonk:Gesture.Grin;
  pose[1]=Since<1?Gesture.Shiver:Gesture.Wave;
  if(Since>2)hint="它决定跟着你的小墨灵回家";
  Look(-33*Smooth(Since/3),-25+38*Smooth((Since-1.4)/1.8));
 }
 public static void Pipit(Graphics g,double t,bool sleep,bool joy){
  var state=g.Save();
  if(!sleep)g.RotateTransform(8*Sin(t*4));
  float u=sleep?1:Sin(t*19);
  var wing=A.C(0x80ead7);
  A.Oval(g,A.milk,7,-6-u,14,7+u);A.Oval(g,wing,7,-6-u,11,4+u);
  A.Oval(g,A.milk,8,-2+u,12,6);A.Oval(g,A.sea,8,-2+u,9,3);
  if(sleep){g.RotateTransform(-18);g.ScaleTransform(1,.84f);}
  A.Pointer(g,-9,-9,1.1f,true,sleep||t%3.2<.12);
  A.Dot(g,A.rose,-3,3,1.2f);
  if(joy)A.Heart(g,A.rose,-1,-17+Sin(t*7),4.7f);
  g.Restore(state);
 }
 public override void Draw(Graphics g){
  double u=Smooth(time/1.65);
  for(int i=0;i<6;i++){
   double a=i*Math.PI/3+u*2.8+time*.29;
   float r=(float)((1-u)*36+48+Sin(time*2)*3);
   if(Won)r+=10*Sin(Since*4);
   float x=r*Cos(a),y=.59f*r*Sin(a)-6;
   var item=g.Save();g.TranslateTransform(x,y);
   float size=(float)(.87*(1-Smooth(Since/1.23)));
   if(size>.02f){g.ScaleTransform(size,size);A.Token(g,i,time);}
   g.Restore(item);
  }
  float k=(float)(Smooth(time/.9)*(1-Smooth((Since-.6)/1.55)));
  if(k>.01f){
   var box=g.Save();g.ScaleTransform(k,k);
   A.Oval(g,Color.FromArgb(60,A.ink),0,36,70,8);
   A.Box(g,A.cream,-19,25,38,10,5);A.Box(g,A.C(0xd2a87e),-28,-24,56,54,7);
   A.Box(g,A.cream,-28,-26,56,52,7);A.Box(g,A.C(0x203047),-24,-21,48,39,6);
   for(int j=0;j<13;j++)A.Dot(g,A.cream,-21+j*11%42,-16+j*7%31,.5f+Sin(time*4+j)*.35f);
   A.Dot(g,A.sea,20,22,1.74f);A.Box(g,A.C(0xdeb385),-20,20,13,2.8f,1.4f);
   if(!Won){
    A.Glow(g,A.gold,0,0,4+Sin(time*4));A.Star(g,A.gold,0,0,10+Sin(time*4));
    A.Star(g,A.cream,0,0,6);
    A.Rim(g,A.C(0x54848a),1.5f,0,0,15);
    if(fill>.01)using(var p=new Pen(A.gold,2.1f))g.DrawArc(p,-15,-15,30,30,-90,(float)fill*360);
   }
   g.Restore(box);
  }
  if(Won){
   var pet=g.Save();
   float h=(float)Smooth((Since-1.4)/2.7);
   float x=-33*h+12*Sin(Since*3)*(1-h),y=-25*(float)Smooth(Since/.73)+38*h+2*Sin(time*4);
   g.TranslateTransform(x,y);
   float scale=.38f+1.23f*(float)Smooth(Since/1.08)-1.03f*h;
   g.ScaleTransform(scale,scale);Pipit(g,time,false,Since>1.5&&Since<3.8);g.Restore(pet);
  }
 }
}
partial class World {
 int SharedToys(){
  int mask=0;foreach(var a in pets)mask|=a.mind.toys;
  return mask&63;
 }
 void NewFriend(SmallScene s,double t){
  city.arrowKeeper=s.lead.index;city.cursorBuddy=true;city.starOffered=true;
  s.lead.loveUntil=t+2.5;s.lead.joy=t+7;
  Note(s.lead,s.cast.Length>1?s.cast[1]:null,"小光标","大家凑齐了六件小物，电脑里的小光标跟着我回了家",0,23,0,true);
 }
 void BuddyMenu(ToolStripMenuItem select){
  var visit=select.DropDownItems.Add("第七件玩具",null,(s,e)=>QueueToy((int)ToyKind.Hatch,clock.Elapsed.TotalSeconds,true));
  var tag=new ToolStripMenuItem("让小光标住在身边"){Checked=city.cursorBuddy,CheckOnClick=true};
  tag.CheckedChanged+=(s,e)=>city.cursorBuddy=tag.Checked;
  select.DropDownItems.Add(tag);
  select.DropDownOpening+=(s,e)=>{
   int mask=SharedToys();
   int n=Enumerable.Range(0,6).Count(q=>(mask&(1<<q))!=0);
   visit.Enabled=n==6;visit.Text=n==6?"第七件玩具   ·   星星醒了":"桌面小物    "+n+" / 6";
   tag.Visible=city.arrowKeeper>=0&&city.arrowKeeper<pets.Length;
   if(tag.Visible)tag.Text="小光标跟着"+pets[city.arrowKeeper].Nick;
   tag.Checked=city.cursorBuddy;
  };
 }
}
