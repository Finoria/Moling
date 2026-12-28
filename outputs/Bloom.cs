using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

partial class Pet {
 // Pressure follows the contact normal. Keep a separate render contour so a
 // shape change never captures the temporary indentation as the base outline.
 public bool smallLot;
 double pressure,pressureRate,nx=1,ny,lean,leanRate,lastX,lastY,dragX,dragY;
 readonly PointF[] skin=new PointF[N];
 public void SpringBody(double dt,double t){
  if(dt<=0)return;
  double d=Math.Min(.045,dt),force=0,ax=nx,ay=ny;
  if(!held&&!flying&&mode!=0&&shape==0&&immersed<.5)foreach(var other in neighbors){
   if(other.mode==0||other.held||other.flying||other.recycled||other.playing||other.island!=island)continue;
   double x=other.point.X-point.X,y=other.point.Y-point.Y;
   if(Math.Abs(x)>41||Math.Abs(y)>35)continue;
   double length=Math.Sqrt(x*x+y*y);if(length<1)continue;
   double overlap=(16-2*Math.Abs(y/length))*(scale+other.scale)+5-length;
   if(overlap<=force)continue;force=overlap;ax=x/length;ay=y/length;
  }
  nx+=(ax-nx)*Math.Min(1,18*d);ny+=(ay-ny)*Math.Min(1,18*d);
  double vx=Math.Max(-1,Math.Min(1,(px-lastX)/d/115)),vy=Math.Max(-1,Math.Min(1,(py-lastY)/d/115));
  if(lastX==0&&lastY==0)vx=vy=0;
  lastX=px;lastY=py;
  double target=held?.18*vx:flying?-.17*Math.Sign(this.vx):.07*vx+.11*(vx-dragX);
  dragX=vx;dragY+=((vy-dragY)*.32);
  // Damped, bounded integration also handles long stalls and steps at 12x speed.
  int steps=(int)Math.Ceiling(d/.012);double h=d/steps;
  for(int j=0;j<steps;j++){
   pressureRate+=((Math.Min(1,force/12)-pressure)*305-19*pressureRate)*h;
   pressure+=pressureRate*h;
   leanRate+=((target-lean)*242-14*leanRate)*h;lean+=leanRate*h;
  }
  pressure=Math.Max(-.2,Math.Min(1.15,pressure));
  if(shape==0&&!held&&!flying&&mode!=0){
   double contact=Math.Max(0,t-land);
   squish+=.036*pressure-.022*dragY+(contact<.65?.07*Math.Sin(contact*30)*Math.Exp(-6*contact):0);
   squish=Math.Max(-.32,Math.Min(.33,squish));
  }
 }
 public bool PressedTogether(){return pressure>.2;}
 PointF[] Flex(double t){
  if(shape!=0||mode==0||Math.Abs(pressure)<.01&&Math.Abs(lean)<.008)return current;
  for(int i=0;i<N;i++){
   double x=current[i].X,y=current[i].Y;
   double normal=x*nx+y*ny,tangent=-x*ny+y*nx;
   double inward=Math.Max(0,normal-8)*.55*pressure,bulge=tangent*pressure*.079;
   skin[i]=new PointF((float)(x-nx*inward-ny*bulge-(y-9)*lean),(float)(y-ny*inward+nx*bulge));
  }
  return skin;
 }
 void Reflection(Graphics g,float y,float z,float depth,double t){
  if(depth<.15||mode==0)return;
  var state=g.Save();g.TranslateTransform(0,y);g.ScaleTransform(z,z);
  for(int i=0;i<4;i++){
   float x=(float)Math.Sin(t*3.8+i*1.9+index)*1.9f,r=14-i*2;
   using(var film=new SolidBrush(Color.FromArgb((int)((66-10*i)*depth),24,69,96)))g.FillEllipse(film,x-r,2+i*2.6f,r*2,3);
   if(i==1)foreach(int side in new[]{-1,1})g.FillEllipse(Brushes.LightCyan,x+side*4.5f,4,2,1.5f);
  }
  for(int i=0;i<2;i++){
   double u=(t*(.75+pace*.3)+.5*i+index*.34)%1;float r=14+(float)u*19;
   using(var line=new Pen(Color.FromArgb((int)(173*depth*(1-u)),207,253,255),1.2f))
    g.DrawArc(line,-r,-.27f*r,2*r,.57f*r,10,150);
   if(pace>.25)using(var bubble=new SolidBrush(Color.FromArgb((int)(195*(1-u)),Color.White)))
    g.FillEllipse(bubble,(i==0?1:-1)*r,-(float)(22*u*(1-u)),2.5f,2.5f);
  }
  g.Restore(state);
 }
}
partial class World {
 double Dusk{get{return Math.Max(0,Math.Cos((DateTime.Now.TimeOfDay.TotalHours-1)*Math.PI/12));}}
 // Small bridges of ink stretch between nearby bodies, thinning on separation.
 void JoinedInk(Graphics g,Pet a,double t,Point origin){
  if(!a.PressedTogether()||a.held||a.shape!=0||a.immersed>.1||a.flying||a.mode==0)return;
  foreach(var b in a.neighbors){
   if(b.index<=a.index||b.held||b.flying||b.recycled||b.playing||b.mode==0||b.shape!=0||b.immersed>.1||b.island!=a.island)continue;
   double x=b.point.X-a.point.X,y=b.point.Y-a.point.Y,r=Math.Sqrt(x*x+y*y),z=(a.scale+b.scale)*.5;
   if(r>40*z||r<20*z)continue;
   var state=g.Save();g.TranslateTransform(a.point.X-origin.X,a.point.Y-origin.Y);g.RotateTransform((float)(Math.Atan2(y,x)*180/Math.PI));
   float length=(float)r,half=length*.5f,h=(float)(Math.Max(.5,Math.Min(6,(41*z-r)*.42)));
   using(var path=new GraphicsPath()){
    path.AddBezier(7,-8,half,-h,half,-h,length-7,-8);
    path.AddLine(length-7,-8,length-7,8);
    path.AddBezier(length-7,8,half,h,half,h,7,8);path.CloseFigure();
    using(var brush=new SolidBrush(Mix(a.dress==null?a.ink:a.dress.Cloth,b.dress==null?b.ink:b.dress.Cloth,.5)))g.FillPath(brush,path);
    using(var edge=new Pen(Color.White,1.25f))g.DrawPath(edge,path);
   }
   g.Restore(state);break;
  }
 }
 void Glow(Graphics g,Building b,double t,double night){
  if(!b.Open())return;
  if(b.kind==1){
   for(int j=0;j<3;j++){
    double phase=(t*.45+j*.33)%1;
    float r=(float)(3+phase*5);
    using(var steam=new SolidBrush(Color.FromArgb((int)(151*(1-phase)),Color.White)))g.FillEllipse(steam,5+(float)(Math.Sin(t+j)*6),-31-(float)phase*18,r*2,r);
   }
  }
  if(night>.08)for(int i=0;i<4;i++){
   int r=i*5+4;
   using(var b1=new SolidBrush(Color.FromArgb((int)((88-i*18)*night),255,216,110)))g.FillEllipse(b1,-r,14-r,2*r,2*r);
  }
 }
 void HeaderDesign(){
  viewer.BackColor=Color.FromArgb(239,244,230);viewer.Padding=new Padding(13);
  tabs.DrawMode=TabDrawMode.OwnerDrawFixed;tabs.SizeMode=TabSizeMode.Fixed;tabs.ItemSize=new Size(79,37);tabs.Multiline=true;
  tabs.DrawItem+=(s,e)=>{
   bool selected=tabs.SelectedIndex==e.Index;
   var rect=tabs.GetTabRect(e.Index);
   using(var brush=new SolidBrush(selected?Color.FromArgb(31,118,102):Color.FromArgb(226,238,222)))e.Graphics.FillRectangle(brush,rect);
   TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,viewer.Font,rect,selected?Color.White:Color.FromArgb(34,65,63),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  };
  var head=new Panel{Width=viewer.ClientSize.Width-26,Dock=DockStyle.Top,Height=80,BackColor=Color.FromArgb(235,244,227)};
  head.Paint+=(s,e)=>{
   if(chooser.SelectedIndex<0)return;
   var p=pets[chooser.SelectedIndex];var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   var state=g.Save();g.TranslateTransform(39,42);g.ScaleTransform(1.32f,1.32f);
   // Separate portrait state, so opening the book cannot reset a live morph.
   portrait.CopyLook(p);portrait.coat=p.coat;portrait.index=p.index;portrait.mood=p.mood;portrait.lookX=p.lookX;portrait.lookY=p.lookY;portrait.ink=p.ink.A==0?Pet.Colors[0]:p.ink;
   portrait.Draw(g,frameTime);g.Restore(state);
   using(var font=new Font("Microsoft YaHei UI",23,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var dark=new SolidBrush(Color.FromArgb(28,74,72))){
    g.DrawString(p.Nick+"   /   "+(p.mind.trade<0?p.Trait:posts[p.mind.trade]),font,dark,85,9);
    g.DrawString(Shore(p.mind.clan)+"    "+p.mood+"    "+p.activity,viewer.Font,dark,87,47);
   }
  };
  chooser.Dock=DockStyle.None;chooser.SetBounds(head.Width-304,23,294,34);chooser.Anchor=AnchorStyles.Top|AnchorStyles.Right;
  head.Controls.Add(chooser);viewer.Controls.Add(head);
  viewer.FormClosed+=(s,e)=>{if(portrait!=null)portrait.win.Dispose();portrait=null;};
  portrait=new Pet{mode=1,mind=new Mind()};
  bookHead=head;
 }
 Pet portrait;
 Panel bookHead;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool PrintWindow(IntPtr handle,IntPtr dc,uint flags);
 static void BodyCheck(){
  var w=NewStory(12);
  try{
   var a=w.pets[0];var b=w.pets[1];a.point=new Point(140,80);b.point=new Point(166,80);
   a.neighbors.Add(b);b.neighbors.Add(a);
   for(int i=0;i<30;i++){a.SpringBody(.025,1+i*.025);b.SpringBody(.025,1+i*.025);}
   Verify(a.PressedTogether(),"contact spring");
   b.point=new Point(202,80);for(int i=0;i<48;i++)a.SpringBody(.025,2+i*.025);
   Verify(!a.PressedTogether(),"release spring");
   w.Inspect(a);Application.DoEvents();
   for(int j=0;j<w.tabs.TabPages.Count;j++){
    w.tabs.SelectedIndex=j;w.RefreshReport();Application.DoEvents();
    Verify(w.tabs.SelectedTab.Controls[0].Text.Length>0,"book page "+j);
   }
   w.tabs.SelectedIndex=8;Application.DoEvents();w.viewer.Refresh();
   Verify(w.tabs.GetTabRect(9).Width>TextRenderer.MeasureText("鼠标研究",w.viewer.Font).Width,"tabs fit DPI");
   using(var shot=new Bitmap(w.viewer.Width,w.viewer.Height)){
    using(var g=Graphics.FromImage(shot)){
     var dc=g.GetHdc();try{PrintWindow(w.viewer.Handle,dc,2);}finally{g.ReleaseHdc(dc);}
    }
    shot.Save("work/Book.png");
   }
   w.viewer.Close();
  }finally{w.ExitThreadCore();}
 }
}
