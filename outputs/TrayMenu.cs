using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class World {
 VillageTray MakeTray(Workshop tools){
  var menu=new VillageTray();
  if(tools!=null)tools.Attach(menu);
  else if(lab==0)menu.Items.Add("工坊未能启动").Enabled=false;
  var daily=menu.Branch("daily","桌边互动");
  var games=menu.Branch("games","游戏与活动");
  var build=menu.Branch("build","桌面建造");
  var journal=menu.Branch("journal","观察与收藏");
  var prefs=menu.Branch("settings","墨灵设置");

  CompanionMenu(daily);
  if(lab==0||testing)daily.DropDownItems.Insert(2,DressMenu());
  ToolStripMenuItem ensemble=null;
  if((lab==0||testing)&&Ensemble.Local!=null){
   ensemble=new ToolStripMenuItem(Ensemble.Local.title){Name="ensemble"};
   ensemble.DropDownItems.Add("…");
   ensemble.DropDownOpening+=(s,e)=>FillActMenu(ensemble.DropDownItems,null);
   daily.DropDownItems.Insert(3,ensemble);
  }
  SetupWorks(build);
  journal.DropDownItems.Add("墨灵观察册",null,(s,e)=>{Inspect(pets[0]);tabs.SelectedIndex=0;}).Name="reader";
  AddBay(games,journal);
  agenda.Name="agenda";journal.DropDownItems.Add(agenda);
  agenda.DropDownItems.Add("正在翻阅…");
  agenda.DropDownOpening+=(s,e)=>Agenda();
  journal.DropDownItems.Add(new ToolStripSeparator());
  journal.DropDownItems.Add("历史年表",null,(s,e)=>OpenBook()).Name="history";

  var play=games.DropDownItems;
  play.Add("墨灵台球  ·  至少 4 只",null,(s,e)=>Play()).Name="pool";
  groupMenu.Name="group";play.Add(groupMenu);
  for(int i=0;i<events.Length;i++){
   int kind=i;
   groupMenu.DropDownItems.Add(events[i],null,(s,e)=>{
    if(!Call(kind,clock.Elapsed.TotalSeconds,true))tray.ShowBalloonTip(2300,"暂时无法集合","请显示并继续运行，舞会和探险至少需要两只，其他活动至少三只。研究活动还需要应用快捷方式。",ToolTipIcon.Info);
   });
  }
  groupMenu.DropDownItems.Add(new ToolStripSeparator());
  groupMenu.DropDownItems.Add("结束活动",null,(s,e)=>Finish(clock.Elapsed.TotalSeconds));
  play.Add("放烟花",null,(s,e)=>Fireworks(clock.Elapsed.TotalSeconds)).Name="fireworks";
  play.Add(new ToolStripSeparator());
  play.Add("召集到快捷方式",null,(s,e)=>{foreach(var p in pets)Begin(p,3,0,50);}).Name="gather";

  var forms=new ToolStripMenuItem("变形");
  var colors=new ToolStripMenuItem("变色");
  prefs.DropDownItems.Add(forms);prefs.DropDownItems.Add(colors);
  forms.DropDownItems.Add("随动作变化",null,(s,e)=>forced=-1);
  for(int i=0;i<names.Length;i++){int k=i;forms.DropDownItems.Add(names[i],null,(s,e)=>forced=k);}
  colors.DropDownItems.Add("自动",null,(s,e)=>tint=-1);
  int j=0;
  foreach(string name in new[]{"墨黑","紫罗兰","青绿","玫红","湖蓝","橘色"}){
   int k=j++;colors.DropDownItems.Add(name,null,(s,e)=>tint=k);
  }
  colors.DropDownItems.Add("自选颜色…",null,(s,e)=>{using(var dialog=new ColorDialog{FullOpen=true})if(dialog.ShowDialog()==DialogResult.OK){custom=dialog.Color;tint=-2;}});
  forms.DropDownOpening+=(s,e)=>MarkChoice(forms,forced+1);
  colors.DropDownOpening+=(s,e)=>MarkChoice(colors,tint==-2?colors.DropDownItems.Count-1:tint+1);
  prefs.DropDownItems.Add(new ToolStripSeparator());
  var weatherSwitch=new ToolStripMenuItem("天气跟随硬件负载"){Checked=autoSky,CheckOnClick=true};
  weatherSwitch.CheckedChanged+=(s,e)=>{autoSky=weatherSwitch.Checked;nextWeather=0;};
  prefs.DropDownItems.Add(weatherSwitch);
  prefs.DropDownOpening+=(s,e)=>weatherSwitch.Text="天气跟随硬件负载"+(autoSky?"  ·  CPU "+cpu+"%  内存 "+mem+"%":"");
  SocietyMenu(journal,games,prefs);
  menu.Divide();
  var pause=menu.Items.Add("暂停生活");pause.Name="pause";
  pause.Click+=(s,e)=>{paused=!paused;if(paused)clock.Stop();else clock.Start();};
  var hide=menu.Items.Add("隐藏墨灵");hide.Name="hide";
  hide.Click+=(s,e)=>hidden=!hidden;
  menu.Items.Add("退出墨灵",null,(s,e)=>ExitThread()).Name="exit";
  menu.Opening+=(s,e)=>{
   if(ensemble!=null)ensemble.Available=pets.Any(p=>p.inEnsemble&&!p.recycled);
   pause.Text=paused?"继续生活":"暂停生活";
   hide.Text=hidden?"显示墨灵":"隐藏墨灵";
   menu.Summary=lab!=0&&!testing?"试玩 · 不存档":presenting?"演示中":hidden?"已隐藏":paused?"已暂停":pets.Count(p=>!p.recycled)+" 只  ·  "+climate;
   menu.NewFind=stash.unseen!=0;
  };
  menu.Prime();
  return menu;
 }
 static void MarkChoice(ToolStripMenuItem menu,int selected){
  for(int i=0;i<menu.DropDownItems.Count;i++)((ToolStripMenuItem)menu.DropDownItems[i]).Checked=i==selected;
 }
}

// Keep the platform's tray popup, keyboard navigation, placement and scrolling.
// All graphics are painted on demand, without a resident animation timer.
sealed class VillageTray:ContextMenuStrip {
 public string Summary="";
 public bool Hotkey,NewFind;
 readonly GardenArt art;
 public VillageTray(){
  art=new GardenArt(this);
  Items.Add(new MeadowHeader(this));
 }
 public ToolStripMenuItem Branch(string name,string title){
  var row=new ToolStripMenuItem(title){Name=name};
  Items.Add(row);return row;
 }
 // NotifyIcon asks for the preferred size before it raises Opening.
 public void Prime(){art.Prepare();}
 public void Divide(){Items.Add(new ToolStripSeparator());}
 protected override void OnOpening(CancelEventArgs e){
  base.OnOpening(e);
  if(!e.Cancel)art.Prepare();
 }
 protected override void Dispose(bool disposing){
  base.Dispose(disposing);
  if(disposing&&art!=null)art.Release();
 }
 sealed class MeadowHeader:ToolStripItem {
  readonly VillageTray menu;
  public MeadowHeader(VillageTray menu){this.menu=menu;AutoSize=true;Margin=Padding.Empty;AccessibleName="墨灵";}
  public override bool CanSelect{get{return false;}}
  public override Size GetPreferredSize(Size proposed){
   return new Size(menu.art.Px(228),menu.art.Px(66));
  }
 }
}

sealed class GardenArt:ToolStripRenderer {
 readonly VillageTray root;
 // Submenus retain their font when closed. Keep each DPI's fonts alive until
 // the entire tray is disposed, including after dragging to another display.
 readonly System.Collections.Generic.Dictionary<int,Font> fonts=new System.Collections.Generic.Dictionary<int,Font>();
 Font label,small,title;
 float scale=1;
 static Color RGB(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
 static readonly Color paper=RGB(0xfffae9),brown=RGB(0x594934),green=RGB(0x207966),coral=RGB(0xbc5744);
 public GardenArt(VillageTray menu){root=menu;}
 public int Px(float value){return (int)Math.Round(value*scale);}
 [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(Point pt,uint flags);
 [DllImport("shcore.dll")]static extern int GetDpiForMonitor(IntPtr h,int mode,out uint x,out uint y);
 public void Release(){
  foreach(var f in fonts.Values)f.Dispose();
  fonts.Clear();
 }
 Font Face(int pixels,bool bold=false){
  int key=bold?-pixels:pixels;
  Font f;
  if(!fonts.TryGetValue(key,out f))fonts[key]=f=new Font("Microsoft YaHei UI",pixels,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
  return f;
 }
 public void Prepare(){
  var cursor=Cursor.Position;
  uint dx,dy;
  float dpi=GetDpiForMonitor(MonitorFromPoint(cursor,2),0,out dx,out dy)==0?dx/96f:1f;
  // Leave room for the taskbar even on low-height displays at large scaling.
  Fit(dpi,Screen.FromPoint(cursor).WorkingArea.Height);
 }
 internal void Fit(float dpi,int height){
  float next=Math.Min(dpi,Math.Max(.8f,(height-12)/486f));
  if(label==null||next!=scale){
   scale=next;
   label=Face(Px(15));small=Face(Px(12));title=Face(Px(21),true);
   Setup(root,true);
  }
  root.PerformLayout();
 }
 void Setup(ToolStripDropDownMenu popup,bool main){
  popup.SuspendLayout();
  if(popup.Renderer!=this)popup.Renderer=this;
  popup.SizeChanged-=Outline;
  popup.SizeChanged+=Outline;
  popup.Font=label;popup.BackColor=paper;popup.ForeColor=brown;
  popup.ShowImageMargin=false;
  int minWidth=Px(main?248:182);
  foreach(ToolStripItem item in popup.Items){
   var row=item as ToolStripMenuItem;
   if(row==null)continue;
   row.Padding=new Padding(0,Px(main?8:6),0,Px(main?8:6));
   int measured=TextRenderer.MeasureText(row.Text,label,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;
   minWidth=Math.Max(minWidth,measured+Px(main?80:string.IsNullOrEmpty(row.ShortcutKeyDisplayString)?63:126));
   if(!row.HasDropDownItems)continue;
   row.DropDownOpening-=RefreshBranch;
   row.DropDownOpening+=RefreshBranch;
  }
  popup.MinimumSize=new Size(minWidth,0);
  popup.ResumeLayout(true);
  popup.PerformLayout();
  // DropDownMenu measures the longest caption independently of MinimumSize.
  // Fill the remaining bounds so the complete visible row is clickable.
  if(!main){
   popup.SuspendLayout();
   int inset=0;
   foreach(var entry in popup.Items.OfType<ToolStripMenuItem>()){
    if(entry.Available){inset=Math.Max(0,popup.Width-entry.Width-1);break;}
   }
   foreach(var entry in popup.Items.OfType<ToolStripMenuItem>())entry.Padding=new Padding(0,Px(6),inset,Px(6));
   popup.ResumeLayout(true);
  }
  Shape(popup);
 }
 void RefreshBranch(object sender,EventArgs e){
  // Memory and wardrobe rows are rebuilt by their owners just before opening.
  Setup((ToolStripDropDownMenu)((ToolStripMenuItem)sender).DropDown,false);
 }
 void Outline(object sender,EventArgs e){Shape((ToolStrip)sender);}
 void Shape(ToolStrip popup){
  if(popup.Width<4||popup.Height<4)return;
  using(var outline=Round(0,0,popup.Width,popup.Height,Px(popup==root?21:15))){
   popup.Region=new Region(outline);
  }
 }
 static GraphicsPath Round(float x,float y,float w,float h,float r){
  var path=new GraphicsPath();float d=Math.Max(1,Math.Min(Math.Min(w,h),2*r));
  path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
  path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
  path.CloseFigure();return path;
 }
 static void Pill(Graphics g,Color c,float x,float y,float w,float h,float radius){
  using(var shape=Round(x,y,w,h,radius))using(var b=new SolidBrush(c))g.FillPath(b,shape);
 }
 static void Oval(Graphics g,int c,float x,float y,float w,float h){
  using(var b=new SolidBrush(RGB(c)))g.FillEllipse(b,x,y,w,h);
 }
 static void Type(Graphics g,string text,Font font,Color color,Rectangle area,TextFormatFlags align){
  TextRenderer.DrawText(g,text,font,area,color,align|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.PreserveGraphicsClipping);
 }
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
  var g=e.Graphics;using(var background=new SolidBrush(paper))g.FillRectangle(background,e.AffectedBounds);
  if(e.ToolStrip==root&&root.Items.Count>0){
   var state=g.Save();g.TranslateTransform(Px(4),root.Items[0].Bounds.Top);
   Banner(g,root.Width-Px(8));
   g.Restore(state);
  }
 }
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var edge=Round(1,1,e.ToolStrip.Width-2,e.ToolStrip.Height-2,Px(e.ToolStrip==root?20:14)))
  using(var p=new Pen(RGB(0xe5d6b5),Math.Max(1,scale*1.6f)))g.DrawPath(p,edge);
 }
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=new Pen(RGB(0xe2d4b6),1.6f*scale){DashStyle=DashStyle.Dot,DashCap=DashCap.Round}){
   g.DrawLine(p,Px(14),e.Item.Height/2,Math.Min(e.Item.Width,e.ToolStrip.ClientSize.Width)-Px(14),e.Item.Height/2);
  }
 }
 void Banner(Graphics g,int w){
  var saved=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  g.ScaleTransform(scale,scale);float width=w/scale;
  using(var sky=Round(3,3,width-6,57,16)){
   using(var mint=new SolidBrush(RGB(0x86d9bc)))g.FillPath(mint,sky);
   g.SetClip(sky,CombineMode.Intersect);
   Oval(g,0x70c8a4,-42,43,187,48);Oval(g,0x66bea2,90,41,220,63);
   Oval(g,0xffd46a,width-37,-13,46,45);
   for(int i=0;i<3;i++)Oval(g,0xfff9dd,width-79+i*10,10-(i%2)*4,16,9+i%2*4);
   Oval(g,0x409d88,15,46,45,7);
   ToolArt.Blob(g,37,35,1.27f,Color.Black,.42,1);
   Flower(g,19,23,1);Flower(g,width-18,48,.72f);
   Flower(g,54,46,.52f);
  }
  g.Restore(saved);
  int badge=TextRenderer.MeasureText(g,root.Summary,small,Size.Empty,TextFormatFlags.NoPadding).Width+Px(22);
  Pill(g,RGB(0xfffbed),w-Px(28)-badge,Px(21),badge,Px(24),Px(12));
  Type(g,root.Summary,small,green,new Rectangle(w-Px(28)-badge,Px(21),badge,Px(24)),TextFormatFlags.HorizontalCenter);
  Type(g,"墨灵",title,RGB(0x225a50),new Rectangle(Px(66),Px(3),w-badge-Px(94),Px(56)),TextFormatFlags.Left);
 }
 static void Flower(Graphics g,float x,float y,float k){
  var saved=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(k,k);
  for(int i=0;i<5;i++){g.RotateTransform(72);g.FillEllipse(Brushes.FloralWhite,-2.6f,-7,5.2f,7);}
  Oval(g,0xffb737,-2.7f,-2.7f,5.4f,5.4f);g.Restore(saved);
 }

 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  var row=(ToolStripMenuItem)e.Item;
  bool main=row.Owner==root,hot=row.Enabled&&(row.Selected||row.Pressed),exit=row.Name=="exit";
  var g=e.Graphics;var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  int w=Math.Min(row.Width,e.ToolStrip.ClientSize.Width-row.Bounds.Left),h=row.Height;
  if(hot)Pill(g,RGB(exit?0xffe1cb:0xffe080),Px(6),1,w-Px(12),h-2,h/2);
  var ink=!row.Enabled?RGB(0x948c79):exit?coral:row.Checked?green:brown;
  string hotkey=main?(row.Name=="workshop"&&root.Hotkey?"Ctrl+Alt+M":null):row.ShortcutKeyDisplayString;
  bool hint=!string.IsNullOrEmpty(hotkey);
  int left=Px(main?49:31);
  Type(g,row.Text,label,ink,new Rectangle(left,0,w-left-Px(hint?93:26),h),TextFormatFlags.Left);
  if(hint)Type(g,hotkey,small,RGB(0x83765a),new Rectangle(w-Px(96),0,Px(78),h),TextFormatFlags.Right);
  if(main&&row.Name=="journal"&&root.NewFind){
   Pill(g,RGB(0xe77854),w-Px(64),h/2-Px(10),Px(28),Px(20),Px(10));
   Type(g,"新",small,Color.White,new Rectangle(w-Px(64),h/2-Px(10),Px(28),Px(20)),TextFormatFlags.HorizontalCenter);
  }
  if(row.HasDropDownItems){
   using(var p=new Pen(hot?brown:RGB(0xaa9876),2*scale){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
    float x=w-22*scale,y=h*.5f;
    g.DrawLines(p,new[]{new PointF(x-2*scale,y-4*scale),new PointF(x+2*scale,y),new PointF(x-2*scale,y+4*scale)});
   }
  }
  g.TranslateTransform(Px(main?26:16),h*.5f);g.ScaleTransform(scale,scale);
  if(main)Symbol(g,row.Name,row.Text);
  else if(!string.IsNullOrEmpty(row.Name))Token(g,row.Name);
  else if(row.Checked){
   Oval(g,0x44ae8f,-8,-8,16,16);
   using(var p=Stroke(Color.White,2))g.DrawLines(p,new[]{new Point(-4,0),new Point(-1,3),new Point(4,-3)});
  }else if(row.CheckOnClick){
   using(var p=Stroke(RGB(0xcbbf9d),1.6f))g.DrawEllipse(p,-7,-7,14,14);
  }
  g.Restore(state);
 }
 // Text, indicators and arrows share the same inset, independent of the
 // system check gutter. Keep the scroll buttons' own arrows on tall lists.
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){if(!(e.Item is ToolStripMenuItem))base.OnRenderItemText(e);}
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){if(!(e.Item is ToolStripMenuItem))base.OnRenderArrow(e);}
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){}
 static Pen Stroke(Color c,float width){return new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};}
 static void Token(Graphics g,string key){
  using(var teal=Stroke(green,1.7f))
  using(var gold=Stroke(RGB(0xe59d41),1.8f))
  using(var light=Stroke(paper,1.7f)){
   switch(key){
    case "fish":
     Oval(g,0x54b9c4,-8,-5,13,10);
     g.FillPolygon(Brushes.CadetBlue,new[]{new Point(2,0),new Point(9,-5),new Point(9,5)});
     Oval(g,0x234e51,-5,-2,2,2);break;
    case "pool":
     Oval(g,0x404449,-8,-8,16,16);Oval(g,0xfff9e6,-5,-6,9,10);
     Oval(g,0x404449,-2,-4,3,3);Oval(g,0x404449,-2,-1,3,3);break;
    case "group":
     ToolArt.Blob(g,-3,0,.4f,Color.Black,.8);ToolArt.Blob(g,4,3,.34f,Color.Black,1.3);break;
    case "fireworks":
     for(int i=0;i<8;i++){g.RotateTransform(45);g.DrawLine(i%2==0?gold:teal,0,4,0,i%2==0?8:6);}
     Oval(g,0xfa8e71,-2,-2,4,4);break;
    case "gather":
     g.DrawLine(teal,-4,1,-3,7);
     g.FillPolygon(Brushes.LightCoral,new[]{new Point(-7,-2),new Point(6,-7),new Point(6,6),new Point(-7,3)});
     g.DrawLine(gold,6,-6,6,6);break;
    case "letter":
     Pill(g,RGB(0xe4a355),-8,-6,16,12,2);
     g.DrawLines(light,new[]{new Point(-7,-4),new Point(0,1),new Point(7,-4)});break;
    case "sandbox":
     Pill(g,RGB(0xe7b076),-8,1,16,6,2);
     g.DrawLine(teal,-3,-7,-3,2);Pill(g,RGB(0xf38964),-3,-7,9,5,2);break;
    case "reader":
     using(var handle=Stroke(RGB(0x4b9e98),3))g.DrawLine(handle,2,2,7,7);
     Oval(g,0xa5e0dc,-8,-8,12,12);g.DrawEllipse(teal,-8,-8,12,12);g.DrawLine(light,-5,-4,-4,-5);break;
    case "outfits":
     g.DrawArc(teal,-3,-9,6,6,180,270);g.DrawLine(teal,0,-3,0,-1);
     g.DrawLines(teal,new[]{new Point(0,-1),new Point(9,6),new Point(-9,6),new Point(0,-1)});break;
    case "case":
     Pill(g,RGB(0xae7654),-8,-6,16,13,3);Pill(g,RGB(0xf5b65c),-8,-6,16,6,2);
     Pill(g,paper,-2,-1,4,5,1);break;
    case "agenda":
     Oval(g,0x419e90,-8,-8,16,16);g.DrawLine(light,0,-5,0,0);g.DrawLine(light,0,0,4,2);break;
    case "notes":case "history":
     g.ScaleTransform(.73f,.73f);g.RotateTransform(-8);
     if(key=="notes")g.RotateTransform(14);
     Symbol(g,"journal",null);break;
    case "museum":
     g.FillPolygon(Brushes.CadetBlue,new[]{new Point(-9,-2),new Point(0,-8),new Point(9,-2)});
     for(int i=-1;i<=1;i++)g.DrawLine(teal,i*5,0,i*5,5);
     g.DrawLine(gold,-8,7,8,7);break;
    case "water":
     Oval(g,0x72cbd4,-9,-5,18,11);g.DrawArc(light,-6,-2,10,5,60,105);Oval(g,0x60ad7b,2,-6,6,4);break;
    case "plant":
     g.DrawLine(teal,0,-1,0,6);
     Oval(g,0x6eb376,-8,-5,9,6);Oval(g,0x449479,0,-8,8,8);
     Pill(g,RGB(0xc28951),-6,4,12,3,2);break;
    case "eraser":
     g.RotateTransform(35);Pill(g,RGB(0xf19388),-5,-8,10,16,2);Pill(g,RGB(0x6aabbb),-5,-3,10,7,1);break;
    case "paper":
     g.RotateTransform(10);Pill(g,RGB(0xf7dca3),-6,-8,12,16,2);
     for(int i=-1;i<=1;i++)g.DrawLine(gold,-3,i*3,3,i*3);break;
    case "statue":
     g.FillPolygon(Brushes.Goldenrod,new[]{new Point(-6,-9),new Point(7,0),new Point(0,1),new Point(-5,6)});
     g.DrawLine(gold,-1,0,2,6);g.DrawLine(teal,-7,7,7,7);break;
    case "undo":
     g.DrawArc(teal,-6,-5,13,11,-140,240);
     g.DrawLines(teal,new[]{new Point(-6,-7),new Point(-6,-2),new Point(-1,-2)});break;
    case "wipe":
     Pill(g,RGB(0x8fc5d6),-8,-4,16,10,4);Oval(g,0x78c7ba,-4,-9,4,4);Oval(g,0x67afc4,2,-8,3,3);break;
    case "move":
     Pill(g,RGB(0xd5a675),-8,-6,16,13,2);Pill(g,RGB(0xf3ca85),-8,-6,16,5,1);
     g.DrawLine(light,0,-5,0,0);break;
   }
  }
 }
 static void Symbol(Graphics g,string key,string text){
  using(var cream=Stroke(Color.FloralWhite,2)){
   switch(key){
    case "workshop":
     using(var handle=Stroke(RGB(0xab6946),2.5f))g.DrawRectangle(handle,-4,-8,8,5);
     Pill(g,RGB(0xd67d47),-11,-5,22,14,3);Pill(g,RGB(0xffb15c),-11,-5,22,7,3);
     Pill(g,paper,-2,-1,4,5,1);break;
    case "quick":
     g.RotateTransform(-38);
     Pill(g,RGB(0x478eb4),-2,-4,4,16,2);
     g.RotateTransform(38);
     using(var b=new SolidBrush(RGB(0xf5b23b))){
      g.TranslateTransform(4,-4);
      var points=Enumerable.Range(0,10).Select(i=>new PointF((i%2==0?8:4.4f)*(float)Math.Sin(i*Math.PI/5),-(i%2==0?8:4.4f)*(float)Math.Cos(i*Math.PI/5))).ToArray();
      g.FillPolygon(b,points);
     }
     Oval(g,0x68bda0,-14,-1,4,4);Oval(g,0xff9a6e,0,8,3,3);break;
    case "daily":
     ToolArt.Blob(g,0,1,.67f,Color.Black,1);
     Flower(g,7,-6,.7f);break;
    case "games":
     g.RotateTransform(-12);
     Pill(g,RGB(0x52ae9b),-11,-7,22,15,6);
     g.DrawLine(cream,-8,0,-2,0);g.DrawLine(cream,-5,-3,-5,3);
     Oval(g,0xffdc74,2,0,4,4);Oval(g,0xfff8e7,6,-4,3,3);break;
    case "build":
     g.RotateTransform(38);Pill(g,RGB(0xbb7952),-2,-4,4,15,2);
     Pill(g,RGB(0x659ca7),-9,-8,18,8,2);Pill(g,RGB(0x99c9cf),-9,-8,4,8,1);
     g.DrawLine(cream,2,-6,6,-6);break;
    case "journal":
     g.RotateTransform(8);Pill(g,RGB(0xa06949),-9,-10,18,21,3);Pill(g,paper,-7,-6,15,15,2);
     Pill(g,RGB(0xed8c69),-9,-10,18,17,3);
     g.DrawLine(cream,-5,-8,-5,5);g.DrawLine(cream,-1,-5,5,-5);break;
    case "settings":
     using(var petal=Stroke(RGB(0x809aca),4.5f))
      for(int i=0;i<8;i++){g.RotateTransform(45);g.DrawLine(petal,0,5,0,8);}
     Oval(g,0x809aca,-8,-8,16,16);Oval(g,0xfffae9,-3.5f,-3.5f,7,7);break;
    case "pause":
     Oval(g,0x62b99a,-10,-10,20,20);
     if(text.StartsWith("继续"))g.FillPolygon(Brushes.FloralWhite,new[]{new Point(-3,-5),new Point(5,0),new Point(-3,5)});
     else{g.DrawLine(cream,-2,-4,-2,4);g.DrawLine(cream,2,-4,2,4);}break;
    case "hide":
     using(var p=Stroke(RGB(0x618f9a),2)){
      g.DrawBezier(p,-10,0,-5,9,5,9,10,0);
      if(text.StartsWith("隐藏")){g.DrawBezier(p,-10,0,-5,-9,5,-9,10,0);Oval(g,0x618f9a,-3.5f,-3.5f,7,7);}
      else for(int i=-1;i<=1;i++)g.DrawLine(p,i*6,6-i*i,i*8,9-i*i);
     }break;
    case "exit":
     using(var p=Stroke(coral,2.4f)){g.DrawArc(p,-8,-7,16,16,-55,290);g.DrawLine(p,0,-10,0,-1);}break;
   }
  }
 }
}
