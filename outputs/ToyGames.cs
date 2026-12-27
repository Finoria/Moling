using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using A=LittleArt;

sealed class PetComputer:Plaything {
 public double x=7,y=-18;
 public int eaten;
 public double pause,lastBite=-3;
 public Point Fruit{get{return eaten==0?new Point(-22,-9):new Point(22,-21);}}
 public PetComputer():base(ToyKind.Monitor){seat[0]=new Point(-65,27);seat[1]=new Point(66,26);}
 protected override void Advance(double dt){
  bool inside=here&&Math.Abs(mouse.X)<45&&mouse.Y>=-40&&mouse.Y<=13;
  pause=inside&&(mouse!=previous||!wasHere)?0:pause+dt;
  double ease=1-Math.Exp(-13*dt);
  double tx=inside?Clamp(mouse.X,-34,31):7+Math.Sin(time*1.6)*8,ty=inside?Clamp(mouse.Y,-31,-5):-16+Math.Cos(time*2.4)*3;
  if(pause>3.1||Won){tx=Won?0:14;ty=Won?-15:-10;}
  x+=(tx-x)*ease;y+=(ty-y)*ease;
  Look(x,y);
  if(!Won&&inside&&time-lastBite>.7&&Near(Fruit.X,Fruit.Y)<10){
   eaten++;lastBite=time;
   if(eaten==2)Win("它给自己的小光标摸了摸头");
   else hint="它还藏了一颗，在屏幕右上角";
  }
  if(Won)Cheer();
  else{
   pose[0]=time-lastBite<.7?Gesture.Grin:pause>3.1?Gesture.Peek:time%3<1.34?Gesture.Watch:Gesture.Peek;
   pose[1]=pause>3.1?Gesture.Duck:Gesture.Watch;
  }
 }
 public override void Draw(Graphics g){
  float wiggle=Sin(time*3);
  A.Oval(g,Color.FromArgb(47,27,44,60),0,44,115,10);
  A.Curve(g,A.ink,1.6f,-13,30,-22,42,-46,40,-53,33);
  A.Oval(g,A.cream,-49,34,10,6);A.Line(g,A.leaf,1,-50,32,-50,33);
  A.Box(g,A.milk,-50,-46,100,80,10);A.Box(g,A.C(0xb09377),-48.5f,-44,97,77,9);
  A.Box(g,A.C(0xe8cfa4),-48,-45,96,74,9);A.Box(g,A.cream,-47,-45,94,70,9);
  A.Box(g,A.C(0x3c5556),-42,-40,84,55,6);A.Box(g,A.C(0x232b46),-41,-39,82,53,6);
  var save=g.Save();
  using(var path=new GraphicsPath()){
   path.AddArc(-39,-37,10,10,180,90);path.AddArc(29,-37,10,10,270,90);
   path.AddArc(29,2,10,10,0,90);path.AddArc(-39,2,10,10,90,90);path.CloseFigure();g.SetClip(path,CombineMode.Intersect);
  }
  bool asleep=pause>3.1&&!Won;
  using(var bg=new LinearGradientBrush(new Rectangle(-40,-38,80,52),asleep?A.C(0x262d5a):A.C(0x66c7cb),
   asleep?A.C(0x7675aa):A.C(0xfdf0c5),90f))g.FillRectangle(bg,-40,-38,80,52);
  A.Dot(g,asleep?A.milk:A.C(0xffe7a2),27,-26,7);
  if(asleep)A.Dot(g,A.C(0x414277),24,-28,6.5f);
  if(asleep)for(int j=0;j<8;j++)A.Star(g,A.cream,-30+j*9,-33+(j*7)%16,1.5f+Sin(time*2+j)*.6f);
  else{
   A.Box(g,A.milk,-21+wiggle*3,-27,20,3.5f,2);A.Dot(g,A.milk,-13+3*wiggle,-27,4);
   A.Box(g,A.milk,1+wiggle*2,-20,12,2.3f,1);
  }
  A.Oval(g,asleep?A.C(0x495c82):A.C(0x7ac4a4),-19,17,114,38);
  A.Oval(g,asleep?A.C(0x273e64):A.C(0x479b88),26,20,98,42);
  A.Box(g,A.gold,-35,-30,9,7,1);A.Box(g,A.gold,-35,-31.5f,4,4,1);A.Box(g,A.C(0xffe6a6),-35,-28,9,5,1);
  A.Box(g,A.milk,-34,-18,6,8,1);A.Line(g,A.blue,.7f,-32,-15,-30,-15);A.Line(g,A.blue,.7f,-32,-13,-30,-13);
  A.Box(g,A.C(0xfff7d8),-39,8,78,4,0);
  for(int j=0;j<4;j++)A.Dot(g,j%2==0?A.rose:A.sea,-33+j*4,10,1.3f);
  if(!Won&&time-lastBite>.7){
   float xx=Fruit.X,yy=Fruit.Y+.8f*wiggle;
   A.Rim(g,A.milk,.85f,xx,yy,7+wiggle);
   var q=g.Save();g.TranslateTransform(xx,yy);g.ScaleTransform(.72f,.72f);Pet.Berry(g,0,0,false,false);g.Restore(q);
   A.Star(g,A.milk,xx+7,yy-5,2+wiggle);
  }
  A.Pointer(g,(float)x-3,(float)y-4,.85f,true,asleep||time%3.1<.13);
  if(asleep){
   A.Box(g,A.C(0xffa299),10,-7,15,6,3);
   for(int j=0;j<2;j++){
    float i=21+j*5,k=-20-j*6+wiggle;
    A.Line(g,A.milk,.91f,i,k,i+3,k);A.Line(g,A.milk,.91f,i+3,k,i,k+3);A.Line(g,A.milk,.91f,i,k+3,i+3,k+3);
   }
  }
  if(Won){
   // The other cursor pets the player-shaped one inside the simulated desktop.
   float stroke=(float)Math.Sin(Since*6);
   A.Heart(g,A.rose,-11,-21+wiggle,4);
   A.Pointer(g,3+stroke*3,-20+wiggle*1.7f,-.61f,false,false);
  }
  if(time-lastBite<.62)A.Burst(g,(float)x,(float)y,(float)((time-lastBite)/.62),22);
  g.Restore(save);
  for(int j=0;j<3;j++)A.Line(g,A.C(0xc3a982),1.32f,-36+j*3,18,-36+j*3,21);
  A.Heart(g,A.rose,0,20,2.4f);
  A.Box(g,A.C(0xcab590),19,18,11,2.7f,1);
  A.Dot(g,asleep?A.rose:A.sea,36,19,1.75f);
  A.Box(g,A.C(0xb59979),-33,34,66,12,4);A.Box(g,A.cream,-33,32,66,11.5f,4);
  for(int i=0;i<21;i++){
   int j=i%11;
   A.Box(g,i==10?A.rose:i==11?A.sea:A.C(0xd4c3a3),-29+j*5.35f+i/11*1.7f,34+i/11*3.8f,4.3f,2.8f,1);
  }
 }
}

// The ball is a toy, independent of locomotion. The residents walk to their marks at the normal cap.
sealed class BeachBall:Plaything {
 public double x=-57,y=3,vx=84,vy=-143,spin;
 public int hits,passes;
 public double leadTop=9,friendTop=9;
 double contact=-2,petBounce=-1;
 public override bool Done{get{return Won?time-contact>4.4||time>36:time>26;}}
 public BeachBall():base(ToyKind.Ball){seat[0]=new Point(-60,34);seat[1]=new Point(61,34);}
 public override int Score{get{return hits;}}
 protected override void Advance(double dt){
  if(Won&&time-contact>1.5){
   x+=(seat[0].X-x)*(1-Math.Exp(-5*dt));y+=(leadTop+4-y)*(1-Math.Exp(-6*dt));
   spin+=20*dt;Look(x,y);pose[0]=Gesture.Cushion;pose[1]=Gesture.Grin;return;
  }
  vy+=244*dt;x+=vx*dt;y+=vy*dt;spin+=vx*dt*2.9;
  if(Math.Abs(x)>89){x=Math.Sign(x)*89;vx=-vx*.92;}
  if(y<-44){y=-44;vy=Math.Abs(vy)*.47;}
  double up=wasHere?previous.Y-mouse.Y:0;
  if(time-contact>.44&&Near(x,y)<23&&mouse.Y>=y-4&&(vy>5||up>1)){
   int side=x>0?-1:1;
   vx=Clamp((x-mouse.X)*4+side*59,-114,114);
   vy=-Math.Min(169,119+Math.Max(0,up)*8);
   contact=time;hits++;
   hint=hits==1?"再来两下，等球落到箭头上":"还有一下，它们已经仰起头了";
   if(hits==3)Win("第三下！它把彩球偷偷藏到头顶");
   if(hits>3)hint="你们已经连续托了 "+hits+" 下";
  }
  if(y>5&&vy>0){
   int which=x>0&&hasFriend?1:0;
   double side=x>0?-1:1;
   double surface=which==0?leadTop:friendTop;
   if(Math.Abs(x-seat[which].X)<24&&y>=surface&&y<surface+6){
    y=surface;vy=-146;vx=Clamp((side*61-x)/1.19,-107,107);
    passes++;petBounce=time;
   }else if(y>31){
    y=31;vy=-155;vx=Clamp((side*57-x)/1.26,-114,114);
    if(Math.Abs(vx)<32)vx=side*51;
   }
  }
  Look(x,y);
  for(int i=0;i<2;i++){
   double target=i==0?Clamp(x-7,-74,-38):Clamp(x+7,38,74);
   seat[i]=At(target,34);
   pose[i]=time-petBounce<.4&&Math.Abs(x-target)<44?Gesture.Grin:Gesture.Peek;
  }
  if(Won)Cheer();
 }
 public override void Draw(Graphics g){
  float cx=(float)x,cy=(float)y;
  A.Oval(g,Color.FromArgb(43,24,36,50),cx,46,22+cy*.17f,4);
  var save=g.Save();g.TranslateTransform(cx,cy);
  float squish=(float)(.16*Math.Max(0,1-(time-Math.Max(contact,petBounce))/.17));
  g.ScaleTransform(1+squish,1-squish);
  A.Ball(g,0,0,13,(float)spin);g.Restore(save);
  if(time-contact<.54)A.Burst(g,cx,cy+7,(float)((time-contact)/.54),24);
  if(!Won){
   for(int i=0;i<3;i++){
    A.Dot(g,Color.FromArgb(173,A.milk),(i-1)*10,43,3.6f);
    if(hits>i)A.Star(g,A.rose,(i-1)*10,43,3);
   }
   float yy=cy+21+Sin(time*8)*2;
   A.Line(g,A.milk,1.8f,cx-4,yy+3,cx,yy);A.Line(g,A.milk,1.8f,cx+4,yy+3,cx,yy);
  }
 }
}


sealed class Dandelion:Plaything {
 sealed class Seed {
  public float x,y,dx,dy,dest,land;
 }
 readonly Seed[] pod=new Seed[18];
 public int sent,flowers;
 double air,energy,lastWind;
 bool breathed;
 public Dandelion():base(ToyKind.Flower){
  seat[0]=new Point(-73,34);seat[1]=new Point(79,34);
  for(int i=0;i<pod.Length;i++){
   double a=i*2.3999;
   pod[i]=new Seed{x=17*Cos(a),y=17*Sin(a)-16,dest=-87+(i*47)%171,land=-1};
  }
  Look(0,-16);
 }
 protected override void Advance(double dt){
  if(wasHere&&Near(0,-16)<43){
   double dx=mouse.X-previous.X,dy=mouse.Y-previous.Y;
   double stroke=Math.Min(12,Len(dx,dy));
   energy+=stroke;
   air=Clamp(air+dx*.12,-1,1);
   if(stroke>.1)lastWind=time;
  }
  air*=Math.Exp(-3.6*dt);
  if(!breathed&&time>11&&sent==0){
   // They can start a breeze alone. Leave plenty of seeds for a late arrival.
   breathed=true;energy+=70;air=1;lastWind=time;
  }
  while(sent<pod.Length&&energy>=10){
   energy-=10;
   int i=sent++;
   var z=pod[i];z.dx=(float)air*32+Cos(i*2.4)*25;z.dy=-20-i%5*6;
  }
  for(int i=0;i<sent;i++){
   var z=pod[i];if(z.land>=0)continue;
   z.dx+=(float)((z.dest-z.x)*1.5+air*63-z.dx)*(float)(1-Math.Exp(-dt*2.5));
   z.dy=Math.Min(41,z.dy+(float)dt*36);
   z.x=(float)Clamp(z.x+dt*(z.dx+10*Sin(time*5+i)),-96,96);
   z.y=(float)Math.Max(-49,z.y+dt*z.dy);
   if(z.y<36+i%4*4)continue;
   z.land=(float)time;flowers++;
  }
  if(sent>0)hint=sent<pod.Length?"还有几把小伞，轻轻扫过绒球":"它们在等第一朵花";
  if(sent==pod.Length&&flowers>=15)Win("风停了，身边却开满了花");
  if(Won){hint="风停了，身边却开满了花";Cheer();Look(0,25);}
  else{
   pose[0]=Math.Abs(air)>.35?Gesture.Duck:Gesture.Watch;
   pose[1]=time-lastWind<.35&&sent>0?Gesture.Wave:Gesture.Peek;
   if(sent>0)Look(pod[sent-1].x,pod[sent-1].y);
  }
 }
 public override void Draw(Graphics g){
  float x=(float)air*7+Sin(time*2)*1.4f;
  float q=(float)(1-Smooth(Since*1.5));
  if(q>0){
   var s=g.Save();g.TranslateTransform(0,40);g.ScaleTransform(q,q);g.TranslateTransform(0,-40);
   A.Oval(g,Color.FromArgb(40,30,60,58),0,42,37,6);
   A.Curve(g,A.leaf,2.6f,0,39,9,20,-4,7,x,-12);
   A.Poly(g,A.sea,4,28,9,16,23,11,17,23);A.Poly(g,A.leaf,3,36,-12,32,-21,20,-7,23);
   A.Dot(g,A.gold,x,-16,5);
   g.Restore(s);
  }
  for(int i=0;i<pod.Length;i++){
   var z=pod[i];
   if(z.land>=0){
    float h=(float)Smooth((time-z.land)*1.56);
    if(h<=.003f)continue;
    float top=z.y-h*(11+i%4*5),tip=z.x+Sin(time*2.5+i)*2;
    A.Line(g,A.leaf,1.6f,z.x,z.y,tip,top);
    A.Oval(g,A.sea,z.x+(i%2==0?3:-3),top*.5f+z.y*.5f,h*7,3*h);
    A.Daisy(g,tip,top,(6+i%3)*h,time*.48+i);
    continue;
   }
   bool flying=i<sent;
   float a=i*2.3999f;
   var save=g.Save();
   if(!flying){
    g.TranslateTransform(x,-16);g.RotateTransform(a*57.2958f+90);
    A.Line(g,A.cream,.91f,0,-18,0,-3);g.TranslateTransform(0,-17);
   }else{
    g.TranslateTransform(z.x,z.y);g.RotateTransform(30*Sin(time*4+i)+(float)air*25);
    A.Line(g,A.cream,1,0,0,0,9);A.Oval(g,A.C(0xb48448),0,10,2.1f,4);
   }
   for(int k=-2;k<=2;k++){
    float ax=2.3f*k,ay=-6+Math.Abs(k)*1.5f;
    A.Line(g,A.milk,.86f,0,0,ax,ay);A.Dot(g,A.milk,ax,ay,1.24f);
   }
   g.Restore(save);
  }
  if(!Won&&sent<18){
   A.Star(g,A.gold,-26,-37+Sin(time*4)*3,4);A.Star(g,A.milk,25,-22,3);
  }
 }
}

sealed class PaperCups:Plaything {
 public readonly Point[] cups=new Point[3];
 readonly int[] lane={0,1,2};
 readonly int[] swaps=new int[5];
 public readonly int hiding;
 public int choice=-1,opened;
 public double dwell;
 public const double Start=2.35,Speed=1.19;
 public double Finish{get{return Start+Speed*swaps.Length;}}
 public PaperCups(int seed):base(ToyKind.Cups){
  var rng=new Random(seed);hiding=rng.Next(3);
  int prev=hiding==1?rng.Next(2):hiding==0?0:1;
  for(int i=0;i<swaps.Length;i++){
   swaps[i]=prev;
   if(i==0||rng.Next(3)>0)prev=1-prev;
  }
  seat[0]=new Point(49*(hiding-1),20);seat[1]=new Point(88,35);
  Arrange();
 }
 void Arrange(){
  int completed=(int)Clamp(Math.Floor((time-Start)/Speed),0,swaps.Length);
  for(int i=0;i<3;i++)lane[i]=i;
  for(int i=0;i<completed;i++){
   int j=swaps[i],b=lane[j];lane[j]=lane[j+1];lane[j+1]=b;
  }
  int next=completed==swaps.Length?-2:swaps[completed];
  double slide=Smooth((time-Start)/Speed-completed),rise=1-Smooth((time-1.36)/.87);
  for(int i=0;i<3;i++){
   int k=lane[i];
   int sign=i==next?1:i==next+1?-1:0;
   double x=(i-1+slide*sign)*49;
   double y=16-sign*17*Math.Sin(Math.PI*slide)-45*rise;
   if(((1<<k)&opened)!=0)y-=Won&&k==hiding?46*Smooth(Since*2.8):29;
   cups[k]=At(x,y);
  }
  seat[0]=At(cups[hiding].X,time>=Start&&!Won?cups[hiding].Y+4:20);
 }
 public override int Score{get{return Won?(opened==(1<<hiding)?2:1):0;}}
 protected override void Advance(double dt){
  Arrange();Look(cups[hiding].X,13);
  hide=time>=2.06&&(!Won||Since<.14);
  if(Won){Cheer();return;}
  if(time<Start){hint="记住这只墨灵，上面的纸杯就要落下来了";pose[0]=time<1.45?Gesture.Wave:Gesture.Duck;return;}
  if(time<Finish){hint="眼睛跟紧，杯子在换位置";pose[1]=Gesture.Peek;return;}
  int over=-1;
  for(int j=0;j<3;j++)if((opened&(1<<j))==0&&Near(cups[j].X,16)<23)over=j;
  if(choice!=over){choice=over;dwell=0;}
  if(over>=0)dwell+=dt;
  hint=opened==0?"把光标停在你猜的杯子上":"这只杯子里只有一点墨，再猜一次";
  pose[1]=over>=0?Gesture.Reach:Gesture.Watch;
  if(dwell<.6||over<0)return;
  opened|=1<<over;
  if(over==hiding)Win(opened==(1<<hiding)?"一下就被你找到了！":"原来它藏在这里");
  choice=-1;dwell=0;
 }
 public override void Draw(Graphics g){
  // Back cup first along the arc; all three sleeves look identical.
  for(int layer=0;layer<3;layer++)for(int i=0;i<3;i++){
   var c=cups[i];int depth=0;
   for(int j=0;j<3;j++)if(cups[j].Y<c.Y||cups[j].Y==c.Y&&j<i)depth++;
   if(depth!=layer)continue;
   float x=c.X,y=c.Y;
   A.Oval(g,Color.FromArgb(48,25,38,49),x,Math.Max(35,y+19),42,7);
   if((opened&(1<<i))!=0&&i!=hiding){A.Dot(g,A.ink,x,29,3);A.Dot(g,A.ink,x+5,32,1.4f);}
   if(i==choice&&!Won)g.TranslateTransform(0,-(float)dwell*5);
   A.Poly(g,A.milk,x-16,y-17,x+16,y-17,x+21,y+16,x-21,y+16);
   A.Poly(g,A.C(0xf68e74),x-14,y-16,x+14,y-16,x+19,y+15,x-19,y+15);
   A.Poly(g,A.C(0xe66960),x+8,y-16,x+14,y-16,x+19,y+15,x+10,y+15);
   A.Oval(g,A.cream,x,y-16,32,6);A.Oval(g,A.C(0xffc59b),x,y-16,24,3);
   A.Star(g,A.cream,x,y,8);
   A.Box(g,A.milk,x-22,y+13,44,5,2.3f);
   if(i==choice&&!Won){
    g.TranslateTransform(0,(float)dwell*5);
    using(var pen=new Pen(A.milk,2.1f))g.DrawArc(pen,x-11,y-11,22,22,-90,(float)(dwell*600));
   }
   if(!Won&&i==hiding&&(time>1.98&&time<2.18||time>Finish+7&&(time-Finish)%3<.7)){
    A.Oval(g,A.ink,x,y+13,19,7);A.Oval(g,A.milk,x-3.7f,y+13,2.7f,4);A.Oval(g,A.milk,x+3.7f,y+13,2.7f,4);
   }
  }
 }
}


sealed class Fireflies:Plaything {
 public readonly PointF[] lights=new PointF[7];
 public int caught;
 public int delivered;
 public static Point Door{get{return new Point(0,6);}}
 public Fireflies():base(ToyKind.Firefly){
  seat[0]=new Point(-50,34);seat[1]=new Point(52,34);
  for(int i=0;i<7;i++)lights[i]=Orbit(i);
 }
 PointF Orbit(int i){
  return new PointF(-79+i*26+14*Sin(time*(.7+i*.05)+i),-24+17*Cos(i*4.01+time*(.94+i*.057)));
 }
 PointF InJar(int j){
  return new PointF(Sin(1.9*time+2.75*j)*10,25+10*Cos(j*4.4+time*1.7));
 }
 public override int Score{get{return delivered;}}
 protected override void Advance(double dt){
  var next=new PointF(0,4);
  if(here)next=new PointF(mouse.X,mouse.Y);
  for(int i=0;i<lights.Length;i++){
   var l=lights[i];
   if(!Won&&i>=delivered&&Near(l.X,l.Y)<14&&Near(0,6)>14)caught|=1<<i;
   PointF dest=Orbit(i);
   double speed=4;
   if(Won){
    double a=i*Math.PI*2/7+Math.PI/7;
    float x=53*Sin(a)*Sin(a)*Sin(a);
    float y=-8-3*(13*Cos(a)-5*Cos(2*a)-2*Cos(3*a)-Cos(4*a));
    float k=(float)Smooth(Since/1.55);
    var start=InJar(i);dest=new PointF(start.X*(1-k)+k*x,start.Y*(1-k)+k*y+2*Sin(time*4));speed=11;
   }else if(i<delivered){dest=InJar(i);speed=6;}
   else if((caught&(1<<i))!=0){
    dest=new PointF((float)Clamp(next.X,-93,93),(float)Clamp(next.Y-2,-50,45));speed=9;
    next=l;
   }
   double f=1-Math.Exp(-dt*speed);
   lights[i]=new PointF((float)(l.X+(dest.X-l.X)*f),(float)(l.Y+(dest.Y-l.Y)*f));
  }
  if(!Won&&caught!=0&&Near(0,6)<20){
   // Pack delivered lights at the start, swapping the free ones into the vacant slots.
   for(int i=delivered;i<7;i++)if((caught&(1<<i))!=0){
    var a=lights[delivered];lights[delivered]=lights[i];lights[i]=a;delivered++;
   }
   caught=0;
   if(delivered>=5)Win("装满以后，墨灵又偷偷打开了瓶盖");
  }
  if(Won){Look(0,-25);Cheer();return;}
  if(caught!=0){Look(mouse.X,mouse.Y);hint="把跟着你的萤火虫带到瓶口";}
  else{Look(lights[delivered].X,lights[delivered].Y);hint=delivered==0?"碰一碰小光点，把五只萤火虫送进瓶子":"还差 "+(5-delivered)+" 只，慢慢靠近亮点";}
  pose[0]=caught!=0?Gesture.Ask:Gesture.Peek;pose[1]=caught!=0?Gesture.Peek:Gesture.Watch;
 }
 public override void Draw(Graphics g){
  A.Oval(g,Color.FromArgb(64,17,26,44),0,48,47,7);
  A.Box(g,Color.FromArgb(159,105,190,197),-17,11,34,35,9);
  A.Box(g,Color.FromArgb(169,43,93,113),-14.8f,12,29.6f,31,8);
  A.Box(g,A.C(0xb3ede0),-13,5,26,10,3);
  A.Oval(g,A.cream,0,6,29,7);A.Oval(g,A.C(0x284558),0,6,23,4);
  A.Line(g,A.milk,1.6f,-13,20,-13,29);A.Dot(g,A.milk,-13,33,1);
  A.Box(g,A.C(0xd89c67),17,37,19,8,3);A.Box(g,A.C(0xffcf8d),16,36,21,4,2);
  for(int j=0;j<5;j++)A.Dot(g,j<delivered?A.gold:A.C(0x7caaaa),-8+j*4,38,1.3f);
  if(Won&&Since>1.3){
   float k=(float)Smooth((Since-1.3)/.5);
   for(int i=0;i<7;i++){
    var a=lights[i];var b=lights[(i+1)%7];
    if(i==6){
     A.Line(g,Color.FromArgb((int)(147*k),A.cream),.98f,a.X,a.Y,0,-26+2*Sin(time*4));
     A.Line(g,Color.FromArgb((int)(147*k),A.cream),.98f,b.X,b.Y,0,-26+2*Sin(time*4));
    }else A.Line(g,Color.FromArgb((int)(147*k),A.cream),.98f,a.X,a.Y,b.X,b.Y);
   }
   // Continuous contour under the seven lights.
   var last=new PointF(0,-23+2*Sin(time*4));
   for(int j=1;j<=60;j++){
    double a=j*Math.PI/30;float x=53*Sin(a)*Sin(a)*Sin(a);
    float y=-8-3*(13*Cos(a)-5*Cos(2*a)-2*Cos(3*a)-Cos(4*a))+2*Sin(time*4);
    A.Line(g,Color.FromArgb((int)(219*k),A.gold),1.32f,last.X,last.Y,x,y);last=new PointF(x,y);
   }
  }
  for(int j=0;j<lights.Length;j++){
   var p=lights[j];float u=3+Sin(time*5+j)*.6f;
   if(!Won&&j>=delivered){
    float v=Cos(time*23+j)*1.7f;
    A.Oval(g,A.cream,p.X-2.4f,p.Y-3,4+v,2.7f);A.Oval(g,A.cream,p.X+2.4f,p.Y-3,4+v,2.7f);
    A.Dot(g,A.ink,p.X,p.Y-2,2);
   }
   A.Glow(g,A.gold,p.X,p.Y,u);
   if(Won)A.Star(g,A.milk,p.X,p.Y,u*1.75f);
  }
  if(!Won&&caught!=0){
   float yy=-2+2*Sin(time*5);
   A.Poly(g,A.gold,-4,yy-4,4,yy-4,0,yy+1);
  }
 }
}

sealed class SoapBubble:Plaything {
 public const int StartX=-53,StartY=17,EndX=61,EndY=-23;
 public double fill,x=StartX,y=StartY;
 public bool flying;
 public SoapBubble():base(ToyKind.Bubble){
  seat[0]=new Point(StartX,StartY+5);seat[1]=new Point(75,36);Look(EndX,EndY);
 }
 protected override void Advance(double dt){
  if(!flying){
   if(time>12&&fill<=0&&!here){
    double wobble=Smooth((time-12)/1.6)*(1-Smooth((time-15)/1.6));
    seat[0]=At(StartX,StartY+5-12*wobble);pose[0]=Gesture.Peek;pose[1]=Gesture.Wave;
    return;
   }
   seat[0]=new Point(StartX,StartY+5);
   fill=Clamp(fill+dt*(Near(StartX,StartY)<24?1.34:-.42),0,1);
   if(fill>=1){flying=true;hint="慢慢把光标移到星星上，泡泡会跟来";}
   pose[0]=Gesture.Watch;pose[1]=Gesture.Peek;return;
  }
  double tx=here?Clamp(mouse.X,-77,77):x+Sin(time*1.9)*4;
  double ty=here?Clamp(mouse.Y,-30,25):6+7*Sin(time*1.8);
  if(Won){tx=hasFriend?45:33;ty=hasFriend?29:34;}
  double dx=tx-x,dy=ty-y;
  double factor=Math.Min(1-Math.Exp(-dt*(Won?4:6)),dt*70/Math.Max(.05,Len(dx,dy)));
  x+=dx*factor;y+=dy*factor;
  seat[0]=At(x,y+(!Won?3:0));
  Look(EndX,EndY);pose[0]=Gesture.Watch;pose[1]=Gesture.Wave;
  if(!Won&&Len(x-EndX,y-EndY)<17&&Near(EndX,EndY)<26)Win(hasFriend?"星星戳破了泡泡，同伴在下面接你":"星星戳破了泡泡，还好落在了软地上");
  if(Won){seat[1]=new Point(45,47);pose[0]=Gesture.Grin;pose[1]=Gesture.Cushion;Look(39,43);}
 }
 public override void Draw(Graphics g){
  float cx=(float)x,cy=(float)y;
  if(!Won){
   for(int j=0;j<5;j++){
    float u=(float)((time*.27+j*.25)%1);
    A.Bubble(g,-81+j*34+5*Sin(time+j),51-94*u,2.7f+(j%3)*1.3f,time);
   }
   float star=10+1.6f*Sin(time*4);
   A.Glow(g,A.gold,EndX,EndY,5.2f);A.Star(g,A.gold,EndX,EndY,star+3);
   A.Star(g,A.cream,EndX,EndY,star*.64f);
   A.Star(g,A.milk,EndX-15,EndY-11,4);
  }
  if(!flying){
   A.Line(g,A.cream,5,StartX-13,StartY+16,StartX-25,StartY+31);
   A.Line(g,A.rose,3.5f,StartX-13,StartY+16,StartX-25,StartY+31);
   A.Rim(g,A.milk,4,cx,cy,22);A.Rim(g,A.rose,2.5f,cx,cy,22);
   if(fill>.01)using(var p=new Pen(A.gold,2.91f))g.DrawArc(p,cx-22,cy-22,44,44,-90,(float)(360*fill));
  }
  if(!Won){
   float size=flying?25+Sin(time*4):20+(float)fill*5;
   if(!flying)cy=seat[0].Y-5;
   A.Oval(g,Color.FromArgb(42,A.ink),cx,46,22,4);
   A.Bubble(g,cx,cy,size,time);
  }else if(Since<.81){
   for(int i=0;i<9;i++){
    double a=i*2.4;float k=(float)(Since/.81);
    A.Bubble(g,EndX+Cos(a)*40*k,EndY+Sin(a)*30*k,(1-k)*7,time);
   }
  }
 }
}
