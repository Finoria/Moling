using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using A=LittleArt;

// One free-swimming representative for each species in the player's journal.
sealed class GlassShoal {
 internal sealed class Swimmer {
  public int id;
  public double x,y,vx,vy,speed,size,heart,phase;
  public bool left;
 }
 sealed class Grain {public double x,y,age,vx;}
 internal readonly List<Swimmer> fish=new List<Swimmer>();
 readonly List<Grain> grains=new List<Grain>();
 internal int Meals{get;private set;}
 internal int Dust{get{return grains.Count;}}
 double time,feedAfter;
 public void Populate(Cabinet c){
  fish.Clear();grains.Clear();time=feedAfter=0;Meals=0;
  for(int i=0;i<12;i++)if(c.fish[i]>0){
   int n=fish.Count;double speed=20+(i*11)%21;
   fish.Add(new Swimmer{id=i,x=158+n%4*207+n%3*22,y=234+n/4*117+29*Math.Sin(n*7.23),
    vx=n%2==0?speed:-speed,left=n%2!=0,speed=speed,size=Math.Min(1.59,.94+Rod.Lengths[i]*.00086),phase=i*3.175});
  }
 }
 public int Hit(Point p){
  double best=1;int id=-1;
  foreach(var a in fish){
   double u=(p.X-a.x)/(40*a.size),v=(p.Y-a.y)/(23*a.size),d=u*u+v*v;
   if(d<best){best=d;id=a.id;}
  }
  return id;
 }
 public void Feed(Point p){
  if(feedAfter>time||grains.Count>12)return;
  feedAfter=time+.52;
  for(int i=-1;i<=1;i++)grains.Add(new Grain{x=Math.Max(101,Math.Min(899,p.X))+i*7,y=Math.Max(191,Math.Min(480,p.Y))-i*i*6,vx=i*19});
 }
 public void Advance(double dt){
  if(dt<=0)return;
  int steps=(int)Math.Ceiling(Math.Min(dt,.2)/.025);
  for(int n=0;n<steps;n++)Move(Math.Min(dt,.2)/steps);
 }
 void Move(double dt){
  time+=dt;
  for(int j=grains.Count-1;j>=0;j--){
   var g=grains[j];g.age+=dt;g.x+=g.vx*dt;g.vx*=Math.Exp(-1.6*dt);g.y=Math.Min(522,g.y+dt*(g.age<.3?51:15));
   if(g.age>=8)grains.RemoveAt(j);
  }
  foreach(var a in fish){
   a.heart=Math.Max(0,a.heart-dt);
   double dx=a.left?-a.speed:a.speed,dy=13*Math.Sin(time*.89+a.phase);
   double dist=380*380;Grain closest=null;
   if(a.heart<=.55)foreach(var b in grains){
    double d=(b.x-a.x)*(b.x-a.x)+(b.y-a.y)*(b.y-a.y);
    if(d<dist){dist=d;closest=b;}
   }
   if(closest!=null){
    double d=Math.Sqrt(dist);
    if(d<15*a.size+6){
     a.heart=1.45;grains.Remove(closest);Meals++;dy=-35;
    }else{
     dx=93*(closest.x-a.x)/d;dy=93*(closest.y-a.y)/d;
    }
   }else{
    if(a.x<115)dx=a.speed;if(a.x>882)dx=-a.speed;
    if(a.y<210)dy+=23;if(a.y>488)dy-=23;
    foreach(var b in fish)if(a!=b){
     double u=a.x-b.x,v=a.y-b.y,d=u*u+4*v*v;
     if(d<8100){
      double force=1-Math.Sqrt(d)/90;
      dy+=Math.Sign(v==0?a.id-b.id:v)*38*force;
      dx+=Math.Sign(u)*15*force;
     }
    }
   }
   double smooth=1-Math.Exp(-dt*(closest==null?2.7:4.7));
   a.vx+=(dx-a.vx)*smooth;a.vy+=(dy-a.vy)*smooth;
   if(Math.Abs(a.vx)>4)a.left=a.vx<0;
   a.x=Math.Max(95,Math.Min(905,a.x+a.vx*dt));a.y=Math.Max(177,Math.Min(524,a.y+a.vy*dt));
  }
 }
 public void Draw(Graphics g){
  foreach(var d in grains){
   float r=(float)(3.55*Math.Min(1,8-d.age));
   A.Dot(g,A.cream,(float)d.x,(float)d.y,r+.54f);A.Dot(g,A.ink,(float)d.x,(float)d.y,r);
  }
  foreach(var a in fish){
   float x=(float)a.x,y=(float)a.y;
   var s=g.Save();g.TranslateTransform(x,y);
   float turn=Math.Min(1,.42f+(float)Math.Abs(a.vx)/18);
   g.RotateTransform((float)((a.left?-1:1)*Math.Max(-23,Math.Min(23,a.vy*.57))));
   g.ScaleTransform(turn,1);
   WaterArt.Fish(g,a.id,0,0,(float)a.size,time+a.phase,a.left);
   g.Restore(s);
   if(a.heart>0)A.Heart(g,Color.FromArgb((int)(240*Math.Min(1,a.heart*2)),A.rose),x,y-54+(float)a.heart*14,7);
  }
 }
}

partial class World {
 sealed partial class BayWindow {
  readonly GlassShoal pool=new GlassShoal();
  readonly Rectangle tankButton=new Rectangle(428,89,168,38),tankArea=new Rectangle(29,140,942,435);
  Bitmap glassBg;
  bool tank;
  void TankView(Graphics g){
   if(glassBg==null){
    glassBg=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
    using(var canvas=Graphics.FromImage(glassBg))GlassGarden(canvas);
   }
   g.DrawImage(glassBg,new Rectangle(0,74,W,H-74),0,74,W,H-74,GraphicsUnit.Pixel);
   TextAt(g,"我的水族箱",29,88,26,ink,true);
   TextAt(g,book.Species()+" / 12 种  ·  每种一条",202,99,15,soft);
   Button(g,tankButton,"回鱼图鉴",false);
   bool complete=pool.fish.Count==12;
   TextAt(g,complete?"小小潜水员今天也下水了":"集齐十二种鱼，会有朋友来潜水",671,99,15,jade,true);
   var scene=g.Save();g.SetClip(tankArea);
   for(int j=0;j<26;j++){
    float u=(float)((t*(23+j%6*5)+j*189)%428),x=65+j*179%870+8*S(t*1.8+j);
    A.Rim(g,Color.FromArgb(136,A.milk),1.2f,x,568-u,3+j%6);
    A.Dot(g,A.milk,x-1,567-u-(j%6)*.6f,1.25f);
   }
   pool.Draw(g);
   if(complete)Diver(g);
   int over=pool.Hit(pointer);
   if(over>=0){
    int x=Math.Max(111,Math.Min(888,pointer.X)),y=Math.Max(165,pointer.Y-43);
    A.Box(g,Color.FromArgb(228,paper),x-77,y-17,154,34,17);
    Center(g,Rod.Fish[over]+"  ·  "+Measure(book.best[over]),x,y,14,ink,true);
   }
   if(Suspended){
    A.Box(g,paper,337,314,326,62,20);
    Center(g,"请在托盘继续运行并显示墨灵",500,345,19,ink,true);
   }
   g.Restore(scene);
   Center(g,"点空处撒几粒墨点   ·   点鱼看它的记录   ·   投喂不消耗鼠标灰",500,612,16,soft,true);
  }
  void Diver(Graphics g){
   float x=500+355*S(t*.25),y=286+86*S(t*.52)+15*S(t*2);
   A.Dot(g,Color.FromArgb(83,A.milk),x,y,41);
   A.Rim(g,Color.FromArgb(204,A.milk),2.2f,x,y,41);
   A.Oval(g,A.milk,x-11,y-31,14,5);
   for(int i=0;i<3;i++){
    float u=(float)((t*29+i*20)%63);
    A.Rim(g,Color.FromArgb(187,A.milk),1.55f,x+31+S(u*.16)*6,y-24-u,3+i);
   }
   var s=g.Save();g.TranslateTransform(x,y+5);g.ScaleTransform(1.61f,1.61f);
   model.CopyLook(Guide);model.coat=Guide.mind.coat;model.ink=Costume.Tone(model.coat);
   model.lookX=pointer==absent?1.6f*S(t*.85):Math.Sign(pointer.X-x)*1.75f;
   model.lookY=pointer==absent?.5f:Math.Sign(pointer.Y-y)*1.35f;
   model.mood=Mood.开心;model.squish=.04*S(3*t);model.Draw(g,t);g.Restore(s);
  }
  void GlassGarden(Graphics g){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(A.C(0xf2f4e9));
   var r=tankArea;
   using(var outline=new GraphicsPath()){
    outline.AddArc(r.Left,r.Top,52,52,180,90);outline.AddArc(r.Right-52,r.Top,52,52,270,90);
    outline.AddArc(r.Right-52,r.Bottom-52,52,52,0,90);outline.AddArc(r.Left,r.Bottom-52,52,52,90,90);outline.CloseFigure();
    g.SetClip(outline);
    using(var ocean=new LinearGradientBrush(r,A.C(0x98ece2),A.C(0x287993),90f))g.FillRectangle(ocean,r);
   }
   for(int j=0;j<11;j++){
    int x=102+j*101;
    A.Poly(g,Color.FromArgb(24+j%3*7,A.milk),x,140,x+22+13*(j%4),140,x-212,576,x-288,576);
   }
   for(int j=0;j<30;j++){
    float x=12+39*j;
    A.Oval(g,A.C(0x55a09f),x,547,183,104+94*S(j*9.51));
    A.Line(g,Color.FromArgb(150,A.milk),2.3f,x,147+3*S(j),x+15+j*47%24,147+3*S(j));
   }
   for(int j=0;j<30;j++){
    float x=12+39*j;
    A.Oval(g,A.C(0x337e89),x,585,205,140+50*S(j*7.28));
   }
   for(int i=0;i<8;i++){
    float x=45+i*176%926,y=537+S(i)*19;
    for(int j=-3;j<=3;j++){
     var leaf=g.Save();g.TranslateTransform(x,y);g.RotateTransform(j*13+7*S(i+j));
     float len=43+(i==0||i==5?94:28)+26*S(j*i+15);
     A.Oval(g,A.C((i+j)%2==0?0x236c70:0x409980),0,-len/2,17,len);
     A.Line(g,A.C(0x6bb690),1.55f,0,-6,0,-len*.84f);g.Restore(leaf);
    }
   }
   for(int i=0;i<11;i++)A.Oval(g,A.C(0xe9c794),i*103,586+S(i*1.3)*11,302,106);
   for(int i=0;i<41;i++){
    float x=35+i*71%937,y=556+i*13%18;
    A.Oval(g,A.C(i%3==0?0xdbaa80:i%3==1?0xffde9c:0xffedbc),x,y,9+i*7%24,5+i*13%8);
   }
   for(int j=0;j<6;j++){
    float x=160+j*109+24*S(j*5.34),y=555+8*S(j*7.3);
    A.Star(g,A.C(0xfa855c),x,y,11);A.Dot(g,A.cream,x,y,2);
   }
   // A small shell on the sand and a bottle among the reeds.
   for(int j=-3;j<=3;j++){
    var shell=g.Save();g.TranslateTransform(668,562);g.RotateTransform(j*17);
    A.Oval(g,A.C(j%2==0?0xffdbbf:0xffb29a),0,-12,13,28);g.Restore(shell);
   }
   A.Oval(g,A.cream,668,561,31,7);A.Dot(g,A.milk,668,554,7.8f);
   Pet.MailIcon(g,759,519,3.6f,0);
   for(int i=0;i<4;i++){
    float x=81+i*271,y=562;
    for(int j=-3;j<=3;j++){
     var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(j*16-3);
     float h=40+S(i+j)*14;
     A.Line(g,i%2==0?A.rose:A.gold,10,0,0,0,-h);
     A.Line(g,i%2==0?A.rose:A.gold,7,0,-h*.52f,11,-h*.85f);
     g.Restore(s);
    }
   }
  }
 }
}
