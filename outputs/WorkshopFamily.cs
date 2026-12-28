using System;
using System.Drawing;
using System.Drawing.Drawing2D;

enum CelKind { None, Egg, Frog, Point, Heart, Twirl, Free }

partial class Pet {
 // The outfit is persistent. Only the wearer owns its temporary pose and timers.
 CelKind usualForm;
 internal CelKind Member{get{return stageForm!=CelKind.None?stageForm:trendForm!=CelKind.None?trendForm:usualForm;}private set{usualForm=value;}}
 double manualUntil,nextMember,reactAfter;
 int memberTurn;
 CelKind lastReason;
 bool UseCel{get{return dress!=null&&dress.FullBody&&dress.Puppet==null;}}
 void ResetMember(){
  EndTrend();danceUntil=foilUntil=0;ClearCue();inEnsemble=dress!=null&&dress.Kind!=CelKind.None&&Ensemble.Local!=null&&Ensemble.Local.Fits(dress);
  Member=dress==null?CelKind.None:dress.Kind;
  if(Member==CelKind.Free)Member=(CelKind)(1+Math.Abs(index%5));
  if(!UseCel){parts=formerParts=CelKind.None;partSize=formerSize=0;}
  manualUntil=nextMember=reactAfter=0;memberTurn=0;lastReason=CelKind.None;
 }
 internal void CopyLook(Pet p){
  dress=p.dress;Member=p.Member;
 }
 internal void RestoreMember(int value){
  if(dress!=null&&dress.Kind!=CelKind.None&&value>=1&&value<=5)Member=(CelKind)value;
 }
 internal bool CycleMember(double now){
  if(Member==CelKind.None)return false;
  Member=(CelKind)(1+(int)Member%5);EndTrend();
  manualUntil=now+30;lastDressTap=-50;
  win.RefreshInk();return true;
 }
 internal void UpdateMember(double now,bool preview){
  if(trendForm!=CelKind.None&&now>=trendUntil)EndTrend();
  if(Member==CelKind.None||stageForm!=CelKind.None||trendForm!=CelKind.None||now<manualUntil)return;
  if(dress.Kind!=CelKind.Free){Member=dress.Kind;manualUntil=0;return;}
  if(held||flying||posing||mode==0||chewing||eatEnd>now||Giggle(now)>0)return;
  CelKind reason=hugEnd>now||loveUntil>now||gesture==Gesture.Shy||friend!=null&&talkEnd>now?CelKind.Heart:
    fish||tending||gesture==Gesture.Point||gesture==Gesture.Watch?CelKind.Point:
    bath||immersed>.4||gesture==Gesture.Duck?CelKind.Frog:
    seated==2?CelKind.Twirl:
    mood==Mood.困倦||mood==Mood.受惊?CelKind.Egg:CelKind.None;
  bool react=reason!=CelKind.None&&reason!=lastReason;
  if(now<reactAfter&&!preview)return;
  lastReason=reason;
  if(manualUntil>0){manualUntil=0;nextMember=now;}
  if(nextMember==0&&!react){nextMember=now+(preview?2+index%3:8+index*7%19);return;}
  if(!react&&now<nextMember)return;
  if(reason!=CelKind.None)Member=reason;
  else{
   int step=1+Math.Abs(index%4);
   Member=(CelKind)(1+((int)Member-1+step)%5);
  }
  memberTurn++;reactAfter=now+6;
  nextMember=now+(preview?3.7:32+Math.Abs((index*17+memberTurn*11)%34));
 }

 // Local coordinates share the resident's ground line at y=13.
 static readonly PointF[][] familyOutlines=new PointF[6][];
 static PointF[] FamilyShape(CelKind kind){
  if(kind<=CelKind.Egg)return EggSilhouette();
  int i=(int)kind;
  if(familyOutlines[i]!=null)return familyOutlines[i];
  using(var p=new GraphicsPath()){
   switch(kind){
    case CelKind.Frog:
     p.AddBezier(0,-16,9,-16,15.4f,-9.8f,15.4f,-1);
     p.AddBezier(15.4f,-1,15.4f,6.7f,11.2f,11.1f,2,11.1f);
     p.AddBezier(2,11.1f,-9.7f,11.1f,-15,-.2f,-15,-2);
     p.AddBezier(-15,-2,-15,-10,-8,-16,0,-16);
     break;
    case CelKind.Point:
    case CelKind.Heart:
     bool love=kind==CelKind.Heart;
     float h=love?-21:-19.5f;
     p.AddBezier(0,h,5.5f,h,6.2f,-17,6.6f,-13);
     p.AddBezier(6.6f,-13,7.4f,-6.8f,11.7f,-4.4f,11.7f,2);
     p.AddBezier(11.7f,2,11.7f,8,7.3f,11,0,11);
     p.AddBezier(0,11,-7.7f,11,-11.6f,7.7f,-11.6f,2);
     p.AddBezier(-11.6f,2,-11.6f,-4.2f,-7,-7.1f,-6.3f,-13.2f);
     p.AddBezier(-6.3f,-13.2f,-5.9f,-17,-5.2f,h,0,h);
     break;
    case CelKind.Twirl:
     p.AddBezier(0,-21,1,-21.4f,-2,-19.1f,1,-18);
     p.AddBezier(1,-18,5,-16.6f,6,-14,5.5f,-12.7f);
     p.AddBezier(5.5f,-12.7f,10,-11.7f,11,-8,9.5f,-5.6f);
     p.AddBezier(9.5f,-5.6f,13.2f,-4,14.2f,0,12.2f,2.2f);
     p.AddBezier(12.2f,2.2f,17,6.2f,16,11,10.1f,12.1f);
     p.AddBezier(10.1f,12.1f,5,13.3f,-8,13.7f,-12.4f,11.1f);
     p.AddBezier(-12.4f,11.1f,-16,8.7f,-15,4.6f,-12.4f,2.8f);
     p.AddBezier(-12.4f,2.8f,-14,0,-13.5f,-3,-10,-4.6f);
     p.AddBezier(-10,-4.6f,-11.2f,-7.2f,-9,-8.65f,-7,-9);
     p.AddBezier(-7,-9,-8.3f,-12,-5.3f,-12.6f,-4.4f,-14.8f);
     p.AddBezier(-4.4f,-14.8f,-4,-18.1f,-1.8f,-20.7f,0,-21);
     break;
   }
   p.CloseFigure();return familyOutlines[i]=Sample(p);
  }
 }
 static void FamilyEyes(CelKind kind,out float x,out float y,out float s){
  x=0;y=-13.5f;s=4.7f;
  switch(kind){
   case CelKind.Frog:x=5.24f;y=-6.25f;s=5.14f;break;
   case CelKind.Point:y=-15;s=3.95f;break;
   case CelKind.Heart:x=.94f;y=-16.1f;s=3.56f;break;
   case CelKind.Twirl:x=-1.3f;y=-14.04f;s=2.62f;break;
  }
 }
}


partial class Pet {
 // Retract the old limbs while the outline melts, then grow the new ones.
 CelKind formerParts,parts;
 float partSize,formerSize;
 static GraphicsPath Curve(params float[] xy){
  var p=new GraphicsPath();
  p.AddBeziers(Poly(xy));p.CloseFigure();return p;
 }
 static void Joint(Graphics g,float x,float y,float size,float degrees){
  g.TranslateTransform(x,y);g.RotateTransform(degrees);g.ScaleTransform(size,size);g.TranslateTransform(-x,-y);
 }
 void Limb(Graphics g,GraphicsPath outline,float x,float y){
  using(outline)
  using(var b=new SolidBrush(Shade(dress.Cloth,0x9e460b,.7f))){
   g.FillPath(b,outline);
   TintLayer(g,outline,b,Shade(dress.Cloth,0xe18116,.55f),.98f,.938f,x*.02f,y*.062f-.18f);
   TintLayer(g,outline,b,dress.Cloth,.923f,.835f,x*.077f-.095f,y*.165f-.39f);
  }
 }
 void FamilyParts(Graphics g,double t,CelKind kind,float size,bool front,bool asleep,float laugh){
  if(size<.012f||kind<=CelKind.Egg||kind==CelKind.Twirl)return;
  var state=g.Save();
  float beat=asleep?0:(float)Math.Sin(t*4+index);
  float stride=asleep?0:(float)(Math.Min(1,Math.Abs(pace))*Math.Sin(t*8+index));
  using(var shine=new SolidBrush(Shade(dress.Cloth,0xfff6c1,.71f)))
  using(var shade=new SolidBrush(Shade(dress.Cloth,0xc26313,.6f))){
   if(kind==CelKind.Frog){
    if(!front){
     Joint(g,0,3,size,0);
     Limb(g,Curve(-11,-2,-15.1f,1,-18,7.8f,-16.5f,8.8f,-14.3f,10,-12,9,-9,5,-5,3,-7,-2,-11,-2),-13,5);
     Limb(g,Curve(11,0,15,2,19,10,16,11,12,12,10,9,9,6,7,4,8,1,11,0),13,6);
    }else for(int i=-1;i<=1;i+=2){
     var paw=g.Save();g.TranslateTransform(i<0?-6.2f:12,0);
     g.ScaleTransform(i<0?1:-.77f,i<0?1:.89f);
     Joint(g,-1,2,size,7*stride*i);
     g.TranslateTransform(0,-Math.Max(0,i*stride)*1.55f);
     Limb(g,Curve(-2.8f,3.2f,-3.45f,4.1f,-2.8f,10,-.6f,12.4f,.5f,13.6f,3.1f,13.5f,3.1f,12.6f,4.6f,13.2f,5.1f,12.1f,4.6f,11.4f,6.6f,11,4,8,2.2f,6,1,5,-1,2.4f,-2.8f,3.2f),1,8);
     using(var pen=new Pen(shade,.31f)){
      g.DrawBezier(pen,3,12.7f,3,12,2.8f,11.6f,2.3f,11.1f);
      g.DrawLine(pen,4.6f,11.45f,3.83f,10.3f);
     }
     g.FillEllipse(shine,-2,5.1f,.68f,2.1f);g.Restore(paw);
    }
   }else if(!front){
    for(int i=-1;i<=1;i+=2){
     var leg=g.Save();g.TranslateTransform(i*5.51f,i*stride*1.1f);
     Joint(g,0,7,size,i*stride*10);
     Limb(g,Curve(-2.5f,6,-2.8f,9,-3.6f,12.3f,-1.6f,12.95f,.2f,13.5f,3.1f,13.2f,3,12,3,9,2.9f,7.3f,2,6,1,5,-1,5,-2.5f,6),0,10);
     g.Restore(leg);
    }
    if(kind==CelKind.Point){
     var arm=g.Save();Joint(g,-8,-6,size,-3+beat*4);
     Limb(g,Curve(-7.8f,-8,-12,-6,-15.9f,1.4f,-12.7f,3.4f,-10.5f,5.7f,-11,1,-9,-1,-8,-3,-6,-7,-7.8f,-8),-10,-2);
     g.Restore(arm);
     arm=g.Save();Joint(g,7,-6,size,asleep?48:Math.Max(-20,Math.Min(32,lookY*10))+beat*2-laugh*12);
     Limb(g,Curve(5.8f,-9.6f,10,-8.4f,12.6f,-11.6f,17.1f,-12.7f,19.3f,-13.4f,19.4f,-12.6f,17.1f,-11.5f,18.4f,-10.9f,18,-9.5f,16.6f,-9.15f,13,-8.1f,11,-5.7f,10,-2.35f,8,-2,6,-6,5.8f,-9.6f),11,-8);
     g.FillEllipse(shine,14,-12,2.9f,.48f);g.Restore(arm);
    }
   }else if(kind==CelKind.Heart){
    float pulse=asleep?0:(float)(.5+.5*Math.Sin(6*t));
    g.TranslateTransform(.96f,asleep?2.1f:-.3f*pulse);
    for(int i=-1;i<=1;i+=2){
     var arm=g.Save();g.ScaleTransform(-i,1);
     Joint(g,-8,-6,size,0);
     Limb(g,Curve(-8.55f,-7.4f,-10,-8.3f,-12.6f,-2.3f,-8,-1.6f,-5.7f,-1.1f,-3.8f,-1.4f,-2.6f,-1.7f,-1.2f,-2,.1f,-.3f,.32f,-1.97f,.05f,-2.85f,-1.86f,-3.55f,-1.58f,-4.64f,-1.39f,-5.43f,-.68f,-4.84f,-.07f,-4.65f,.89f,-5.53f,-1.1f,-7.6f,-2.33f,-6.4f,-4.1f,-4.79f,-8.4f,-5.36f,-8.55f,-7.4f),-5,-4.6f);
     g.FillEllipse(shine,-7.6f,-5.39f,3.41f,.62f);g.Restore(arm);
    }
    if(size>.67f){
     float r=(size-.67f)/.33f*(.87f+.16f*pulse+.2f*laugh);
     Joint(g,0,-3.85f,r,0);
     using(var p=Curve(0,-2.05f,-.4f,-2.55f,-2.55f,-3.9f,-1.44f,-5.05f,-.95f,-5.5f,-.38f,-5.3f,0,-4.88f,.58f,-5.65f,1.71f,-5.5f,1.71f,-4.5f,1.71f,-3.6f,.3f,-2.56f,0,-2.05f)){
      shade.Color=Color.FromArgb(234,112,64);g.FillPath(shade,p);g.FillEllipse(shine,-1.24f,-4.99f,.63f,.57f);
     }
    }
   }
  }
  g.Restore(state);
 }
 void TwirlBands(Graphics g,PointF[] contour,float size){
  if(size<.01f)return;
  var save=g.Save();
  using(var clip=new GraphicsPath()){
   clip.AddPolygon(contour);g.SetClip(clip,CombineMode.Intersect);
  }
  Color c=dress.Cloth;
  int a=(int)(size*255);
  using(var b=new SolidBrush(Color.FromArgb(a,Shade(c,0xffedaa,.61f)))){
   g.FillEllipse(b,-3.6f,-18.3f,2.48f,.79f);
   for(int j=0;j<3;j++){
    var band=g.Save();
    g.TranslateTransform(-.85f+j*.57f,-9.1f+6.94f*j);
    g.ScaleTransform(.53f+.23f*j,.73f+.09f*j);
    using(var p=Curve(-13,-1,-12,2,9,1,12,-4,14,2.1f,3,2.9f,-9,2.4f,-11,2.4f,-13,1,-13,-1)){
     b.Color=Color.FromArgb(a,Shade(c,0xbd6210,.75f));g.FillPath(b,p);
     TintLayer(g,p,b,Color.FromArgb(a,Shade(c,0xe89222,.54f)),1,.88f,0,-.6f);
    }
    using(var p=Curve(-15,6.5f,-14,2,-12,1.25f,-10,2.12f,-6,3,5,2.5f,11,.1f,7,3.9f,-6,3.5f,-10,3.5f,-12,3.5f,-14,4,-15,6.5f)){
     b.Color=Color.FromArgb(a,Shade(c,0xfff7bd,.75f));g.FillPath(b,p);
    }
    g.Restore(band);
   }
  }
  g.Restore(save);
 }
}
