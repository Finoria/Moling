using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using P=System.IntPtr;

// Sprites stay in the native window stack. The compositor, not a timer or a
// collection of sampled points, clips them against each moving window.
partial class Sprite {
 const int Prev=3,NoActivate=0x10,NoOwner=0x200,KeepBounds=3;
 [DllImport("user32.dll")]static extern P GetWindow(P hwnd,int cmd);
 [DllImport("user32.dll")]static extern bool IsWindow(P hwnd);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(P hwnd);
 [DllImport("user32.dll")]static extern bool IsIconic(P hwnd);
 [DllImport("user32.dll")]static extern bool GetWindowRect(P h,out Rectangle r);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern P FindWindowEx(P parent,P after,string name,string title);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(P h,int attr,out Rectangle r,int size);
 static readonly List<Sprite> layers=new List<Sprite>();
 static P shell,lastBase;
 static double nextRepair;
 static Rectangle cover;
 static bool full;
 P under,host;
 int level;
 bool arranging,attached;
 Point shown;
 public bool Exposed{get;private set;}
 static P DesktopBase(){
  if(GroundBrush.input!=P.Zero&&IsWindow(GroundBrush.input))return GroundBrush.input;
  if(shell!=P.Zero&&IsWindow(shell))return shell;
  P root=FindWindowEx(P.Zero,P.Zero,"Progman",null);
  if(root!=P.Zero&&FindWindowEx(root,P.Zero,"SHELLDLL_DefView",null)!=P.Zero)return shell=root;
  P worker=P.Zero;
  for(int i=0;i<128;i++){
   worker=FindWindowEx(P.Zero,worker,"WorkerW",null);
   if(worker==P.Zero)break;
   if(FindWindowEx(worker,P.Zero,"SHELLDLL_DefView",null)!=P.Zero)return shell=worker;
  }
  return root;
 }
 static int Rank(Pet pet){
  if(pet.groundImage!=null)return 0;
  if(pet.lake)return pet.smallLot?12:10;
  if(pet.mind!=null)return 30;
  return 20;
 }
 public static void Frame(double t,P front){
  // Bounds are only a power-saving hint. A hidden pixel never removes its
  // neighbours, and uncovering a window doesn't require a new paint.
  cover=Rectangle.Empty;full=false;
  if(shell==P.Zero&&t>=nextRepair)DesktopBase();
  Rectangle r;
  if(front!=P.Zero&&front!=shell&&front!=GroundBrush.input&&IsWindowVisible(front)&&!IsIconic(front)&&
     (GetWindowLong(front,-20)&0x80020)==0&&
     (DwmGetWindowAttribute(front,9,out r,16)==0||GetWindowRect(front,out r))){
   cover=Rectangle.FromLTRB(r.Left,r.Top,r.Width,r.Height);
   if(cover.Width>0&&cover.Height>0){
    full=cover.Contains(Screen.PrimaryScreen.WorkingArea);
    if(full&&ClearAt(new Point(cover.Left+cover.Width/2,cover.Top+cover.Height/2))){
     cover=Rectangle.Empty;full=false;
    }else if(!full)cover.Inflate(-10,-10);
   }
  }
  if(t<nextRepair&&nextRepair-t<1&&GroundBrush.input==lastBase)return;
  nextRepair=t+.8;lastBase=GroundBrush.input;
  if(shell!=P.Zero&&FindWindowEx(shell,P.Zero,"SHELLDLL_DefView",null)==P.Zero)shell=P.Zero;
  P anchor=DesktopBase();
  foreach(var s in layers){
   if(s.host!=P.Zero||!s.Visible||!s.IsHandleCreated)continue;
   s.under=anchor;s.Align();anchor=s.Handle;
  }
 }
 static bool Covered(Point p,bool wide){
  if(full)return true;
  return !cover.IsEmpty&&(wide?cover.Contains(new Rectangle(p.X-112,p.Y-64,224,128)):
    cover.Contains(new Rectangle(p.X-40,p.Y-40,80,80)));
 }
 // Foreground windows can be promoted independently of us. Insert just
 // above the matching desktop/host and never change anyone else's order.
 P Insertion(){
  if(under==P.Zero||!IsWindow(under))return new P(1);
  P prev=GetWindow(under,Prev);
  if(prev==Handle)return prev;
  if(!TopMost&&prev!=P.Zero&&(GetWindowLong(prev,-20)&8)!=0)return P.Zero;
  return prev;
 }
 void Align(){
  P prev=Insertion();
  if(prev!=Handle)SetWindowPos(Handle,prev,0,0,0,0,KeepBounds|NoActivate|NoOwner);
 }
 void Showing(P pos){
  if(!arranging||pos==P.Zero)return;
  P target=Insertion();int f=2*P.Size+16;
  int flags=Marshal.ReadInt32(pos,f);
  if(target==Handle)flags|=4;
  else{Marshal.WriteIntPtr(pos,P.Size,target);flags&=~4;}
  Marshal.WriteInt32(pos,f,flags|NoActivate|NoOwner);
 }
 void ForgetLayer(){
  if(!attached)return;
  int i=layers.IndexOf(this);
  if(i>=0){
   layers.RemoveAt(i);
   for(int j=i;j<layers.Count;j++)if(layers[j].host==host){layers[j].under=under;break;}
  }
  if(host!=P.Zero)Untrack();
  attached=false;under=host=P.Zero;Exposed=false;
 }
 protected override void OnVisibleChanged(EventArgs e){
  if(!Visible)ForgetLayer();
  base.OnVisibleChanged(e);
 }
 protected override void OnHandleDestroyed(EventArgs e){
  ForgetLayer();base.OnHandleDestroyed(e);
 }
 void JoinLayer(P owner,int rank,bool held){
  if(held){
   ForgetLayer();if(!TopMost)TopMost=true;return;
  }
  if(attached&&host==owner&&level>=rank){
   if(host!=P.Zero){
    bool pinned=(GetWindowLong(host,-20)&8)!=0;
    if(pinned!=TopMost)TopMost=pinned;
    Align();
   }
   return;
  }
  ForgetLayer();
  host=owner;level=rank;
  bool top=host!=P.Zero&&(GetWindowLong(host,-20)&8)!=0;
  if(TopMost!=top)TopMost=top;
  under=owner==P.Zero?DesktopBase():owner;
  int i=0;
  for(;i<layers.Count&&layers[i].level<=rank;i++)if(layers[i].host==owner)under=layers[i].Handle;
  for(int j=i;j<layers.Count;j++)if(layers[j].host==owner){layers[j].under=Handle;break;}
  layers.Insert(i,this);attached=true;
  if(host!=P.Zero)Track();
  if(Visible)Align();
 }
 public void RaisePet(){
  if(!Visible)return;
  if(attached){JoinLayer(host,40,false);return;}
  SetWindowPos(Handle,new P(-1),0,0,0,0,KeepBounds|NoActivate|NoOwner);
 }
 void ShowLayer(){
  arranging=attached;
  try{Show();}finally{arranging=false;}
  if(attached)Align();
 }
 void MoveSurface(Point center){
  if(center==shown)return;
  int w=surface.Width,h=surface.Height;
  if(SetWindowPos(Handle,P.Zero,center.X-w/2,center.Y-h/2,0,0,1|4|NoActivate|NoOwner))shown=center;
 }
 // LOCATIONCHANGE is scoped to threads that currently host a perch,
 // a folder bottle or an island. No input events or injected code.
 const uint LocationChange=0x800b;
 delegate void WindowEvent(P hook,uint kind,P window,int obj,int child,uint thread,uint stamp);
 [DllImport("user32.dll")]static extern P SetWinEventHook(uint a,uint b,P module,WindowEvent callback,uint pid,uint tid,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(P hook);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(P hwnd,out uint pid);
 static readonly WindowEvent moved=OnHostMove;
 sealed class Watch {public P hook;public int refs;}
 static readonly Dictionary<P,Watch> watches=new Dictionary<P,Watch>();
 Rectangle located;
 bool trackRight,trackBottom;
 void Track(){
  Watch w;
  if(!watches.TryGetValue(host,out w)){
   uint pid,tid=GetWindowThreadProcessId(host,out pid);w=new Watch();
   if(tid!=0&&pid!=0)w.hook=SetWinEventHook(LocationChange,LocationChange,P.Zero,moved,pid,tid,0);
   watches[host]=w;
  }
  w.refs++;
 }
 void Untrack(){
  Watch w;
  if(watches.TryGetValue(host,out w)&&--w.refs==0){
   watches.Remove(host);
   if(w.hook!=P.Zero)UnhookWinEvent(w.hook);
  }
 }
 void RememberHost(Pet pet){
  if(host==P.Zero||!GetWindowRect(host,out located))return;
  // Native RECT carries the right/bottom coordinates in Width/Height.
  trackRight=pet.particle==6||pet.point.X>(located.X+located.Width)/2;
  trackBottom=pet.particle==6;
 }
 static void OnHostMove(P hook,uint kind,P window,int obj,int child,uint thread,uint stamp){
  if(obj!=0||child!=0||window==P.Zero)return;
  Watch w;Rectangle rect;
  if(!watches.TryGetValue(window,out w)||w.hook!=hook||!GetWindowRect(window,out rect))return;
  bool gone=IsIconic(window)||!IsWindowVisible(window);
  for(int j=layers.Count-1;j>=0;j--){
   Sprite s=layers[j];if(s.host!=window||!s.Visible||s.surface==null)continue;
   if(gone){s.Hide();continue;}
   Rectangle from=s.located;if(from==rect||from.IsEmpty)continue;
   int dx=s.trackRight?rect.Width-from.Width:rect.Left-from.Left;
   int dy=s.trackBottom?rect.Height-from.Height:rect.Top-from.Top;
   s.located=rect;
   Point center=s.shown;center.Offset(dx,dy);s.MoveSurface(center);
  }
 }
}
