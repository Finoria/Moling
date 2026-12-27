using System;
using System.Drawing;
using System.Linq;
using System.Drawing.Drawing2D;
using A=LittleArt;

static class WaterArt {
 static float S(double t){return (float)Math.Sin(t);}
 static readonly int[] bodies={0x313848,0xff9854,0x28ada5,0xe6b55b,0xf96971,0x739fbd,0xf4cb47,0xbab6ec,0x3e4c9e,0x8ecce4,0x4778a1,0x474279};
 static readonly int[] fins={0x191f37,0xe7593e,0x89edc2,0x48424f,0xffad98,0xf7b35b,0xe7894d,0x796ac3,0x7268bb,0xbb92d7,0x2b516e,0xe1a852};
 public static void Fish(Graphics g,int id,float x,float y,float scale,double time,bool left){
  if(id<0||id>=12)return;
  var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(left?-scale:scale,scale);
  var baseColor=A.C(bodies[id]);var tail=A.C(fins[id]);float f=S(time*4.2+id),u=S(time*2.3+id);
  float ey=-3,ex=13;
  if(id==9){
   for(int i=-2;i<=2;i++){
    float a=6*i;
    A.Curve(g,i%2==0?A.C(0x9576c2):A.milk,2.5f,a,0,a-11,16,a+9*f,16,a+4*u,22+3*S(i*2.31+time*3));
   }
   A.Oval(g,tail,0,2,44,11);
   using(var b=new GraphicsPath()){
    b.AddBezier(-23,1,-23,-33,23,-33,23,1);
    b.AddBezier(23,1,10,5,-14,5,-23,1);b.CloseFigure();
    using(var brush=new LinearGradientBrush(new Point(0,-25),new Point(0,3),A.C(0xf2e0ff),baseColor))g.FillPath(brush,b);
   }
   for(int i=0;i<5;i++)A.Dot(g,A.C(0xace7ea),i*9-18,2,4.5f);
   A.Oval(g,A.milk,-7,-17,9,4);
   Eye(g,-6,-6,2);Eye(g,6,-6,2);g.Restore(st);return;
  }
  if(id==8){
   A.Curve(g,baseColor,2.4f,-12,0,-29,-7,-28,19*f,-42,16*f);
   using(var ray=new GraphicsPath()){
    ray.AddBezier(-23,-23+f*4,8,-16,25,-20,26,0);
    ray.AddBezier(26,0,22,19,1,15,-24,22-f*4);
    ray.AddBezier(-24,22-f*4,-10,11,-9,-8,-23,-23+f*4);
    using(var b=new SolidBrush(baseColor))g.FillPath(b,ray);
   }
   A.Curve(g,tail,3,-18,-19+f*4,-8,-7,6,-24,23,-4);
   for(int i=0;i<9;i++)A.Star(g,i%2==0?A.gold:A.milk,-10+i*5%20,-12+i*13%25,1.5f+.8f*S(i+time*4));
   Eye(g,16,-6,2.5f);Eye(g,16,6,2.5f);g.Restore(st);return;
  }
  if(id==3||id==11){
   float k=9*f;
   A.Curve(g,tail,12,-34,k,-20,-22*f,-8,16*f,10,0);
   A.Curve(g,baseColor,8,-34,k,-20,-22*f,-8,16*f,10,0);
   if(id==3){
    A.Poly(g,A.cream,-31,k-6,-31,k+6,-43,k);A.Poly(g,A.ink,-39,k-2,-43,k,-39,k+2);
    A.Line(g,tail,2,1,-6,1,6);A.Line(g,tail,2,5,-6,5,6);
    A.Box(g,A.rose,16,-7,10,14,3);
   }else{
    A.Poly(g,A.gold,-28,k-2,-41,k-11,-37,k,-42,k+10,-29,k+3);
    A.Dot(g,A.gold,5,-15,7);A.Dot(g,baseColor,8,-17,6);
    A.Curve(g,tail,1.5f,21,6,31,7+5*f,35,13,42,5+6*u);
    for(int i=0;i<5;i++)A.Star(g,A.milk,3-i*6,3*S(i*1.5)*f,2);
   }
   A.Oval(g,baseColor,14,0,23,17);Eye(g,18,-1,2.9f);A.Oval(g,A.rose,21,4,5,2.6f);
   g.Restore(st);return;
  }
  if(id==7){
   A.Poly(g,tail,-17,-6,-34,-15+f*3,-31,12+f*4,-17,6);
   A.Poly(g,A.milk,-18,-4,2,-23,21,-4,32,-9,15,14,-13,14,-28,-9);
   A.Poly(g,baseColor,2,-23,19,-4,2,-4);A.Poly(g,tail,-26,-8,14,14,-12,14);
   A.Poly(g,baseColor,-12,14,30,-8,15,14);Eye(g,17,1,2.3f);g.Restore(st);return;
  }
  bool puffer=id==5;
  if(id==6){g.ScaleTransform(.84f,1.12f);}
  if(id==2){g.ScaleTransform(1,.72f);A.Glow(g,A.C(0x6cf9e7),-13,0,8);}
  if(id==10){g.ScaleTransform(1.1f,1);A.Curve(g,A.sea,2,9,-11,7,-27,19,-26,20,-20);A.Dot(g,A.milk,8,-22,2.5f);}
  var wag=g.Save();g.TranslateTransform(-17,0);g.RotateTransform(f*17);
  using(var fin=new GraphicsPath()){
   fin.AddBezier(3,0,0,-5,-9,-14,-20,-13);
   fin.AddBezier(-20,-13,-18,-4,-13,0,-16,1);
   fin.AddBezier(-16,1,-18,3,-18,11,-19,13);fin.AddBezier(-19,13,-10,13,1,5,3,0);
   using(var fill=new SolidBrush(tail))g.FillPath(fill,fin);
  }
  g.Restore(wag);
  A.Poly(g,tail,-14,-8,-12,-18-2*f,2,-18,12,-10);
  if(puffer){
   for(int i=0;i<10;i++){
    var q=g.Save();g.RotateTransform(i*36);
    A.Poly(g,tail,-3,-18,0,-24,3,-18);g.Restore(q);
   }
   A.Dot(g,baseColor,0,0,20);ex=10;ey=-4;
  }else A.Oval(g,baseColor,2,0,49,31);
  A.Oval(g,id==10?A.C(0x99c8cd):A.cream,puffer?1:4,puffer?10:8,puffer?33:38,puffer?19:14);
  if(id==0){
   A.Oval(g,A.cream,2,1,37,24);A.Box(g,baseColor,-9,5,14,10,2);A.Dot(g,A.rose,0,-6,4.5f);
   ex=12;ey=0;
  }
  if(id==4||id==1||id==6){
   for(int i=0;i<3;i++){
    if(id==4){A.Dot(g,A.cream,1+i*5,-9+i%2*3,1.6f);A.Dot(g,A.cream,-8+i*4,-4,1.4f);}
    else A.Curve(g,id==6?A.ink:A.cream,id==6?3.5f:4,-11+i*8,-11,-7+i*7,-8,-7+i*7,-4,-12+i*8,4);
   }
  }
  if(id==2)A.Curve(g,A.milk,2,-20,0,-10,-3,0,0,8,-2);
  if(id==4)A.Oval(g,A.leaf,0,-16,13,6);
  if(id==5)for(int i=0;i<6;i++)A.Dot(g,A.milk,-11+i*4,-10+3*SinIndex(i),1.6f);
  if(id==10){
   for(int i=0;i<4;i++)A.Box(g,A.gold,-12+i*5,-8,3.1f,4.7f,1);
   ex=16;
  }
  var side=g.Save();g.TranslateTransform(-7,4);g.RotateTransform(-19+13*u);A.Oval(g,tail,-2,0,14,7);g.Restore(side);
  Eye(g,ex,ey,3.25f);A.Oval(g,A.C(0xf99894),ex+3,ey+5,5,2.7f);
  g.Restore(st);
 }
 static float SinIndex(int j){return S(j*2.6);}
 static void Eye(Graphics g,float x,float y,float r){
  A.Dot(g,A.milk,x,y,r+1);A.Dot(g,A.ink,x,y,r);A.Dot(g,A.milk,x-r*.36f,y-r*.42f,r*.32f);
 }
 public static void Bob(Graphics g,int k,float x,float y,float size,double t){
  var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size,size);g.RotateTransform(5*S(t*4));
  switch(k){
   case 1:
    A.Oval(g,A.gold,0,1,30,16);A.Dot(g,A.gold,6,-9,9);
    A.Oval(g,A.C(0xf38244),15,-7,10,5);A.Oval(g,A.C(0xffe9a5),-4,0,15,9);Eye(g,9,-11,1.55f);break;
   case 2:
    A.Dot(g,A.rose,0,-4,12);A.Oval(g,A.leaf,3,-16,15,6);A.Oval(g,A.sea,-6,-15,8,5);
    for(int i=0;i<6;i++)A.Oval(g,A.cream,-7+i%3*6,-8+i/3*7,2,3.4f);break;
   case 3:
    A.Oval(g,A.cream,0,4,21,9);A.Line(g,A.ink,2,0,1,0,-15);
    var spin=g.Save();g.TranslateTransform(0,-13);g.RotateTransform((float)(t*117%360));
    for(int j=0;j<4;j++){A.Poly(g,j%2==0?A.rose:A.sea,0,0,-10,-7,1,-12);g.RotateTransform(90);}
    A.Dot(g,A.gold,0,0,3.5f);g.Restore(spin);break;
   case 4:
    g.TranslateTransform(0,-5);g.ScaleTransform(1.6f,1.6f);A.Token(g,4,t);break;
   case 5:
    A.Oval(g,A.milk,0,-3,28,23);A.Oval(g,A.C(0xdce8e8),1,3,30,9);
    Eye(g,-6,-5,1.65f);Eye(g,6,-5,1.65f);A.Oval(g,A.ink,0,-1,4,3);
    A.Dot(g,A.rose,-10,-1,2);A.Dot(g,A.rose,10,-1,2);break;
   case 6:
    A.Dot(g,A.C(0x575287),0,-3,12);A.Star(g,A.milk,4,-7,4);
    g.RotateTransform(-22);
    using(var pen=new Pen(A.gold,2.7f))g.DrawArc(pen,-18,-8,36,10,-24,236);
    A.Dot(g,A.rose,-16,-1,4);break;
   default:
    A.Line(g,A.ink,2.4f,0,0,0,-21);A.Dot(g,A.gold,0,-23,3.6f);
    A.Dot(g,A.cream,0,-1,9);A.Oval(g,A.rose,0,-6,17,11);A.Oval(g,A.cream,-3,-8,4,2);break;
  }
  g.Restore(save);
 }
}

sealed class BayFish {
 public readonly Pet sprite=new Pet{quickPaint=true};
 public int kind=-1;
 public double x,y,heading,swing;
 public bool placed;
 public double fond;
 public void Hide(){
  placed=false;fond=0;
  if(sprite.win.Visible)sprite.win.Hide();
 }
 public BayFish(){
  sprite.paint=(g,t)=>{
   var s=g.Save();g.RotateTransform((float)(heading*180/Math.PI));
   bool back=Math.Cos(heading)<0;if(back)g.ScaleTransform(1,-1);
   WaterArt.Fish(g,kind,0,0,.35f,t+swing,false);g.Restore(s);
   if(fond>.65){
    float lift=(float)((t+swing*.7)%2.4);
    if(lift<1.25f)A.Heart(g,Color.FromArgb((int)(205*(1-lift/1.26f)),A.rose),2,-10-13*lift,3.9f);
    else A.Rim(g,Color.FromArgb(148,A.milk),1.1f,-3,-9-11*(lift-1.25f),2.8f);
   }
  };
 }
 public static bool Wet(Meadow m,int x,int y){
  if(m==null)return false;
  for(int j=-16;j<=16;j+=8)for(int k=-16;k<=16;k+=8)
   if(j*j+k*k<=290&&m.At(x+j,y+k)!=1)return false;
  return true;
 }
 public void Move(Meadow m,double t,double dt,Point lure){
  if(!placed)return;
  if(!Wet(m,(int)x,(int)y)){placed=false;return;}
  if(dt<=0)return;
  double dx=lure.X-x,dy=lure.Y-y,d=dx*dx+dy*dy;
  bool curious=d<155*155&&m.At(lure.X,lure.Y)==1;
  if(curious){
   double turn=Math.Atan2(dy,dx)-heading;
   // Bank around the tip of the cursor when the fish catches up.
   if(d<37*37)turn+=1.56;
   heading+=Math.Max(-1,Math.Min(1,Math.Atan2(Math.Sin(turn),Math.Cos(turn))))*dt*3.5;
  }
  fond=Math.Max(0,Math.Min(1,fond+dt*(curious&&d<55*55?1:-2)));
  heading+=Math.Sin(t*1.7+swing)*dt*.78;
  for(int j=0;j<9;j++){
   double speed=(curious&&d>42*42?30:17)+5*Math.Sin(t*3+swing);
   double u=x+Math.Cos(heading)*speed*dt,v=y+Math.Sin(heading)*speed*dt;
   int px=(int)Math.Round(u),py=(int)Math.Round(v);
   if(Wet(m,px,py)&&Wet(m,(int)(x+Math.Cos(heading)*5),(int)(y+Math.Sin(heading)*5))){
    x=u;y=v;sprite.point=new Point(px,py);return;
   }
   heading+=.79;
  }
  placed=false;
 }
}
partial class World {
 readonly BayFish[] shoal=new BayFish[3];
 double nextShoal;
 void HideShoal(){foreach(var a in shoal)if(a!=null)a.Hide();}
 void SwimBay(double t,double dt,Point lure){
  int id=stash.pond;
  if(id<0||id>=12||stash.fish[id]<=0||land==null||spots[0].Count==0||Editing){HideShoal();return;}
  bool search=t>=nextShoal;if(search)nextShoal=t+1.6;
  for(int i=0;i<3;i++){
   if(i>=stash.fish[id]){if(shoal[i]!=null)shoal[i].Hide();continue;}
   var a=shoal[i]??(shoal[i]=new BayFish{swing=i*2.1});
   if(a.kind!=id){a.kind=id;a.placed=false;a.sprite.win.RefreshInk();search=true;}
   if(!a.placed&&search){
    for(int step=0;step<45;step++){
     var pos=spots[0][fortune.Next(spots[0].Count)];
     if(!BayFish.Wet(land,pos.X,pos.Y))continue;
     a.placed=true;a.x=pos.X;a.y=pos.Y;a.heading=fortune.NextDouble()*6.28;
     a.sprite.point=pos;break;
    }
   }
   a.Move(land,t,paused?0:dt,lure);
   if(!a.placed){a.Hide();continue;}
   if(testing)continue;
   Point p=a.sprite.point;
   Point tile=new Point(p.X/224*224+112,p.Y/128*128+64);
   if(!terrain.Any(q=>q.point==tile&&q.win.Visible))a.sprite.win.Hide();
   else a.sprite.win.PaintAt(a.sprite,t,true);
  }
 }
}
