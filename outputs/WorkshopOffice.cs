using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Runtime.InteropServices;

public class ToolAlarm {
 public string kind,text,path;
 public DateTime due;
 public int period,minutes;
 public bool delivered;
 public override string ToString(){return (delivered?"已送达 ":"")+due.ToString("MM/dd HH:mm")+"   "+text+(path==null?"":"  ·  "+Path.GetFileName(path));}
}
public sealed partial class ToolBook {
 public List<ToolAlarm> alarms=new List<ToolAlarm>();
 public List<string> notes=new List<string>(),todo=new List<string>();
}

sealed class QuickMath {
 string s;int i,depth;
 char Next{get{return i<s.Length?s[i]:'\0';}}
 decimal Part(){
  if(++depth>40)throw new FormatException("括号或符号太多");
  decimal value;int start=i;
  if(Next=='('){i++;value=Sum();if(Next!=')')throw new FormatException("缺少右括号");i++;}
  else if(Next=='-'||Next=='+'){char sign=s[i++];value=Part()*(sign=='-'?-1:1);}
  else{
   while(char.IsDigit(Next)||Next=='.')i++;
   if(!decimal.TryParse(s.Substring(start,i-start),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value))throw new FormatException("请检查数字、括号和运算符。");
  }
  if(Next=='%'){value/=100;i++;}depth--;return value;
 }
 decimal Term(){decimal n=Part();while(Next=='*'||Next=='/'){char op=s[i++];var b=Part();n=op=='*'?n*b:n/b;}return n;}
 decimal Sum(){var n=Term();while(Next=='+'||Next=='-'){char op=s[i++];var b=Term();n=op=='+'?n+b:n-b;}return n;}
 public static decimal Eval(string input){
  if(input.Length>1024)throw new FormatException("算式过长");
  var p=new QuickMath{s=Regex.Replace(input,@"\s","").Replace('×','*').Replace('÷','/').Replace('（','(').Replace('）',')')};
  var v=p.Sum();if(p.i!=p.s.Length)throw new FormatException("只支持四则运算、括号和百分数。");return v;
 }
}

sealed class LetterCard:Form {
 public Action act,again;
 readonly Timer clock=new Timer{Interval=80};
 readonly ToolAlarm alarm;
 readonly Stopwatch shown=Stopwatch.StartNew();
 public double Age{get{return shown.Elapsed.TotalSeconds;}}
 public LetterCard(ToolAlarm a){
  alarm=a;Font=DeskPanel.Body;TopMost=true;ShowInTaskbar=false;Text=a.kind+" · 墨灵来信";Icon=Program.Badge;DoubleBuffered=true;
  StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.FixedToolWindow;ClientSize=new Size(361,178);
  var area=Screen.FromPoint(Cursor.Position).WorkingArea;Location=new Point(area.Right-Width-15,area.Bottom-Height-20);
  BackColor=Color.FloralWhite;
  var message=new Label{Text=a.text+(a.path==null?"":"\n"+Path.GetFileName(a.path)),UseMnemonic=false,AutoEllipsis=true,Bounds=new Rectangle(17,55,326,74)};
  var open=new Button{Text=a.path==null?"收到啦":"打开文件位置",Bounds=new Rectangle(16,132,150,32)};
  var later=new Button{Text="十分钟后再来",Bounds=new Rectangle(180,132,150,32)};
  Controls.AddRange(new Control[]{open,later,message});
  open.Click+=(s,e)=>{act();Close();};later.Click+=(s,e)=>{again();Close();};
  clock.Tick+=(s,e)=>Invalidate(new Rectangle(0,0,355,55));clock.Start();
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  double t=ToolArt.Time;float wave=(float)Math.Sin(t*5);
  for(int j=0;j<3;j++)ToolArt.Blob(g,126+j*41,32+wave*(j%2==0?2:-3),1,Color.Black,t+j,1,alarm.kind=="久坐提醒"?wave*.24f:0);
  if(alarm.kind=="喝水提醒"){g.FillRectangle(Brushes.LightSkyBlue,231,26,18,18);g.DrawRectangle(Pens.Teal,231,20,18,24);g.DrawArc(Pens.Teal,244,23,14,14,-90,180);}
  else ToolArt.Badge(g,Trade.邮递员,230,32+wave*3,t);
 }
 protected override void Dispose(bool disposing){if(disposing)clock.Dispose();base.Dispose(disposing);}
}
partial class Workshop {
 [StructLayout(LayoutKind.Sequential)]struct Idle{public uint size,last;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Idle info);
 static int InactiveSeconds(){var x=new Idle{size=8};return GetLastInputInfo(ref x)?(int)((unchecked((uint)Environment.TickCount)-x.last)/1000):0;}
 DateTime nextStatus=DateTime.MinValue;
 LetterCard notice;
 ToolAlarm Focus{get{return data.alarms.Find(a=>!a.delivered&&(a.kind=="专注陪伴"||a.kind=="番茄钟"));}}
 void Tick(){
  if(closed||world.capturing||world.presenting)return;
  var now=DateTime.Now;
  SystemTick(now);Review(now);
  var current=Focus;
  if(current!=null)foreach(var p in world.Team)p.focusing=!p.recycled;
  if(notice!=null&&!notice.IsDisposed){
   if(notice.Age<45)return;
   notice.Close();notice=null;
  }
  var alarm=data.alarms.Where(a=>!a.delivered&&a.due<=now).OrderBy(a=>a.due).FirstOrDefault();
  if(alarm==null)return;
  if(alarm.period>0&&InactiveSeconds()>180){alarm.due=now.AddMinutes(alarm.period);Save();return;}
  if(alarm==current){
   world.StudyTime(alarm.minutes);data.minutes+=alarm.minutes;
  }
  if(alarm.period>0)alarm.due=now.AddMinutes(alarm.period);
  else alarm.delivered=true;
  Done(alarm.path==null?Trade.钟表匠:Trade.邮递员,"已送达 · "+alarm.kind);
  notice=new LetterCard(alarm);Watch(notice);
  notice.act=()=>Guard(()=>{if(alarm.path!=null){if(!File.Exists(alarm.path))throw new FileNotFoundException("原文件已移动，请检查原路径。");Locate(alarm.path);}});
  notice.again=()=>Guard(()=>{
   if(alarm.period>0){alarm.due=DateTime.Now.AddMinutes(10);Save();return;}
   data.alarms.Add(new ToolAlarm{kind="定时提醒",text=alarm.text,path=alarm.path,due=DateTime.Now.AddMinutes(10)});Save();
  });
  if(!desk.testMode)notice.Show();
 }
 bool OfficeTool(string name){
  switch(name){
   case "快速计算":
    Page(name,"支持加减乘除、括号及百分数。按 Enter 计算。",Trade.工程师);
    var expr=desk.Input("",false);var line=desk.Label("",62);string result="";
    Action calc=()=>{result=QuickMath.Eval(expr.Text).ToString("G29",CultureInfo.InvariantCulture);line.Text="=   "+result;Done(Trade.工程师,"算好了");};
    var r=desk.Row();desk.Button(r,"计算",calc,106,true);desk.Button(r,"复制结果",()=>Copy(result));
    expr.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Guard(calc);}};expr.Focus();return true;
   case "字数统计":
    Page(name,"粘贴一段文字，或者只统计选中的部分。",Trade.图书管理员);
    var input=desk.Input("",true,214);var info=desk.Label("",60);string previous=null;
    desk.refresh=()=>{
     var text=input.SelectionLength>0?input.SelectedText:input.Text;if(text==previous)return;previous=text;
     info.Text=(input.SelectionLength>0?"选中  ·  ":"")+"字符 "+new StringInfo(text).LengthInTextElements+"    不计空白 "+text.Count(c=>!char.IsWhiteSpace(c))+
      "    汉字 "+Regex.Matches(text,@"[\u3400-\u9fff]").Count+"    英文单词 "+Regex.Matches(text,@"[A-Za-z]+(?:['-][A-Za-z]+)*").Count;
    };
    desk.Button(desk.Row(),"复制统计",()=>{Copy(info.Text);Done(Trade.图书管理员,"统计已复制");});input.Focus();return true;
   case "番茄钟":case "专注陪伴":case "久坐提醒":case "喝水提醒":case "定时提醒":case "墨灵邮局":Alarms(name);return true;
   case "剪贴板收藏":Pocket(true);return true;
   case "桌面便签":case "待办清单":Notes(name=="桌面便签");return true;
   case "快速启动":Launcher();return true;
  }return false;
 }
 void Alarms(string name){
  bool focus=name=="番茄钟"||name=="专注陪伴",mail=name=="墨灵邮局";
  Page(name,focus?"专注时墨灵会安静读书，结束后补充建筑墨水并尝试组织野餐。":"到点自动送达，退出期间错过的信件会在下次启动时送来。",mail?Trade.邮递员:Trade.钟表匠);
  var time=desk.Label("累计专注 "+data.minutes+" 分钟   ·   当前提醒与已送达记录",36);
  var box=desk.List(165);
  foreach(var item in data.alarms.OrderBy(a=>a.delivered).ThenBy(a=>a.due))box.Items.Add(item);
  if(box.Items.Count>0)box.SelectedIndex=0;
  var r=desk.Row();desk.Button(r,focus?"开始专注":"新增"+name,()=>NewAlarm(name,null),148,true);
  desk.Button(r,"取消 / 移除",()=>{
   var a=box.SelectedItem as ToolAlarm;if(a==null)return;
   if(a==Focus)foreach(var p in world.Team)p.focusing=false;
   data.alarms.Remove(a);Save();Alarms(name);
  });
  desk.Button(r,"查看",()=>{
   var a=box.SelectedItem as ToolAlarm;if(a==null)return;
   MessageBox.Show(desk,a.text+(a.path==null?"":"\n"+a.path)+(a.period>0?"\n每 "+a.period+" 分钟":""),a.kind);
   if(a.delivered&&a.path!=null&&File.Exists(a.path))Locate(a.path);
  },76);
  desk.Button(r,"刷新",()=>Alarms(name),74);
  if(mail)desk.Button(desk.Row(),"附带一个文件",()=>{var f=Files("文件|*.*",false);if(f.Length>0)NewAlarm(name,f[0]);},162);
  if(Focus!=null){
   var active=Focus;
   desk.refresh=()=>{time.Text=active.delivered?"专注完成  ·  "+data.minutes+" 分钟":active.kind+"   "+TimeSpan.FromSeconds(Math.Max(0,(active.due-DateTime.Now).TotalSeconds)).ToString(@"hh\:mm\:ss")+"   ·   累计 "+data.minutes+" 分钟";};
  }
 }
 void NewAlarm(string kind,string path){
  bool focus=kind=="专注陪伴"||kind=="番茄钟",repeat=kind=="久坐提醒"||kind=="喝水提醒";
  if(focus&&Focus!=null)throw new InvalidOperationException("已经在专注了，请先结束当前一轮。");
  if(repeat&&data.alarms.Any(a=>a.kind==kind))throw new InvalidOperationException("已存在相同提醒，请先移除原有提醒。");
  Page(kind,path==null?"选择时间，填写想让墨灵捎来的话。":"邮局记住文件原路径，不复制文件。到时可直接定位。",Trade.钟表匠);
  var msg=desk.Input(focus?"休息一下吧，我们替你做了些建筑墨水。":kind=="久坐提醒"?"起身和我们一起伸个懒腰吧。":kind=="喝水提醒"?"该喝一口水了。":"",true,91);
  desk.Label(focus?"这一轮专注多少分钟":repeat?"间隔分钟 · 离开电脑三分钟以上会顺延":"本地送达时间");
  var row=desk.Row();
  var minutes=new NumericUpDown{Minimum=1,Maximum=720,Value=focus?25:kind=="喝水提醒"?40:55};
  var due=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd HH:mm:ss",Value=DateTime.Now.AddHours(1),Width=250};
  row.Controls.Add(focus||repeat?(Control)minutes:due);
  desk.Button(desk.Row(),focus?"开始专注":"交给墨灵",()=>{
   var now=DateTime.Now;int n=(int)minutes.Value;var at=focus||repeat?now.AddMinutes(n):due.Value;
   if(at<=now)throw new ArgumentException("请选择未来的时间。");
   var text=msg.Text.Trim();if(text==""&&path==null)throw new ArgumentException("请写点内容。");
   data.alarms.Add(new ToolAlarm{kind=kind,due=at,text=text.Length==0?"你的文件送到了。":text,path=path,period=repeat?n:0,minutes=focus?n:0});
   Save();Alarms(kind);Done(kind=="墨灵邮局"?Trade.邮递员:Trade.钟表匠,"约好 "+at.ToString("MM/dd HH:mm"));
  },168,true);
 }
 void Notes(bool notes){
  var list=notes?data.notes:data.todo;
  Page(notes?"桌面便签":"待办清单",notes?"便签在本机保存，可贴在屏幕上。关掉便签窗口仍可从这里找回。":"选一件完成的小事，让墨灵替你盖章。",notes?Trade.图书管理员:Trade.印刷师);
  var box=desk.List(200);foreach(var line in list)box.Items.Add(line.Replace("\r","").Replace("\n"," "));
  if(list.Count>0)box.SelectedIndex=0;
  Action<bool> edit=existing=>{
   int i=box.SelectedIndex;if(i<0&&existing)return;
   string value=Ask(notes?"便签内容":"待办内容",existing?list[i]:"",notes);
   if(string.IsNullOrWhiteSpace(value))return;
   if(existing)list[i]=value;else list.Add(value);Save();Notes(notes);Done(Trade.图书管理员,"记下来了");
  };
  var row=desk.Row();desk.Button(row,"新增",()=>edit(false),89,true);desk.Button(row,"编辑",()=>edit(true),89);
  desk.Button(row,notes?"贴在桌面":"完成 / 重开",()=>{
   int i=box.SelectedIndex;if(i<0)return;
   if(notes){
    var f=new Form{Text="墨灵便签",Icon=Program.Badge,TopMost=true,ShowInTaskbar=false,ClientSize=new Size(268,191),FormBorderStyle=FormBorderStyle.SizableToolWindow};
    f.Controls.Add(new TextBox{Dock=DockStyle.Fill,Font=DeskPanel.Body,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Text=list[i],BackColor=Color.LemonChiffon,BorderStyle=BorderStyle.None});
    Watch(f);f.Show();
   }else{list[i]=list[i].StartsWith("✓ ")?list[i].Substring(2):"✓ "+list[i];Save();Notes(false);Done(Trade.印刷师,"清单已更新");}
  },132);
  desk.Button(row,"移除",()=>{int i=box.SelectedIndex;if(i>=0&&Confirm("移除这一条记录？")){list.RemoveAt(i);Save();Notes(notes);}},92);
 }
 void Launcher(){
  Page("快速启动","选择常用程序或快捷方式，双击启动。不会自动执行收到的文件。",Trade.工程师);
  var box=desk.List(220);box.Items.AddRange(data.launch.ToArray());
  if(box.Items.Count>0)box.SelectedIndex=0;
  Action open=()=>{if(box.SelectedIndex<0)return;string p=(string)box.SelectedItem;StartItem(p);Done(Trade.工程师,"已请求启动 "+Path.GetFileName(p));};
  var row=desk.Row();desk.Button(row,"启动",open,99,true);box.DoubleClick+=(s,e)=>Guard(open);
  desk.Button(row,"添加程序",()=>{foreach(var p in Programs())if(!data.launch.Contains(p))data.launch.Add(p);Save();Launcher();});
  desk.Button(row,"移除",()=>{if(box.SelectedIndex>=0){data.launch.RemoveAt(box.SelectedIndex);Save();Launcher();}});
 }
 string[] Programs(){
  using(var pick=new OpenFileDialog{Multiselect=true,DereferenceLinks=false,Filter="程序和快捷方式|*.exe;*.lnk",RestoreDirectory=true}){
   return pick.ShowDialog(desk)==DialogResult.OK?pick.FileNames:new string[0];}
 }
 static void StartItem(string path){
  if(!File.Exists(path)||!(DeskFiles.Ext(path)==".exe"||DeskFiles.Ext(path)==".lnk"))throw new IOException("请选择有效程序或快捷方式。");
  Process.Start(new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(path)});
 }
}
