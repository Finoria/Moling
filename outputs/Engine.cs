using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Threading;
using W=System.Windows;
using M=System.Windows.Media;
using P=System.IntPtr;

partial class Pet { public double nextPaint; }

partial class Sprite {
 [DllImport("gdi32.dll",SetLastError=true)]
 static extern P CreateDIBSection(P dc, int[] header,uint usage,out P bits,P section,uint offset);
 Bitmap surface;
 Graphics canvas;

 void ReleaseCanvas(){
  if(canvas!=null)canvas.Dispose();canvas=null;
  if(surface!=null)surface.Dispose();surface=null;
  if(dc!=P.Zero){
   if(hb!=P.Zero){SelectObject(dc,old);DeleteObject(hb);hb=P.Zero;}
   DeleteDC(dc);dc=P.Zero;
  }
 }
 void Canvas(bool wide){
  int width=wide?224:80,height=wide?128:80;
  if(surface!=null&&surface.Width==width)return;
  ReleaseCanvas();dc=CreateCompatibleDC(P.Zero);
  P bits;
  hb=CreateDIBSection(dc,new[]{40,width,-height,(32<<16)|1,0,0,0,0,0,0},0,out bits,P.Zero,0);
  if(hb==P.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
  old=SelectObject(dc,hb);
  surface=new Bitmap(width,height,width*4,System.Drawing.Imaging.PixelFormat.Format32bppPArgb,bits);
  canvas=Graphics.FromImage(surface);
 }
}

partial class World {
 bool protectSave,recovered;
 // The v5 envelope carries the v4 payload including the extensible Society data.
 // Never rotate an unreadable primary into the good backup.
 void WriteSafe(byte[] payload){
  using(var output=new BinaryWriter(File.Create(savePath+".tmp"))){
   output.Write(6105);output.Write(payload.Length);
   using(var hash=System.Security.Cryptography.SHA256.Create())output.Write(hash.ComputeHash(payload));
   output.Write(payload);output.Flush();((FileStream)output.BaseStream).Flush(true);
  }
  if(File.Exists(savePath))File.Replace(savePath+".tmp",savePath,recovered?savePath+".damaged":savePath+".bak");
  else File.Move(savePath+".tmp",savePath);
  recovered=false;
 }
 static byte[] ReadPayload(string path){
  if(new FileInfo(path).Length>64000000)throw new InvalidDataException();
  byte[] bytes=File.ReadAllBytes(path);
  if(bytes.Length<4)throw new InvalidDataException();
  if(BitConverter.ToInt32(bytes,0)!=6105)return bytes;
  if(bytes.Length<40||BitConverter.ToInt32(bytes,4)!=bytes.Length-40)throw new InvalidDataException();
  using(var hash=System.Security.Cryptography.SHA256.Create()){
   if(!hash.ComputeHash(bytes,40,bytes.Length-40).SequenceEqual(bytes.Skip(8).Take(32)))throw new InvalidDataException("checksum");
  }
  var data=new byte[bytes.Length-40];Buffer.BlockCopy(bytes,40,data,0,data.Length);return data;
 }
 void LoadLife(){
  string dir=Path.GetDirectoryName(savePath);
  var files=new List<string>{savePath,savePath+".bak",savePath+".tmp"};
  if(!files.Any(File.Exists)&&Path.GetFileName(savePath)=="life-v4.dat")
   for(int i=3;i>=1;i--)files.Add(Path.Combine(dir,"life-v"+i+".dat"));
  foreach(string file in files){
   if(!File.Exists(file))continue;
   try{
    var bytes=ReadPayload(file);
    // Decode in isolation first so a truncated older file never leaks half a family.
    var probe=new World(true,9);
    try{probe.RestoreLife(bytes);}
    finally{probe.ExitThreadCore();}
    RestoreLife(bytes);recovered=file==savePath+".bak"||file==savePath+".tmp";protectSave=false;return;
   }catch(Exception ex){
    protectSave=true;
    if(!testing)Program.LogError("load",ex);
   }
  }
 }
 sealed class Snapshot {
  public struct Dot { public short x,y;public byte variant; }
  public Dot[] people;public int n,sleeping,food,records;
  public double time;
  public string headline;
  public Snapshot(World w){
   people=new Dot[w.pets.Length];time=w.storySecond;records=w.city.serial;
   foreach(var p in w.pets){
    if(w.indoors.Contains(p)){sleeping++;continue;}
    people[n++]=new Dot{x=(short)p.point.X,y=(short)p.point.Y,variant=(byte)(p.King?3:p.busy?2:p.mind.clan)};
   }
   food=w.city.stores.Sum(s=>s.Total());
   var last=w.city.facts.LastOrDefault();headline=last==null?"等大家散开，看看谁先找到食物":w.pets[last.who].Nick+"  "+last.text;
  }
 }
 public static void Stress(){
  var report=new List<string>();
  foreach(int size in new[]{100,500,1000}){
   var w=NewStory(size);var watch=new Stopwatch();var ms=new List<double>();
   try{
    for(int i=0;i<1550;i++){
     watch.Restart();w.StoryStep(.04,absent);var snap=new Snapshot(w);watch.Stop();
     if(i>=50)ms.Add(watch.Elapsed.TotalMilliseconds);
     Verify(snap.n+snap.sleeping==size&&w.city.stores.All(b=>b.Balanced()),"resident/food conservation");
    }
    ms.Sort();Verify(w.pets.All(p=>!Double.IsNaN(p.px))&&w.city.facts.Count<=512,"bounded crowd");
    report.Add(string.Format("{0} 只   1500 步   模拟及快照平均 {1:F2} ms   P95 {2:F2} ms   最大 {3:F2} ms   事件 {4}",size,ms.Average(),ms[1425],ms.Last(),w.city.serial));
   }finally{w.ExitThreadCore();}
  }
  File.WriteAllLines("work/stress.txt",report.Concat(new[]{"PASS"}));
 }
 public static void CrowdMode(bool verify){
  var view=new CrowdView(verify);
  new W.Application().Run(view);
 }
 sealed class CrowdView:W.Window {
  volatile bool quit,frozen;
  volatile int rate=1;
  volatile Snapshot current;
  volatile M.Imaging.BitmapSource background;
  volatile string problem;
  readonly Thread run;
  readonly System.Windows.Threading.DispatcherTimer pulse=new System.Windows.Threading.DispatcherTimer();
  readonly List<Snapshot> tape=new List<Snapshot>();
  readonly CrowdPaper paper=new CrowdPaper();
  int cursor=-1;
  readonly bool verify;
  Stopwatch age=Stopwatch.StartNew();
  int painted;
  public CrowdView(bool diagnostic){
   verify=diagnostic;Width=Math.Min(1180,W.SystemParameters.WorkArea.Width-46);Height=Math.Min(870,W.SystemParameters.WorkArea.Height-56);MinWidth=620;MinHeight=490;
   Title="墨灵   /   千灵原野     独立模拟";WindowStartupLocation=W.WindowStartupLocation.CenterScreen;
   Background=M.Brushes.FloralWhite;Content=paper;
   using(var stream=new MemoryStream()){Program.Badge.Save(stream);stream.Position=0;Icon=M.Imaging.BitmapFrame.Create(stream,M.Imaging.BitmapCreateOptions.None,M.Imaging.BitmapCacheOption.OnLoad);}
   KeyDown+=(s,e)=>{
    if(e.Key==W.Input.Key.Space){frozen=!frozen;cursor=-1;}
    if(e.Key==W.Input.Key.D1)rate=1;if(e.Key==W.Input.Key.D2)rate=2;if(e.Key==W.Input.Key.D4)rate=4;
    if(e.Key==W.Input.Key.Left||e.Key==W.Input.Key.Right){
     frozen=true;cursor=Math.Max(0,Math.Min(tape.Count-1,(cursor<0?tape.Count-1:cursor)+(e.Key==W.Input.Key.Left?-10:10)));
    }
   };
   run=new Thread(Simulate){IsBackground=true};run.SetApartmentState(ApartmentState.STA);
   pulse.Interval=TimeSpan.FromMilliseconds(16);pulse.Tick+=RefreshScene;
   Loaded+=(s,e)=>{run.Start();pulse.Start();};
   Closed+=(s,e)=>{quit=true;pulse.Stop();run.Join(1500);};
  }
  void Simulate(){
   try{
    var w=NewStory(1000);
    try{
     // Bake static scenery once on the simulation STA. Only a frozen bitmap
     // crosses to the WPF dispatcher, never a Form or a mutable resident.
     using(var garden=new Daybook(w))using(var stream=new MemoryStream()){
      garden.BakeLandscape(stream);stream.Position=0;
      var source=M.Imaging.BitmapFrame.Create(stream,M.Imaging.BitmapCreateOptions.PreservePixelFormat,M.Imaging.BitmapCacheOption.OnLoad);
      source.Freeze();background=source;
     }
     var sw=Stopwatch.StartNew();double target=0;
     while(!quit){
      double now=sw.Elapsed.TotalSeconds;
      if(frozen){target=now;Thread.Sleep(30);continue;}
      if(now<target){Thread.Sleep(2);continue;}
      w.StoryStep(.04,absent);current=new Snapshot(w);target=Math.Max(target+.04/rate,now-.08);
     }
    }finally{w.ExitThreadCore();}
   }catch(Exception ex){problem=ex.ToString();if(!verify)Program.LogError("crowd",ex);}
  }
  void RefreshScene(object sender,EventArgs e){
   var next=current;
   if(problem!=null)Title="模拟中断  "+problem.Split('\n')[0];
   if(next!=null&&WindowState!=W.WindowState.Minimized){
    if(tape.Count==0||tape.Last()!=next){tape.Add(next);if(tape.Count>750)tape.RemoveAt(0);}
    paper.background=background;
    var shown=cursor>=0?tape[cursor]:next;
    if(paper.frame!=shown||paper.stopped!=frozen||paper.rate!=rate){
     paper.frame=shown;paper.stopped=frozen;paper.rate=rate;paper.InvalidateVisual();painted++;
    }
   }
   if(verify&&age.Elapsed.TotalSeconds>7){
    var result=problem??("WPF tier "+(M.RenderCapability.Tier>>16)+" frames "+painted+" steps "+(next==null?0:next.time*25));
    if(problem==null&&painted>5){
     var shot=new M.Imaging.RenderTargetBitmap((int)paper.ActualWidth,(int)paper.ActualHeight,96,96,M.PixelFormats.Pbgra32);
     shot.Render(paper);var enc=new M.Imaging.PngBitmapEncoder();enc.Frames.Add(M.Imaging.BitmapFrame.Create(shot));
     using(var output=File.Create("work/Crowd.png"))enc.Save(output);
     int live=tape.Count-1;
     if(live>=10&&tape[live-10].time<next.time)result+=" history="+tape.Count+" PASS";
    }
    File.WriteAllText("work/crowd.txt",result);Close();
   }
  }
 }
 sealed class CrowdPaper:W.FrameworkElement {
  public Snapshot frame;
  public M.Imaging.BitmapSource background;
  public bool stopped;
  public int rate;
  readonly M.Brush ink=Paint(33,61,63),leaf=Paint(152,202,144);
  readonly M.DrawingGroup[] stamps=new M.DrawingGroup[4];
  static M.Brush Paint(byte r,byte g,byte b){var p=new M.SolidColorBrush(M.Color.FromRgb(r,g,b));p.Freeze();return p;}
  public CrowdPaper(){
   for(int i=0;i<4;i++){
    var stamp=stamps[i]=new M.DrawingGroup();
    using(var d=stamp.Open()){
     d.DrawEllipse(leaf,null,new W.Point(0,3),6,2);
     d.DrawEllipse(Paint(29,30,42),null,new W.Point(),5.2,4.7);
     foreach(int x in new[]{-2,2})d.DrawEllipse(M.Brushes.White,null,new W.Point(x,-.7),.92,1.45);
     d.DrawEllipse(new[]{M.Brushes.Plum,M.Brushes.Turquoise,M.Brushes.Coral,M.Brushes.Gold}[i],null,new W.Point(3,-4),1.8,1.8);
    }
    stamp.Freeze();
   }
  }
  void Label(M.DrawingContext d,string caption,int x,int y,int size){
   var f=new M.FormattedText(caption,System.Globalization.CultureInfo.CurrentCulture,W.FlowDirection.LeftToRight,new M.Typeface("Microsoft YaHei UI"),size,ink,M.VisualTreeHelper.GetDpi(this).PixelsPerDip);
   d.DrawText(f,new W.Point(x,y));
  }
  protected override void OnRender(M.DrawingContext d){
   double scale=Math.Min(ActualWidth/850,ActualHeight/640);if(scale<=0)return;
   d.PushTransform(new M.TranslateTransform((ActualWidth-850*scale)/2,(ActualHeight-640*scale)/2));
   d.PushTransform(new M.ScaleTransform(scale,scale));
   d.DrawRectangle(M.Brushes.FloralWhite,null,new W.Rect(0,0,850,640));
   Label(d,"千灵原野   /   1,000",18,10,19);
   Label(d,"空格 暂停 / 返回     ← → 回看     1 / 2 / 4 倍速",573,17,11);
   d.PushTransform(new M.TranslateTransform(18,49));
   if(background!=null)d.DrawImage(background,new W.Rect(0,0,814,546));
   if(frame!=null){
    for(int i=0;i<frame.n;i++){
     var dot=frame.people[i];d.PushTransform(new M.TranslateTransform(dot.x,dot.y));d.DrawDrawing(stamps[dot.variant]);d.Pop();
    }
    Label(d,(stopped?"停留":"运行 "+rate+"×")+"    "+TimeSpan.FromSeconds(frame.time).ToString(@"hh\:mm\:ss")+"    瓶中 "+frame.sleeping+"    存粮 "+frame.food+"    事件 "+frame.records,181,-32,11);
    Label(d,frame.headline,1,556,13);Label(d,"紫岸  /  青岸     橙点正在工作     金点是王",573,556,12);
   }
   d.Pop();d.Pop();d.Pop();
  }
 }
}

// Persistent facts, paths, Strings and individual film frames are immutable
// after publication. Copy mutable collections and entities at the tick boundary.
public partial class Mind {
 internal Mind Copy(){
  var m=(Mind)MemberwiseClone();
  m.traits=traits.ToArray();m.feelings=feelings.ToArray();m.mentors=mentors.ToArray();
  m.changedAt=changedAt.ToArray();m.highlights=highlights.ToList();
  m.notes=notes.Select(s=>s.Copy()).ToList();m.ties=ties.Select(r=>r.Copy()).ToList();
  m.skills=skills.Select(v=>v.Copy()).ToArray();
  return m;
 }
}
public partial class Society {
 internal Society Copy(){
  var c=(Society)MemberwiseClone();
  c.cabinet=cabinet.Copy();c.stock=produced;c.bottles=new Dictionary<string,double>(bottles);
  c.grow=grow.ToArray();c.firstStyle=firstStyle.ToArray();c.shelf=shelf.ToArray();c.by=by.ToArray();
  c.album=album.Select(x=>x.Copy()).ToList();c.facts=facts.ToList();c.openDeals=openDeals.ToArray();c.survey=survey.Copy();
  c.minds=minds.Select(m=>m.Copy()).ToList();c.museum=museum.Select(ep=>ep.Copy()).ToList();
  c.stores=stores.Select(b=>b.Copy()).ToArray();c.towns=towns.Select(b=>b.Copy()).ToArray();
  c.town=town.Select(b=>b.Copy()).ToList();c.plots=plots.Select(b=>b.Copy()).ToList();
  return c;
 }
}
partial class World {
 System.Threading.Tasks.Task saving;
 void WriteSnapshot(Society data,byte[] header){
  try{
   using(var buffer=new MemoryStream()){
    using(var output=new BinaryWriter(buffer)){output.Write(header);output.Write(json.Serialize(data));}
    WriteSafe(buffer.ToArray());
   }
  }catch(Exception ex){Program.LogError("save snapshot",ex);if(testing)throw;}
 }
}
