using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;

// The stage drives the same actions and Pet.Draw as the live desktop. No desktop access, hooks or save.
partial class World {
 PetStage rehearsal;
 public static void StageMode(){using(var stage=new PetStage())Application.Run(stage);}
 void ShowStage(){
  if(rehearsal==null||rehearsal.IsDisposed)rehearsal=new PetStage();
  if(rehearsal.WindowState==FormWindowState.Minimized)rehearsal.WindowState=FormWindowState.Normal;
  rehearsal.Show();rehearsal.Activate();
 }
 sealed class PetStage:Form {
  readonly string[] titles={"换我喂你","窗边的顺风车","只有我们懂","还有我！","认错鼠标","第一次滑翔","刚好能遮两只","冬天的秘密"};
  readonly string[] help={"等墨灵放下果子，用鼠标尖碰一碰。也可以等它自己想办法。","拖动小窗让它搭车，轻点右上角的横线，看它撑伞落地。","在纸上按住左键画一笔。重复一遍，第三次试试只画前半笔。","按住左键把两只大墨灵框起来，等一等角落里的小家伙。","小的刚学会变箭头。收起你的光标，看看谁先认出来。","大墨灵在落点等着。看它们什么时候偷偷收起软垫。","刚刚还背对着背。它们会假装自己只是喜欢淋雨。","把鼠标尖放进袜口，看看它们藏了什么。"};
  readonly Color ink=Color.FromArgb(32,65,64),soft=Color.FromArgb(83,111,104),jade=Color.FromArgb(37,117,100);
  readonly Point center=new Point(220,148);
  readonly Timer ticker=new Timer{Interval=16};
  readonly Stopwatch clock=Stopwatch.StartNew();
  readonly World lab=new World(true,12);
  Pet[] players;
  int page;
  double t,previous,ended,still;
  Point cursor=absent,rest,down;
  bool dragging,active,maxed,automatic;
  Rectangle pane;
  Patch pad;
  public PetStage(){
   Text="桌边小事   ·   墨灵试玩   /   独立小剧场";Icon=Program.Badge;DoubleBuffered=true;KeyPreview=true;
   FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(880,528);
   lab.sandbox=true;lab.pets[11].birth=DateTime.UtcNow.Ticks;
   lab.Place(Craft.Paper,new Rectangle(117,84,206,106));pad=lab.patches.Last();
   lab.avoid.Clear();LoadPage(0);
   ticker.Tick+=(o,e)=>{
    double now=clock.Elapsed.TotalSeconds;
    double dt=Math.Min(.07,now-previous);previous=now;
    if(WindowState==FormWindowState.Minimized)return;
    while(dt>0){double step=Math.Min(.02,dt);Step(step);dt-=step;}Invalidate();
   };
   Shown+=(o,e)=>{if(!automatic)ticker.Start();};
  }
  protected override void Dispose(bool disposing){
   if(disposing&&!IsDisposed){ticker.Dispose();lab.ExitThreadCore();}
   base.Dispose(disposing);
  }
  void LoadPage(int n){
   lab.EndScene(t);lab.EndRide(t);lab.CancelLesson(pad);pad.spec.dots.Clear();pad.previous.Clear();
   if(lab.proof!=null){lab.proof.Dispose();lab.proof=null;}
   page=(n+titles.Length)%titles.Length;t=10;active=dragging=maxed=false;ended=still=0;rest=absent;
   var p=lab.pets;
   foreach(var q in p){
    q.busy=q.interrupt=q.held=q.flying=false;q.placed=false;q.shape=0;q.gesture=Gesture.None;
    q.job=6;q.mode=1;q.mind.hunger=25;q.mind.feelings=new double[5];q.ink=Pet.Colors[0];
    q.angry=q.scared=q.shamUntil=q.cry=q.until=q.frameUntil=q.joy=q.loveUntil=q.land=q.eatEnd=q.patUntil=0;
    q.lookX=q.lookY=0;q.neighbors.Clear();q.scale=q.Little?.53:1;q.hop=q.squish=0;
   }
   var a=p[2];var b=p[7];var kid=p[11];
   players=page<2?new[]{a}:page==2?new[]{a,kid}:page==4?new[]{kid,b}:page==6?new[]{a,b}:new[]{a,b,kid};
   foreach(var q in players)PutAt(q,q==kid?new Point(356,177):q==a?new Point(119,154):new Point(292,154));
   if(page==1){
    pane=new Rectangle(80,61,214,134);lab.StartRide(a,new IntPtr(48),8,pane,1,.5,true,t);active=true;
   }
   if(page>=4){
    var incident=new[]{Incident.Mistake,Incident.Glide,Incident.Cloud,Incident.Stocking}[page-4];
    lab.TellAt(incident,center,t,players);active=true;
   }
   Invalidate();
  }
  void Step(double dt){
   t+=dt;lab.frameTime=t;lab.city.now+=dt;
   if(page==0&&!active){
    if(cursor.Y>60&&cursor.Y<194&&cursor.X>91&&cursor.X<355){
     if(Distance(rest,cursor)>6){rest=cursor;still=t;}
     if(t-still>.65){lab.OfferToPlayer(players[0],cursor,t);active=true;}
    }else still=t;
   }
   if(page==1&&lab.ride!=null){
    var r=lab.ride;
    if(r.freefall<0){
     r.visible+=dt;RideMotion(r,pane,dt);
     Sit(r,Math.Min(34,423-pane.Right),maxed,cursor,false,dt,false);
    }else{
     var a=r.pet;double v=t-r.freefall;
     double k=Math.Min(1,Math.Max(0,(v-.35)/1.24));
     PutAt(a,Offset(r.anchor,(int)(Math.Sin(k*7)*14),(int)((188-r.anchor.Y)*k*k)));
     a.shape=v>.35?8:0;a.lookY=1.9f;
     if(k>=1)lab.EndRide(t);
    }
   }
   if(page==2&&lab.lesson!=null){lab.PrepareLesson(t,true);active=true;}
   if(lab.moment!=null)lab.StoryBeat(t,dt,cursor,true);
   foreach(var p in players)lab.React(p,t,dt,cursor,false,false);
   if(active&&lab.moment==null&&lab.lesson==null&&lab.ride==null&&page!=2){
    if(ended==0)ended=t;
    if(t-ended>(page==3?5:2.4)&&!automatic)LoadPage(page);
   }
  }
  Point Local(Point pt){return new Point(pt.X/2,pt.Y/2);}
  protected override void OnMouseDown(MouseEventArgs e){Press(Local(e.Location));}
  protected override void OnMouseMove(MouseEventArgs e){MoveTo(Local(e.Location));}
  protected override void OnMouseUp(MouseEventArgs e){Release(Local(e.Location));}
  protected override void OnMouseLeave(EventArgs e){if(!dragging)cursor=absent;}
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Left)LoadPage(page-1);else if(e.KeyCode==Keys.Right)LoadPage(page+1);
   else if(e.KeyCode==Keys.Space)LoadPage(page);else if(e.KeyCode==Keys.Escape)Close();
  }
  void Press(Point pt){
   cursor=pt;
   if(pt.Y>=218){
    if(pt.X>=389)LoadPage(page+1);else if(pt.X>=351)LoadPage(page-1);else if(pt.X>=305)LoadPage(page);
    return;
   }
   if(pt.Y<=41&&pt.X>=297){
    int i=(pt.X-297)/16;if(i>=0&&i<titles.Length)LoadPage(i);return;
   }
   if(page==1&&lab.ride!=null&&lab.ride.freefall<0){
    if(!pane.Contains(pt))return;
    if(pt.Y<pane.Top+24&&pt.X>pane.Right-30){lab.BeginFall(t,false);maxed=true;return;}
   }else if(page==2){
    if(Math.Abs(pt.X-220)>99||Math.Abs(pt.Y-137)>51)return;
    lab.BeginSign(pad,pt);
   }else if(page!=3||active)return;
   down=pt;dragging=true;if(!automatic)Capture=true;
  }
  void MoveTo(Point pt){
   cursor=pt;if(!dragging)return;
   if(page==1){
    pane.X=Math.Max(14,Math.Min(418-pane.Width,pane.X+pt.X-down.X));
    pane.Y=Math.Max(49,Math.Min(212-pane.Height,pane.Y+pt.Y-down.Y));down=pt;
   }
   if(page==2&&lab.paper!=null)lab.ExtendSign(pt);
  }
  void Release(Point pt){
   if(!dragging)return;
   MoveTo(pt);dragging=false;if(!automatic)Capture=false;
   if(page==2)lab.FinishSign(t);
   if(page==3)active=lab.Arrange(t,Between(down,pt),false);
  }
  static void Pill(Graphics g,Brush b,float x,float y,float w,float h){
   float d=Math.Min(w,h);
   using(var p=new GraphicsPath()){
    p.AddArc(x,y,d,d,90,180);p.AddArc(x+w-d,y,d,d,270,180);p.CloseFigure();g.FillPath(b,p);
   }
  }
  void Scenery(Graphics g){
   g.Clear(Color.FromArgb(255,253,246));
   using(var wash=new LinearGradientBrush(new Rectangle(0,0,880,440),page==6?Color.FromArgb(180,206,214):Color.FromArgb(200,231,225),Color.FromArgb(253,249,220),90f))g.FillRectangle(wash,0,0,880,439);
   using(var leaf=new SolidBrush(Color.FromArgb(153,199,167))){
    if(page!=6){leaf.Color=Color.FromArgb(255,226,149);g.FillEllipse(leaf,660,87,106,106);}
    for(int j=0;j<3;j++){
     int x=j==0?-43:j==1?397:701,y=j==0?131:j==1?179:141;
     Pill(g,Brushes.FloralWhite,x,y,155,25);g.FillEllipse(Brushes.FloralWhite,x+31,y-22,62,41);g.FillEllipse(Brushes.FloralWhite,x+66,y-10,42,28);
    }
    leaf.Color=Color.FromArgb(170,213,184);g.FillEllipse(leaf,-158,203,648,354);g.FillEllipse(leaf,288,219,784,352);
    leaf.Color=Color.FromArgb(226,201,155);g.FillRectangle(leaf,0,259,880,181);
    leaf.Color=Color.FromArgb(252,235,198);g.FillRectangle(leaf,0,263,880,176);
    leaf.Color=Color.FromArgb(248,224,184);
    for(int i=0;i<4;i++)g.FillRectangle(leaf,0,269+i*49,880,3);
    for(int i=0;i<60;i++){
     int x=(i*217+35)%854,y=(i*57+19)%145+280;
     g.FillEllipse(leaf,x,y,12+i%6*6,2);
    }
    for(int j=0;j<2;j++){
     var saved=g.Save();if(j==1){g.TranslateTransform(880,0);g.ScaleTransform(-1,1);}
     leaf.Color=Color.FromArgb(117,169,126);g.FillEllipse(leaf,-42,314,142,154);
     for(int k=0;k<8;k++){
      var sub=g.Save();g.TranslateTransform(24+k*10,400+5*k);g.RotateTransform(-32+k*15);
      leaf.Color=k%2==0?Color.FromArgb(106,170,137):Color.FromArgb(157,197,121);
      g.FillEllipse(leaf,-19,-77-k%3*17,42,124);g.Restore(sub);
     }
     g.FillEllipse(Brushes.FloralWhite,59,343,22,15);g.FillEllipse(Brushes.FloralWhite,64,339,12,25);g.FillEllipse(Brushes.Gold,66,347,8,8);
     g.Restore(saved);
    }
   }
   g.FillRectangle(Brushes.FloralWhite,0,440,880,88);
   LabelAt(g,"桌 边 小 事   /   "+(page+1).ToString("00"),32,21,16,soft,true);
   LabelAt(g,titles[page],30,48,31,ink,true);
   LabelAt(g,help[page],33,475,17,soft,false);
   using(var fill=new SolidBrush(jade)){
    for(int j=0;j<8;j++){
     fill.Color=page==j?jade:Color.FromArgb(126,171,154);
     g.FillEllipse(fill,604+j*32,44,page==j?16:10,page==j?16:10);
    }
    fill.Color=Color.FromArgb(226,239,230);Pill(g,fill,615,464,75,42);Pill(g,fill,705,464,53,42);
    fill.Color=jade;Pill(g,fill,771,464,77,42);
    LabelAt(g,"重来",635,474,16,jade,true);LabelAt(g,"‹",726,462,30,jade,true);LabelAt(g,"下一幕",784,474,16,Color.White,true);
   }
  }
  void Render(Graphics g,bool pointer){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   Scenery(g);var screen=g.Save();g.ScaleTransform(2,2);g.SetClip(new Rectangle(0,43,440,176));
   if(page==0&&!active){
    using(var pen=new Pen(Color.FromArgb(130,41,112,92),1){DashStyle=DashStyle.Dot})g.DrawEllipse(pen,245,128,32,32);
    LabelAt(g,"把光标停在这里",227,165,9,soft,false);
   }
   if(page==1&&!maxed){
    var r=pane;g.FillRectangle(Brushes.DarkSlateGray,r.X+2,r.Y+3,r.Width,r.Height);
    g.FillRectangle(Brushes.FloralWhite,r);g.FillRectangle(Brushes.CadetBlue,r.X,r.Y,r.Width,22);
    g.FillRectangle(Brushes.White,r.Right-20,r.Y+12,10,1.6f);
    for(int i=0;i<3;i++)g.FillEllipse(new[]{Brushes.LightCoral,Brushes.Khaki,Brushes.PaleGreen}[i],r.X+10+i*10,r.Y+8,5,5);
    using(var brush=new SolidBrush(Color.FromArgb(211,230,220))){
     for(int i=0;i<5;i++)Pill(g,brush,r.X+19,r.Y+39+i*17,i==0?66:107+i%2*64,i==0?8:4);
    }
   }
   if(page==2){var s=g.Save();g.TranslateTransform(220,137);pad.tile.Draw(g,t);g.Restore(s);}
   if(page==6)using(var pen=new Pen(Color.FromArgb(165,238,255,255),1.4f)){
    for(int i=0;i<42;i++){
     float y=(float)((t*128+i*71+i*i*31)%178)+42,x=i*97%448-3;
     g.DrawLine(pen,x,y,x-3,y+9);
    }
   }
   if(page==7&&lab.moment!=null&&lab.moment.phase>0){
    var sub=g.Save();g.TranslateTransform(center.X,center.Y);
    Pet.Stocking(g,t,(float)lab.stitch,(float)lab.stars);g.Restore(sub);
   }
   foreach(var p in players.OrderBy(q=>q.point.Y)){
    var sub=g.Save();g.TranslateTransform(p.point.X,p.point.Y);p.Draw(g,t);g.Restore(sub);
   }
   if(page==0&&lab.moment!=null&&lab.moment.phase>=1&&!lab.moment.answered){
    var at=lab.berry.point;Pet.Berry(g,at.X,at.Y,lab.fruitSplit,false);
    Glint(g,at.X+9,at.Y-10,3+(float)Math.Sin(t*5),Brushes.White);
   }
   if(page==3&&dragging){
    var r=Between(down,cursor);
    using(var b=new SolidBrush(Color.FromArgb(45,26,132,127)))g.FillRectangle(b,r);
    using(var pen=new Pen(Color.Teal,1.1f){DashStyle=DashStyle.Dash})g.DrawRectangle(pen,r);
   }
   if(page==3&&lab.proof!=null){
    g.FillRectangle(Brushes.Tan,111,67,220,141);g.DrawImage(lab.proof,108,63,220,141);
   }
   if(pointer&&cursor!=absent){
    var points=new[]{cursor,Offset(cursor,2,17),Offset(cursor,6,13),Offset(cursor,11,20),Offset(cursor,14,18),Offset(cursor,10,11),Offset(cursor,16,11)};
    using(var pen=new Pen(ink,1.3f){LineJoin=LineJoin.Round}){g.FillPolygon(Brushes.White,points);g.DrawPolygon(pen,points);}
   }
   g.Restore(screen);
  }
  protected override void OnPaint(PaintEventArgs e){Render(e.Graphics,false);}
  public void Film(){
   automatic=true;
   Directory.CreateDirectory("work/reels");
   using(var bmp=new Bitmap(880,528,PixelFormat.Format32bppPArgb))
   using(var g=Graphics.FromImage(bmp)){
    for(int i=0;i<8;i++){
     LoadPage(i);cursor=absent;
     for(int j=0;j<220;j++){
      if(i==0)MoveTo(new Point(263-(int)Math.Min(29,Math.Max(0,j-73)*1.9),142+(int)Math.Min(13,Math.Max(0,j-73)*.85)));
      if(i==1){
       if(j==4)Press(new Point(161,73));
       if(j>=5&&j<=64)MoveTo(new Point(161+2*(j-4),73+(j-4)/5));
       if(j==65)Release(new Point(281,85));
       if(j==92)Press(new Point(pane.Right-13,pane.Top+12));
      }
      if(i==2){
       if(j==0)Press(new Point(149,141));
       if(j<42)MoveTo(new Point(149+j*3,141+(int)(24*Math.Sin(j*.16))));
       if(j==42){Release(cursor);cursor=absent;}
      }
      if(i==3){
       if(j==0)Press(new Point(85,102));
       if(j<=35)MoveTo(new Point(85+j*7,102+j*2));
       if(j==35){Release(cursor);cursor=absent;}
      }
      if(i==7&&j==89)MoveTo(Offset(center,0,-11));
      Step(.02);Step(.02);Step(.01);
      if(j==(new[]{67,69,116,127,42,51,120,104})[i]){
       Render(g,true);bmp.Save("work/reels/scene"+i+".png",ImageFormat.Png);
      }
      if((i==0||i==4||i==7)&&j<128){
       Render(g,true);var data=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
       var pixels=new byte[bmp.Width*bmp.Height*4];Marshal.Copy(data.Scan0,pixels,0,pixels.Length);bmp.UnlockBits(data);
       using(var file=new FileStream("work/reels/"+i+".bgra",j==0?FileMode.Create:FileMode.Append))file.Write(pixels,0,pixels.Length);
      }
     }
     if(i==0)Verify(players[0].mind.thanks==1,"stage treat");
     if(i==1)Verify(lab.ride==null,"stage window");
     if(i==2)Verify(players[0].mind.secret!=null,"stage paper");
     if(i==3)Verify(lab.proof!=null&&lab.lastPic.surprise==11,"stage photo");
     if(i==7)Verify(lab.city.facts.Any(f=>f.text.Contains("袜子")),"stocking surprise");
    }
   }
  }
 }
 public static void RecordStage(){
  try{using(var f=new PetStage())f.Film();File.WriteAllText("work/reels.txt","PASS");}
  catch(Exception ex){File.WriteAllText("work/reels.txt",ex.ToString());Environment.ExitCode=1;}
 }
}
