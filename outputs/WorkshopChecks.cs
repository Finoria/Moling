using System;
using System.IO;
using System.Linq;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Collections.Generic;

// Only synthetic images and files under a unique test root. No clipboard, actual
// shutdown, saved desktop, sound, browser or third-party windows in these checks.
partial class Workshop {
 static readonly CancellationToken none=CancellationToken.None;
 static void Expect(bool ok,string label){if(!ok)throw new Exception(label);}
 static void Reject(Action action,string label){bool failed=false;try{action();}catch{failed=true;}Expect(failed,label);}
 static void Stage(Form panel,string name){
  panel.PerformLayout();panel.Refresh();Application.DoEvents();
  using(var b=new Bitmap(panel.Width,panel.Height)){panel.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save("work/"+name+".png",ImageFormat.Png);}
 }
 static string PathIn(string dir,string name){return Path.Combine(dir,name);}
 public static void Checks(){
  var log=new StringBuilder();
  try{
   string tmp=Path.GetFullPath("work/ink-test-"+Guid.NewGuid().ToString("N").Substring(0,8));Directory.CreateDirectory(tmp);
   var first=PathIn(tmp,"墨灵 A.png");var second=PathIn(tmp,"B.png");
   using(var image=new Bitmap(520,140))using(var g=Graphics.FromImage(image))using(var f=new Font("Arial",57,FontStyle.Bold,GraphicsUnit.Pixel)){
    g.Clear(Color.White);g.DrawString("MOLING 2026",f,Brushes.Black,10,21);image.Save(first);
    var read=Task.Run(()=>DeskImages.Ocr(image,true)).GetAwaiter().GetResult();
    log.AppendLine("OCR "+read);Expect(read.Replace(" ","").Contains("2026"),"OCR");
    g.Clear(Color.White);g.DrawString("墨灵工坊",f,Brushes.Black,10,25);
    var zh=Task.Run(()=>DeskImages.Ocr(image)).GetAwaiter().GetResult();
    log.AppendLine("OCR default "+zh);Expect(!string.IsNullOrWhiteSpace(zh),"default OCR produced no text");
    g.Clear(Color.CadetBlue);g.FillRectangle(Brushes.Gold,255,0,265,140);image.Save(second);
    var colors=ColorsOf(image);Expect(colors.Length>=2&&colors.Any(c=>c.R>230&&c.G>180),"swatches");
    using(var seal=Stamp("墨团","庆祝",77))Expect(seal.GetPixel(1,1).A==0&&seal.Width==300,"stamp alpha");
   }
   string code="墨灵测试 Moling 2026";
   using(var qr=DeskImages.QR(code))Expect(DeskImages.Decode(qr)==code,"QR unicode");
   using(var page=new Bitmap(330,970))using(var g=Graphics.FromImage(page)){
    var rng=new Random(251);g.Clear(Color.White);
    for(int i=0;i<500;i++)g.FillRectangle(Brushes.Black,rng.Next(302),rng.Next(960),rng.Next(8,55),rng.Next(1,6));
    using(var top=page.Clone(new Rectangle(0,0,330,620),PixelFormat.Format32bppArgb))
    using(var bottom=page.Clone(new Rectangle(0,350,330,620),PixelFormat.Format32bppArgb)){
     int shift=DeskImages.Shift(top,bottom);Expect(shift==350&&DeskImages.Shift(top,top)==0,"overlap "+shift);
     using(var merged=DeskImages.Append(top,bottom,shift)){
      Expect(merged.Height==970,"height");
      for(int i=0;i<1000;i++){int x=rng.Next(330),y=rng.Next(970);Expect(merged.GetPixel(x,y)==page.GetPixel(x,y),"pixel");}
     }
    }
   }
   log.AppendLine("Long capture alignment, palette, QR, stamp PASS");
   var pair=new[]{first,second};
   foreach(string type in new[]{"JPG","PNG","BMP"}){
    string result=PathIn(tmp,"resized."+type);DeskFiles.ConvertFile(first,result,type,84,130,0,none);
    using(var b=Image.FromFile(result))Expect(b.Width==130&&b.Height==35,"resize "+type);
   }
   string pdf=PathIn(tmp,"book.pdf");DeskFiles.Pdf(pair,pdf,none);var doc=Encoding.ASCII.GetString(File.ReadAllBytes(pdf));
   Expect(doc.StartsWith("%PDF-")&&doc.Contains("/Count 2")&&doc.EndsWith("%%EOF\n"),"PDF");
   foreach(bool vertical in new[]{true,false}){
    string output=PathIn(tmp,vertical?"long.png":"wide.png");DeskFiles.Join(pair,output,vertical,none);
    using(var pic=new Bitmap(output))Expect(pic.Width==(vertical?520:1040)&&pic.Height==(vertical?280:140),"join");
   }
   if(File.Exists(DeskFiles.Media)){
    var video=PathIn(tmp,"sample 01.mp4");
    var start=new ProcessStartInfo(DeskFiles.Media,"-hide_banner -loglevel error -nostdin -f lavfi -i testsrc2=size=160x120:rate=12 -t 1 -c:v libx264 -threads 2 \""+video+"\""){CreateNoWindow=true,UseShellExecute=false};
    using(var p=Process.Start(start)){Expect(p.WaitForExit(20000)&&p.ExitCode==0,"video fixture");}
    foreach(string format in new[]{"MP4","MKV","WebM","GIF","WebP"}){
     string path=PathIn(tmp,"输出."+format);DeskFiles.ConvertFile(format=="WebP"?second:video,path,format,86,128,1,none);
     Expect(new FileInfo(path).Length>50,format);
     if(format=="GIF")using(var a=Image.FromFile(path))Expect(a.GetFrameCount(FrameDimension.Time)>1,"animation");
     if(format=="WebP")using(var a=DeskFiles.Open(path,none))Expect(a.Width==128,"WebP round trip");
    }
    log.AppendLine("FFmpeg MP4, MKV, WebM, GIF, WebP PASS");
   }else log.AppendLine("Optional FFmpeg absent, skipped");
   var archive=PathIn(tmp,"packed.zip");DeskFiles.Zip(pair,archive,none);
   var dst=DeskFiles.Extract(archive,PathIn(tmp,"展开"),none);
   Expect(File.ReadAllBytes(first).SequenceEqual(File.ReadAllBytes(PathIn(dst,Path.GetFileName(first)))),"ZIP");
   var bad=PathIn(tmp,"bad.zip");using(var z=ZipFile.Open(bad,ZipArchiveMode.Create))z.CreateEntry("../escape.txt");
   Reject(()=>DeskFiles.Extract(bad,PathIn(tmp,"wrong"),none),"unsafe zip");Expect(!File.Exists(PathIn(tmp,"escape.txt")),"no escape");
   var filedir=PathIn(tmp,"find");Directory.CreateDirectory(filedir);
   var one=PathIn(filedir,"a.txt");var two=PathIn(filedir,"b.txt");File.WriteAllText(one,"口袋工作室");File.Copy(one,two);
   Expect(DeskFiles.Find(filedir,null,none).Count==2&&DeskFiles.Find(filedir,"口袋",none).Count==2,"content");
   var rename=DeskFiles.Plan(new[]{one,two},"图-");DeskFiles.Move(rename,none);Expect(!File.Exists(one),"moved");
   var sort=DeskFiles.Plan(rename.Values.ToArray(),null);DeskFiles.Move(sort,none);Expect(sort.Values.All(File.Exists),"sort");
   DeskFiles.Move(sort.ToDictionary(p=>p.Value,p=>p.Key),none);DeskFiles.Move(rename.ToDictionary(p=>p.Value,p=>p.Key),none);
   string collision=DeskFiles.Output(one,tmpFile=>File.WriteAllText(tmpFile,"other"));Expect(File.ReadAllText(one)=="口袋工作室"&&collision!=one,"collision");
   var cancel=new CancellationToken(true);Reject(()=>DeskFiles.Move(rename,cancel),"cancellation");
   Expect(File.Exists(one)&&File.Exists(two),"cancel protection");
   Expect(QuickMath.Eval("(12+8)×50%+1")==11,"calculation");Reject(()=>QuickMath.Eval("1/0"),"division");
   log.AppendLine("JPEG, PNG, BMP, PDF, joins, ZIP, cancellation, duplicates, search, rename, classify and undo PASS");
   var now=DateTime.Now;
   Expect(!AutomaticDue(false,now,now,true)&&!AutomaticDue(true,now,now.AddMinutes(1),true)&&!AutomaticDue(true,now,now,false)&&AutomaticDue(true,now,now,true),"automatic shutdown guard");
   var w=new World(true,9);
   try{
    using(var stub=new NotifyIcon())using(var tool=new Workshop(w,stub,PathIn(tmp,"data"))){
     tool.data.quiet=true;
     w.CheckTray(tool,log);
     tool.KeepText("口袋文本");tool.KeepFiles(pair);using(var a=new Bitmap(first))tool.KeepImage(a);
     Expect(tool.data.pocket.Count==4&&tool.data.pocket[0].Pack(tool.root).ContainsImage(),"pocket");
     tool.PutAway(one);Expect(!File.Exists(one)&&tool.data.box.Count==1,"store");
     File.WriteAllText(one,"occupied");Reject(()=>tool.ReturnFile(tool.data.box[0]),"occupied");
     Expect(File.ReadAllText(one)=="occupied","preserve");File.Move(one,PathIn(tmp,"occupied.txt"));tool.ReturnFile(tool.data.box[0]);
     Expect(File.ReadAllText(one)=="口袋工作室","return");
     for(int i=0;i<9;i++)for(int j=0;j<4;j++)w.Help(tool.data,(Trade)i,w.Team[i]);
     tool.data.alarms.Add(new ToolAlarm{kind="墨灵邮局",text="明天见",path=one,due=DateTime.Now.AddDays(1)});
     tool.data.sites.Add(new WorkSite{name="开发",items=new List<SiteItem>{new SiteItem{path=tmp,type="文件夹"}}});
     tool.data.todo.Add("便签");tool.Save();
     var saved=ToolBook.Load(tool.bookPath);
     Expect(saved.alarms.Count==1&&saved.alarms[0].path==one&&saved.sites[0].items[0].path==tmp&&saved.pocket.Count==4&&saved.todo.Count==1,"persistence");
     for(int i=0;i<9;i++)Expect(saved.Specialty(i)==i,"trade "+i);
     w.StudyTime(25);
     int xp=tool.data.minutes;
     var focus=new ToolAlarm{kind="专注陪伴",text="休息一下",due=DateTime.Now.AddMinutes(-1),minutes=25};
     tool.data.alarms.Add(focus);tool.Tick();tool.Tick();
     Expect(focus.delivered&&tool.data.minutes==xp+25&&tool.data.alarms[0].delivered==false,"one completion");
     tool.notice.Dispose();tool.notice=null;
     tool.Home();Stage(tool.desk,"WorkshopHome");
     tool.DropFiles(pair);Stage(tool.desk,"WorkshopDrop");
     tool.FileTool("图片转换",pair);Stage(tool.desk,"WorkshopConvert");
     var startButton=tool.desk.Controls.OfType<FlowLayoutPanel>().SelectMany(panel=>panel.Controls.OfType<FlowLayoutPanel>()).SelectMany(row=>row.Controls.OfType<Button>()).First(b=>b.Text=="开始处理");
     startButton.PerformClick();
     var sw=Stopwatch.StartNew();
     while(tool.task!=null&&sw.Elapsed.TotalSeconds<12){Application.DoEvents();Thread.Sleep(8);}
     Expect(tool.task==null&&File.Exists(Path.Combine(tmp,"墨灵 A-图片转换.png"))&&File.Exists(Path.Combine(tmp,"B-图片转换.png")),"asynchronous conversion and delivery");
     tool.PalettePage(new[]{Color.Tomato,Color.BlueViolet,Color.CadetBlue,Color.Goldenrod,Color.SeaGreen,Color.Black});Stage(tool.desk,"WorkshopPalette");
     tool.Trades();Stage(tool.desk,"WorkshopTrades");
     foreach(var name in new[]{"桌面便签","待办清单","定时提醒","专注陪伴","喝水提醒","久坐提醒","墨灵邮局","快速计算","字数统计","快速启动","墨灵口袋","色卡家族","工作现场","墨灵印章","临时收纳箱","偏好设置","音量调节","定时关机"})tool.Go(name);
     tool.Pocket();Stage(tool.desk,"WorkshopPocket");
     tool.SystemTool("电脑状态");tool.desk.refresh();Stage(tool.desk,"WorkshopComputer");
     tool.Go("工作现场");tool.SiteDetail(tool.data.sites[0]);
     tool.TogglePresentation();Expect(w.presenting&&!tool.desk.Visible,"presentation hides desk");
     tool.TogglePresentation();Expect(!w.presenting,"leave presentation");
     tool.Home();Stage(tool.desk,"WorkshopHome");
     var c=tool.desk.Controls.OfType<FlowLayoutPanel>().First();
     var input=c.Controls.OfType<TextBox>().First();
     input.Text="压缩";Application.DoEvents();Expect(c.Controls.OfType<FlowLayoutPanel>().Last().Controls.Count==2,"search");
     var dto=new DataObject();dto.SetFileDropList(new System.Collections.Specialized.StringCollection{first,second});
     tool.Drop(dto,w.Team[2]);Expect(tool.chosen==w.Team[2],"drop choice");
     tool.ReadPicture(new Bitmap(first),"文字提取",true);sw.Restart();
     while(tool.task!=null&&sw.Elapsed.TotalSeconds<30){Application.DoEvents();Thread.Sleep(8);}
     Expect(tool.task==null&&c.Controls.OfType<TextBox>().Any(b=>b.Text.Contains("2026")),"OCR result page");
     log.AppendLine("Buttons, async delivery, power guard, one-shot alarm, presentation and screen OCR PASS");
     using(var image=new Bitmap(612,330))using(var g=Graphics.FromImage(image)){
      g.Clear(Color.FloralWhite);
      for(int i=0;i<9;i++)ToolArt.Scene(g,(Trade)i,100+200*(i%3),60+102*(i/3),3.0,true,Color.Black,i==6?"视频转换":"");
      image.Save("work/WorkshopActors.png");
     }
     log.AppendLine("Pocket, file recovery, skills, reminders, workspaces, tool pages and rendering PASS");
    }
   }finally{w.ExitThread();}
   using(var temporary=new Mutex(false)){
    Expect(BesideOlderBuild(temporary,PathIn(tmp,"old")),"handover");temporary.ReleaseMutex();
   }
   using(var context=new ApplicationContext())using(var tick=new System.Windows.Forms.Timer{Interval=40}){
    tick.Tick+=(s,e)=>{tick.Stop();context.ExitThread();};tick.Start();Application.Run(context);
   }
   log.AppendLine("Legacy host and new message loop PASS");
   log.AppendLine(tmp);log.AppendLine("PASS");
  }catch(Exception ex){log.AppendLine(ex.ToString());Environment.ExitCode=1;}
  File.WriteAllText("work/workshop.txt",log.ToString());
 }
}

partial class World {
 // Exercise the native opening handlers without showing a popup or taking focus.
 static void RaiseMenu(object item,string method,object args){
  item.GetType().GetMethod(method,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(item,new[]{args});
 }
 static void TraySnapshot(ToolStripDropDown menu,string path,StringBuilder log){
  menu.PerformLayout();menu.Size=menu.GetPreferredSize(Size.Empty);menu.PerformLayout();
  foreach(var row in menu.Items.OfType<ToolStripMenuItem>().Where(r=>r.Available)){
   Verify(row.Width>=menu.Width-3,path+" menu hitbox "+row.Bounds+" / "+menu.Size);
   Verify(row.Width<=menu.Width+3,path+" overflow "+row.Bounds+" / "+menu.Size);
  }
  log.AppendLine(path+" "+menu.Size);
  using(var b=new Bitmap(menu.Width,menu.Height)){
   menu.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save("work/Tray"+path+".png",ImageFormat.Png);
  }
 }
 internal void CheckTray(Workshop tool,StringBuilder log){
  using(var menu=MakeTray(tool)){
   Action refresh=()=>RaiseMenu(menu,"OnOpening",new System.ComponentModel.CancelEventArgs());
   refresh();
   Verify(menu.Items.OfType<ToolStripMenuItem>().Count()==10,"main tray actions");
   foreach(string key in new[]{"quick","daily","games","build","journal","settings"}){
    var item=(ToolStripMenuItem)menu.Items[key];
    RaiseMenu(item,"OnDropDownShow",EventArgs.Empty);
    TraySnapshot(item.DropDown,key,log);
    foreach(var next in item.DropDownItems.OfType<ToolStripMenuItem>().Where(row=>row.HasDropDownItems)){
     RaiseMenu(next,"OnDropDownShow",EventArgs.Empty);
     Verify(next.DropDownItems.Count>0,"empty "+next.Text);
     if(next==agenda)TraySnapshot(next.DropDown,"memory",log);
    }
   }
   menu.Items["games"].Select();TraySnapshot(menu,"Home",log);
   var screen=Screen.FromPoint(Cursor.Position).WorkingArea;
   var place=typeof(ToolStripDropDown).GetMethod("CalculateDropDownLocation",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   var edge=(Rectangle)place.Invoke(menu,new object[]{new Point(screen.Right-2,screen.Bottom-2),ToolStripDropDownDirection.AboveLeft});
   Verify(screen.Contains(edge),"tray screen edge "+edge+" / "+screen);
   log.AppendLine("Bottom right "+edge+" within "+screen);
   menu.Location=edge.Location;
   var games=(ToolStripMenuItem)menu.Items["games"];
   var sub=games.DropDown;
   var locate=typeof(ToolStripDropDownItem).GetMethod("get_DropDownLocation",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   var box=new Rectangle((Point)locate.Invoke(games,null),sub.Size);
   log.AppendLine("Games popup "+box);
   if(screen.Width>=menu.Width+sub.Width+4)Verify(screen.Contains(box)&&box.Right<=edge.Left+6,"submenu edge");
   using(var scene=new Bitmap(menu.Width+sub.Width+10,Math.Max(menu.Height,sub.Height)))
   using(var g=Graphics.FromImage(scene)){
    int y=Math.Min(games.Bounds.Top,scene.Height-sub.Height);
    g.Clear(Color.Transparent);
    foreach(var pane in new[]{sub,menu}){
     using(var layer=new Bitmap(pane.Width,pane.Height)){
      pane.DrawToBitmap(layer,new Rectangle(Point.Empty,layer.Size));
      var save=g.Save();g.TranslateTransform(pane==menu?sub.Width+10:0,pane==menu?0:y);
      g.SetClip(pane.Region,System.Drawing.Drawing2D.CombineMode.Replace);
      g.DrawImageUnscaled(layer,Point.Empty);g.Restore(save);
     }
    }
    scene.Save("work/TrayPreview.png",ImageFormat.Png);
   }
   foreach(float scale in new[]{1f,1.25f,2f,1.5f}){
    int height=scale==1.5f?680:1200;
    ((GardenArt)menu.Renderer).Fit(scale,height);
    menu.Size=menu.GetPreferredSize(Size.Empty);menu.PerformLayout();
    Verify(menu.Height<height,"tray scale "+scale+" "+menu.Size);
    var settings=(ToolStripMenuItem)menu.Items["settings"];
    RaiseMenu(settings,"OnDropDownShow",EventArgs.Empty);
    if(scale==1f)TraySnapshot(menu,"100",log);
    foreach(var child in settings.DropDownItems.OfType<ToolStripMenuItem>().Where(row=>row.HasDropDownItems)){
     RaiseMenu(child,"OnDropDownShow",EventArgs.Empty);
     Verify(child.DropDownItems.OfType<ToolStripMenuItem>().Count(i=>i.Checked)==1,"single active style");
    }
   }
   refresh();
   menu.Items["pause"].PerformClick();menu.Items["hide"].PerformClick();refresh();
   Verify(paused&&hidden&&menu.Items["pause"].Text.Contains("继续")&&menu.Items["hide"].Text.Contains("显示"),"tray state");
   menu.Items["pause"].PerformClick();menu.Items["hide"].PerformClick();refresh();
   Verify(!paused&&!hidden,"tray restore");
   log.AppendLine("Tray groups, live branches, pause and visibility PASS");
  }
 }
}
