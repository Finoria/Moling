using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using A=LittleArt;

partial class World {
 public static void OpenToys(){using(var form=new ToyRoom())Application.Run(form);}
 void ShowToys(){
  if(toyRoom==null||toyRoom.IsDisposed)toyRoom=new ToyRoom();
  if(toyRoom.WindowState==FormWindowState.Minimized)toyRoom.WindowState=FormWindowState.Normal;
  toyRoom.Show();toyRoom.Activate();
 }

 // The same Plaything instance drives the clear desktop sprite and this larger rehearsal.
 sealed partial class ToyRoom:Form {
  const int W=960,H=624;
  const float Zoom=3.1f;
  readonly Point origin=new Point(480,246);
  readonly World lab=new World(true,12);
  readonly Timer timer=new Timer{Interval=16};
  readonly Stopwatch elapsed=Stopwatch.StartNew();
  Pet[] actors;
  readonly Color text=A.C(0x234b4b),mute=A.C(0x587471),jade=A.C(0x257b6b),sheet=A.C(0xfffcf3);
  readonly Random dice=new Random();
  Bitmap lake;
  int page,hover=-1,wonMask;
  double t=10,last,after;
  bool recording,offered;
  Point cursor=absent;
  string result;
  public ToyRoom(){
   Text="墨灵的玩具盒   ·   独立试玩";Icon=Program.Badge;DoubleBuffered=true;KeyPreview=true;
   StartPosition=FormStartPosition.CenterScreen;
   AutoScaleMode=AutoScaleMode.None;
   var b=Screen.PrimaryScreen.WorkingArea;
   double fit=Math.Min(1,Math.Min((b.Width-56.0)/W,(b.Height-78.0)/H));
   MinimumSize=new Size(504,370);ClientSize=new Size((int)(W*fit),(int)(H*fit));
   lab.sandbox=true;lab.avoid.Clear();
   actors=new[]{lab.pets[2],lab.pets[7]};
   lab.pets[7].birth=DateTime.UtcNow.AddDays(-7).Ticks;
   SelectToy(0);
   Shown+=(s,e)=>{last=elapsed.Elapsed.TotalSeconds;if(!recording)timer.Start();};
   timer.Tick+=(s,e)=>{
    double now=elapsed.Elapsed.TotalSeconds,dt=Math.Min(.085,now-last);last=now;
    if(WindowState==FormWindowState.Minimized)return;
    while(dt>.000001){double step=Math.Min(dt,.02);Step(step);dt-=step;}
    Invalidate();
   };
   Resize+=(s,e)=>Invalidate();
  }
  protected override void Dispose(bool disposing){
   if(disposing&&!IsDisposed){timer.Dispose();lab.ExitThreadCore();if(lake!=null)lake.Dispose();}
   base.Dispose(disposing);
  }
  void SelectToy(int id){
   lab.EndScene(t);result=null;after=0;
   int old=page;page=id==6?6:(id+6)%6;
   if(page==6)offered=true;
   actors=page==5?new[]{lab.pets[7],lab.pets[2]}:new[]{lab.pets[2],lab.pets[7]};
   if(lake==null||old!=page){
    if(lake!=null)lake.Dispose();
    lake=new Bitmap(W,461,PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(lake))Backdrop(g);
   }
   foreach(var a in actors){
    a.mode=1;a.job=6;a.loveUntil=a.joy=a.land=a.frameUntil=a.tokenUntil=0;
    a.lookX=a.lookY=0;a.pace=a.hop=a.squish=0;a.gesture=Gesture.None;
    a.mind.feelings=new double[5];a.mind.hunger=23;a.mind.wear=0;
   }
   lab.StartToy((ToyKind)page,t,origin,actors,recording?9305:dice.Next());
   for(int j=0;j<actors.Length;j++){
    var pos=lab.toy.seat[j];PutAt(actors[j],Offset(origin,pos.X,pos.Y));
   }
   lab.StoryBeat(t,.001,absent,false);
   Invalidate();
  }
  void Step(double dt){
   t+=dt;lab.frameTime=t;lab.city.now+=dt;
   var m=cursor==absent?absent:new Point(origin.X+(int)Math.Round((cursor.X-origin.X)/Zoom),origin.Y+(int)Math.Round((cursor.Y-origin.Y)/Zoom));
   if(lab.moment!=null){
    lab.StoryBeat(t,dt,m,m!=absent&&cursor.Y>=47&&cursor.Y<460);
    if(lab.toy!=null&&lab.toy.Won){
     if(page<6)wonMask|=1<<page;
     result=lab.toy.hint;
    }
   }
   foreach(var a in actors)lab.React(a,t,dt,m,false,false);
   if(lab.moment==null){
    if(after==0)after=t;
    if(!recording&&!(page==6&&result!=null)&&t-after>(result==null?.45:2.1)){
     SelectToy(!offered&&wonMask==63?6:page);
    }
   }
  }
  float Ratio{get{return Math.Max(.01f,Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H));}}
  Point Map(Point p){
   float f=Ratio;
   return new Point((int)((p.X-(ClientSize.Width-W*f)*.5f)/f),(int)((p.Y-(ClientSize.Height-H*f)*.5f)/f));
  }
  int ButtonAt(Point p){
   if(new Rectangle(811,475,119,45).Contains(p))return 6;
   if(wonMask==63&&result==null&&new Rectangle(771,21,162,51).Contains(p))return 7;
   if(p.Y>=536&&p.Y<=603&&p.X>=25&&p.X<937&&(p.X-25)%152<141)return (p.X-25)/152;
   return -1;
  }
  protected override void OnMouseMove(MouseEventArgs e){
   cursor=Map(e.Location);hover=ButtonAt(cursor);
   Cursor=hover>=0?Cursors.Hand:Cursors.Default;
  }
  protected override void OnMouseLeave(EventArgs e){cursor=absent;hover=-1;}
  protected override void OnMouseDown(MouseEventArgs e){
   if(e.Button!=MouseButtons.Left)return;
   int k=ButtonAt(Map(e.Location));if(k>=0)SelectToy(k==7?6:k==6?page:k);
  }
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Left)SelectToy(page-1);
   else if(e.KeyCode==Keys.Right)SelectToy(page>=5?(page==5&&wonMask==63?6:0):page+1);
   else if(e.KeyCode==Keys.Space||e.KeyCode==Keys.R)SelectToy(page);
   else if(e.KeyCode==Keys.Escape)Close();
   else if(e.KeyValue>=49&&e.KeyValue<=55)SelectToy(e.KeyValue-49);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float f=Ratio;g.Clear(sheet);
   g.TranslateTransform((ClientSize.Width-W*f)*.5f,(ClientSize.Height-H*f)*.5f);g.ScaleTransform(f,f);
   DrawRoom(g,false);
  }
  void DrawRoom(Graphics g,bool pointer){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(lake,new Rectangle(0,0,W,461),0,0,W,461,GraphicsUnit.Pixel);
   var crop=g.Save();g.SetClip(new Rectangle(0,0,W,461));
   Breeze(g);
   var scene=g.Save();g.TranslateTransform(origin.X,origin.Y);g.ScaleTransform(Zoom,Zoom);
   if(lab.toy!=null)lab.toy.Paint(g);
   foreach(var a in actors.OrderBy(b=>b.point.Y)){
    if(a.inCup)continue;
    var sub=g.Save();g.TranslateTransform(a.point.X-origin.X,a.point.Y-origin.Y);a.Draw(g,t);g.Restore(sub);
   }
   g.Restore(scene);
   if(pointer&&cursor!=absent)A.Pointer(g,cursor.X,cursor.Y,1.34f,false,false);
   g.Restore(crop);
   var front=page>=4&&page!=5?A.cream:text;
   LabelAt(g,"墨 灵 的 玩 具 盒",30,24,15,front,true);
   LabelAt(g,page==6?"星星醒了":Plaything.Names[page],28,46,32,front,true);
   A.Box(g,Color.FromArgb(50,front),32,97,115,4,2);
   A.Box(g,page==4||page==6?A.gold:jade,32,97,115f*Math.Min(page+1,6)/6,4,2);
   LabelAt(g,page==6?"✦":"0"+(page+1)+"   /   06",159,87,15,front,true);
   if(result!=null){
    A.Box(g,sheet,691,23,239,56,28);
    var k=g.Save();g.TranslateTransform(726,51);g.ScaleTransform(1.66f,1.66f);if(page==6)LittleHatch.Pipit(g,t,false,false);else A.Token(g,page,t);g.Restore(k);
    LabelAt(g,page==6?"小光标来啦":"收到了"+Plaything.Treasures[page],755,38,18,jade,true);
   }else{
    A.Box(g,Color.FromArgb(162,sheet),778,28,149,37,18);
    for(int j=0;j<6;j++){
     float x=799+j*21;bool found=(wonMask&(1<<j))!=0;
     if(found)A.Star(g,A.rose,x,46,9);else A.Rim(g,j==page?jade:A.C(0x98afab),1.8f,x,46,j==page?5:3.6f);
    }
   }
   string hint=lab.toy!=null?lab.toy.hint:page==6&&result!=null?"把光标靠近大墨灵，看看它的小跟班":result??"再试一次，它们还想玩";
   A.Box(g,sheet,0,461,W,H-461,0);
   A.Dot(g,A.C(0xdceee3),52,497,18);
   A.Pointer(g,46,488,.85f,false,false);
   LabelAt(g,hint,81,482,20,text,true);
   A.Box(g,hover==6?A.C(0xcbe8da):A.C(0xe5f2e9),811,475,119,44,22);
   using(var p=new Pen(jade,2.2f){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawArc(p,833,489,15,15,227,295);
   A.Poly(g,jade,833,486,833,494,841,493);LabelAt(g,"重来",859,484,17,jade,true);
   for(int j=0;j<6;j++){
    int x=25+j*152;bool picked=j==page;
    A.Box(g,picked?jade:hover==j?A.C(0xdaede5):A.C(0xf2efe5),x,536,141,66,18);
    var sub=g.Save();g.TranslateTransform(x+28,569);g.ScaleTransform(1.53f,1.53f);
    A.Token(g,j,j==page||hover==j?t:0);g.Restore(sub);
    string name=new[]{"小电脑","顶彩球","蒲公英","躲猫猫","萤火虫","吹泡泡"}[j];
    LabelAt(g,name,x+53,556,17,picked?A.milk:mute,true);
    if((wonMask&(1<<j))!=0)A.Star(g,picked?A.gold:A.rose,x+126,549,6);
   }
  }
  static float S(double q){return (float)Math.Sin(q);}
  void Backdrop(Graphics g){
   bool night=page==4||page==6;
   var sky=new[]{0xace3de,0x9cddf2,0xbfe9ce,0xffcfaf,0x243259,0xbacff4,0x213051};
   var glow=new[]{0xfff6cc,0xfff2cb,0xffefbb,0xffe1b9,0x827ab0,0xffdfd4,0xb47f98};
   g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var wash=new LinearGradientBrush(new Rectangle(0,-1,W,288),A.C(sky[page]),A.C(glow[page]),90f))g.FillRectangle(wash,0,0,W,287);
   int sun=night?763:801;
   A.Dot(g,Color.FromArgb(45,A.milk),sun,151,76);A.Dot(g,Color.FromArgb(62,A.milk),sun,151,59);
   A.Dot(g,night?A.cream:A.C(0xffe9a0),sun,151,48);
   if(night)A.Dot(g,A.C(0x575b88),sun-21,136,42);
   for(int i=0;i<5;i++){
    float x=new[]{-41,122,577,819,358}[i],y=new[]{148,193,105,189,90}[i];
    var fill=night?A.C(0x696b99):A.C(0xfffcdf);
    A.Dot(g,fill,x+56,y-3,17);A.Dot(g,fill,x+87,y-12,27);A.Dot(g,fill,x+115,y-6,18);A.Box(g,fill,x,y,166,13,6.5f);
   }
   int[] colors=night?new[]{0x656d96,0x485780,0x324665}:page==3?new[]{0xe4b197,0xbea18a,0x839a83}:new[]{0xafe0c5,0x8ecaba,0x66b1a0};
   for(int n=0;n<3;n++)for(int j=-1;j<7;j++){
    int i=j+2+n*8;
    float h=118+38*S(47*i)-17*n;
    float x=j*198+n*63;
    A.Oval(g,A.C(colors[n]),x,296,377+n*22,h*2);
    if(n==2)for(int z=0;z<5;z++){
     float xx=x-43+z*13,yy=301-h+S(i+z)*4;
     A.Oval(g,A.C(colors[2]),xx,yy,18,34+16*S(z+i));
    }
   }
   using(var water=new LinearGradientBrush(new Rectangle(0,263,W,200),A.C(night?0x586d91:0x9bddd0),A.C(night?0x233b60:0x61b7b4),90f))g.FillRectangle(water,0,263,W,200);
   for(int i=0;i<87;i++){
    float x=i*3701%964,y=265+(i*97)%196,w=i*3101%41+6;
    A.Line(g,Color.FromArgb(56,A.cream),1+i%3,x,y,x+w,y);
   }
   for(int j=0;j<2;j++){
    var st=g.Save();if(j!=0){g.TranslateTransform(W,0);g.ScaleTransform(-1,1);}
    for(int i=0;i<5;i++){
     float x=19+i*34,y=312+28*S(i*3.98+j);
     A.Oval(g,A.C(night?0x426274:0x56a88c),x,y,44-i*3,10);
     if(i==2||i==3)for(int k=-1;k<=1;k++){
      var f=g.Save();g.TranslateTransform(x,y-1);g.RotateTransform(k*38);
      A.Oval(g,k==0?A.cream:A.C(0xfca6a1),0,-8,11,18);g.Restore(f);
     }
    }
    g.Restore(st);
   }
   for(int j=0;j<4;j++){
    int y=333+j*35;
    A.Poly(g,A.C(night?0x5e5367:0xb28065),130-31*j,y,830+31*j,y,861+31*j,y+35,99-31*j,y+35);
    A.Poly(g,A.C(night?0x8d7585:0xf2c891),130-31*j,y,830+31*j,y,858+31*j,y+32,102-31*j,y+32);
    A.Line(g,Color.FromArgb(102,A.cream),2,132-31*j,y+1,829+31*j,y+1);
    for(int i=0;i<16;i++){
     float xx=134+i*397%670,yy=y+6+i*53%23;
     A.Line(g,Color.FromArgb(55,A.C(night?0x503a5a:0xaa6343)),1.8f,xx,yy,xx+i*119%31+3,yy);
    }
   }
   for(int j=0;j<2;j++){
    var st=g.Save();if(j!=0){g.TranslateTransform(W,0);g.ScaleTransform(-1,1);}
    for(int k=0;k<2;k++){
     int x=k==0?111:26,y=k==0?336:427;
     A.Box(g,A.C(night?0x4c3954:0x9c6151),x-18,y-29,36,49,8);
     A.Oval(g,A.C(night?0xba95a0:0xffcf90),x,y-29,36,12);A.Oval(g,A.C(night?0x8d677e:0xd39669),x,y-29,24,6);
     for(int i=0;i<2;i++)A.Box(g,A.C(night?0xb49a94:0xffdda2),x-21,y-16+i*6,42,5,2.4f);
    }
    for(int i=0;i<16;i++){
     var leaf=g.Save();g.TranslateTransform(i*6-10,473+i%4*7);g.RotateTransform(-39+i*8);
     A.Oval(g,A.C(night?i%2==0?0x234c57:0x315c66:i%2==0?0x459c7f:0x80bc7c),0,-48,31,109+i%5*14);g.Restore(leaf);
    }
    for(int i=0;i<4;i++)A.Daisy(g,25+27*i,423+19*S(i*9+j*2),10+4*(i%2),i);
    g.Restore(st);
   }
  }
  void Breeze(Graphics g){
   for(int j=0;j<14;j++){
    float x=784+j*301%74,y=265+j*5;
    A.Line(g,Color.FromArgb(156,A.cream),2.5f,x-j*4+S(t*2+j)*11,y,x-j+S(t*2+j)*11+13,y);
   }
   if(page==4||page==6){
    for(int j=0;j<42;j++){
     float xx=(43+j*247)%965,yy=14+j*37%199;
     if(xx<252&&yy<117||xx>665&&yy<87)continue;
     A.Star(g,A.cream,xx,yy,2+2*S(t*1.8+j));
    }
    for(int j=0;j<13;j++)A.Glow(g,A.gold,(j%2==0?45:890)+S(t+j*31)*74,339+S(t*.7+j*19)*112,2.3f+1.3f*S(t*2+j));
   }else for(int i=0;i<3;i++){
    float x=(float)((t*13+155+i*41)%1110)-70,y=138+S(t*1.63+i)*10-17*i;
    if(x<235&&y<121)continue;
    float h=5+S(t*3+i)*3;
    A.Curve(g,A.milk,2.7f,x-10,y-h,x-4,y-h,x-2,y-3,x,y);
    A.Curve(g,A.milk,2.7f,x,y,x+3,y-5,x+6,y-h,x+12,y-h);
   }
  }
 }
}
