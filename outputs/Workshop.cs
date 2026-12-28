using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using P=System.IntPtr;

// The workshop has its own save. Sandbox worlds never touch a player's tools.
public sealed partial class ToolBook {
 public Dictionary<string,int[]> experience=new Dictionary<string,int[]>();
 public List<string> palettes=new List<string>();
 public List<string> stamps=new List<string>();
 public List<string> launch=new List<string>();
 public int minutes;
 public bool quiet,disableKeys;
 static JavaScriptSerializer Codec(){return new JavaScriptSerializer{MaxJsonLength=8*1024*1024};}
 public static ToolBook Load(string path){
  if(!File.Exists(path))return new ToolBook();
  var book=Codec().Deserialize<ToolBook>(File.ReadAllText(path));
  if(book==null||book.experience==null||book.experience.Values.Any(v=>v==null||v.Length!=9))throw new InvalidDataException("工坊记录损坏，原文件已保留。");
  return book;
 }
 public void Save(string path){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   var content=Codec().Serialize(this);
   File.WriteAllText(tmp,content);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public int[] Skills(int id){
  int[] s;if(!experience.TryGetValue(id.ToString(),out s))experience[id.ToString()]=s=new int[9];return s;
 }
 public int Specialty(int id){var s=Skills(id);return s.Max()<3?-1:Array.IndexOf(s,s.Max());}
 public int[] Totals(){return Enumerable.Range(0,9).Select(i=>experience.Values.Sum(s=>s[i])).ToArray();}
}

enum Trade { 摄影师,调色师,搬运工,邮递员,印刷师,翻译官,工程师,图书管理员,钟表匠 }
partial class Pet {
 public int specialty=-1;
 public double workingTo,stainTo;
 public Color stain;
 public bool focusing;
 public void ToolDetails(Graphics g,double t){
  if(mode==0||held||flying||immersed>.2||shape!=0||busy||scared>t||angry>t||cry>t||seated>=0)return;
  LoadMood(g,t);
  if(focusing){
   using(var p=new Pen(Color.DarkTurquoise,2.5f)){g.DrawArc(p,-14,-18,28,22,172,197);g.FillEllipse(Brushes.Teal,-17,-9,7,11);g.FillEllipse(Brushes.Teal,10,-9,7,11);}
   if(index%2==0){g.FillPolygon(Brushes.Cornsilk,Poly(-11,4,0,7,11,4,11,12,0,14,-11,12));g.DrawLine(Pens.Tan,0,7,0,14);}
  }else if(specialty>=0&&(t<workingTo||(t+index*7)%64<4))ToolArt.Badge(g,(Trade)specialty,16,-14+(float)Math.Sin(t*6),t);
 }
}
partial class World {
 Workshop workshop;
 public bool presenting,capturing;
 public Pet[] Team{get{return pets;}}
 public bool Muted{get{return hidden||presenting||capturing;}}
 public double Now{get{return clock.Elapsed.TotalSeconds;}}
 int workshopDistrict=-1;
 void LearnTradition(ToolBook book){
  var count=book.Totals();
  int best=Array.IndexOf(count,count.Max());
  workshopDistrict=count.Sum()<3?-1:new[]{7,6,12,4,13,2,8,3,10}[best];
 }
 public void ApplyTools(ToolBook book){
  foreach(var p in pets)p.specialty=book.Specialty(p.index);LearnTradition(book);
 }
 public Pet Help(ToolBook book,Trade job,Pet choice){
  int id=(int)job;
  var team=pets.Where(p=>!p.recycled&&!p.playing).ToArray();
  var pet=choice!=null&&team.Contains(choice)?choice:team.OrderBy(p=>p.specialty==id?0:p.specialty<0?1:2)
    .ThenByDescending(p=>book.Skills(p.index)[id]).ThenBy(p=>(p.index-id+pets.Length)%pets.Length).FirstOrDefault();
  if(pet==null)return null;
  int before=pet.specialty;
  int level=++book.Skills(pet.index)[id];pet.specialty=book.Specialty(pet.index);
  pet.workingTo=Now+6;pet.joy=Now+3;
  Remember(pet,"帮你完成了一次"+job+"的工作");
  if(pet.specialty!=before&&pet.specialty>=0)Note(pet,null,"手艺","学会了"+(Trade)pet.specialty+"的手艺",1,13,0,true);
  if(level%6==0){
   var learner=team.FirstOrDefault(p=>p!=pet&&p.specialty<0&&book.Skills(p.index)[id]<2);
   if(learner!=null){book.Skills(learner.index)[id]++;Change(learner,pet,2,1,2);Note(pet,learner,"教学","教"+learner.Nick+"练习"+job+"的手艺",1,5,0,false);}
  }
  LearnTradition(book);
  return pet;
 }
 public void StudyTime(int minutes){
  if(minutes<=0)return;
  int amount=Math.Max(0,Math.Min(30-city.inkStock,1+minutes/25));city.inkStock+=amount;city.inkMade+=amount;
  foreach(var p in pets)p.focusing=false;
  Record("陪你专注了 "+minutes+" 分钟，合力做好了 "+amount+" 份建筑墨水。");
  if(!Muted&&!paused)Call(0,Now,true);
 }
 void StartWorkshop(){
  try{workshop=new Workshop(this,tray);}
  catch(Exception ex){if(workshop!=null)workshop.Dispose();workshop=null;Program.LogError("工坊",ex);}
 }
 void WireToolPet(Pet p){
  p.win.MouseClick+=(s,e)=>{
   if(e.Button!=MouseButtons.Right)return;
   if((Control.ModifierKeys&Keys.Shift)!=0||workshop==null)DressUp(p);
   else workshop.Open(p);
  };
  p.win.AllowDrop=true;
  p.win.DragEnter+=(s,e)=>Workshop.Accept(e);
  p.win.DragDrop+=(s,e)=>{if(workshop!=null)workshop.Drop(e.Data,p);};
 }
}

sealed class ToolKeys:NativeWindow,IDisposable {
 [DllImport("user32.dll")]static extern bool RegisterHotKey(P h,int id,uint mods,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(P h,int id);
 public Action<int> Press;
 public string missing="";
 public ToolKeys(){CreateHandle(new CreateParams{Caption="Moling.ToolKeys",Parent=new P(-3)});}
 public void Enable(bool yes){
  missing="";var keys=new[]{Keys.M,Keys.S,Keys.C,Keys.O,Keys.P};
  for(int i=0;i<keys.Length;i++){
   UnregisterHotKey(Handle,120+i);
   if(yes&&!RegisterHotKey(Handle,120+i,0x4003,(uint)keys[i]))missing+=" "+keys[i];
  }
 }
 protected override void WndProc(ref Message m){if(m.Msg==0x312&&Press!=null)Press(m.WParam.ToInt32()-120);else base.WndProc(ref m);}
 public void Dispose(){Enable(false);DestroyHandle();}
}

partial class Workshop:IDisposable {
 readonly World world;
 bool beside;
 // During an in-place upgrade the original process still owns life-v4.dat.
 // Only the separate tool book is writable. Acquire the desktop mutex before
 // constructing a live World, never run two desktop simulations concurrently.
 internal static bool BesideOlderBuild(System.Threading.Mutex desktop,string testPath=null){
  bool handover=false;if(testPath==null)Program.OpenWorkshop.WaitOne(0);
  var shell=new World(true,9);
  try{
   using(var ui=new ApplicationContext())
   using(var badge=new NotifyIcon{Icon=Program.Badge,Text="墨灵工坊 · 旧版仍在运行"})
   using(var menu=new VillageTray())
   using(var check=new Timer{Interval=750})
   using(var service=new Workshop(shell,badge,testPath)){
    service.beside=true;
    menu.Summary="独立工坊";menu.Items.Add("打开工坊",null,(s,e)=>service.Open(null)).Name="workshop";
    menu.Items.Add("关闭独立工坊",null,(s,e)=>ui.ExitThread()).Name="exit";
    menu.Prime();badge.ContextMenuStrip=menu;badge.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)service.Open(null);};badge.Visible=testPath==null;
    service.desk.Text="墨灵工坊 · 旧版退出后接手桌宠";
    service.Open(null);
    check.Tick+=(s,e)=>{
     if(testPath==null&&Program.OpenWorkshop.WaitOne(0))service.Open(null);
     if(service.task!=null||service.captureActive||service.desk.Modal||service.shutdown.HasValue)return;
     try{handover=desktop.WaitOne(0);}catch(System.Threading.AbandonedMutexException){handover=true;}
     if(!handover)return;
     if(service.desk.Visible&&testPath==null)Program.OpenWorkshop.Set();
     check.Stop();ui.ExitThread();
    };
    check.Start();Application.Run(ui);badge.Visible=false;
   }
  }catch(Exception error){Program.LogError("独立工坊",error);MessageBox.Show("请从旧版托盘退出墨灵后，再打开工坊。\n"+error.Message,"墨灵工坊");}
  finally{shell.ExitThread();}
  return handover;
 }
 readonly NotifyIcon tray;
 readonly ToolKeys keys=new ToolKeys();
 readonly Timer pulse=new Timer{Interval=1000};
 readonly string root,bookPath;
 readonly ToolBook data;
 readonly DeskPanel desk;
 readonly HashSet<Form> children=new HashSet<Form>();
 Pet chosen;
 bool closed;
 System.Threading.CancellationTokenSource task;
 ToolStripMenuItem projection;
 internal static string DefaultRoot{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Moling","Workshop");}}
 internal Workshop(World w,NotifyIcon icon,string testRoot=null){
  world=w;tray=icon;root=testRoot??DefaultRoot;bookPath=Path.Combine(root,"desk.json");
  data=ToolBook.Load(bookPath);world.ApplyTools(data);
  desk=new DeskPanel{testMode=testRoot!=null,ShowInTaskbar=testRoot==null};desk.home=Home;desk.dropped=i=>Drop(i,null);desk.cancel=()=>{if(task!=null)task.Cancel();};
  desk.Guard=Guard;
  if(testRoot==null){
   keys.Press=i=>Guard(()=>Shortcut(i));keys.Enable(!data.disableKeys);
   pulse.Tick+=(s,e)=>Guard(Tick);pulse.Start();
  }
 }
 public static void Resolve(){
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
   if(new System.Reflection.AssemblyName(e.Name).Name!="zxing")return null;
   using(var stream=typeof(Workshop).Assembly.GetManifestResourceStream("zxing.dll"))
   using(var bytes=new MemoryStream()){stream.CopyTo(bytes);return System.Reflection.Assembly.Load(bytes.ToArray());}
  };
 }
 public void Attach(VillageTray menu){
  var main=menu.Items.Add("墨灵工坊",null,(s,e)=>Open(null));main.Name="workshop";
  menu.Opening+=(s,e)=>menu.Hotkey=!data.disableKeys&&!keys.missing.Contains("M");
  var quick=menu.Branch("quick","随手工具");
  foreach(var name in new[]{"区域截图","滚动长截图","截图翻译","文字提取","屏幕取色","放大镜","墨灵口袋","专注陪伴","窗口管理","电脑状态"}){
   if(name=="墨灵口袋")quick.DropDownItems.Add(new ToolStripSeparator());
   string n=name;
   var row=new ToolStripMenuItem(n);
   row.Click+=(s,e)=>Guard(()=>Go(n));
   quick.DropDownItems.Add(row);
   string key=n=="区域截图"?"S":n=="文字提取"?"O":n=="屏幕取色"?"C":n=="墨灵口袋"?"P":null;
   if(key!=null)quick.DropDownOpening+=(s,e)=>row.ShortcutKeyDisplayString=data.disableKeys||keys.missing.Contains(key)?"":"Ctrl+Alt+"+key;
  }
  quick.DropDownItems.Add(new ToolStripSeparator());
  projection=new ToolStripMenuItem("进入演示模式");
  projection.Click+=(s,e)=>Guard(TogglePresentation);quick.DropDownItems.Add(projection);
  quick.DropDownItems.Add("工坊偏好设置…",null,(s,e)=>Guard(()=>Go("偏好设置")));
  menu.Divide();
 }
 void Shortcut(int id){
  if(world.presenting){if(id==0)TogglePresentation();return;}
  if(lens!=null&&!lens.IsDisposed){lens.Close();if(id==0)return;}
  if(task!=null){desk.Reveal();return;}
  if(captureActive){LongKey(id);return;}
  if(id==0){if(desk.Visible&&desk.ContainsFocus)desk.Hide();else Open(null);return;}
  if(id==1||id==2){Capture(id==1?"区域截图":"屏幕取色",true);return;}
  Go(new[]{"","区域截图","屏幕取色","文字提取","墨灵口袋"}[id]);
 }
 public void Open(Pet pet){
  Guard(()=>{if(lens!=null&&!lens.IsDisposed)lens.Close();if(captureActive)return;if(task!=null){desk.Reveal();return;}chosen=pet;if(world.presenting)TogglePresentation();Home();});
 }
 public void Dispose(){
  closed=true;keys.Dispose();pulse.Dispose();
  if(task!=null)task.Cancel();
  foreach(var f in children.ToArray())f.Dispose();
  StopExtras();desk.Dispose();
 }
 void Guard(Action action){
  if(closed)return;
  try{action();}catch(OperationCanceledException){}catch(Exception ex){Error(ex);}
 }
 void Error(Exception ex){
  if(closed)return;
  if(world.presenting)return;
  desk.End("未完成 · "+ex.GetBaseException().Message,true);
  if(!desk.Visible)MessageBox.Show(ex.GetBaseException().Message,"墨灵工坊",MessageBoxButtons.OK,MessageBoxIcon.Information);
 }
 void Save(){data.Save(bookPath);}
 void Watch(Form f){children.Add(f);f.FormClosed+=(s,e)=>children.Remove(f);}
 bool Confirm(string text){return MessageBox.Show(desk.Visible?desk:null,text,"墨灵工坊 · 请确认",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
 void Tip(string message){
  if(!world.Muted&&!data.quiet)tray.ShowBalloonTip(3000,"墨灵工坊",message,ToolTipIcon.Info);
 }
 Pet Done(Trade role,string message){
  var pet=world.Help(data,role,chosen);Save();
  desk.job=role;desk.End((pet==null?"":pet.Nick+"  ·  ")+message,false);
  if(!desk.Visible)Tip(message);return pet;
 }
 async void Run<T>(Trade job,string what,Func<System.Threading.CancellationToken,T> work,Action<T> ready){
  if(task!=null){desk.End("已有任务在运行，可以先取消它。",true);return;}
  var source=task=new System.Threading.CancellationTokenSource();
  desk.Begin(what,job);
  try{
   T result=await Task.Run(()=>work(source.Token));
   if(closed){if(result is IDisposable)((IDisposable)result).Dispose();return;}
   desk.Busy(false);ready(result);
  }catch(OperationCanceledException){if(!closed)desk.End("已停止，已完成的输出保留。",false);}
  catch(Exception ex){if(!closed)Error(ex);}
  finally{task=null;source.Dispose();if(!closed)desk.Busy(false);}
 }
 void Page(string name,string info,Trade job){
  if(world.presenting)throw new OperationCanceledException();
  desk.Page(name,info,job);desk.Reveal();
 }
 string Ask(string title,string initial="",bool multi=false){
  using(var f=new Form{Text=title,Icon=Program.Badge,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(456,multi?250:110),Font=DeskPanel.Body,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false}){
   var box=new TextBox{Text=initial,Multiline=multi,ScrollBars=multi?ScrollBars.Vertical:ScrollBars.None,Bounds=new Rectangle(14,16,428,multi?169:29)};
   var yes=new Button{Text="确定",Bounds=new Rectangle(342,f.ClientSize.Height-49,100,34),DialogResult=DialogResult.OK};
   var no=new Button{Text="取消",Bounds=new Rectangle(230,yes.Top,100,34),DialogResult=DialogResult.Cancel};
   f.Controls.AddRange(new Control[]{box,yes,no});if(!multi)f.AcceptButton=yes;f.CancelButton=no;
   return f.ShowDialog(desk.Visible?desk:null)==DialogResult.OK?box.Text.Trim():null;
  }
 }
 string[] Files(string filter="所有文件|*.*",bool multi=true){
  using(var pick=new OpenFileDialog{Multiselect=multi,Filter=filter,RestoreDirectory=true}){
   return pick.ShowDialog(desk.Visible?desk:null)==DialogResult.OK?pick.FileNames:new string[0];}
 }
 string Folder(string purpose){
  using(var pick=new FolderBrowserDialog{Description=purpose,ShowNewFolderButton=true})
   return pick.ShowDialog(desk.Visible?desk:null)==DialogResult.OK?pick.SelectedPath:null;
 }
 static void Locate(string path){Process.Start("explorer.exe","/select,\""+path+"\"");}
 static void Copy(string text){if(!string.IsNullOrEmpty(text))Clipboard.SetText(text);}
 static void Copy(Bitmap image){Clipboard.SetImage(image);}
 static readonly string[] blocks={"屏幕","图片","文件","办公","电脑","生活"};
 static readonly string[][] tools={
  new[]{"区域截图","滚动长截图","截图翻译","文字提取","屏幕取色","放大镜","识别二维码"},
  new[]{"图片转换","图片压缩","图片拼接","图片转 PDF","色卡家族","墨灵印章","视频转换","视频转 GIF"},
  new[]{"压缩 ZIP","解压 ZIP","批量改名","文件分类","重复查找","内容搜索","临时收纳箱","墨灵口袋"},
  new[]{"番茄钟","定时提醒","久坐提醒","喝水提醒","桌面便签","待办清单","剪贴板收藏","快速计算","字数统计","生成二维码","快速启动","窗口管理"},
  new[]{"电脑状态","内存排行","磁盘空间","下载速度","电池与充电","音量调节","定时关机","演示模式"},
  new[]{"墨灵口袋","色卡家族","工作现场","墨灵邮局","墨灵印章","临时收纳箱","专注陪伴","手艺与文明","偏好设置"}
 };
 int tab;
 static Trade Category(string name){
  if(name.Contains("取色")||name.Contains("色卡"))return Trade.调色师;
  if(name.Contains("文字")||name.Contains("译")||name.Contains("识别"))return Trade.翻译官;
  if(name.Contains("截图")||name=="放大镜")return Trade.摄影师;
  if(name.Contains("提醒")||name.Contains("邮局"))return Trade.邮递员;
  if(name.Contains("钟")||name.Contains("专注")||name=="定时关机")return Trade.钟表匠;
  if(name.Contains("图片")||name.Contains("印章")||name=="待办清单")return Trade.印刷师;
  if(name.Contains("查找")||name.Contains("搜索")||name.Contains("收藏")||name.Contains("字数")||name.Contains("便签"))return Trade.图书管理员;
  if(tools[2].Contains(name)||name=="窗口管理"||name=="工作现场")return Trade.搬运工;
  return Trade.工程师;
 }
 void Home(){
  if(world.presenting||task!=null)return;
  Page(chosen==null?"墨灵工坊":chosen.Nick+" 的工坊","Ctrl + Alt    M 工坊    S 截图    C 取色    O 识字    P 口袋",Trade.工程师);
  var row=desk.Row();
  for(int i=0;i<blocks.Length;i++){int j=i;desk.Button(row,blocks[i],()=>{tab=j;Home();},78,tab==j);}
  var query=desk.Input("",false);query.AccessibleName="搜索工具";
  DeskPanel.Placeholder(query,"搜索全部工具  ·  输入后按 Enter 打开第一项");var holder=desk.Row(258);
  Action fill=()=>{
   DeskPanel.Clear(holder);
   var names=string.IsNullOrWhiteSpace(query.Text)?tools[tab]:tools.SelectMany(b=>b).Distinct().Where(n=>n.Contains(query.Text.Trim())).ToArray();
   foreach(string title in names){string n=title;var tile=desk.Button(holder,n,()=>Go(n),163,false,54);
    var work=Category(n);tile.TextAlign=ContentAlignment.MiddleLeft;tile.Padding=new Padding(37,0,0,0);
    tile.Paint+=(s,e)=>{e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;ToolArt.Badge(e.Graphics,work,23,26,0.5);};
    tile.MouseEnter+=(s,e)=>{desk.job=work;desk.action=n;};
   }
   if(names.Length==0)desk.Button(holder,"没找到，清空搜索",()=>query.Clear(),213);
  };
  fill();query.TextChanged+=(s,e)=>fill();
  query.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter&&holder.Controls.Count>0){e.SuppressKeyPress=true;((Button)holder.Controls[0]).PerformClick();}};
  if(task==null)desk.End(beside?"独立工坊已就绪。请从旧版托盘点「退出墨灵」，新版会自动接手桌宠。":"拖入文件试试，或者直接交给桌面上的墨灵。",false);
  if(world.Wardrobe!=null){
   desk.outfits.Text=chosen==null?"试衣间":"给它换装";desk.outfits.Visible=true;
   desk.outfits.Click-=OpenOutfit;desk.outfits.Click+=OpenOutfit;
  }
  query.Focus();
 }
 void OpenOutfit(object sender,EventArgs args){
  Guard(()=>{if(task==null&&!captureActive&&world.Wardrobe!=null){world.DressUp(chosen);desk.Hide();}});
 }
 void Go(string name){
  if(task!=null){desk.Reveal();return;}
  if(lens!=null&&!lens.IsDisposed)lens.Close();
  if(world.presenting&&name!="演示模式"){Tip("演示已开启");return;}
  if(captureActive)return;
  if(ScreenTool(name)||FileTool(name,null)||OfficeTool(name)||SystemTool(name)||LifeTool(name))return;
  throw new InvalidOperationException("工具未找到 · "+name);
 }
 public static void Accept(DragEventArgs e){
  if(e.Data.GetDataPresent(DataFormats.FileDrop)||e.Data.GetDataPresent(DataFormats.UnicodeText)||e.Data.GetDataPresent(DataFormats.Bitmap))
   e.Effect=e.AllowedEffect&DragDropEffects.Copy;
 }
 public void Drop(IDataObject item,Pet pet){
  Guard(()=>{
   if(world.Muted||task!=null)return;
   chosen=pet;
   var paths=item.GetData(DataFormats.FileDrop) as string[];
   if(paths!=null&&paths.Length==1&&world.Wardrobe!=null&&string.Equals(Path.GetExtension(paths[0]),".moling",StringComparison.OrdinalIgnoreCase)){
    world.DressUp(pet,paths[0]);return;
   }
   if(paths!=null&&paths.Length>0){DropFiles(paths);return;}
   StoreDrop(item);Pocket();
  });
 }
}

sealed class DeskPanel:Form {
 public static readonly Font Body=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
 static readonly Font Heading=new Font("Microsoft YaHei UI",22,FontStyle.Bold,GraphicsUnit.Pixel);
 static readonly Color ink=Color.FromArgb(29,54,55),teal=Color.FromArgb(21,111,101),paper=Color.FromArgb(250,248,241);
 readonly FlowLayoutPanel content=new FlowLayoutPanel();
 readonly Label status=new Label();
 readonly Button stop;
 internal readonly Button outfits;
 readonly Timer clock=new Timer{Interval=65};
 public Action home,cancel;
 public Action<Action> Guard;
 public Action<IDataObject> dropped;
 public Trade job;
 public Color dye=Color.Black;
 public bool busy;
 string heading="",hint="";
 public Action refresh;
 public string action="";
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern P SendMessage(P w,int msg,P state,string text);
 public static void Placeholder(TextBox b,string text){SendMessage(b.Handle,0x1501,new P(1),text);}
 public static void DescribeFile(ListBox box){
  box.FormattingEnabled=true;
  box.Format+=(s,e)=>{string path=e.ListItem as string;if(path!=null)e.Value=Path.GetFileName(path)+"     ·     "+Path.GetDirectoryName(path);};
 }
 public DeskPanel(){
  Icon=Program.Badge;Text="墨灵工坊";BackColor=paper;ForeColor=ink;Font=Body;
  DoubleBuffered=true;KeyPreview=true;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
  ClientSize=new Size(580,552);MinimumSize=new Size(580,410);MaximizeBox=false;AllowDrop=true;
  content.SetBounds(16,100,548,384);content.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right;
  content.FlowDirection=FlowDirection.TopDown;content.WrapContents=false;content.AutoScroll=true;content.BackColor=paper;
  Controls.Add(content);
  status.SetBounds(21,486,536,62);status.Anchor=AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right;status.TextAlign=ContentAlignment.MiddleLeft;status.ForeColor=teal;
  Controls.Add(status);stop=Button(this,"取消",()=>cancel(),72);stop.Location=new Point(470,499);stop.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;stop.Visible=false;
  outfits=Button(this,"试衣间",()=>{},98,true);outfits.SetBounds(448,497,98,36);
  outfits.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;outfits.Visible=false;
  outfits.VisibleChanged+=(s,e)=>status.Width=outfits.Visible?outfits.Left-26:ClientSize.Width-44;
  var back=Button(this,"首页",()=>home(),65);back.SetBounds(18,15,65,34);
  clock.Tick+=(s,e)=>{if(Visible&&WindowState!=FormWindowState.Minimized){Invalidate(new Rectangle(368,0,208,69));if(refresh!=null)refresh();}};
  VisibleChanged+=(s,e)=>{clock.Enabled=Visible;};
  FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
  DragEnter+=(s,e)=>Workshop.Accept(e);DragDrop+=(s,e)=>dropped(e.Data);
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Hide();};
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var b=new SolidBrush(Color.FromArgb(225,240,230)))g.FillRectangle(b,0,0,Width,94);
  TextRenderer.DrawText(g,heading,Heading,new Rectangle(98,9,288,46),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
  TextRenderer.DrawText(g,hint,Body,new Rectangle(19,56,542,34),ink,TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
  ToolArt.Scene(g,job,474,30,ToolArt.Time,busy,dye,action);
 }
 public bool testMode;
 protected override bool ShowWithoutActivation{get{return testMode;}}
 public void Reveal(){
  if(testMode){if(!Visible){Location=new Point(-16000,-16000);Show();}return;}
  if(!Visible){
   var a=Screen.FromPoint(Cursor.Position).WorkingArea;
   Location=new Point(a.Left+Math.Max(0,(a.Width-Width)/2),a.Top+Math.Max(0,(a.Height-Height)/2));
   Show();
  }
  WindowState=FormWindowState.Normal;Activate();
 }
 public static void Clear(Control c){while(c.Controls.Count!=0)c.Controls[0].Dispose();}
 public void Page(string name,string info,Trade role){
  outfits.Visible=false;status.Width=ClientSize.Width-44;
  refresh=null;action=heading=name;hint=info;job=role;dye=Color.Black;
  Clear(content);content.AutoScrollPosition=Point.Empty;if(!busy)End("",false);Invalidate();
 }
 public FlowLayoutPanel Row(int height=42){
  var row=new FlowLayoutPanel{Size=new Size(517,height),Margin=new Padding(1,2,0,1),WrapContents=true,AutoScroll=height>60};
  content.Controls.Add(row);return row;
 }
 public Button Button(Control parent,string title,Action run,int width=122,bool primary=false,int height=34){
  var b=new Button{Text=title,UseMnemonic=false,Size=new Size(width,height),FlatStyle=FlatStyle.Flat,BackColor=primary?teal:Color.White,ForeColor=primary?Color.White:ink,Margin=new Padding(3,3,4,3),TextAlign=ContentAlignment.MiddleCenter,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderColor=primary?teal:Color.FromArgb(215,224,215);b.Click+=(s,e)=>Guard(run);parent.Controls.Add(b);return b;
 }
 public Label Label(string text,int h=32){
  var a=new Label{Width=508,Height=h,Text=text,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};content.Controls.Add(a);return a;
 }
 public TextBox Input(string text,bool multi=true,int height=135){
  var t=new TextBox{Width=508,Height=multi?height:30,Multiline=multi,Text=text,ScrollBars=multi?ScrollBars.Vertical:ScrollBars.None,MaxLength=1048576,BackColor=Color.White,ForeColor=ink};
  content.Controls.Add(t);return t;
 }
 public ListBox List(int h=166){
  var box=new ListBox{Width=508,Height=h,IntegralHeight=false,HorizontalScrollbar=true,BorderStyle=BorderStyle.FixedSingle};content.Controls.Add(box);return box;
 }
 public PictureBox ImageBox(Bitmap b,int h=210){
  var p=new PictureBox{Width=508,Height=h,SizeMode=PictureBoxSizeMode.Zoom,Image=b,BackColor=Color.FromArgb(225,229,223)};
  p.Disposed+=(s,e)=>b.Dispose();content.Controls.Add(p);return p;
 }
 public void Begin(string label,Trade kind){job=kind;Busy(true);End(label+" …",false);}
 public void Busy(bool on){content.Enabled=!on;if(on)outfits.Visible=false;busy=stop.Visible=on;status.Width=on?437:outfits.Visible?outfits.Left-26:ClientSize.Width-44;}
 public void End(string text,bool error){
  status.Text=text;status.ForeColor=error?Color.Firebrick:teal;status.AutoEllipsis=true;
 }
 protected override void Dispose(bool disposing){if(disposing)clock.Dispose();base.Dispose(disposing);}
}
