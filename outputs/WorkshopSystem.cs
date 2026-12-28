using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Net.NetworkInformation;
using System.Text;
using P=System.IntPtr;

public sealed class WorkSite {
 public string name;
 public List<SiteItem> items=new List<SiteItem>();
 public override string ToString(){return name+"  ·  "+items.Count+" 项";}
}
public sealed class SiteItem {
 public string type,path;
 public int x,y,w,h;
 public override string ToString(){return type+"  ·  "+path+(w>0?"   "+w+"×"+h:"");}
 public Rectangle Box(){return new Rectangle(x,y,w,h);}
}
public sealed partial class ToolBook {
 public List<WorkSite> sites=new List<WorkSite>();
 public bool meter;
}

sealed class ToolWindow {
 delegate bool Visit(P h,P l);
 [DllImport("user32.dll")]static extern bool EnumWindows(Visit f,P data);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(P h);
 [DllImport("user32.dll")]static extern bool IsIconic(P h);
 [DllImport("user32.dll")]static extern bool IsZoomed(P h);
 [DllImport("user32.dll")]static extern bool GetWindowRect(P h,out Rectangle r);
 [DllImport("user32.dll")]static extern int GetWindowLong(P h,int n);
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(P h,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(P h,StringBuilder b,int size);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(P h,int cmd);
 [DllImport("user32.dll")]static extern bool SetWindowPos(P h,P after,int x,int y,int w,int height,int flags);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(P h,int id,out int value,int len);
 [DllImport("user32.dll")]public static extern P SendMessage(P h,int type,P w,P l);
 public string title;
 public int id;
 public P handle;
 public bool Pinned{get{return (GetWindowLong(handle,-20)&8)!=0;}}
 public override string ToString(){return (Pinned?"[置顶]  ":"")+title;}
 public string PathName(){try{using(var p=Process.GetProcessById(id)){return p.MainModule.FileName;}}catch{return null;}}
 public Rectangle Bounds(){
  Rectangle r;GetWindowRect(handle,out r);return Rectangle.FromLTRB(r.X,r.Y,r.Width,r.Height);
 }
 public static List<ToolWindow> All(){
  int owner=Process.GetCurrentProcess().Id;
  var result=new List<ToolWindow>();
  EnumWindows((h,l)=>{
   int pid,cloaked;GetWindowThreadProcessId(h,out pid);
   if(pid==owner||!IsWindowVisible(h)||(GetWindowLong(h,-20)&0x80)!=0||
    (DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0))return true;
   var b=new StringBuilder(250);
   if(GetWindowText(h,b,b.Capacity)>0&&b.ToString()!="Program Manager")result.Add(new ToolWindow{title=b.ToString(),id=pid,handle=h});
   return true;
  },P.Zero);return result;
 }
 void Valid(){
  int now;GetWindowThreadProcessId(handle,out now);
  if(now!=id||!IsWindowVisible(handle))throw new InvalidOperationException("窗口已关闭，请刷新。");
 }
 public void Pin(){
  Valid();
  if(!SetWindowPos(handle,new P(Pinned?-2:-1),0,0,0,0,1|2|16|0x4000))throw new InvalidOperationException("窗口不允许置顶");
 }
 public void Place(Rectangle r){
  Valid();if(IsIconic(handle)||IsZoomed(handle))ShowWindowAsync(handle,9);
  if(!SetWindowPos(handle,P.Zero,r.X,r.Y,r.Width,r.Height,4|16|0x4000))throw new InvalidOperationException("窗口不允许调整位置");
 }
 public SiteItem Mark(){
  string path=PathName();if(path==null||IsIconic(handle)||path.EndsWith("\\explorer.exe",StringComparison.OrdinalIgnoreCase))
   throw new InvalidOperationException("此窗口无法记录。文件夹请通过「加入目录」选择。");
  var b=Bounds();return new SiteItem{type="窗口",path=path,x=b.X,y=b.Y,w=b.Width,h=b.Height};
 }
}

sealed class Meter {
 [StructLayout(LayoutKind.Sequential)]struct RAM{public uint length,percent;public ulong total,free,a,b,c,d,e;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref RAM r);
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long cpu);
 long total0,idle0,bytes=-1;
 double at;
 public int memory,load;
 public double download;
 public string disk="",power="",ram="";
 public int battery;
 public bool charging;
 public void Read(){
  long idle,k,user;
  if(GetSystemTimes(out idle,out k,out user)){
   long total=user+k;
   if(total0!=0&&total>total0)load=(int)Math.Max(0,Math.Min(100,100-100*(idle-idle0)/(total-total0)));
   total0=total;idle0=idle;
  }
  var m=new RAM{length=(uint)Marshal.SizeOf(typeof(RAM))};
  if(GlobalMemoryStatusEx(ref m)){
   memory=(int)m.percent;ram=memory+"%    可用 "+(m.free/1073741824.0).ToString("F1")+" / "+(m.total/1073741824.0).ToString("F1")+" GB";
  }
  var powerLine=SystemInformation.PowerStatus;
  charging=(powerLine.BatteryChargeStatus&BatteryChargeStatus.Charging)!=0;
  battery=powerLine.BatteryChargeStatus==BatteryChargeStatus.Unknown||(powerLine.BatteryChargeStatus&BatteryChargeStatus.NoSystemBattery)!=0||powerLine.BatteryLifePercent>1?-1:(int)Math.Round(100*powerLine.BatteryLifePercent);
  power=battery<0?"没有检测到电池":(battery+"%  ·  "+(charging?"正在充电":powerLine.PowerLineStatus==PowerLineStatus.Online?"已接通电源":"使用电池"));
  try{
   long received=0;
   foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces()){
    if(adapter.OperationalStatus!=OperationalStatus.Up||adapter.NetworkInterfaceType==NetworkInterfaceType.Loopback||adapter.NetworkInterfaceType==NetworkInterfaceType.Tunnel)continue;
    try{received+=adapter.GetIPStatistics().BytesReceived;}catch(NetworkInformationException){}
   }
   var t=ToolArt.Time;
   if(bytes>=0&&t>at+.1)download=Math.Max(0,(received-bytes)/1024.0/(t-at));bytes=received;at=t;
  }catch(NetworkInformationException){}
 }
 public string Network{get{return download>=1024?(download/1024).ToString("F2")+" MB/s":download.ToString("F1")+" KB/s";}}
 public bool Drives(){
  var lines=new List<string>();bool low=false;
  foreach(var d in DriveInfo.GetDrives())try{
   if(d.DriveType!=DriveType.Fixed||!d.IsReady)continue;
   bool red=d.AvailableFreeSpace<d.TotalSize*.08;low|=red;
   lines.Add(d.Name+"   可用 "+(d.AvailableFreeSpace/1073741824.0).ToString("F1")+" / "+(d.TotalSize/1073741824.0).ToString("F1")+" GB"+(red?"    空间偏低":""));
  }catch(IOException){}catch(UnauthorizedAccessException){}
  disk=string.Join(Environment.NewLine,lines);return low;
 }
 public static string Largest(){
  var items=new List<Tuple<string,long>>();
  foreach(var p in Process.GetProcesses())using(p)try{items.Add(Tuple.Create(p.ProcessName,p.WorkingSet64));}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
  return string.Join(Environment.NewLine,items.OrderByDescending(z=>z.Item2).Take(10).Select(z=>z.Item1+"     "+(z.Item2/1048576)+" MB"));
 }
}

sealed class InkMeter:Control{
 public Meter meter;public string mode;
 public InkMeter(){DoubleBuffered=true;Width=508;Height=85;}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  var t=ToolArt.Time;float s=(float)Math.Sin(t*6);
  ToolArt.Blob(g,44,47,1.5f+meter.memory*.006f,Color.Black,t);
  if(meter.load>=70)g.FillEllipse(Brushes.DeepSkyBlue,77,29+s*9,6,9);
  float x=107+(float)(t*(14+Math.Min(145,meter.download*.06))%200);
  g.FillPolygon(Brushes.Teal,new[]{new PointF(x-27,52),new PointF(x+26,40),new PointF(x-10,65),new PointF(x-8,54)});
  ToolArt.Blob(g,x-5,38+s*2,.78f,Color.Black,t+1,2);
  var tint=meter.charging?Color.FromArgb(45,158+(int)(s*46),144):Color.LightSteelBlue;
  ToolArt.Blob(g,404,44,1.68f,tint,t+2);
  if(meter.battery>=0){int h=meter.battery*25/100;g.FillRectangle(Brushes.Teal,451,57-h,25,h);g.DrawRectangle(Pens.DarkSlateGray,451,32,25,25);}
 }
}
partial class Workshop {
 readonly Meter monitor=new Meter();
 DateTime? shutdown;
 bool automatic;
 ShutdownCard warning;
 void CancelPower(){
  shutdown=null;automatic=false;
  if(warning!=null){var card=warning;warning=null;card.Dispose();}
 }
 internal static bool AutomaticDue(bool optIn,DateTime due,DateTime now,bool shown){
  return optIn&&shown&&now>=due&&(now-due).TotalSeconds<5;
 }
 DateTime warningAfter;
 bool monitoring;
 readonly List<Form> projected=new List<Form>();
 void TogglePresentation(){
  if(beside)throw new InvalidOperationException("接手桌面后才可以隐藏墨灵，请从旧版托盘退出。");
  if(world.capturing)return;
  if(task!=null)throw new InvalidOperationException("有任务正在运行，请等待完成或先取消。");
  if(!world.presenting&&shutdown.HasValue)throw new InvalidOperationException("请先取消定时关机再进入演示。");
  world.presenting=!world.presenting;
  if(world.presenting){
   projected.Clear();desk.Hide();
   foreach(var f in Application.OpenForms.Cast<Form>().ToArray())if(f.Visible&&f!=desk&&!(f is Sprite)&&f!=roller){projected.Add(f);f.Hide();}
  }else{
   foreach(var f in projected)if(!f.IsDisposed)f.Show();projected.Clear();
  }
  if(projection!=null)projection.Text=world.presenting?"结束演示 · 显示墨灵":"进入演示模式";
 }
 void SystemTick(DateTime now){
  if(shutdown.HasValue&&automatic&&now<shutdown.Value&&(shutdown.Value-now).TotalSeconds<=60){
   if(warning==null){
    warning=new ShutdownCard();warning.cancel=CancelPower;Watch(warning);warning.Show();
   }
   if(warning!=null)warning.SetTime((int)Math.Ceiling((shutdown.Value-now).TotalSeconds));
  }
  if(shutdown.HasValue&&now>=shutdown.Value){
   bool allowed=AutomaticDue(automatic,shutdown.Value,now,warning!=null&&warning.Visible&&warning.SecondsShown>=20);
   CancelPower();
   if(allowed||Confirm("定时已到。请确认文件已保存，现在请求 Windows 正常关机？\n选择「否」即取消。")){
    Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),"/s /t 0"){UseShellExecute=false,CreateNoWindow=true});
   }
  }
  bool viewed=desk.Visible&&monitoring;
  if((viewed||data.meter)&&now>=nextStatus){
   nextStatus=now.AddSeconds(viewed?2:12);
   monitor.Read();bool low=monitor.Drives();
   if(data.meter&&now>warningAfter&&(low||monitor.load>89||monitor.memory>=88)){
    warningAfter=now.AddMinutes(30);
    Tip(low?"本地磁盘可用空间不足 8%，打开电脑状态看看。":monitor.memory>=88?"内存用到 "+monitor.memory+"% 了。":"CPU 忙碌中 · "+monitor.load+"%");
    var p=world.Team.FirstOrDefault(x=>!x.recycled);if(p!=null){p.meterUntil=world.Now+10;p.meterMemory=monitor.memory>=88;p.meterDisk=low;}
   }
  }
 }
 bool SystemTool(string name){
  if(name=="演示模式"){TogglePresentation();return true;}
  if(name=="窗口管理"){Windows();return true;}
  if(name=="工作现场"){Sites();return true;}
  if(name=="音量调节"){
   Page(name,"在墨灵身上滚动鼠标，或点击下方按钮调节系统主音量。",Trade.工程师);
   var pad=new InkMeter{meter=monitor,mode=name};
   var r=desk.Row(100);r.Controls.Add(pad);
   Action<int> volume=cmd=>{
    ToolWindow.SendMessage(desk.Handle,0x319,desk.Handle,new P(cmd<<16));pad.Invalidate();desk.End(cmd==8?"切换静音":cmd==9?"调低音量":"调高音量",false);
   };
   pad.MouseWheel+=(s,e)=>volume(e.Delta>0?10:9);pad.MouseEnter+=(s,e)=>pad.Focus();
   var row=desk.Row();desk.Button(row,"音量 −",()=>volume(9));desk.Button(row,"静音切换",()=>volume(8));desk.Button(row,"音量 +",()=>volume(10));
   desk.refresh=()=>pad.Invalidate();return true;
  }
  if(name=="定时关机"){
   Page(name,"仅在墨灵运行时有效。默认到点再次确认，关机不会强制关闭应用。",Trade.钟表匠);
   var info=desk.Label("",58);var countdown=desk.Row();var value=new NumericUpDown{Value=60,Minimum=1,Maximum=1440};countdown.Controls.Add(value);
   var auto=new CheckBox{Text="到点自动关机，最后一分钟显示取消按钮",Width=426,Height=33,Checked=automatic};
   desk.Row().Controls.Add(auto);
   desk.Button(countdown,"分钟后关机",()=>{
    if(Confirm("预约 "+value.Value+" 分钟后关机？"+(auto.Checked?"你选择了自动关机，请提前保存工作。":"到点需要你再次确认。"))){
     CancelPower();automatic=auto.Checked;shutdown=DateTime.Now.AddMinutes((int)value.Value);Done(Trade.钟表匠,"已预约");
    }
   },161,true);
   desk.Button(countdown,"取消预约",()=>{CancelPower();auto.Checked=false;desk.End("已取消关机",false);});
   desk.refresh=()=>{info.Text=shutdown.HasValue?(automatic?"距自动关机  ":"距关机确认  ")+(shutdown.Value-DateTime.Now).ToString(@"d\.hh\:mm\:ss"):"未预约关机";};return true;
  }
  if(!tools[4].Contains(name))return false;
  Page(name,"本机工作集按进程统计。网速为活动网卡的接收总量估算。",Trade.工程师);
  if(name=="内存排行"){
   var top=desk.Input(Meter.Largest(),true,249);top.ReadOnly=true;
   desk.Button(desk.Row(),"刷新排行",()=>top.Text=Meter.Largest());return true;
  }
  var hero=new InkMeter{meter=monitor,mode=name};desk.Row(106).Controls.Add(hero);
  var status=desk.Label("",95);var drives=desk.Input("",true,82);drives.ReadOnly=true;
  var buttons=desk.Row();desk.Button(buttons,"内存排行",()=>SystemTool("内存排行"));
  var notify=desk.Button(buttons,data.meter?"关闭负载提醒":"开启负载提醒",()=>{data.meter=!data.meter;Save();SystemTool(name);},149);
  notify.AccessibleName="高负载及磁盘提醒";
  monitor.Read();monitor.Drives();monitoring=true;nextStatus=DateTime.Now.AddSeconds(1);
  hero.Disposed+=(s,e)=>monitoring=false;
  desk.refresh=()=>{
   status.Text="CPU  "+monitor.load+"%       内存  "+monitor.ram+"\r\n接收速度  "+monitor.Network+"\r\n电池  "+monitor.power;
   if(drives.Text!=monitor.disk)drives.Text=monitor.disk;hero.Invalidate();
  };return true;
 }
 void Windows(){
  Page("窗口管理","在列表中选中窗口，可多选。分屏按列表顺序平铺到工坊所在屏幕。",Trade.搬运工);
  var list=desk.List(180);list.SelectionMode=SelectionMode.MultiExtended;
  foreach(var w in ToolWindow.All())list.Items.Add(w);
  var row=desk.Row();
  desk.Button(row,"置顶 / 取消",()=>{foreach(ToolWindow w in list.SelectedItems)w.Pin();Windows();Done(Trade.搬运工,"置顶状态已切换");},125,true);
  var screen=Screen.FromControl(desk).WorkingArea;
  Action<int> tile=mode=>{
   var targets=list.SelectedItems.Cast<ToolWindow>().ToArray();if(targets.Length==0)return;
   for(int j=0;j<targets.Length;j++){
    int n=mode<2?2:targets.Length;
    int cols=mode==3?(int)Math.Ceiling(Math.Sqrt(n)):n,rows=(n+cols-1)/cols;
    int pos=mode<2?mode:j;
    targets[j].Place(new Rectangle(screen.X+pos%cols*screen.Width/cols,screen.Y+pos/cols*screen.Height/rows,screen.Width/cols,screen.Height/rows));
   }Done(Trade.搬运工,"已发送排列请求");
  };
  desk.Button(row,"左半屏",()=>tile(0),100);desk.Button(row,"右半屏",()=>tile(1),100);desk.Button(row,"刷新",Windows,90);
  var more=desk.Row();desk.Button(more,"左右平铺",()=>tile(2));desk.Button(more,"网格排列",()=>tile(3));
  desk.Button(more,"保存为工作现场",()=>CreateSite(list.SelectedItems.Cast<ToolWindow>().Select(x=>x.Mark()).ToList()),175);
 }
 void Sites(){
  Page("工作现场","保存自己指定的窗口布局、应用、网址和目录。恢复前会列出所有项目。",Trade.搬运工);
  var box=desk.List(183);foreach(var item in data.sites)box.Items.Add(item);if(box.Items.Count>0)box.SelectedIndex=0;
  var row=desk.Row();
  desk.Button(row,"查看 / 恢复",()=>{if(box.SelectedItem!=null)SiteDetail((WorkSite)box.SelectedItem);},128,true);
  desk.Button(row,"新建",()=>CreateSite(new List<SiteItem>()),99);desk.Button(row,"从窗口创建",Windows);
  desk.Button(row,"移除",()=>{if(box.SelectedItem!=null&&Confirm("移除工作现场配置？")){data.sites.Remove((WorkSite)box.SelectedItem);Save();Sites();}},89);
 }
 void CreateSite(List<SiteItem> items){
  string name=Ask("为这个工作现场起个名字");if(string.IsNullOrWhiteSpace(name))return;
  var site=new WorkSite{name=name,items=items};data.sites.Add(site);Save();SiteDetail(site);
 }
 static bool WebUrl(string text){Uri u;return Uri.TryCreate(text,UriKind.Absolute,out u)&&(u.Scheme=="https"||u.Scheme=="http");}
 void SiteDetail(WorkSite site){
  Page("工作现场","当前方案  ·  "+site.name,Trade.搬运工);
  var box=desk.List(172);foreach(var s in site.items)box.Items.Add(s);
  var row=desk.Row();Action<string,string> add=(kind,path)=>{if(!string.IsNullOrEmpty(path))site.items.Add(new SiteItem{type=kind,path=path});Save();SiteDetail(site);};
  desk.Button(row,"加入程序",()=>{foreach(var p in Programs())add("程序",p);});
  desk.Button(row,"加入目录",()=>add("文件夹",Folder("选择文件夹")));
  desk.Button(row,"加入网页",()=>{var url=Ask("输入 HTTP 或 HTTPS 网址");if(url==null)return;if(!WebUrl(url))throw new ArgumentException("请输入完整网址。");add("网页",url);});
  desk.Button(row,"移除选中",()=>{if(box.SelectedItem!=null){site.items.Remove((SiteItem)box.SelectedItem);Save();SiteDetail(site);}},110);
  var next=desk.Row();desk.Button(next,"恢复现场",()=>RestoreSite(site),132,true);desk.Button(next,"所有现场",Sites);
 }
 async void RestoreSite(WorkSite site){
  var items=site.items.ToArray();if(items.Length==0)return;
  if(!Confirm("启动以下项目并恢复已记录的窗口位置？\n"+string.Join("\n",items.Select(a=>a.path))))return;
  var taken=new HashSet<P>();var failed=new List<string>();
  foreach(var item in items){
   if(closed)return;
   try{
    if(item.type=="网页"&&WebUrl(item.path))Process.Start(item.path);
    else if(item.type=="文件夹"&&Directory.Exists(item.path))Process.Start("explorer.exe","\""+item.path+"\"");
    else if(item.type=="程序")StartItem(item.path);
    else if(item.type=="窗口"){
     Func<ToolWindow> find=()=>ToolWindow.All().FirstOrDefault(w=>!taken.Contains(w.handle)&&string.Equals(w.PathName(),item.path,StringComparison.OrdinalIgnoreCase));
     var window=find();if(window==null){StartItem(item.path);for(int j=0;j<16&&window==null&&!closed;j++){await System.Threading.Tasks.Task.Delay(350);window=find();}}
     if(window==null)throw new InvalidOperationException();taken.Add(window.handle);
     var rect=item.Box();if(Screen.AllScreens.All(screen=>!screen.WorkingArea.IntersectsWith(rect)))rect=Screen.PrimaryScreen.WorkingArea;
     window.Place(rect);
    }else throw new IOException();
   }catch(Exception){failed.Add(Path.GetFileName(item.path));}
  }
  if(!closed)Guard(()=>Done(Trade.搬运工,failed.Count==0?"已发送恢复请求":"未能恢复 "+string.Join("、",failed)));
 }
}
partial class Pet {
 public double meterUntil;public bool meterMemory,meterDisk;
 public void LoadMood(Graphics g,double t){
  if(t>=meterUntil)return;
  if(meterDisk)ToolArt.Badge(g,Trade.搬运工,18,-10,t);
  else if(meterMemory)g.FillEllipse(Brushes.Coral,10,-14,9,10);
  else g.FillEllipse(Brushes.DeepSkyBlue,15,(float)((t*18)%13)-10,4,7);
 }
}

sealed class ShutdownCard:Form {
 public Action cancel;
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly Label tick;
 public int SecondsShown{get{return (int)watch.Elapsed.TotalSeconds;}}
 public ShutdownCard(){
  Text="墨灵 · 请保存工作";Font=DeskPanel.Body;TopMost=true;Icon=Program.Badge;
  StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(355,152);
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
  BackColor=Color.FloralWhite;
  tick=new Label{Bounds=new Rectangle(20,14,314,60),TextAlign=ContentAlignment.MiddleCenter};
  var stop=new Button{Text="取消自动关机",Bounds=new Rectangle(57,87,241,43)};
  Controls.Add(tick);Controls.Add(stop);
  stop.Click+=(s,e)=>cancel();FormClosed+=(s,e)=>cancel();
 }
 public void SetTime(int n){tick.Text="墨灵会在 "+n+" 秒后请求关机。\r\n请先保存正在进行的工作。";}
}
