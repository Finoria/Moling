using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using P=System.IntPtr;

public partial class Society {
 public bool accompany=true;
 public int preferred=-1;
}
public partial class Mind {
 public int rides,slips;
 public double company;
}

// Only game memories survive. Window identifiers, cursor positions and input ages are transient.
sealed class Ride {
 public Pet pet,relief;
 public P handle;
 public uint pid;
 public int side;
 public Rectangle rect;
 public double fraction,age,visible,timeAway,gap=34,duck,wind,speed,freefall=-1,swap,nextSwap=168;
 public Point anchor;
 public bool pinned,concealed,tossed;
}
partial class Pet {
 public bool perched,doze,paperBall,bringing,sharing;
 public double squeeze,wind,dodge,arrival,frameUntil;
 public void ResetPerch(){
  perched=doze=paperBall=bringing=sharing=false;squeeze=wind=dodge=arrival=0;
  onWindow=P.Zero;win.RefreshInk();
 }
 // The book-mark has its own contour because two horizontal eyes stop fitting in a narrow gap.
 public void DrawPerch(Graphics g,double t){
  float u=(float)Math.Min(1,squeeze),w=15.6f-10.6f*u,h=13.2f+5.4f*u;
  float bob=(float)Math.Sin(t*(doze?2.1:3.5)+index);
  float blink=doze?.16f:(float)(1-.84*Math.Max(0,1-Math.Abs((t+index*.18)%3.7-.21)/.13));
  float stretch=(float)(1+Math.Min(.34,Math.Abs(wind)*.28)-.29*(doze?1:0));
  float pop=(float)Math.Max(0,1-arrival/.6);
  h=(h+bob*.7f)*stretch*(1-pop*.33f);w*=1+pop*.14f;
  float lean=(float)(wind*6)*(1-u),c=1-(float)dodge*.52f;
  g.ScaleTransform(c,c);
  if(Little)g.ScaleTransform(.65f,.65f);
  if(FullLook){
   var pose=g.Save();
   g.TranslateTransform(lean*.5f,h);g.ScaleTransform(w/16f,h/13.2f);g.TranslateTransform(0,-13);
   MiniLook(g,t,doze);g.Restore(pose);
  }else{
  using(var path=new GraphicsPath()){
   path.AddBezier(-w,h*.43f,-w*1.1f,-h*.6f,-w*.6f+lean,-h,lean,-h);
   path.AddBezier(lean,-h,w*.85f+lean,-h,w*1.07f,-h*.27f,w,h*.38f);
   path.AddBezier(w,h*.38f,w*.88f,h*1.23f,-w*.94f,h*1.19f,-w,h*.43f);
   path.CloseFigure();
   using(var edge=new Pen(Color.FromArgb(240,255,255,255),2.6f))g.DrawPath(edge,path);
   using(var b=new SolidBrush(InSuit?dress.Cloth:Costume.Tone(coat)))g.FillPath(b,path);
   if(InSuit&&u<.24f)DressDetail(g,path,t);
   else if(coat>0&&u<.24f)Costume.Detail(g,path,coat,t,true,true);
  }
  if(u<.35f)using(var p=new Pen(Color.FromArgb(152,255,255,255),1.7f){StartCap=LineCap.Round,EndCap=LineCap.Round})
   g.DrawArc(p,lean-w*.66f,-h*.69f,w*.82f,h*.85f,206,52);
  for(int i=-1;i<=1;i+=2){
   float x=lean*.48f+lookX*(1-.84f*u)+i*4.65f*(1-u),y=lookY*.66f+i*5.1f*u;
   float bh=(6.5f-u*1.3f)*blink;
   g.FillEllipse(Costume.Tone(coat).GetBrightness()>.64f?Brushes.Black:Brushes.White,x-1.94f,y-bh/2,3.88f,bh);
   if(sharing)g.FillEllipse(Brushes.LightPink,x+4*i-2,y+2,4,2);
  }
  }
  if(doze&&u<.5f){
   g.FillPolygon(Brushes.PaleTurquoise,Poly(-16,1,11,4,15,11,11,14,-11,12));
   g.DrawLine(Pens.Teal,-15,3,11,6);
   g.DrawLines(Pens.SlateGray,Poly(8,-15+bob,13,-15+bob,8,-10+bob,13,-10+bob));
  }
  if(paperBall&&u<.5f&&!Juggle(g,t)){
   float x=(float)Math.Sin(t*2.6)*16;
   g.FillEllipse(Brushes.Cornsilk,x-4,9,9,8);g.DrawEllipse(Pens.Sienna,x-4,9,9,8);
   g.DrawLines(Pens.BurlyWood,Poly(x-3,12,x+1,14,x+3,11));
  }
  if(bringing){
   Crumb(g,-10,9,4);g.FillEllipse(Brushes.YellowGreen,-9,3,5,3);
  }
 }
 public void LittleFrame(Graphics g,double t){
  if(frameUntil<=t||held||perched||mode==0)return;
  var state=g.Save();g.RotateTransform((float)Math.Sin(t*3)*6);
  using(var pen=new Pen(Color.White,3.7f))g.DrawRectangle(pen,-19,-17,38,31);
  using(var pen=new Pen(Color.CadetBlue,2.3f))g.DrawRectangle(pen,-19,-17,38,31);
  g.FillRectangle(Brushes.CadetBlue,-19,-17,38,4);g.FillEllipse(Brushes.Khaki,13,-16,2.8f,2.8f);
  g.Restore(state);
 }
}
partial class World {
 [DllImport("user32.dll")]static extern P GetForegroundWindow();
 Ride ride;
 P candidate;
 double checkHost,stableHost,nextRide=5,checkIdle;
 uint idleAge;
 static bool Shifted{get{return (Control.ModifierKeys&Keys.Shift)!=0;}}
 static Point SafePoint(Point p,Rectangle b,int padding=30){
  return new Point(Math.Max(b.Left+padding,Math.Min(b.Right-padding,p.X)),Math.Max(b.Top+padding,Math.Min(b.Bottom-padding,p.Y)));
 }
 static void PutAt(Pet a,Point pt){
  a.point=a.target=pt;a.placed=true;a.px=pt.X;a.py=pt.Y;a.pace=0;
 }
 static bool Outer(P h,out Rectangle rect){
  Rectangle r;rect=Rectangle.Empty;
  if(h==P.Zero||IsIconic(h)||!IsWindowVisible(h))return false;
  if(DwmGetWindowAttribute(h,9,out r,16)!=0&&!GetWindowRect(h,out r))return false;
  rect=Rectangle.FromLTRB(r.Left,r.Top,r.Width,r.Height);return rect.Width>=235&&rect.Height>=164;
 }
 bool Suitable(P h,out Rectangle rect,out uint pid){
  pid=0;rect=Rectangle.Empty;
  if(h==P.Zero||GetWindowThreadProcessId(h,out pid)==0||pid==own||(GetWindowLong(h,-20)&0x08000080)!=0||
     (GetWindowLong(h,-16)&0xc00000)==0||!Outer(h,out rect))return false;
  var b=Screen.FromHandle(h);
  return b.WorkingArea.IntersectsWith(rect)&&!rect.Contains(b.Bounds);
 }
 bool Fullscreen(P h){
  Rectangle r;
  return h!=P.Zero&&Outer(h,out r)&&r.Contains(Screen.FromHandle(h).Bounds)&&!Sprite.ClearAt(new Point(r.X+3,r.Y+3));
 }
 static int SideAt(Point pos,Rectangle r){
  if(pos.Y<r.Top+42||pos.Y>r.Bottom-38)return 0;
  if(Math.Abs(pos.X-r.Left)<=29)return -1;
  return Math.Abs(pos.X-r.Right)<=29?1:0;
 }
 bool Pin(Pet p,Point pos,double t){
  if(!city.accompany||testing||paused||hidden||Editing||porter!=null)return false;
  var h=GetAncestor(Sprite.WindowFromPoint(pos),2);
  Rectangle r;uint pid;
  if(!Suitable(h,out r,out pid))return false;
  int side=SideAt(pos,r);if(side==0)return false;
  StartRide(p,h,pid,r,side,(pos.Y-r.Top)/(double)r.Height,true,t);
  return true;
 }
 void StartRide(Pet p,P h,uint pid,Rectangle r,int side,double position,bool pinned,double t){
  if(ride!=null)EndRide(t);
  ride=new Ride{pet=p,handle=h,pid=pid,rect=r,pinned=pinned,side=side,fraction=Math.Max(.17,Math.Min(.8,position))};
  StartErrand(p,0,"陪你工作");p.perched=true;p.immersed=0;p.hugEnd=p.runEnd=p.eatEnd=p.until=0;
  p.mind.rides++;p.win.Hit(false);p.win.RefreshInk();p.nextPaint=0;
  if(pinned)city.preferred=p.index;
  if(p.mind.rides==1||pinned)Note(p,null,"陪班",(p.mind.rides==1?"第一次":"又")+"爬上窗沿陪你工作",0,12,0,true);
 }
 void Back(Pet p,double t,bool souvenir){
  if(p==null)return;
  ReleaseErrand(p);p.ResetPerch();p.shape=0;p.land=t;p.contactAfter=t+3;p.joy=t+2;
  PutAt(p,SafePoint(p.point,Area,42));p.freeAt=p.point;Begin(p,6,0,4);
  if(souvenir){p.frameUntil=t+10;p.activity="带回来一小片窗框";Remember(p,p.activity);}
 }
 void EndRide(double t){
  if(ride==null)return;
  Back(ride.relief,t,false);Back(ride.pet,t,ride.visible>65);ride=null;nextRide=t+22;
 }
 bool Riding(Pet p){return ride!=null&&(ride.pet==p||ride.relief==p);}
 void ChangeShift(Ride r,double dt,double t,bool room){
  if(r.relief==null){
   if(!room||r.pinned||r.visible<r.nextSwap)return;
   r.nextSwap=r.visible+26;
   var q=pets.Where(a=>CanGo(a,t)&&!a.Little&&Reaction(a)>=0&&a.mind.hunger<75)
    .OrderByDescending(a=>r.pet.mind.Preference(a.index)+a.trust+(a.mate==r.pet.index?30:0)).FirstOrDefault();
   if(q==null)return;
   r.relief=q;r.swap=0;StartErrand(q,0,"带墨果来换班");q.perched=true;q.bringing=true;
   q.win.Hit(false);q.nextPaint=0;q.win.RefreshInk();
  }
  var other=r.relief;
  if(!room){Back(other,t,false);r.relief=null;r.pet.sharing=false;return;}
  r.swap+=dt;other.arrival=r.swap;
  other.onWindow=r.handle;other.focus=r.pet.point;
  PutAt(other,Offset(r.pet.point,0,25+(int)(54*Math.Pow(Math.Max(0,1-r.swap/2),2))));
  other.bringing=r.swap<2;other.sharing=r.pet.sharing=r.swap>=2;
  if(r.swap<4)return;
  Change(other,r.pet,2,2,1);Note(other,r.pet,"换班","带来了一颗墨果，让"+r.pet.Nick+"回去打盹",0,13,0,false);
  Back(r.pet,t,true);r.pet=other;r.pet.mind.rides++;other.sharing=false;
  r.relief=null;r.visible=0;r.nextSwap=168;
 }
 static bool RideMotion(Ride r,Rectangle next,double dt){
  int dx=r.side<0?next.Left-r.rect.Left:next.Right-r.rect.Right,dy=next.Top-r.rect.Top;
  r.rect=next;
  if(dt<=0||dt>.13){r.speed=r.wind=0;return false;}
  double v=Math.Sqrt(dx*dx+dy*dy)/Math.Max(.015,dt);
  double prior=r.speed;
  r.speed+=(Math.Min(4400,v)-r.speed)*(1-Math.Exp(-dt*19));
  r.wind+=(Math.Max(-1,Math.Min(1,-dx/(dt*690.0)))-r.wind)*(1-Math.Exp(-dt*12));
  return r.visible>1&&prior>1350&&v<120&&Math.Abs(dx)<5;
 }
 static void Sit(Ride r,int gap,bool maxed,Point mouse,bool allowGrab,double dt,bool resting){
  var a=r.pet;var b=r.rect;
  int x=r.side<0?b.Left:b.Right-1;
  int y=Math.Max(b.Top+58,Math.Min(b.Bottom-58,b.Top+(int)(b.Height*r.fraction)));
  double ease=1-Math.Exp(-dt*14);
  bool near=!allowGrab&&Math.Abs(mouse.X-x)<94&&Math.Abs(mouse.Y-y)<86;
  r.duck+=((near?1:0)-r.duck)*ease;
  r.gap+=((maxed?0:gap)-r.gap)*ease;
  a.arrival=r.visible;a.dodge=r.duck;a.wind=r.wind;
  a.squeeze=Math.Max(0,Math.Min(1,(33-r.gap)/22));
  int inward=maxed||gap<8?-8:Math.Min(15,gap/2);
  Point at=new Point(x+inward*r.side,y+(int)(r.duck*(r.fraction>.5?-48:48)));
  r.anchor=at;PutAt(a,at);a.onWindow=r.handle;a.focus=mouse;
  bool nap=!resting&&r.visible>15&&r.visible%35>12;
  a.doze=nap;a.paperBall=resting&&r.visible>8;
  a.activity=a.paperBall?"等你闲下来，自己玩纸球":nap?"贴着窗沿打盹":near?"给鼠标让地方":a.squeeze>.55?"挤成小书签":"陪你工作";
 }
 void BeginFall(double t,bool jerk){
  var r=ride;var a=r.pet;
  Back(r.relief,t,false);r.relief=null;
  r.freefall=t;r.anchor=a.point;r.concealed=false;
  a.ResetPerch();a.immersed=0;a.shape=0;a.activity="低头找落点";
  if(jerk){a.mind.slips++;a.scared=t+.46;r.tossed=Area.Contains(r.anchor);}
 }
 void Fall(double t){
  var r=ride;var a=r.pet;
  double d=t-r.freefall;
  a.focus=Offset(r.anchor,0,150);a.lookY=2;
  if(r.tossed&&d>.08&&Area.Contains(a.point)){
   EndRide(t);a.soft=false;a.height=0;a.rebounds=0;a.lift=334;a.flying=true;
   a.vx=-r.wind*245;a.vy=106;a.activity="从窗沿弹了下来";return;
  }
  if(d<.39)return;
  double u=Math.Min(1,(d-.39)/1.45);
  var b=Screen.FromPoint(r.anchor).WorkingArea;
  int dest=Math.Min(b.Bottom-32,r.anchor.Y+222);
  a.shape=8;a.activity="撑成一把小伞";
  PutAt(a,SafePoint(Offset(r.anchor,(int)(Math.Sin(u*8)*20),(int)((dest-r.anchor.Y)*u*u)),b));
  if(u<1)return;
  var p=a.point;EndRide(t);
  if(Area.Contains(p)&&land!=null&&land.At(p.X,p.Y)==1){Begin(a,0,0,42);a.plotGoal=p;}
 }
 int Gap(Ride r,Rectangle b){
  int x=r.side<0?b.Left:b.Right-1;
  int y=Math.Max(b.Top+58,Math.Min(b.Bottom-58,b.Top+(int)(b.Height*r.fraction)));
  if(GetAncestor(Sprite.WindowFromPoint(new Point(x-r.side*6,y)),2)!=r.handle)return -1;
  var screen=Screen.FromHandle(r.handle).WorkingArea;
  int room=r.side<0?x-screen.Left:screen.Right-1-x;
  for(int gap=34;gap>6;gap-=7){
   if(room>=gap&&Sprite.ClearAt(new Point(x+r.side*gap,y))&&Sprite.ClearAt(new Point(x+r.side*gap/2,y)))return gap;
  }
  return 0;
 }
 void Follow(double t,double dt,Point mouse){
  FollowHost(t,dt,mouse,GetForegroundWindow());
 }
 void FollowHost(double t,double dt,Point mouse,P front){
  if(!city.accompany||Editing||porter!=null){EndRide(t);return;}
  if(front!=candidate){candidate=front;stableHost=t;}
  Rectangle b;uint pid;
  if(ride==null){
   if(paused||t<nextRide||t<checkHost||t-stableHost<2.6||held!=null||pressed!=null)return;
   checkHost=t+1;
   if(!Suitable(front,out b,out pid))return;
   var p=pets.Where(a=>CanGo(a,t)&&!a.Little&&Reaction(a)>=1&&a.mind.hunger<75)
     .OrderByDescending(a=>CompanyScore(a)).FirstOrDefault();
   if(p==null)return;
   StartRide(p,front,pid,b,-1,.64,false,t);
  }
  var r=ride;
  // During the handoff after minimize Windows can briefly have no foreground
  // window. Keep checking our own host and its occlusion in that interval.
  if(paused||Fullscreen(front)){r.concealed=true;return;}
  if(pressed!=null&&Riding(pressed))return;
  if(r.freefall>=0){r.concealed=false;Fall(t);return;}
  if(GetWindowThreadProcessId(r.handle,out pid)==0||pid!=r.pid||IsIconic(r.handle)){
   if(r.concealed)EndRide(t);else BeginFall(t,false);return;
  }
  if(!r.pinned&&front!=r.handle&&t-stableHost>2.6&&Suitable(front,out b,out pid)){
   r.handle=front;r.pid=pid;r.rect=b;r.speed=0;r.wind=0;r.timeAway=0;
  }
  int gap=Outer(r.handle,out b)?Gap(r,b):-1;
  r.concealed=gap<0;
  if(r.concealed){
   r.timeAway+=dt;if(r.timeAway>(r.pinned?90:12))EndRide(t);return;
  }
  if(r.timeAway>0||IsZoomed(r.handle)||Math.Abs(b.Width-r.rect.Width)>120||Math.Abs(b.Height-r.rect.Height)>120){r.rect=b;r.speed=0;}
  r.timeAway=0;r.visible+=dt;r.age+=dt;r.pet.mind.company+=dt;
  if(RideMotion(r,b,dt)){BeginFall(t,true);return;}
  if(t>=checkIdle){
   var a=new InputAge{size=8};if(GetLastInputInfo(ref a))idleAge=unchecked((uint)Environment.TickCount-a.stamp);
   checkIdle=t+.48;
  }
  Sit(r,gap,IsZoomed(r.handle),mouse,Shifted,dt,idleAge>=14000);
  ChangeShift(r,dt,t,gap>=32&&r.duck<.08&&r.pet.point.Y<b.Bottom-100);
  if(r.visible>420||r.pet.mind.hunger>92||r.age>900)EndRide(t);
 }
 double CompanyScore(Pet p){
  return Reaction(p)+p.mind.BondLevel()*1.5+(city.preferred==p.index?60:0)-p.mind.slips*(p.index%8==0?2:.25)+Math.Min(5,p.mind.company/90);
 }
 void CompanionMenu(ToolStripMenuItem item){
  item.DropDownItems.Add(new ToolStripSeparator());
  item.DropDownItems.Add("请一只墨灵送墨果",null,(s,e)=>{askPhoto=false;askFruit=true;nextMoment=0;});
  SetUpAlbum(item);ToyMenu(item);
  item.DropDownItems.Add("桌边小剧场 · 试玩八幕",null,(o,e)=>ShowStage());
  item.DropDownItems.Add(new ToolStripSeparator());
  var enabled=new ToolStripMenuItem("窗口陪班"){CheckOnClick=true,Checked=city.accompany};
  enabled.CheckedChanged+=(s,e)=>{city.accompany=enabled.Checked;if(!city.accompany)EndRide(clock.Elapsed.TotalSeconds);};
  item.DropDownItems.Add(enabled);
  var recall=item.DropDownItems.Add("下班",null,(s,e)=>{double t=clock.Elapsed.TotalSeconds;EndRide(t);nextRide=t+300;});
  item.DropDownOpening+=(s,e)=>{recall.Enabled=ride!=null;recall.Text=ride==null?"暂无墨灵陪班":ride.pet.Nick+"下班 · 休息五分钟";};
  item.DropDownItems.Add("抱到窗口侧边上班，按住 Shift 拖回").Enabled=false;
  item.DropDownItems.Add(new ToolStripSeparator());
  item.DropDownItems.Add("找回回收站里的墨灵",null,(s,e)=>{foreach(var p in pets)if(p.recycled){p.recycled=false;p.placed=false;p.job=-1;}Status();});
 }
}
