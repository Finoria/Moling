using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Shapes are drawn at the caller's scale, including the enlarged toy room.
static class LittleArt {
 public static Color C(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 public static readonly Color cream=C(0xfffae9),ink=C(0x222132),leaf=C(0x438676),sea=C(0x52baa9),
  rose=C(0xee7469),blue=C(0x6a87b2),gold=C(0xffc955),milk=C(0xfffefa);
 public static void Oval(Graphics g,Color color,float x,float y,float w,float h){
  if(w<=0||h<=0)return;
  using(var b=new SolidBrush(color))g.FillEllipse(b,x-w/2,y-h/2,w,h);
 }
 public static void Dot(Graphics g,Color color,float x,float y,float r){Oval(g,color,x,y,r*2,r*2);}
 public static void Rim(Graphics g,Color color,float width,float x,float y,float r){
  if(r>0)using(var pen=new Pen(color,width))g.DrawEllipse(pen,x-r,y-r,2*r,2*r);
 }
 public static void Line(Graphics g,Color color,float width,float x,float y,float a,float b){
  using(var p=new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(p,x,y,a,b);
 }
 public static void Curve(Graphics g,Color col,float w,float a,float b,float c,float d,float e,float f,float x,float y){
  using(var p=new Pen(col,w){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawBezier(p,a,b,c,d,e,f,x,y);
 }
 public static void Box(Graphics g,Color color,float x,float y,float w,float h,float radius){
  if(w<=0||h<=0)return;
  float d=Math.Min(Math.Min(w,h),radius*2);
  using(var fill=new SolidBrush(color)){
   if(d<.01f){g.FillRectangle(fill,x,y,w,h);return;}
   using(var p=new GraphicsPath()){
    p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
    p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);
    p.CloseFigure();g.FillPath(fill,p);
   }
  }
 }
 public static void Poly(Graphics g,Color color,params float[] v){
  var points=new PointF[v.Length/2];
  for(int j=0;j<points.Length;j++)points[j]=new PointF(v[2*j],v[2*j+1]);
  using(var brush=new SolidBrush(color))g.FillPolygon(brush,points);
 }
 public static void Star(Graphics g,Color color,float x,float y,float r){
  if(r<=0)return;
  Poly(g,color,x,y-r,x+.29f*r,y-.27f*r,x+.85f*r,y,x+.24f*r,y+.28f*r,x,y+r,x-.27f*r,y+.28f*r,x-r*.85f,y,x-.27f*r,y-.26f*r);
 }
 public static void Heart(Graphics g,Color color,float x,float y,float r){
  Dot(g,color,x-.43f*r,y-.32f*r,.58f*r);Dot(g,color,x+.43f*r,y-.32f*r,.58f*r);
  Poly(g,color,x-.96f*r,y-.09f*r,x+.96f*r,y-.09f*r,x,y+r);
 }
 public static void Glow(Graphics g,Color color,float x,float y,float r){
  for(int j=4;j>=1;j--)Dot(g,Color.FromArgb(12+9*(4-j),color),x,y,r*j);
  Dot(g,milk,x,y,r*.85f);Dot(g,color,x,y,r*.55f);
 }
 public static void Burst(Graphics g,float x,float y,float u,float radius){
  if(u<0||u>1)return;
  for(int i=0;i<18;i++){
   float size=(float)Math.Sin(Math.PI*u)*(i%4+2);
   float a=i*2.4f,r=(1-(1-u)*(1-u))*(.43f+i%5*.13f)*radius;
   float cx=x+r*(float)Math.Cos(a),cy=y+.62f*r*(float)Math.Sin(a)+u*u*14-7;
   Star(g,i%3==0?gold:i%3==1?milk:C(0xff9793),cx,cy,size);
  }
 }
 public static void Pointer(Graphics g,float x,float y,float size,bool alive,bool blink){
  var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size,size);
  Poly(g,ink,-1,-2,17,9,11,10,15,17,9.8f,20,6,13,1,18);
  Poly(g,milk,.3f,.2f,13.8f,8.4f,9,9,13.3f,16.6f,10.3f,18,6.5f,11,2,15);
  if(alive){
   Oval(g,ink,3.9f,7,1.7f,blink?.65f:3);Oval(g,ink,7.2f,6,1.7f,blink?.65f:3);
  }
  g.Restore(s);
 }
 public static void Ball(Graphics g,float x,float y,float r,float spin){
  var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(spin);g.ScaleTransform(r/14,r/14);
  Dot(g,milk,0,0,15.3f);Dot(g,gold,0,0,14);
  for(int i=0;i<3;i++){
   using(var q=new GraphicsPath()){
    q.AddBezier(-2,-5,4,-9,12,-5,14,0);
    q.AddArc(-14,-14,28,28,0,64);q.AddBezier(6.14f,12.58f,7,3,.5f,1,-2,-5);
    using(var fill=new SolidBrush(i==0?rose:i==1?sea:milk))g.FillPath(fill,q);
   }
   g.RotateTransform(120);
  }
  Dot(g,cream,-2,-5,3.2f);
  Dot(g,Color.FromArgb(177,Color.White),-7,-7,2.1f);
  g.Restore(s);
 }
 public static void Daisy(Graphics g,float x,float y,float r,double rot){
  for(int j=0;j<7;j++){
   float a=(float)(j*2*Math.PI/7+rot);
   Dot(g,milk,x+(float)Math.Cos(a)*r*.59f,y+(float)Math.Sin(a)*r*.59f,r*.43f);
  }
  Dot(g,gold,x,y,r*.45f);Dot(g,C(0xffed92),x-r*.14f,y-r*.13f,r*.14f);
 }
 public static void Boat(Graphics g){
  Poly(g,milk,-13,-3,-6,-2,0,-10,7,-2,13,-3,7,6,-7,6);
  Poly(g,C(0xffca73),-10,-1,10,-1,6,5,-6,5);
  Poly(g,rose,-10,-1,7,5,-6,5);Poly(g,C(0x91d6c4),-5,-1,0,-8,5,-1);
 }
 public static void Bubble(Graphics g,float x,float y,float r,double t){
  if(r<.5)return;
  Dot(g,Color.FromArgb(49,155,240,255),x,y,r);
  Rim(g,Color.FromArgb(200,250,255,255),1.35f,x,y,r);
  float roll=9*(float)Math.Sin(t*2);
  for(int i=0;i<3;i++){
   using(var p=new Pen(i==0?C(0xff9fd3):i==1?C(0x68d4ff):C(0xffe89a),Math.Max(.75f,r*.085f)){StartCap=LineCap.Round,EndCap=LineCap.Round})
    g.DrawArc(p,x-r*.93f,y-r*.93f,r*1.86f,r*1.86f,i*120+roll,78);
  }
  using(var p=new Pen(milk,Math.Max(.7f,r*.128f)){StartCap=LineCap.Round,EndCap=LineCap.Round})
   g.DrawArc(p,x-r*.75f,y-r*.75f,r*1.5f,r*1.5f,207+roll,39);
  Dot(g,milk,x+r*.39f,y+r*.55f,r*.095f);Dot(g,milk,x-r*.1f,y-r*.75f,r*.053f);
 }
 public static void Token(Graphics g,int k,double t){
  switch(k){
   case 0:Pointer(g,-7,-10,.97f,true,false);break;
   case 1:Ball(g,0,0,8.4f,(float)(t*25%360));break;
   case 2:Daisy(g,0,0,9,t*.7);break;
   case 3:Boat(g);break;
   case 4:
    Rim(g,leaf,1.5f,0,-4,6);Box(g,cream,-7,-6,14,15,5);
    Box(g,gold,-5,-4,10,11,3);Box(g,leaf,-6,-7,12,3,1);Star(g,milk,0,1,4);
    Glow(g,gold,0,1,2+(float)Math.Sin(t*4)*.5f);break;
   case 5:Bubble(g,2,-1,7.1f,t);Bubble(g,-5,2,4.6f,t);Bubble(g,-5,-6,3,t);break;
  }
 }
}
