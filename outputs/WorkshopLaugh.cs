using System;
using System.Drawing;
using System.Drawing.Drawing2D;

partial class Pet {
 // Bend, rebound, double over, then lean back and hold the straight face.
 // The four tracks are time in seconds, bend, jaw opening and eye opening.
 static readonly float[,] chuckle={
  {0,0,0,1},{.21f,.29f,.83f,0},{.43f,.7f,.56f,0},{.62f,.14f,1,0},
  {.76f,.18f,.93f,0},{1.02f,.86f,.73f,0},{1.15f,.75f,.96f,0},
  {1.36f,.99f,.8f,0},{1.52f,.81f,.93f,0},{1.72f,.57f,.9f,0},
  {1.94f,1,.85f,0},{2.07f,.91f,.42f,0},{2.23f,.63f,.61f,0},
  {2.39f,.47f,.48f,0},{2.61f,.1f,1,0},{2.83f,-.35f,.97f,0},
  {3.01f,-.44f,.96f,0},{3.07f,-.42f,0,1},{3.23f,-.39f,0,1},
  {3.3f,-.28f,.71f,.8f},{3.4f,.04f,.67f,.13f},{3.56f,0,0,1}
 };
 static PointF[] upright,bent,raised;
 PointF[] laughing;
 static void LaughTracks(float elapsed,out float bend,out float jaw,out float eyes){
  int j=1;
  while(j<chuckle.GetLength(0)-1&&elapsed>chuckle[j,0])j++;
  float s=(elapsed-chuckle[j-1,0])/(chuckle[j,0]-chuckle[j-1,0]);
  s=s*s*(3-2*s);
  bend=chuckle[j-1,1]*(1-s)+chuckle[j,1]*s;
  jaw=chuckle[j-1,2]*(1-s)+chuckle[j,2]*s;
  eyes=chuckle[j-1,3]*(1-s)+chuckle[j,3]*s;
 }
 void LaughBody(Graphics g,double t,float amount,PointF[] contour,float x,float y,float depth){
  if(upright==null){
   using(var p=Curve(-2,-21,4,-21,4.9f,-15.2f,8.3f,-11.6f,11.2f,-8.4f,13,-4,13,.2f,
    13,7.7f,7,10.2f,0,10.2f,-7.2f,10.2f,-13,6.4f,-13,.1f,-13,-5,-10,-8.4f,-9.4f,-12.1f,-9,-16,-8,-21,-2,-21))upright=Sample(p);
   using(var p=Curve(1,-24,8.4f,-24,7.25f,-18,8.85f,-12.3f,10.7f,-8.8f,12.75f,-4,12.75f,.2f,
    12.75f,7.7f,7,10.2f,0,10.2f,-7.2f,10.2f,-13,6.4f,-13,.1f,-13,-6.7f,-8.8f,-9.7f,-7.3f,-14.1f,-6.4f,-20,-6.6f,-24,1,-24))raised=Sample(p);
   using(var p=Curve(-10.1f,-16,-4.8f,-16,-3.3f,-13.3f,1,-12.7f,9.2f,-11.4f,14,-5.2f,14,1.8f,
    14,8.1f,7.4f,10.3f,.5f,10.3f,-7.6f,10.3f,-11.7f,7.2f,-12.4f,2,-13,-2.7f,-17.5f,-4.3f,-17.5f,-9.4f,-17.5f,-13,-14.8f,-16,-10.1f,-16))bent=Sample(p);
  }
  if(laughing==null)laughing=new PointF[N];
  float b,jaw,eyes;
  float age=(float)(t-laughAt);
  LaughTracks(age,out b,out jaw,out eyes);
  float pulse=(float)Math.Sin(age*32)*jaw;
  b+=pulse*.038f;
  float mix=amount*amount*(3-2*amount);
  for(int i=0;i<N;i++){
   var v=b<0?Lerp(upright[i],raised[i],-b/.44f):Lerp(upright[i],bent[i],b);
   v.Y+=pulse*.018f*(10-v.Y);
   v.X*=1+pulse*.014f;
   laughing[i]=Lerp(contour[i],v,mix);
  }
  float faceX=-2.65f-(b<0?7.5f:7.95f)*b,faceY=-15.7f+5.36f*b+.48f*pulse;
  float bellyX=-1.56f-.96f*b,bellyY=1.55f+1.43f*b+.3f*pulse;
  float grow=Math.Max(.001f,mix);
  float retract=partSize*Math.Max(0,1-1.43f*mix);
  FamilyParts(g,t,parts,retract,false,false,0);
  // The feet stay planted while the shoulders and belly bob independently.
  for(int sign=-1;sign<=1;sign+=2){
   var leg=g.Save();
   g.TranslateTransform(sign*(6.6f+1.08f*b),0);Joint(g,0,7,grow,0);
   Limb(g,Curve(-3.25f,6,-3.5f,8,-3.8f,11.7f,-2.6f,12.5f,-1.4f,13.4f,2.8f,13.4f,3,12.2f,3.5f,9,3,6.5f,2,5,1,4,-2,4,-3.25f,6),0,9);
   g.Restore(leg);
  }
  CelBody(g,laughing,false,.9f*(1-mix));
  if(parts==CelKind.Twirl)TwirlBands(g,laughing,retract);
  FamilyParts(g,t,parts,retract,true,false,0);
  var pose=g.Save();
  g.TranslateTransform(bellyX,bellyY);
  g.ScaleTransform(grow,grow);
  using(var pad=new SolidBrush(Shade(dress.Cloth,0xfff4df,.73f))){
   g.FillEllipse(pad,-9,-7.2f,18,13.9f);
   pad.Color=Shade(dress.Cloth,0xfffbef,.9f);
   g.FillEllipse(pad,-8.45f,-7.14f,15.9f,11.65f);
  }
  for(int side=-1;side<=1;side+=2){
   var arm=g.Save();
   g.ScaleTransform(side*(side>0?1.16f:.9f),1);
   g.TranslateTransform(0,.28f*pulse);
   Limb(g,Curve(8.2f,-6.65f,10.9f,-7.9f,14.2f,-2,12.3f,.3f,10.4f,2.5f,6.65f,3.95f,3.15f,4.1f,1,4.2f,1,1,2.8f,.18f,5.9f,-1.2f,7.5f,-1.1f,8.27f,-2.01f,8.9f,-3.1f,7.36f,-5.04f,8.2f,-6.65f),8,-1);
   g.Restore(arm);
  }
  using(var hand=new SolidBrush(Shade(dress.Cloth,0x583222,.83f)))
  using(var crease=new Pen(Shade(dress.Cloth,0x361e1a,.91f),.34f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   for(int side=-1;side<=1;side+=2){
    var wrist=g.Save();g.ScaleTransform(side,1);
    g.TranslateTransform(-.39f,.25f*pulse+side*.24f);g.RotateTransform(side*4);
    using(var p=Curve(4.8f,3.9f,3.4f,5.15f,.3f,5.4f,-.7f,4.6f,-2.4f,3.1f,-.64f,2.36f,.98f,2,2,1.7f,.17f,.1f,1.65f,.1f,3.4f,.15f,6.1f,2.9f,4.8f,3.9f))g.FillPath(hand,p);
    g.DrawLine(crease,.1f,3.24f,2.1f,2.75f);g.DrawLine(crease,.24f,4.19f,2.49f,3.74f);
    g.Restore(wrist);
   }
  }
  g.Restore(pose);
  faceY=Math.Min(faceY,4.8f-14*depth);
  float fx=x+(faceX-x)*mix,fy=y+(faceY-y)*mix;
  var head=g.Save();g.TranslateTransform(fx,fy);g.RotateTransform((-9-22*b)*mix);
  using(var light=new SolidBrush(Color.FromArgb((int)(mix*225),Shade(dress.Cloth,0xfff8c7,.75f)))){
   g.FillEllipse(light,-4.1f,-3.34f,3.9f,.99f);g.FillEllipse(light,-5,-2.39f,.8f,.55f);
  }
  LaughFace(g,jaw,eyes,amount);
  g.Restore(head);
  puppetMouth=new PointF(fx,fy+2.5f);
 }
 void LaughFace(Graphics g,float jaw,float eyes,float amount){
  bool tiny;using(var m=g.Transform)tiny=Math.Abs(m.Elements[0])<1.85f;
  float spacing=gap+(3.58f-gap)*amount;
  using(var pen=new Pen(Color.FromArgb(87,45,21),tiny?1.04f:.62f){StartCap=LineCap.Round,EndCap=LineCap.Round})
  using(var brush=new SolidBrush(dress.Edge)){
   for(int side=-1;side<=1;side+=2){
    float ex=spacing*side;
    if(eyes<.24f){
     pen.Color=Shade(dress.Cloth,0xac510e,.53f);
     pen.Width=tiny?1.56f:1.1f;
     g.DrawBezier(pen,ex-1.76f,.26f,ex-1.2f,-1.42f,ex+1.18f,-1.52f,ex+1.82f,.13f);
     pen.Color=Color.FromArgb(82,38,12);pen.Width=tiny?.91f:.53f;
     g.DrawBezier(pen,ex-1.85f,.46f,ex-1.39f,-.61f,ex+.9f,-.97f,ex+1.84f,.23f);
    }else{
     float r=(tiny?1.95f:1.72f)*eyes;
     brush.Color=dress.Edge;g.FillEllipse(brush,ex-1.78f,-r,3.56f,2*r);
     brush.Color=Color.FromArgb(22,19,11);g.FillEllipse(brush,ex-1.07f,-r*.52f,2.07f,1.21f*r);
     if(!tiny)g.FillEllipse(Brushes.Ivory,ex-.6f,-r*.32f,.42f,.42f);
    }
   }
   if(jaw<.09f){
    g.DrawBezier(pen,-2.94f,2.85f,-1,3.42f-1.52f*amount,1,3.42f-1.52f*amount,2.94f,2.85f);
    return;
   }
   float w=3.05f+2.35f*jaw,h=1.05f+5.52f*jaw;
   var lips=g.Save();g.TranslateTransform(0,2.6f-.84f*jaw);g.ScaleTransform(w,h);
   using(var mouth=Curve(-1,.02f,-.85f,-.065f,-.25f,.16f,.93f,-.018f,1.22f,-.04f,.75f,1.06f,.07f,1,-.48f,1.05f,-.89f,.51f,-1,.02f)){
    brush.Color=Shade(dress.Cloth,0xaa4b16,.58f);
    TintLayer(g,mouth,brush,brush.Color,1.085f,1.1f,0,.028f);
    brush.Color=Color.FromArgb(38,19,28);g.FillPath(brush,mouth);
   }
   if(jaw>.22f){
    using(var teeth=Curve(-.91f,.04f,-.7f,.01f,-.1f,.18f,.89f,.006f,.89f,.09f,.84f,.17f,.8f,.2f,.32f,.31f,-.61f,.29f,-.8f,.22f,-.84f,.18f,-.88f,.11f,-.91f,.04f))g.FillPath(Brushes.FloralWhite,teeth);
    using(var teeth=Curve(-.49f,.73f,-.14f,.93f,.26f,.94f,.56f,.71f,.4f,1.04f,-.25f,1.06f,-.49f,.73f))g.FillPath(Brushes.AntiqueWhite,teeth);
   }
   g.Restore(lips);
  }
 }
}
