using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;

class Meadow {
 public int w,h;
 public byte[] cells;
 public static readonly string[] names={"橡皮","水池","墨果","胡萝卜","小麦","番茄","南瓜"};
 public static readonly Color[] palette={Color.Transparent,Color.Turquoise,Color.MediumPurple,Color.Orange,Color.Gold,Color.Tomato,Color.DarkOrange};
 public Meadow(int width,int height){w=(width+1)/2;h=(height+1)/2;cells=new byte[w*h];}
 public byte At(int x,int y){return x<0||y<0||x/2>=w||y/2>=h?(byte)0:cells[x/2+y/2*w];}
 public void Stamp(Point p,int r,byte value){
  for(int y=Math.Max(0,(p.Y-r)/2);y<=Math.Min(h-1,(p.Y+r)/2);y++)
  for(int x=Math.Max(0,(p.X-r)/2);x<=Math.Min(w-1,(p.X+r)/2);x++){
   int a=x*2-p.X,b=y*2-p.Y;if(a*a+b*b<=r*r)cells[y*w+x]=value;
  }
 }
 public void Import(Pet p,byte v){
  if(p.point.IsEmpty)return;
  using(var path=p.Border())for(int y=-58;y<=58;y+=2)for(int x=-106;x<=106;x+=2){
   int u=p.point.X+x,b=p.point.Y+y;if(u>=0&&b>=0&&u<w*2&&b<h*2&&path.IsVisible(x,y))cells[b/2*w+u/2]=v;
  }
 }
 public string Pack(){
  using(var m=new MemoryStream()){
   using(var z=new DeflateStream(m,CompressionMode.Compress,true))using(var b=new BinaryWriter(z)){b.Write(w);b.Write(h);b.Write(cells);}
   return Convert.ToBase64String(m.ToArray());}
 }
 public void Load(string text){
  using(var m=new MemoryStream(Convert.FromBase64String(text)))using(var z=new DeflateStream(m,CompressionMode.Decompress))using(var b=new BinaryReader(z)){
   int cols=b.ReadInt32(),rows=b.ReadInt32();
   if(cols<1||cols>32768||rows<1||rows>32768)throw new IOException();
   for(int j=0;j<Math.Min(rows,h);j++){var a=b.ReadBytes(cols);Array.Copy(a,0,cells,j*w,Math.Min(cols,w));}
  }
 }
}
// Sits just in front of Explorer's desktop, below normal application windows.
class BrushWindow:Form {
 protected override CreateParams CreateParams{get{var a=base.CreateParams;a.ExStyle|=0x80;return a;}}
 public BrushWindow(){MinimizeBox=false;MaximizeBox=false;}
 protected override void OnResize(EventArgs e){
  base.OnResize(e);
  if(WindowState==FormWindowState.Minimized&&IsHandleCreated&&!Disposing)
   BeginInvoke((Action)(()=>{if(!IsDisposed&&Visible&&WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;}));
 }
}
class DeskInput:BrushWindow {
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int cmd);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,int flags);
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override void WndProc(ref Message m){if(m.Msg==33){m.Result=new IntPtr(3);return;}base.WndProc(ref m);}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);public string trace="";public bool placed; public DeskInput(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
  Bounds=Screen.PrimaryScreen.WorkingArea;Opacity=.004;Cursor=Cursors.Cross;
 }
 public void Place(){
  for(var h=GetWindow(Handle,0);h!=IntPtr.Zero;h=GetWindow(h,2)){
   if(FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null)==IntPtr.Zero)continue;
   var prev=GetWindow(h,3);trace+="found";if(prev!=Handle)SetWindowPos(Handle,prev,0,0,0,0,19);var next=GetWindow(Handle,2);while(next!=IntPtr.Zero&&next!=h&&!IsWindowVisible(next))next=GetWindow(next,2);placed=next==h;trace+=Handle+" after "+prev+" expected next "+h+" actual "+GetWindow(Handle,2)+" prev after "+GetWindow(h,3);return;
  }
  SetWindowPos(Handle,new IntPtr(1),0,0,0,0,19);
 }
}
class GroundBrush:BrushWindow {
 public static IntPtr input,bar;
 readonly DeskInput pad=new DeskInput();
 public readonly Meadow map;
 public int radius=36;
 byte tool,seed=2;
 Point last,grab;
 bool drawing,erase,dragging;
 readonly List<byte[]> undo=new List<byte[]>();
 readonly Action accept;
 public Action<Rectangle,bool> preview;
 public string TraceOrder{get{return pad.trace;}}public bool InputReady{get{return pad.placed;}}
 public GroundBrush(Meadow m,byte type,Action save){
  map=m;tool=type;accept=save;
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ClientSize=new Size(318,92);
  Location=new Point((Screen.PrimaryScreen.WorkingArea.Width-Width)/2,34);
  TopMost=true;ShowInTaskbar=false;DoubleBuffered=true;KeyPreview=true;
  BackColor=Color.FromArgb(249,251,241);Font=new Font("Microsoft YaHei UI",12,GraphicsUnit.Pixel);
  pad.MouseDown+=(s,e)=>BeginStroke(e.Location,e.Button==MouseButtons.Right);
  pad.MouseMove+=(s,e)=>{if(drawing)Stroke(e.Location,false);};
  pad.MouseUp+=(s,e)=>{if(drawing){Stroke(e.Location,true);drawing=false;pad.Capture=false;}};
  pad.MouseWheel+=(s,e)=>ResizeTip(Math.Sign(e.Delta));
 }
 public void Open(){
  Show();bar=Handle;input=pad.Handle;
  if(!pad.Visible)pad.Show();
  pad.Place();Activate();
 }
 public void BeginStroke(Point at,bool clear){
  undo.Add((byte[])map.cells.Clone());if(undo.Count>8)undo.RemoveAt(0);
  drawing=true;erase=clear;last=at;if(pad.Visible)pad.Capture=true;Stroke(at,false);
 }
 public void Stroke(Point to,bool end){
  var box=Rectangle.FromLTRB(Math.Min(last.X,to.X),Math.Min(last.Y,to.Y),Math.Max(last.X,to.X)+1,Math.Max(last.Y,to.Y)+1);
  box.Inflate(radius+10,radius+10);
  int n=1+Math.Max(box.Width,box.Height)/Math.Max(2,radius/2);
  for(int j=1;j<=n;j++)map.Stamp(new Point(last.X+(to.X-last.X)*j/n,last.Y+(to.Y-last.Y)*j/n),radius,erase?(byte)0:tool);
  last=to;if(preview!=null)preview(box,end);
 }
 public void Undo(){if(undo.Count==0)return;map.cells=undo.Last();undo.RemoveAt(undo.Count-1);if(preview!=null)preview(Rectangle.Empty,true);}
 void ResizeTip(int by){radius=Math.Max(6,Math.Min(140,radius+6*by));Invalidate();}
 void SelectTip(byte value){tool=value;if(tool>1)seed=tool;Invalidate();}
 void Finish(){accept();Close();}
 protected override void OnMouseDown(MouseEventArgs e){
  int x=e.X,y=e.Y;
  if(y<25){if(x>290)Close();else{dragging=true;grab=e.Location;Capture=true;}return;}
  if(y<59){
   if(x<65)SelectTip(1);
   else if(x<134)SelectTip(seed);
   else if(x<191)SelectTip(0);
   else if(x<247)Undo();else Finish();
  }else if(x<37)ResizeTip(-1);else if(x<112)ResizeTip(1);else SelectTip((byte)(2+Math.Min(4,(x-112)/40)));
 }
 protected override void OnMouseMove(MouseEventArgs e){
  if(dragging){var b=Screen.PrimaryScreen.WorkingArea;Location=new Point(Math.Max(0,Math.Min(b.Right-Width,Left+e.X-grab.X)),Math.Max(0,Math.Min(b.Bottom-Height,Top+e.Y-grab.Y)));}
 }
 protected override void OnMouseUp(MouseEventArgs e){dragging=false;Capture=false;}
 protected override void OnMouseWheel(MouseEventArgs e){ResizeTip(Math.Sign(e.Delta));}
 protected override void OnKeyDown(KeyEventArgs e){
  if(e.KeyCode==Keys.Escape)Close();else if(e.KeyCode==Keys.Enter)Finish();
  else if(e.Control&&e.KeyCode==Keys.Z)Undo();
  else if(e.KeyCode>=Keys.D0&&e.KeyCode<=Keys.D6)SelectTip((byte)(e.KeyValue-48));
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  var green=Color.FromArgb(32,86,79);var ink=Color.FromArgb(35,56,55);
  using(var b=new SolidBrush(green))g.FillRectangle(b,0,0,Width,25);
  TextRenderer.DrawText(g,"⠿  地形画笔     左键画   右键擦   滚轮调大小",Font,new Point(5,4),Color.White);
  TextRenderer.DrawText(g,"×",Font,new Point(294,3),Color.White);
  int[] xs={5,65,134,191,247,316};string[] labels={"水池","田地","橡皮","撤销","完成"};
  for(int j=0;j<5;j++){
   var rect=new Rectangle(xs[j],29,xs[j+1]-4-xs[j],27);
   bool active=j==0&&tool==1||j==1&&tool>1||j==2&&tool==0;
   using(var b=new SolidBrush(j==4?green:active?Color.FromArgb(159,227,212):Color.FromArgb(230,237,226)))g.FillRectangle(b,rect);
   TextRenderer.DrawText(g,labels[j],Font,rect,j==4?Color.White:ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
  }

  g.FillRectangle(Brushes.Honeydew,6,61,26,26);g.FillRectangle(Brushes.Honeydew,79,61,26,26);
  TextRenderer.DrawText(g,"−",Font,new Point(10,65),ink);
  TextRenderer.DrawText(g,"+",Font,new Point(83,65),ink);
  TextRenderer.DrawText(g,radius+" px",Font,new Rectangle(30,60,52,28),ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  using(var small=new Font(Font.FontFamily,11,GraphicsUnit.Pixel))for(int j=2;j<=6;j++){
   int x=112+(j-2)*40;if(j==tool)g.FillRectangle(Brushes.PaleTurquoise,x,60,40,29);
   using(var b=new SolidBrush(Meadow.palette[j]))g.FillEllipse(b,x+16,62,8,8);
   TextRenderer.DrawText(g,Meadow.names[j],small,new Rectangle(x,70,40,17),ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  }
 }
 protected override void Dispose(bool disposing){if(disposing){input=bar=IntPtr.Zero;pad.Dispose();}base.Dispose(disposing);}
}

partial class Pet {public Point plotGoal;public Bitmap groundImage;public int groundKinds=-1;}
partial class World {
 Meadow land;GroundBrush brush;
 List<Pet> terrain=new List<Pet>();
 List<Point>[] spots={new List<Point>(),new List<Point>()};
 static readonly string[] crops=Meadow.names;
 void InitGround(){
  var screen=Screen.PrimaryScreen.WorkingArea;land=new Meadow(screen.Right,screen.Bottom);
  if(string.IsNullOrEmpty(city.land)){
   city.grow[2]=ponds[2].growth;city.grow[3]=ponds[3].growth;
   for(int i=0;i<4;i++)land.Import(ponds[i],(byte)(i<2?1:i));
   foreach(var b in city.plots.Where(b=>b.kind<=Craft.Field).ToArray()){
    var z=new Patch(b);land.Import(z.tile,(byte)(b.kind==Craft.Pond?1:2));z.tile.win.Dispose();city.plots.Remove(b);}
  }else land.Load(city.land);
  Rebuild();
  if(pendingBrush.HasValue){var tip=pendingBrush.Value;pendingBrush=null;OpenBrush(tip);}
 }
 void OpenBrush(byte tool){
  EndPick();
  if(hidden){hidden=false;if(hide!=null)hide.Text="隐藏";}
  if(land==null){pendingBrush=tool;return;}
  try{
   if(brush!=null&&!brush.IsDisposed){brush.Open();return;}
  var copy=new Meadow(land.w*2,land.h*2);copy.cells=(byte[])land.cells.Clone();
  bool applied=false;
  brush=new GroundBrush(copy,tool,()=>{applied=true;CommitLand(copy);});
  brush.preview=PreviewGround;
  brush.FormClosed+=(sender,e)=>{if(!applied&&!closing)Rebuild();};
  brush.Open();
  }catch(Exception ex){
   Program.LogError("OpenBrush",ex);
   if(brush!=null)brush.Dispose();
   brush=null;
   if(testing)throw;
   tray.ShowBalloonTip(3000,"画笔未能打开","请重新打开画笔。已记录错误，原地形保留。",ToolTipIcon.Warning);
  }
 }
 byte? pendingBrush;
 readonly HashSet<Point> edited=new HashSet<Point>();
 bool Editing{get{return brush!=null&&!brush.IsDisposed&&brush.Visible;}}
 void PreviewGround(Rectangle rect,bool end){
  if(rect.IsEmpty){foreach(var a in terrain)edited.Add(Offset(a.point,-112,-64));}
  else for(int y=Math.Max(0,rect.Top/128)*128;y<Math.Min(land.h*2,rect.Bottom);y+=128)
   for(int x=Math.Max(0,rect.Left/224)*224;x<Math.Min(land.w*2,rect.Right);x+=224)edited.Add(new Point(x,y));
  foreach(var pt in edited){
   var origin=pt;var center=Offset(pt,112,64);var tile=terrain.Find(a=>a.point==center);
   if(tile==null){tile=new Pet{lake=true,point=center,groundImage=new Bitmap(224,128)};terrain.Add(tile);}
   if(!end&&!rect.IntersectsWith(new Rectangle(pt,new Size(224,128))))continue;
   if(end){
    tile.groundImage.Dispose();tile.groundImage=Bake(origin,brush.map);
    tile.paint=(g,t)=>tile.groundKinds=PaintPatch(g,t,origin,tile.groundImage,brush.map);
   }else{
    using(var g=Graphics.FromImage(tile.groundImage)){
     g.CompositingMode=CompositingMode.SourceCopy;
     var bounds=Rectangle.Intersect(rect,new Rectangle(pt,new Size(224,128)));
     for(int y=bounds.Top&~1;y<bounds.Bottom;y+=2)for(int x=bounds.Left&~1;x<bounds.Right;){
      int v=brush.map.At(x,y)%10,left=x;x+=2;
      while(x<bounds.Right&&brush.map.At(x,y)%10==v)x+=2;
      using(var b=new SolidBrush(Meadow.palette[v]))g.FillRectangle(b,left-pt.X,y-pt.Y,x-left,2);
     }
    }
    tile.paint=(g,t)=>g.DrawImageUnscaled(tile.groundImage,-112,-64);
   }
   tile.win.RefreshInk();
  }
  if(end)edited.Clear();
 }
 void CommitLand(Meadow copy){
  for(int i=0;i<copy.cells.Length;i++){
   byte c=copy.cells[i];if(c!=0&&c!=land.cells[i])copy.cells[i]=(byte)(c+10);
  }
  orders.RemoveAll(o=>o.earth);if(work!=null&&work.earth)StopWork();
  land=copy;Rebuild();Save();
 }
 void ClearTiles(){
  foreach(var a in terrain){a.win.Dispose();a.groundImage.Dispose();}terrain.Clear();
 }
 void Rebuild(){
  edited.Clear();ClearTiles();city.land=land.Pack();
  foreach(var l in spots)l.Clear();
  foreach(var p in pets)p.plotGoal=Point.Empty;
  var tiles=new HashSet<Point>();var pendingPlots=new List<Point>[] {new List<Point>(),new List<Point>()};
  for(int i=0;i<land.cells.Length;i++){
   int v=land.cells[i];if(v==0)continue;
   int x=i%land.w*2,y=i/land.w*2;
   tiles.Add(new Point(x/224*224,y/128*128));
   int k=v%10==1?0:1;
   if(v>10)pendingPlots[k].Add(new Point(x,y));
   else if(x>=24&&y>=26&&x<land.w*2-24&&y<land.h*2-26)spots[k].Add(new Point(x,y));
  }
  for(int k=0;k<2;k++){
   var l=spots[k];for(int j=0;j<2;j++)ponds[2*k+j].point=l.Count==0?Point.Empty:l[l.Count*(1+j*2)/4];
   if(pendingPlots[k].Count>0&&!orders.Any(o=>o.earth&&o.kind==(Craft)k)&&!(work!=null&&work.earth&&work.kind==(Craft)k)){
    orders.Insert(0,new WorkOrder{kind=(Craft)k,earth=true,start=pendingPlots[k][pendingPlots[k].Count/2]});}
  }
  foreach(var pt in tiles){
   var origin=pt;
   var a=new Pet{lake=true,point=Offset(pt,112,64),groundImage=Bake(pt)};
   a.paint=(g,t)=>a.groundKinds=PaintPatch(g,t,origin,a.groundImage);terrain.Add(a);
  }
 }
 // Signed distance sampled across the whole world. The margin keeps adjoining windows seamless.
 const int pitch=160,rows=112,pad=24;
 static float[] DistanceBand(int[] kinds,int type){
  var depth=new float[kinds.Length];
  for(int i=0;i<depth.Length;i++)depth[i]=kinds[i]==type?72:0;
  for(int dir=1;dir>=-1;dir-=2)for(int y=1;y<rows-1;y++)for(int x=1;x<pitch-1;x++){
   int i=dir==1?y*pitch+x:depth.Length-1-y*pitch-x;
   if(depth[i]==0)continue;
   int above=i-dir*pitch;
   depth[i]=Math.Min(depth[i],Math.Min(Math.Min(depth[i-dir],depth[above])+2,Math.Min(depth[above-1],depth[above+1])+2.82843f));
  }
  return depth;
 }
 static float[] SmoothBand(float[] a,float[] other,float[] blank){
  var b=new float[a.Length];
  for(int i=0;i<b.Length;i++)b[i]=a[i]-other[i]-blank[i];
  for(int j=0;j<3;j++){
   for(int i=1;i<b.Length-1;i++)a[i]=(b[i-1]+2*b[i]+b[i+1])*.25f;
   for(int i=pitch;i<b.Length-pitch;i++)b[i]=(a[i-pitch]+2*a[i]+a[i+pitch])*.25f;
  }
  return b;
 }
 static double Level(float[] a,int i,double fx,double fy){
  return ((1-fx)*a[i]+fx*a[i+1])*(1-fy)+((1-fx)*a[i+pitch]+fx*a[i+pitch+1])*fy;
 }
 static int Seed(int x,int y){
  unchecked{uint h=(uint)(x*1597334677+y*381201581+571);h=(h^(h>>16))*2246822519u;h=(h^(h>>13))*3266489917u;return (int)((h^(h>>16))&0x7fffffff);}
 }
 static double Sat(double v){return Math.Min(1,Math.Max(0,v));}
 static double Noise(double x,double y){
  int i=(int)Math.Floor(x),j=(int)Math.Floor(y);x-=i;y-=j;x=x*x*(3-2*x);y=y*y*(3-2*y);
  return (((1-x)*(Seed(i,j)&1023)+x*(Seed(i+1,j)&1023))*(1-y)+((1-x)*(Seed(i,j+1)&1023)+x*(Seed(i+1,j+1)&1023))*y)/1023;
 }
 static double RowWave(double x,double y){return 3*Math.Sin(x*.033+y*.008)+2*Math.Sin(x*.013-y*.021);}
 static int Mirror(int x,int period){return Math.Abs(x%(period*2)-period);}
 static Color Tone(Color c,double v){
  return Color.FromArgb((int)Math.Max(0,Math.Min(255,c.R+v)),(int)Math.Max(0,Math.Min(255,c.G+v)),(int)Math.Max(0,Math.Min(255,c.B+v)));
 }
 static int[] waterPaint,earthPaint;
 static int[] Pixels(Bitmap bm){
  var buffer=new int[bm.Width*bm.Height];
  var data=bm.LockBits(new Rectangle(0,0,bm.Width,bm.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  try{System.Runtime.InteropServices.Marshal.Copy(data.Scan0,buffer,0,buffer.Length);}finally{bm.UnlockBits(data);}return buffer;
 }
 Bitmap Bake(Point o,Meadow land=null){
  if(land==null)land=this.land;
  if(waterPaint==null){waterPaint=Pixels(Pet.Spring("Pond"));earthPaint=Pixels(Pet.Spring("Field"));}
  var kinds=new int[pitch*rows];
  for(int i=0;i<kinds.Length;i++){
   int k=land.At(o.X+2*(i%pitch-pad),o.Y+2*(i/pitch-pad))%10;
   kinds[i]=Math.Min(2,k);
  }
  var blank=DistanceBand(kinds,0);var wet=DistanceBand(kinds,1);var dry=DistanceBand(kinds,2);
  var water=SmoothBand((float[])wet.Clone(),dry,blank);var field=SmoothBand(dry,wet,blank);
  var pixels=new int[224*128];
  for(int y=0;y<128;y++)for(int x=0;x<224;x++){
   int u=x+o.X,v=y+o.Y,i=(pad+y/2)*pitch+pad+x/2;
   double fx=.25+.5*(x%2),fy=.25+.5*(y%2);
   double w=Level(water,i,fx,fy),f=Level(field,i,fx,fy);
   double d=Math.Max(w,f);
   if(d< -1.2)continue;
   bool lake=w>=f;
   double broad=Noise(u*.013,v*.021),fleck=Noise(u*.11,v*.16);
   double grain=(Seed(u,v)%100)*.05-2.5;
   double bank=d-6-4*Noise(u*.043,v*.055)-1.3*fleck;
   Color grass=Mix(Color.FromArgb(93,166,89),Color.FromArgb(207,233,107),Sat(.18+.5*broad+.32*fleck+.16*Math.Sin(d*.51)));
   Color c=grass;
   if(bank> -1){
    Color fill;
    if(lake){
     int a=157+Mirror((int)(u*1.25+26*Math.Sin(v*.048)+45*broad),194);
     int b=83+Mirror((int)(v*1.6+13*Math.Sin(u*.047)+35*fleck*.15),91);
     var paint=Color.FromArgb(waterPaint[b*512+a]);
     var deep=Mix(Color.FromArgb(61,198,204),Color.FromArgb(24,140,181),Sat(.11+.55*broad+.32*Noise(u*.022,v*.018)));
     fill=Mix(Color.FromArgb(153,238,206),deep,Sat(bank/32));
     fill=Mix(fill,paint,.24+fleck*.18);
     fill=Tone(fill,Math.Max(0,paint.R-80)*.35-23*Sat(1-bank/3));
    }else{
     double ridge=v-RowWave(u,v);
     int a=100+Mirror((int)(u+17*Math.Cos(v*.04)),300);
     int b=75+Mirror((int)(ridge*1.5),98);
     var paint=Color.FromArgb(earthPaint[b*512+a]);
     var baseSoil=Mix(Color.FromArgb(167,93,58),Color.FromArgb(236,162,96),broad);
     fill=Mix(baseSoil,paint,.32);
     double wave=Math.Cos((ridge-12)*Math.PI/14);
     fill=Tone(fill,17*wave-23*Math.Pow((1-wave)*.5,5)+8*fleck-24*Sat(1-bank/4));
    }
    c=Mix(grass,fill,Sat(bank+.5));
   }
   c=Tone(c,grain+6*fleck-3);
   c=Mix(Color.FromArgb(47,93,84),c,Sat((d-.85)*1.12));
   int k=land.At(u,v);double opacity=k>10?((u+v)%16<6?.72:.39):1;
   int alpha=(int)(255*opacity*Sat(d+.6));
   pixels[y*224+x]=(alpha<<24)|(c.ToArgb()&0xffffff);
  }
  var bitmap=new Bitmap(224,128,PixelFormat.Format32bppArgb);
  var data=bitmap.LockBits(new Rectangle(0,0,224,128),ImageLockMode.WriteOnly,bitmap.PixelFormat);
  try{System.Runtime.InteropServices.Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}finally{bitmap.UnlockBits(data);}
  using(var g=Graphics.FromImage(bitmap)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(-o.X,-o.Y);
   Scatter(g,o,water,field,land);
  }
  return bitmap;
 }
 static void Oval(Graphics g,Color c,float x,float y,float w,float h,float tilt=0){
  using(var brush=new SolidBrush(c)){
   if(tilt==0){g.FillEllipse(brush,x-w/2,y-h/2,w,h);return;}
   var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(tilt);g.FillEllipse(brush,-w/2,-h/2,w,h);g.Restore(state);
  }
 }
 static void Bloom(Graphics g,int x,int y,float s){
  for(int j=0;j<5;j++){double t=j*1.2566;Oval(g,Color.FloralWhite,x+s*2.4f*(float)Math.Cos(t),y+s*2*(float)Math.Sin(t),4*s,3.6f*s);}
  Oval(g,Color.FromArgb(255,196,68),x,y,3.2f*s,2.9f*s);
 }
 static void Lotus(Graphics g,int x,int y,int seed){
  Oval(g,Color.FromArgb(55,17,100,112),x,y+2,21,14);
  using(var b=new SolidBrush(Color.FromArgb(128,194,78)))g.FillPie(b,x-10,y-6,20,13,seed%360,327);
  Oval(g,Color.FromArgb(188,221,85),x+10,y+6,12,7,-20);
  Oval(g,Color.FromArgb(180,255,255,220),x+7,y+5,3,1.6f);
  if(seed%4==0)return;
  for(int j=-2;j<=2;j++)Oval(g,j==0?Color.LightPink:Color.FromArgb(255,176,193),x+j*2.6f,y-4+Math.Abs(j),5,10,j*32);
  Oval(g,Color.LavenderBlush,x-2,y-2,8,4,22);Oval(g,Color.LavenderBlush,x+3,y-2,8,4,-22);
  Oval(g,Color.Gold,x,y-3,5,3);
 }
 void Scatter(Graphics g,Point o,float[] water,float[] field,Meadow land){
  for(int y=(o.Y-40)/10*10;y<o.Y+158;y+=10)for(int x=(o.X-40)/10*10;x<o.X+254;x+=10){
   int s=Seed(x,y),u=x+s%9,v=y+(s>>9)%9;
   if(u<0||v<0)continue;
   int i=(pad+v/2-o.Y/2)*pitch+pad+u/2-o.X/2;
   double d=Math.Max(water[i],field[i]);if(d<3||land.At(u,v)>10)continue;
   if(d<9){
    if(water[i]>0&&s%11==1){
     for(int j=-2;j<=2;j++){
      float h=12+(Seed(x+j,y)%10);
      Oval(g,j%2==0?Color.FromArgb(74,151,81):Color.FromArgb(160,208,73),u+j*2.7f,v-h*.27f,3.6f,h,19*j);
     }
     Oval(g,Color.FromArgb(194,135,66),u-2,v-14,3.4f,8,-12);
    }
    else if(s%7==0){Bloom(g,u,v,.9f);Bloom(g,u+5,v+3,.52f);}
    else if(s%3==0){
     for(int j=-1;j<=1;j++)Oval(g,j==1?Color.FromArgb(89,164,74):Color.FromArgb(191,224,95),u+j*3,v-2,3,8+j*2,j*35);
    }else if(s%5==0){
     Oval(g,Color.FromArgb(165,153,130),u,v,12,7,-15);Oval(g,Color.FromArgb(225,216,193),u-1,v-1,10,6,-14);Oval(g,Color.Bisque,u+7,v+1,5,4);
    }
   }else if(water[i]>14&&water[i]<28&&x%40==0&&y%30==0&&s%3!=0)Lotus(g,u,v,s);
   else if(field[i]>12&&s%3==0)Oval(g,Color.FromArgb(115,255,218,147),u,v,2+s%4,1.8f,-18);
  }
 }

 static void Plant(Graphics g,int k,int stage,int s){
  Oval(g,Color.FromArgb(87,107,44,20),0,2,18,6);
  if(stage==0){Oval(g,Color.Wheat,-2,0,4,2,26);Oval(g,Color.Bisque,2,-1,3,2,-38);return;}
  Oval(g,Color.FromArgb(67,139,64),-4,-4,12,7,31);
  Oval(g,Color.FromArgb(154,205,64),4,-6,12,7,-37);
  if(stage<2)return;
  if(k==4){
   for(int j=-1;j<=1;j++){
    int a=j*5,b=-15+Math.Abs(j)*3;
    g.DrawLine(Pens.OliveDrab,0,0,a,b);
    for(int i=0;i<4;i++)Oval(g,stage==2?Color.YellowGreen:i%2==1?Color.FromArgb(255,196,44):Color.FromArgb(255,228,104),a+(i%2==1?-1.5f:1.5f),b+i*2,3.7f,6,i%2==1?-33:33);
   }return;
  }
  if(stage==2){Bloom(g,0,-6,.83f);return;}
  if(k==3){
   using(var path=new GraphicsPath()){
    path.AddBezier(-6,-6,-5,4,0,7,1,7);path.AddBezier(1,7,12,-9,2,-10,-6,-6);
    g.FillPath(Brushes.DarkOrange,path);
   }
   Oval(g,Color.Orange,-1,-5,10,5);Oval(g,Color.PeachPuff,-3,-4,3,1.5f);
   for(int i=-1;i<=1;i++)Oval(g,i==0?Color.YellowGreen:Color.FromArgb(101,166,51),i*3,-11,4,10,i*42);
  }else if(k==6){
   Oval(g,Color.FromArgb(211,97,22),0,-3,21,14);
   for(int j=-1;j<=1;j++)Oval(g,j==0?Color.FromArgb(255,181,38):Color.FromArgb(250,139,19),j*5,-4,8,13,j*-9);
   Oval(g,Color.OliveDrab,1,-11,3,6,24);Oval(g,Color.Moccasin,-5,-7,3,2);
  }else{
   int count=k==2?3:1;
   for(int j=0;j<count;j++){
    int x=count==1?0:j==0?-4:j==1?4:0,y=count==1?-3:j==2?0:-6,r=count==1?7:5;
    Oval(g,k==2?Color.Indigo:Color.Firebrick,x,y,2*r,2*r);
    Oval(g,k==2?Color.MediumPurple:Color.Tomato,x-1,y-1,1.7f*r,1.55f*r);
    Oval(g,Color.Cornsilk,x-2,y-2,3,2,-22);
   }
   Oval(g,Color.OliveDrab,-2,-10,8,3,24);Oval(g,Color.YellowGreen,3,-10,7,3,-32);
  }
 }
 int PaintPatch(Graphics g,double t,Point o,Bitmap image,Meadow land=null){
  int kinds=0;
  if(land==null)land=this.land;
  g.DrawImageUnscaled(image,-112,-64);
  var layer=g.Save();g.TranslateTransform(-112-o.X,-64-o.Y);
  for(int y=o.Y/28*28-28;y<o.Y+154;y+=28)for(int x=o.X/32*32-32;x<o.X+254;x+=32){
   int s=Seed(x,y),u=x+7+s%15,v=y+13+(int)RowWave(u,y)+(s>>12)%5-2,k=land.At(u,v);
   if(k==0||k>6||land.At(u-12,v)!=k||land.At(u+12,v)!=k||land.At(u,v-14)!=k||land.At(u,v+7)!=k)continue;
   kinds|=1<<k;
   if(k==1){
    double phase=t*1.5+s%31;
    if(s%13==0&&land.At(u-24,v)==1&&land.At(u+24,v)==1&&land.At(u,v+19)==1&&land.At(u,v-24)==1){
     var saved=g.Save();g.TranslateTransform(u+9*(float)Math.Sin(phase*.34),v+4*(float)Math.Cos(phase*.34));
     g.RotateTransform((float)(15*Math.Sin(phase*.6)));
     if(Math.Cos(phase*.34)<0)g.ScaleTransform(-1,1);
     var shade=Color.FromArgb(105,27,108,144);
     Oval(g,shade,0,0,14,5);
     Oval(g,shade,-8,1,7,2.5f,-25);Oval(g,shade,-8,-1,7,2.5f,25);g.Restore(saved);
    }else if(s%4==0){
     float r=4+(float)((t*5+s%13)%11);
     using(var pen=new Pen(Color.FromArgb((int)(140*(15-r)/11),Color.White),1.15f))g.DrawArc(pen,u-r,v-r*.42f,r*2,r*.84f,12,294);
    }else if(s%3!=0){
     float a=u+3*(float)Math.Sin(phase);
     Oval(g,Color.FromArgb((int)(126+100*Math.Sin(phase)),Color.White),a,v,6+s%6,1.7f,-6);
     Oval(g,Color.FromArgb(140,Color.White),a+9,v-2,3,1.6f);
    }
   }else{
    var state=g.Save();g.TranslateTransform(u,v);float z=.81f+.025f*(s%13);g.ScaleTransform(z,z);g.RotateTransform(s%17-8);
    Plant(g,k,(int)(city.grow[k]/15),s);g.Restore(state);
   }
  }g.Restore(layer);return kinds;
 }

 void Farm(Pet p,double t,double dt){
  int k=land.At(p.plotGoal.X,p.plotGoal.Y);if(k<2||k>6)return;
  int before=(int)(city.grow[k]/15);
  Rehearse(p,1,dt);city.grow[k]+=dt*(1+Bonus(p,1));p.activity=new[]{"播种","浇水","照料","采收"}[(int)Math.Min(3,city.grow[k]/15)]+crops[k];
  if(city.grow[k]>=60){city.grow[k]=0;p.harvest++;p.likes[p.slot]++;p.joy=t+9;Remember(p,"收获了"+crops[k]);BringHome(p,0,3,"采收了"+crops[k]);}
  // Dry tiles have no animated content. Refresh when the visible plants
  // change stage (including harvest), not on every water animation tick.
  if(before!=(int)(city.grow[k]/15))
   foreach(var tile in terrain)if((tile.groundKinds&(1<<k))!=0)tile.win.RefreshInk();
 }
}

partial class World {
 void BrushTests(){
  var w=new World(true,8);var m=new Meadow(896,384);
  m.Stamp(new Point(110,130),70,1);m.Stamp(new Point(320,130),70,1);
  for(int x=110;x<=320;x+=12)m.Stamp(new Point(x,130),35,1);
  Verify(m.At(224,130)==1,"join");
  for(int y=0;y<240;y+=8)m.Stamp(new Point(224,y),10,0);
  Verify(m.At(224,130)==0,"erase");m.Stamp(new Point(224,130),44,1);
  for(int k=2;k<=6;k++){m.Stamp(new Point(446+(k-2)*90,130),76,(byte)k);w.city.grow[k]=46;}
  w.land=m;w.Rebuild();var loaded=new Meadow(896,384);loaded.Load(w.city.land);
  Verify(m.cells.SequenceEqual(loaded.cells),"ground save");
  using(var bitmap=new Bitmap(896,256))using(var g=Graphics.FromImage(bitmap)){
   g.Clear(Color.AliceBlue);foreach(var a in w.terrain){g.ResetTransform();g.TranslateTransform(a.point.X,a.point.Y);a.Draw(g,1);}
   bitmap.Save("work/Ground.png");}
  var p=w.pets[0];p.plotGoal=new Point(806,130);w.Farm(p,1,16);Verify(p.harvest==1,"crop");
  for(int j=0;j<500;j++)w.CursorFood(Point.Empty,false,j%2==1,400,j);
  Verify(w.travel<5000,"dust cap");
  for(int j=500;j<=720;j++)w.CursorFood(Point.Empty,false,false,0,j);
  Verify(w.travel>=5000,"dust time");
  var test=new Pulse();for(int i=0;i<500;i++)test.Analyze(i*.01,i%50==0?.32:.002,.6,.05);
  Verify(test.style==1&&test.strength>0,"beat");
  w.audio.enabled=true;w.audio.style=test.style;w.audio.strength=test.strength;
  var dancer=w.pets[1];dancer.mode=1;dancer.ink=Pet.Colors[0];w.Music(dancer,5,.035);
  Verify(dancer.hop>1&&dancer.ink!=Pet.Colors[0],"dance response");
  var draft=new Meadow(896,384);draft.Load(w.city.land);draft.Stamp(new Point(120,285),30,1);
  w.CommitLand(draft);Verify(w.orders.Any(o=>o.earth)&&w.land.At(120,285)==11,"queued brush");
  foreach(var a in w.pets){a.placed=true;a.px=120;a.py=285;a.point=new Point(120,285);a.mode=1;a.job=0;}
  for(int j=1;j<380;j++)w.Crew(j*.04,.04,Point.Empty,false);
  Verify(w.land.At(120,285)==1,"brush built");
  using(var editor=new GroundBrush(w.land,2,()=>{}))using(var pic=new Bitmap(editor.Width,editor.Height))editor.DrawToBitmap(pic,editor.ClientRectangle);
  w.land=new Meadow(1000,384);w.city.grow[6]=46;
  for(int x=110;x<415;x+=4)w.land.Stamp(new Point(x,166+(int)(33*Math.Sin(x*.018))),80+(int)(21*Math.Cos(x*.026)),1);
  for(int x=592;x<902;x+=3)w.land.Stamp(new Point(x,174+(int)(15*Math.Sin(x*.028))),94,(byte)Math.Min(6,2+(x-590)/63));
  w.Rebuild();
  using(var view=new Bitmap(1000,340))using(var g=Graphics.FromImage(view)){
   g.Clear(Color.FromArgb(234,244,241));foreach(var a in w.terrain){g.ResetTransform();g.TranslateTransform(a.point.X,a.point.Y);a.Draw(g,1.7);}
   view.Save("work/SpringGround.png");}
  w.ExitThreadCore();File.AppendAllText("work/test.txt"," join erase reload crops dust-cap pulse");
 }
}
