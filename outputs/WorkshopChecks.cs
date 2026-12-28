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
     w.CheckDresses(tmp,log);
     CheckExtension(tmp,log);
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
   w.CheckQueuedPaint();
   log.AppendLine("Late timer after sprite disposal PASS");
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

partial class World {
 internal void CheckQueuedPaint(){
  Verify(closing&&!timer.Enabled,"stop world clock before disposing");
  double stamp=lastTime;Tick();Verify(lastTime==stamp,"late paint ignored");
 }
 internal void CheckDresses(string tmp,StringBuilder log){
  var path=Path.Combine(tmp,"outfits","closet.json");
  LoadDresses(path);
  var eggFile=Path.GetFullPath("packs/晴天蛋.moling");
  var hoodFile=Path.GetFullPath("packs/荷叶小雨衣.moling");
  if(!File.Exists(eggFile)||!File.Exists(hoodFile)){
   eggFile=Path.Combine(tmp,"shell.moling");hoodFile=Path.Combine(tmp,"hood.moling");
   string stub="{\"format\":1,\"id\":\"one\",\"name\":\"晴天蛋\",\"cut\":\"shell\",\"fabric\":\"#FFCA54\",\"trim\":\"#F38C48\",\"action\":\"wobble\"}";
   File.WriteAllText(eggFile,stub);File.WriteAllText(hoodFile,stub.Replace("shell","hood").Replace("one","two").Replace("wobble","leap"));
  }
  var egg=DressPattern.Read(eggFile);var hood=DressPattern.Read(hoodFile);
  var fail=Path.Combine(tmp,"invalid.moling");
  foreach(string bad in new[]{new string('a',8300),"{}",File.ReadAllText(eggFile).Replace("shell","unknown"),File.ReadAllText(hoodFile).Replace("\"format\"","\"script\":\"bad\",\"format\"")}){
   File.WriteAllText(fail,bad);bool rejected=false;
   try{DressPattern.Read(fail);}catch(InvalidDataException){rejected=true;}Verify(rejected,"invalid pack");
  }
  // Exercise the texture decoder and both scale levels even without any local pack.
  using(var b=new Bitmap(120,120))using(var g=Graphics.FromImage(b))using(var stream=new MemoryStream()){
   g.Clear(Color.Gold);b.Save(stream,ImageFormat.Png);
   const string rig="60,110,100,32,38,38,8,8,82,38,8,8,60,60,20,0,0|10,10,10,100,110,100,110,10,90,1,30,1,10,10";
   string tex=Convert.ToBase64String(stream.ToArray());
   var valid="{\"format\":2,\"id\":\"test\",\"name\":\"样例\",\"cut\":\"puppet\",\"action\":\"leap\",\"fabric\":\"#FFCD50\",\"trim\":\"#556632\",\"rig\":\""+rig+"\",\"texture\":\""+tex+"\"}";
   File.WriteAllText(fail,valid);
   var texture=DressPattern.Read(fail);
   string legacy=valid.Replace("\"test\"","\"local-egg\"");
   File.WriteAllText(fail,legacy);
   var migrated=DressPattern.Read(fail);
   Verify(migrated.id=="local-egg-cel"&&migrated.Puppet==null&&migrated.texture==null,"retired pack");
   var oldBook=Path.Combine(tmp,"previous.json");
   File.WriteAllText(oldBook,"{\"items\":{\"local-egg\":"+legacy+"},\"uniform\":\"local-egg\",\"worn\":{\"one\":\"local-egg\"},\"disabled\":[\"local-egg\"]}");
   var book= DressBook.Load(oldBook);
   Verify(book.uniform==migrated.id&&book.worn["one"]==migrated.id&&book.disabled.Contains(migrated.id)&&DressBook.Load(oldBook).items.Count==1&&!File.ReadAllText(oldBook).Contains(tex),"closet migration");
   var m=new Pet{index=3,mode=1,dress=texture};
   try{g.TranslateTransform(60,60);m.Draw(g,1);g.ScaleTransform(2,2);m.Draw(g,2);}finally{m.win.Dispose();}
   foreach(string bad in new[]{valid.Replace(tex,"AAAA"),valid.Replace(rig,"1,2"),valid.Replace("60,60,20","250,60,20"),valid.Replace("110,100","999,100")}){
    File.WriteAllText(fail,bad);bool rejected=false;
    try{DressPattern.Read(fail);}catch(InvalidDataException){rejected=true;}
    Verify(rejected,"bad sprite rig");
   }
  }
  CheckCelOutfits(log);
  CheckFamily(log);
  var lead=pets[2];int oldCoat=lead.mind.coat;lead.mind.coat=5;
  foreach(var p in pets){p.mode=1;p.placed=true;p.point=new Point(2000+p.index*220,300);}
  lead.point=new Point(100,80);pets[1].point=new Point(200,80);pets[0].point=new Point(302,80);
  pets[4].mode=0;pets[4].point=lead.point;
  var next=outfits.Copy();next.Install(egg);next.Wear(lead,egg.id);CommitDress(next);
  Verify(lead.dress==egg&&pets.Count(p=>p.dress!=null)==1,"individual dress");
  DressTap(lead,lead.point,30);Verify(lead.laughAt<0,"single tap");
  DressTap(lead,lead.point,30.04);
  Verify(lead.laughAt>30&&pets[1].laughAt>lead.laughAt&&pets[0].laughAt>pets[1].laughAt&&pets[4].laughAt<0&&pets[5].laughAt<0,"chain distance and sleep");
  LoadDresses(path);Verify(lead.dress!=null&&lead.dress.id==egg.id,"reload");
  using(var f=new FittingRoom(this,false)){
   f.Pick(lead,null);
   f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-16000,-16000);f.Show();Application.DoEvents();
   Action<string> click=caption=>f.Controls.OfType<Button>().First(b=>b.Text==caption).PerformClick();
   Action<string> snap=name=>{using(var b=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
    using(var all=new Bitmap(f.Width,f.Height)){
     f.DrawToBitmap(all,new Rectangle(Point.Empty,all.Size));
     var pt=f.PointToScreen(Point.Empty);
     using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(all,f.Left-pt.X,f.Top-pt.Y);
    }
    b.Save("work/"+name+".png",ImageFormat.Png);
   }};
   snap("ClosetEgg");click("停用这套");Verify(lead.dress==null&&lead.mind.coat==5,"original coat");
   click("启用这套");Verify(lead.dress!=null,"resume");
   f.Pick(lead,hoodFile);snap("ClosetHood");
   Verify(lead.dress.id==egg.id,"preview is isolated");
   click("全员换装");Verify(pets.All(p=>p.dress!=null&&p.dress.id==hood.id),"all dress");
   LoadDresses(path);Verify(pets.All(p=>p.dress!=null&&p.dress.id==hood.id),"group reload");
   click("恢复各自搭配");Verify(lead.dress.id==egg.id&&pets[1].dress==null,"restore mixed outfits");
   using(var menu=new VillageTray()){
    var branch=DressMenu();menu.Items.Add(branch);menu.Prime();
    RaiseMenu(branch,"OnDropDownShow",EventArgs.Empty);
    TraySnapshot(branch.DropDown,"Looks",log);
    branch.DropDownItems.OfType<ToolStripMenuItem>().First(item=>item.Text=="全员 · "+hood.name).PerformClick();
    Verify(pets.All(p=>p.dress!=null&&p.dress.id==hood.id),"tray dress");
    RaiseMenu(branch,"OnDropDownShow",EventArgs.Empty);
    Verify(branch.DropDownItems.OfType<ToolStripMenuItem>().Any(item=>item.Checked&&item.Text=="全员 · "+hood.name),"tray selection");
   }
   click("这只脱下");Verify(lead.dress==null&&pets[1].dress!=null,"single reset");
   LoadDresses(path);
   Verify(lead.dress==null&&pets[1].dress.id==hood.id,"single exception persists");
   var infant=new Pet{index=99,birth=11};
   try{outfits.ApplyOne(infant);Verify(infant.dress.id==hood.id,"newborn uniform");}finally{infant.win.Dispose();}
   int oldMark=stash.found[0];stash.found[0]=1;
   Verify(Dress(0,pets[1])&&pets[1].dress==null&&pets[0].dress.id==hood.id,"collectible replaces outfit locally");
   ResetDress(0,pets[1]);stash.found[0]=oldMark;
   click("全员脱下");Verify(pets.All(p=>p.dress==null),"reset");
   var picture=new Portrait{ids=new[]{1,2},styles=new[]{0,0},sizes=new[]{100,100},date="test",outfits=new[]{egg.id,hood.id}};
   var snapPhoto=picture.Copy();picture.outfits[0]=null;
   Verify(snapPhoto.outfits[0]==egg.id,"independent photo outfit");
   using(var original=Develop(snapPhoto))using(var changed=Develop(picture)){
    bool differs=false;
    for(int x=200;x<300&&!differs;x+=5)for(int y=171;y<255;y+=5)
     if(original.GetPixel(x,y)!=changed.GetPixel(x,y)){differs=true;break;}
    Verify(differs,"saved outfit in photo");
   }
   log.AppendLine("Live tray, individual exceptions, restore, newborns, album and collectible coat PASS");
   if(Directory.Exists("packs/local")&&Environment.GetEnvironmentVariable("MOLING_DRESS_PREVIEW")=="1"){
    var files=Directory.GetFiles("packs/local","*.moling").OrderBy(x=>x,StringComparer.Ordinal).Take(16).ToArray();
    var actors=files.Select(DressPattern.Read).Where(d=>d.FullBody).ToArray();
    if(actors.Length>0){
     f.Pick(lead,files.First(fp=>DressPattern.Read(fp).FullBody));snap("LocalCloset");
     click("穿给这只");Verify(lead.dress!=null&&lead.dress.FullBody,"texture equip");
     LoadDresses(path);Verify(lead.dress!=null&&lead.dress.FullBody,"texture reload");
     click("全员脱下");
     var saved=outfits.Copy();
     foreach(var d in actors)saved.Install(d);
     saved.Save(path);var restored=DressBook.Load(path);
     Verify(actors.All(d=>restored.items[d.id].FullBody),"all texture packs persisted");
     outfits.Save(path);
     if(actors.Length>=2){
      QuickDress(actors[0].id,actors[0]);
      var custom=outfits.Copy();custom.Install(actors[1]);custom.Wear(lead,actors[1].id);CommitDress(custom);
      LoadDresses(path);Verify(lead.dress.id==actors[1].id&&pets[1].dress.id==actors[0].id,"mixed textures");
      QuickDress("",null);Verify(pets.All(p=>p.dress==null),"hide textures");
      QuickDress(null,null);Verify(lead.dress.id==actors[1].id&&pets[1].dress==null,"restore personalized texture");
      QuickDress("",null);
     }
     PuppetStage(actors.Where(d=>d.Puppet!=null).ToArray());
     foreach(var d in actors.Where(d=>d.Kind!=CelKind.None)){
      var wearer=new Pet{mode=1,dress=d};
      try{
       using(var b=new Bitmap(90,90))using(var paint=Graphics.FromImage(b)){
        var start=wearer.Member;
        for(int i=0;i<6;i++){
         if(i>0)Verify(wearer.CycleMember(i),"cycle "+d.id);
         paint.ResetTransform();paint.TranslateTransform(45,45);wearer.Draw(paint,i+.1);
        }
        Verify(wearer.Member==start,"round trip "+d.id);
       }
      }finally{wearer.win.Dispose();}
     }
     using(var demo=new FittingRoom(this,true)){
      demo.StartPosition=FormStartPosition.Manual;demo.Location=new Point(-16000,-16000);demo.Show();
      using(var capture=new Bitmap(demo.Width,demo.Height)){
       demo.DrawToBitmap(capture,new Rectangle(Point.Empty,capture.Size));
       capture.Save("work/TextureDemo.png",ImageFormat.Png);
      }
      demo.Close();
     }
     log.AppendLine("Local outfits + persisted styles "+actors.Length+" PASS");
    }
   }
   f.Close();
  }
  next=outfits.Copy();next.Wear(lead,egg.id);next.Remove(egg.id);
  Verify(next.Assigned(lead)==null&&!next.items.ContainsKey(egg.id),"uninstall");
  lead.mind.coat=oldCoat;
  using(var b=new Bitmap(810,348))using(var g=Graphics.FromImage(b)){
   g.Clear(Color.FromArgb(232,244,226));
   for(int line=0;line<2;line++)for(int i=0;i<5;i++){
    var model=new Pet{index=2,mode=i==4?0:1,dress=line==0?egg:hood,mood=i==2?Mood.气鼓鼓:Mood.开心,held=i==1,immersed=i==3?1:0};
    try{
     if(i==0)model.laughAt=2;
     g.ResetTransform();g.TranslateTransform(-200,-200);model.Draw(g,1.0);g.ResetTransform();g.TranslateTransform(80+i*162,94+line*172);g.ScaleTransform(3.15f,3.15f);model.Draw(g,2.31);
    }finally{model.win.Dispose();}
   }
   b.Save("work/OutfitActions.png",ImageFormat.Png);
  }
  if(Environment.GetEnvironmentVariable("MOLING_DRESS_PREVIEW")=="1")DressFrames(egg,hood);
  log.AppendLine("Outfits: isolated preview, import, validation, wear, toggle, remove, reload, laughter chain, original coat and render PASS");
 }
}

partial class World {
 // Optional recording of three detached actors. All frames use the desktop draw path.
 static void DressFrames(DressPattern first,DressPattern second,bool cel=false){
  string dir=cel?"work/cel-frames":"work/outfit-frames";Directory.CreateDirectory(dir);
  var trio=new[]{new Pet{mode=1,index=1,dress=first},new Pet{mode=1,index=2},new Pet{mode=1,index=4,dress=second}};
  try{
   if(cel)trio[1].dress=first;
   using(var b=new Bitmap(660,225))using(var g=Graphics.FromImage(b)){
    for(int k=-25;k<(cel?200:125);k++){
     double t=2+k*.04;
     g.ResetTransform();g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     using(var sky=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,660,225),Color.FromArgb(172,227,218),Color.FromArgb(254,249,213),90f))g.FillRectangle(sky,0,0,660,225);
     g.FillEllipse(Brushes.LemonChiffon,550,12,72,72);
     using(var hill=new SolidBrush(Color.FromArgb(141,202,159)))g.FillEllipse(hill,200,115,625,186);
     using(var grass=new SolidBrush(Color.FromArgb(199,227,164)))g.FillEllipse(grass,-120,153,1020,185);
     for(int i=0;i<11;i++){
      int x=44+i*57,y=187+i*43%36;
      for(int j=0;j<5;j++)g.FillEllipse(Brushes.FloralWhite,x-3+(float)Math.Sin(j*1.257)*4,y-3+(float)Math.Cos(j*1.257)*4,6,6);
      g.FillEllipse(Brushes.Goldenrod,x-2,y-2,4,4);
     }
     for(int i=0;i<3;i++){
      var m=trio[i];m.laughAt=3+i*.48;m.lookX=(float)(Math.Sin(t*1.25)*1.5);m.mood=Mood.开心;
      if(cel){
       m.laughAt=i==0?5.3:-50;
       m.mood=Mood.平静;
       if(i==1)m.shape=k<12?0:k<53?1:k<97?2:k<141?9:0;
       if(i==2){m.mode=k>=55&&k<147?0:1;m.lookX=-1.7f;m.fish=k>=147;}
      }
      g.ResetTransform();g.TranslateTransform(135+i*195,132);g.ScaleTransform(3.6f,3.6f);m.Draw(g,t);
     }
     if(k>=0)b.Save(Path.Combine(dir,k.ToString("D3")+".png"),ImageFormat.Png);
    }
   }
  }finally{foreach(var p in trio)p.win.Dispose();}
 }
}

partial class World {
 static void PuppetStage(DressPattern[] actors,bool family=false){
  if(actors.Length==0)return;
  var models=actors.Select((d,i)=>new Pet{mode=1,index=i+1,dress=d}).ToArray();
  bool record=Environment.GetEnvironmentVariable("MOLING_DRESS_PREVIEW")=="1";
  string dir=family?"work/family-frames":"work/texture-frames";
  if(record)Directory.CreateDirectory(dir);
  try{
   int width=196*actors.Length;
   using(var sheet=new Bitmap(width,550))using(var pen=Graphics.FromImage(sheet)){
    pen.Clear(Color.FromArgb(243,246,230));
    for(int i=0;i<models.Length;i++){
     var m=models[i];
     for(int row=0;row<5;row++){
      pen.ResetTransform();
      pen.TranslateTransform(98+i*196,row==0?-153:row==1?121:row==2?317:row==3?433:496);
      float mag=row<3?4.9f:row==3?1:1.6f;
      pen.ScaleTransform(mag,mag);
      m.laughAt=row==2?2:-50;m.Draw(pen,1.45+row*.87);
     }
    }
    sheet.Save(family?"work/FamilyPoses.png":"work/TexturePoses.png",ImageFormat.Png);
    pen.Clear(Color.FromArgb(43,48,58));
    for(int i=0;i<models.Length;i++){
     var m=models[i];
     for(int j=0;j<3;j++){
      pen.ResetTransform();pen.TranslateTransform(98+i*196,102+j*180);pen.ScaleTransform(4f,4f);
      m.lookX=j==1?-2.4f:2.3f;m.lookY=j==0?-2.5f:2.6f;
      m.held=j==1;m.immersed=j==2?1:0;m.mood=j==0?Mood.哭泣:j==1?Mood.受惊:Mood.气鼓鼓;
      m.Draw(pen,3.7);
     }
     m.lookX=m.lookY=0;m.immersed=0;
    }
    sheet.Save(family?"work/FamilyMoods.png":"work/TextureMoods.png",ImageFormat.Png);
   }
   if(!record)return;
   using(var b=new Bitmap(width,240))using(var g=Graphics.FromImage(b)){
    for(int k=0;k<(family?250:150);k++){
     double t=4+.04*k;
     g.ResetTransform();g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     using(var sky=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,width,240),Color.FromArgb(154,222,217),Color.FromArgb(255,247,215),90f))g.FillRectangle(sky,0,0,width,240);
     g.FillEllipse(Brushes.LemonChiffon,width-120,16,78,78);
     using(var hill=new SolidBrush(Color.FromArgb(153,208,171)))g.FillEllipse(hill,width/4,115,width,206);
     using(var grass=new SolidBrush(Color.FromArgb(208,230,172)))g.FillEllipse(grass,-250,158,width+550,198);
     for(int i=0;i<models.Length*3;i++){
      int x=40+i*64,y=207+i*67%32;
      for(int j=0;j<5;j++)g.FillEllipse(Brushes.FloralWhite,x-3+(float)Math.Sin(j*1.257)*4,y-3+(float)Math.Cos(j*1.257)*4,6,6);
      g.FillEllipse(Brushes.Goldenrod,x-2,y-2,4,4);
     }
     for(int i=0;i<models.Length;i++){
      var m=models[i];m.laughAt=5.6+i*.37;m.mood=Mood.开心;m.lookX=(float)Math.Sin(k*Math.PI/75)*1.35f;
      m.lookY=(float)Math.Sin(k*Math.PI/37.5)*1.9f;
      if(family){
       m.laughAt=-50;
       if(k%50==12+i*3)m.CycleMember(t);
       m.lookX=(float)Math.Sin(k*Math.PI/125)*1.55f;
      }
      m.pace=.38;
      g.ResetTransform();g.TranslateTransform(98+i*196,139);g.ScaleTransform(4.05f,4.05f);
      m.Draw(g,t);
     }
     b.Save(Path.Combine(dir,k.ToString("D3")+".png"),ImageFormat.Png);
    }
   }
  }finally{foreach(var p in models)p.win.Dispose();}
 }
}

partial class World {
 static void CheckLaugh(DressPattern[] styles,StringBuilder log){
  bool record=Environment.GetEnvironmentVariable("MOLING_DRESS_PREVIEW")=="1";
  var motion=LaughMotion.Local;
  if(record&&File.Exists("packs/local/laugh.mlvec"))Verify(motion!=null,"vector sheet loaded");
  if(motion!=null){
   int start=0;
   for(int i=0;i<motion.Count;i++){
    int end=motion.Until(i);
    Verify(motion.Frame(.01*start)==i&&motion.Frame(.01*end-.0001)==i,"motion exposure "+i);
    if(record){
     const string frames="work/laugh-poses";
     Directory.CreateDirectory(frames);
     using(var b=new Bitmap(200,200))using(var g=Graphics.FromImage(b)){
      g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
      motion.Draw(g,i);b.Save(Path.Combine(frames,i.ToString("D2")+".png"),ImageFormat.Png);
     }
    }
    start=end;
   }
   Verify(start==356,"full laugh length");
   log.AppendLine("Timed vector poses "+motion.Count+" at 3.56 s PASS");
  }
  const string dir="work/laugh-frames";
  if(record)Directory.CreateDirectory(dir);
  var group=styles.Take(5).Select((d,i)=>new Pet{mode=1,index=i,dress=d,laughAt=2+i*.26}).ToArray();
  try{
   using(var b=new Bitmap(940,220))using(var g=Graphics.FromImage(b))
   using(var sheet=new Bitmap(940,660))using(var grid=Graphics.FromImage(sheet))
   using(var tiny=new Bitmap(400,160))using(var actual=Graphics.FromImage(tiny)){
    int row=0;
    for(int k=0;k<140;k++){
     double t=1.5+.04*k;
     g.ResetTransform();g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     using(var sky=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,940,220),Color.FromArgb(171,226,212),Color.FromArgb(255,248,227),90f))g.FillRectangle(sky,0,0,940,220);
     using(var grass=new SolidBrush(Color.FromArgb(200,226,163)))g.FillEllipse(grass,-450,151,1840,198);
     for(int j=0;j<10;j++){
      int x=31+j*93,y=208-j%2*13;
      for(int i=0;i<5;i++)g.FillEllipse(Brushes.FloralWhite,x-3+(float)Math.Sin(i*1.257)*4,y-3+(float)Math.Cos(i*1.257)*4,6,6);
      g.FillEllipse(Brushes.Goldenrod,x-2,y-2,4,4);
     }
     for(int i=0;i<5;i++){
      var p=group[i];p.UpdateMember(t,false);
      g.ResetTransform();g.TranslateTransform(94+i*188,130);g.ScaleTransform(4,4);p.Draw(g,t);
      Verify(p.Member==(CelKind)(i+1),"laugh retains member");
     }
     if(k==60||k==92){
      for(int i=0;i<5;i++){
       actual.ResetTransform();actual.TranslateTransform(40+80*i,k==60?40:120);
       actual.FillRectangle(Brushes.PaleTurquoise,-40,-40,80,80);group[i].Draw(actual,t);
      }
     }
     if(k==4||k==60||k==92){grid.DrawImageUnscaled(b,0,220*row++);}
     if(k==60){
      int black=0,teeth=0;
      for(int y=70;y<130;y++)for(int x=38;x<100;x++){
       var c=b.GetPixel(x,y);
       if(c.R<65&&c.B<65)black++;
       if(c.R>245&&c.G>235&&c.B>215)teeth++;
      }
      Verify(black>100&&teeth>20,"belly laugh mouth and teeth "+black+"/"+teeth);
     }
     if(record)b.Save(Path.Combine(dir,k.ToString("D3")+".png"),ImageFormat.Png);
    }
    sheet.Save("work/LaughPoses.png",ImageFormat.Png);
    tiny.Save("work/LaughTiny.png",ImageFormat.Png);
   }
   log.AppendLine("Belly laugh, teeth, held gaze and return on all five styles PASS");
  }finally{foreach(var p in group)p.win.Dispose();}
 }
 static void CheckFamily(StringBuilder log){
  var styles=new[]{"cel","cel-frog","cel-point","cel-heart","cel-twirl","cel-family"}.Select(c=>{
   var d=new DressPattern{format=1,id="local-"+(c=="cel"?"egg":c.Substring(4))+"-cel",name="测试",cut=c,fabric="#F7D175",trim="#66913F",action="wobble"};
   d.Check();return d;
  }).ToArray();
  PuppetStage(styles.Take(5).ToArray(),true);
  CheckLaugh(styles,log);
  var p=new Pet{mode=1,index=0,dress=styles[5]};
  var copy=new Pet{mode=1,index=2,dress=styles[5]};
  try{
   var seen=new HashSet<CelKind>();
   for(int i=0;i<5;i++){p.UpdateMember(1+i*70,false);seen.Add(p.Member);}
   Verify(seen.Count==5,"idle repertoire");
   p.bath=true;p.UpdateMember(400,false);Verify(p.Member==CelKind.Frog,"swimming");
   p.fish=true;p.bath=false;p.UpdateMember(410,false);Verify(p.Member==CelKind.Point,"fishing");
   p.fish=false;p.hugEnd=425;p.UpdateMember(420,false);Verify(p.Member==CelKind.Heart,"hug");
   p.laughAt=429;p.UpdateMember(430,false);Verify(p.Member==CelKind.Heart,"laugh holds the wearer's style");
   p.seated=2;p.UpdateMember(433,false);Verify(p.Member==CelKind.Twirl,"party");p.seated=-1;
   p.mood=Mood.困倦;p.UpdateMember(440,false);Verify(p.Member==CelKind.Egg,"drowsy");
   Verify(p.CycleMember(441)&&p.Member==CelKind.Frog,"manual shift");
   p.fish=true;p.UpdateMember(470,false);Verify(p.Member==CelKind.Frog&&copy.Member==CelKind.Point,"isolated hold");
   copy.CopyLook(p);p.UpdateMember(472,false);
   Verify(p.Member==CelKind.Point&&copy.Member==CelKind.Frog,"auto resumes, independent portrait");
   copy.RestoreMember(999);Verify(copy.Member==CelKind.Frog,"invalid portrait");
   p.dress=styles[3];p.CycleMember(480);p.UpdateMember(512,false);
   Verify(p.Member==CelKind.Heart,"manual returns to fixed style");
   using(var b=new Bitmap(90,90))using(var g=Graphics.FromImage(b)){
    p.dress=styles[5];
    for(int i=0;i<100;i++){
     if(i%7==0)p.CycleMember(520+i*.1);
     p.mode=i%11==0?0:1;p.immersed=i%3==0?1:0;p.shape=i%12;
     g.ResetTransform();g.Clear(Color.Transparent);g.TranslateTransform(45,45);p.Draw(g,520+i*.1);
     var c=b.GetPixel(45,42);
     Verify(c.A>100&&c.R>120&&c.R>c.B,"body during interrupted shift "+i);
     p.MiniLook(g,520+i*.1,true);
    }
   }
   p.dress=null;Verify(!p.CycleMember(600)&&p.Member==CelKind.None,"unequip");
   log.AppendLine("Five procedural forms, autonomous activity, independent cycling, hold, miniatures and interrupted transitions PASS");
  }finally{p.win.Dispose();copy.win.Dispose();}
 }
 static void CheckCelOutfits(StringBuilder log){
  var pack=new DressPattern{format=1,id="cel-check",name="金色",cut="cel",fabric="#F7D175",trim="#66913F",action="wobble"};
  pack.Check();
  if(Environment.GetEnvironmentVariable("MOLING_DRESS_PREVIEW")=="1")DressFrames(pack,pack,true);
  var m=new Pet{mode=1,index=2,dress=pack};
  m.icon=Enumerable.Range(0,128).Select(i=>{
   double angle=i*Math.PI/64,rad=14.5+2*Math.Cos(angle*5);
   return new PointF((float)(Math.Sin(angle)*rad),(float)(-Math.Cos(angle)*rad));
  }).ToArray();
  try{
   using(var sheet=new Bitmap(900,640))using(var pen=Graphics.FromImage(sheet))
   using(var frame=new Bitmap(150,160))using(var g=Graphics.FromImage(frame)){
    pen.Clear(Color.FromArgb(245,247,234));
    for(int i=0;i<24;i++){
     m.shape=i<12?i:0;m.mode=i==12?0:1;m.held=i==13;m.immersed=i==14?1:0;m.bath=i==14;m.fish=i==15;
     m.mood=i==16?Mood.哭泣:i==17?Mood.气鼓鼓:i==18?Mood.受惊:Mood.平静;
     m.perched=i==19||i==20;m.doze=i==20;m.arrival=2;m.squeeze=i==20?.7:0;
     double t=4+i*2;m.laughAt=i==21?t-.44:-50;m.lookX=i==22?2.2f:0;
     if(i==23)m.squish=.25;
     g.ResetTransform();g.Clear(Color.Transparent);g.TranslateTransform(75,91);g.ScaleTransform(3.2f,3.2f);var before=g.Save();m.Draw(g,t-1);g.Restore(before);
     g.Clear(Color.Transparent);m.Draw(g,t);
     int yellow=0;
     for(int x=0;x<150;x+=3)for(int y=0;y<160;y+=3){var c=frame.GetPixel(x,y);if(c.A>100&&c.R>175&&c.G>100&&c.B<165&&c.R>c.B*1.32)yellow++;}
     Verify(yellow>64,"cel costume lost in pose "+i+" count "+yellow);
     pen.DrawImageUnscaled(frame,(i%6)*150,i/6*160);
    }
    sheet.Save("work/CelMoves.png",ImageFormat.Png);
   }
   var house=new Pet{particle=6,stage=4};m.squish=0;m.mode=0;
   try{
    house.Tuck(m);
    using(var b=new Bitmap(390,320))using(var g=Graphics.FromImage(b)){
     g.Clear(Color.FromArgb(203,234,225));g.TranslateTransform(195,162);g.ScaleTransform(2.6f,2.6f);
     house.Draw(g,4);b.Save("work/CelHome.png",ImageFormat.Png);
     var c=b.GetPixel(195,226);Verify(c.R>c.B&&c.R>140,"cel bottle sleeper");
    }
   }finally{house.win.Dispose();}
   using(var table=new Table(new List<Pet>{m}))
   using(var b=new Bitmap(830,526))using(var g=Graphics.FromImage(b)){
    table.Render(g);var c=b.GetPixel(540,269);
    Verify(c.R>c.B&&c.R>140,"cel table");
   }
   log.AppendLine("Cel outfit on 12 morphs, sleep, drag, bathing, fishing, expressions and window companion PASS");
  }finally{m.win.Dispose();}
 }
}

partial class Workshop {
 static void CheckExtension(string tmp,StringBuilder log){
  string bad=Path.Combine(tmp,"missing.mlplay");
  Expect(Ensemble.Load(bad)==null,"absent extension");
  File.WriteAllText(bad,"{\"version\":1,\"title\":\"invalid\"}");Expect(Ensemble.Load(bad)==null,"partial extension");
  File.WriteAllText(bad,new string('a',17000));Expect(Ensemble.Load(bad)==null,"oversized extension");
  if(!File.Exists("packs/local/ensemble.mlplay")||Environment.GetEnvironmentVariable("MOLING_DRESS_PREVIEW")!="1"){
   log.AppendLine("Optional performance pack absent or disabled for tests PASS");return;
  }
  Expect(Ensemble.Local!=null,"load local ensemble");
  var stage=new World(true,9);
  try{stage.CheckActs(tmp,log);stage.CheckCulture(tmp,log);}finally{stage.ExitThread();}
 }
}

partial class World {
 internal void CheckActs(string tmp,StringBuilder log){
  sandbox=true;LoadDresses(Path.Combine(tmp,"play","closet.json"));
  var pack=Ensemble.Local;
  var samples=DressSamples().Where(pack.Fits).ToArray();
  Verify(samples.Length>=2,"samples");var fixedLook=samples.First(d=>d.Kind==CelKind.Frog);
  var egg=samples.First(d=>d.Kind==CelKind.Egg);
  var b=outfits.Copy();b.Install(egg);b.Install(fixedLook);b.Group(fixedLook.id);CommitDress(b);
  var lead=pets[2];
  foreach(var p in pets){p.mode=1;PutAt(p,new Point(336+p.index*15,266));}
  pets[7].dress=null;
  int before=history.Count;
  Verify(CostumeRipple(lead,1)>1&&pets[0].response=="flee"&&pets[1].response=="bump"&&pets[3].response=="write"&&
   pets[8].response=="referee"&&pets[7].response==null&&pets[7].laughAt<0,"role isolation");
  Verify(history.Count==before+1&&AnswerSound(pets[0],2)&&pets[0].point.X<336,"history and escape");
  var ball=pets[5];ball.dress=egg;ball.vx=280;ball.height=10;ball.flying=true;
  BumpCast(ball,9);Verify(pets[6].response=="tumble","low bounce contact");
  ball.flying=false;ball.dress=fixedLook;pets[7].dress=fixedLook;
  using(var root=new VillageTray()){
   var branch=new ToolStripMenuItem(pack.title);root.Items.Add(branch);
   FillActMenu(branch.DropDownItems,null);root.Prime();
   RaiseMenu(branch,"OnDropDownShow",EventArgs.Empty);TraySnapshot(branch.DropDown,"Ensemble",log);
   Verify(branch.DropDownItems.Count==pack.acts.Length+(club==null?3:5),"action menu");
  }
  using(var room=new FittingRoom(this,false)){
   room.Pick(lead,null);room.StartPosition=FormStartPosition.Manual;room.Location=new Point(-16000,-16000);room.Show();Application.DoEvents();
   using(var pic=new Bitmap(room.Width,room.Height)){
    room.DrawToBitmap(pic,new Rectangle(Point.Empty,pic.Size));pic.Save("work/ActRoom.png",ImageFormat.Png);
   }
  }
  string folder="work/ensemble-preview";Directory.CreateDirectory(folder);
  string original=File.ReadAllText(dressPath);
  var mouse=new Point(490,224);
  int index=0;
  foreach(var a in pack.acts){
   double t=100+index++*60;
   foreach(var p in pets){PutAt(p,new Point(257+p.index*39,272));p.talkEnd=0;}
   Verify(CallAct(a,lead,t)==null&&take.team[0]==lead,"leader "+a.name);
   var group=take.team;
   int frame=0;
   for(int k=0;k<1200&&take!=null;k++){
    double now=t+k*.025;
    AdvanceAct(now,.025);
    if(take==null)break;
    foreach(var p in group){
     React(p,now,.025,mouse,false,false);
     p.UpdateMember(now,false);p.CostumeAct(now);ActPose(p,now,mouse);
    }
    if(now>=take.start){
     if(a.motion=="copy"&&now-take.start>6.2)Verify(group.All(p=>p.Member==take.example),"copy team");
     if(a.motion=="watch")Verify(lead.lookX>0&&lead.lookY<0,"gaze");
     if(a.motion=="laugh")Verify(group.All(p=>p.laughAt==t),"synchronous");
     if(a.motion=="spring"&&now-take.start>3.6&&now-take.start<4.5)
      Verify(lead.Member==CelKind.Egg&&group.Last().point.Y<lead.point.Y-60,"pile");
     if(a.motion=="spring"||a.motion=="dance"||a.motion=="debate"){
      if(k%2!=0)continue;
      using(var image=new Bitmap(720,362))using(var g=Graphics.FromImage(image)){
       g.Clear(Color.FromArgb(255,248,224));
       using(var brush=new SolidBrush(Color.FromArgb(211,234,191)))g.FillEllipse(brush,-80,162,882,320);
       foreach(var p in group){
        var state=g.Save();
        g.TranslateTransform(360+1.72f*(p.point.X-take.center.X),205+1.72f*(p.point.Y-take.center.Y));
        g.ScaleTransform(1.72f,1.72f);p.Draw(g,now);g.Restore(state);
       }
       if(a.motion=="spring"||frame==65)image.Save(Path.Combine(folder,a.motion+frame.ToString("D3")+".png"),ImageFormat.Png);
       frame++;
      }
     }
    }
   }
   foreach(var p in pets)p.UpdateMember(t+55,false);
   Verify(take==null&&pets.All(p=>!p.busy&&p.Member==CelKind.Frog),"release "+a.name);
  }
  Verify(File.ReadAllText(dressPath)==original,"temporary performance");
  Verify(CallAct(pack.acts[0],lead,800)==null,"interrupt test");
  Press(lead,lead.point,800.1);Verify(take==null&&!lead.busy,"interrupt on touch");pressed=null;lead.win.Capture=false;
  Verify(CallAct(pack.acts[0],lead,801)==null,"replay");QuickDress("",null);
  Verify(take==null&&pets.All(p=>!p.busy&&!p.inEnsemble&&p.Member==CelKind.None),"remove while performing");
  QuickDress(fixedLook.id,fixedLook);
  using(var warmup=StickerMaker.Snapshot(lead,808)){}
  using(var still=StickerMaker.Snapshot(lead,810))using(var sticker=StickerMaker.Render(still,-1,pack.captions[0])){
   Verify(sticker.GetPixel(0,0).A==0&&sticker.GetPixel(256,256).A>200,"transparent png");
   sticker.Save("work/Sticker.png",ImageFormat.Png);
  }
  using(var maker=new StickerMaker(lead,810)){
   maker.StartPosition=FormStartPosition.Manual;maker.Location=new Point(-16000,-16000);maker.Show();Application.DoEvents();
   using(var pic=new Bitmap(maker.Width,maker.Height)){
    maker.DrawToBitmap(pic,new Rectangle(Point.Empty,pic.Size));pic.Save("work/StickerUI.png",ImageFormat.Png);
   }
  }
  if(File.Exists(DeskFiles.Media)&&LaughMotion.Local!=null){
   var path=Path.Combine(tmp,"laugh.gif");
   StickerMaker.Encode(StickerMaker.Frames(pack.captions[5],false).GetAwaiter().GetResult(),path);
   using(var gif=Image.FromFile(path)){
    var times=gif.GetPropertyItem(0x5100).Value;
    int end=0;Verify(gif.GetFrameCount(FrameDimension.Time)==LaughMotion.Local.Count,"GIF poses");
    for(int i=0;i<LaughMotion.Local.Count;i++){
     end+=BitConverter.ToInt32(times,i*4);Verify(end==LaughMotion.Local.Until(i),"GIF delay "+i+" "+end);
    }
   }
   File.Copy(path,"work/StickerLaugh.gif",true);
   log.AppendLine("Transparent captioned animation, exact exposure times PASS");
  }
  log.AppendLine("Optional actors, role reactions, menu, "+pack.acts.Length+" acts, interruption, wardrobe, PNG PASS");
 }
}

partial class World {
 internal void CheckCulture(string tmp,StringBuilder log){
  Verify(club!=null,"load optional club");
  var root=Path.Combine(tmp,"culture-test");
  string path=Path.Combine(root,"closet.json"),file=Path.Combine(root,"Culture","progress.json");
  var look=DressSamples().First(d=>d.Kind==CelKind.Frog&&Ensemble.Local.Fits(d));
  LoadDresses(path);QuickDress(look.id,look);
  string original=File.ReadAllText(path);
  var state=club.state;var rules=club.spec;
  paused=true;club.Advance(820,.1);paused=false;
  Verify(state.age==0&&state.students.Count==0,"paused culture");
  state.quiet=true;club.Advance(824,.1);state.quiet=false;
  Verify(state.age==0&&state.students.Count==0,"passive culture disabled");
  foreach(var p in pets){
   p.mode=1;p.placed=true;p.EndTrend();p.ClearCue();p.talkEnd=0;p.job=1;
   p.neighbors.Clear();PutAt(p,new Point(360+p.index*12,283));
  }
  Nearby(825);
  club.Advance(830,.05);Verify(state.students.Count==1,"one pioneer");
  var source=pets.First(p=>state.students.Contains(DressBook.Key(p)));
  Verify(source.Member==(CelKind)state.form&&source.trendUntil>830,"first change");
  for(int i=0;i<100&&state.foil==0;i++)club.Advance(834+i*4,.05);
  Verify(state.foil>=1&&state.students.Count>1,"proximity transmission");
  foreach(var p in pets)p.UpdateMember(1290,false);
  state.foil=state.found=0;state.students.Clear();
  Verify(club.Build(1291)!=null&&take==null,"construction requires foil");
  club.Select(pets[0]);pets[0].trust=5;stillSince=1;
  Verify(club.Accompany(pets[0],1295,true,new Point(270,270)),"reader follows idle cursor");
  PutAt(pets[0],new Point(320,280));
  club.Select(pets[1]);club.Greet(pets[1],1296);
  Verify(pets[1].danceUntil>1296&&pets[2].danceUntil>1296,"dance buddy");
  club.Select(pets[2]);
  for(int i=0;i<4;i++){
   club.Learn(pets[i],1300,rules.chance);club.Learn(pets[i],1301,0);
   Verify(state.foil==i+1&&pets[i].Variant>0,"bonus and once per student");
  }
  Verify(state.found==15,"four unique discoveries");
  using(var img=new Bitmap(776,228))using(var g=Graphics.FromImage(img)){
   g.Clear(Color.FromArgb(246,244,222));
   for(int i=0;i<4;i++){
    var p=pets[i];var saved=g.Save();
    g.TranslateTransform(90+180*i,116);g.ScaleTransform(3.65f,3.65f);
    p.stageForm=CelKind.Heart;Verify(p.Variant==0,"stage priority");p.stageForm=CelKind.None;
    p.Draw(g,1300);g.Restore(saved);
   }
   g.Clear(Color.FromArgb(246,244,222));
   for(int i=0;i<4;i++){
    var p=pets[i];var saved=g.Save();bool scribe=p.scribe;p.scribe=false;
    g.TranslateTransform(97+194*(p.Variant-1),139);g.ScaleTransform(3.65f,3.65f);
    p.Draw(g,1303);p.scribe=scribe;g.Restore(saved);
   }
   img.Save("work/ClubRares.png",ImageFormat.Png);
  }
  foreach(var p in pets)p.UpdateMember(1350,false);
  Verify(pets.All(p=>p.Member==CelKind.Frog&&p.Variant==0),"rare expires");
  Verify(club.Build(1351)==null,"prepare work");StopAct();
  Verify(state.level==0&&state.foil==4,"no reward for cancellation");
  using(var img=new Bitmap(840,233))using(var g=Graphics.FromImage(img)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.Clear(Color.FromArgb(225,241,213));
   for(int tier=1;tier<=3;tier++){
    state.foil=rules.costs[tier-1];
    double start=1400+50*tier;
    Verify(club.Build(start)==null,"start work "+tier);
    for(int frame=0;frame<1200&&take!=null;frame++)AdvanceAct(start+frame*.025,.025);
    Verify(state.level==tier&&take==null&&pets.All(p=>!p.busy),"finish work "+tier);
    club.PaintSite(start+32);
    var saved=g.Save();g.TranslateTransform(140+280*(tier-1),134);g.ScaleTransform(2.15f,2.15f);
    club.monument.Draw(g,start+33);g.Restore(saved);
   }
   img.Save("work/ClubMonument.png",ImageFormat.Png);
  }
  Verify(File.ReadAllText(path)==original,"club leaves closet alone");
  int old=state.form;state.age=rules.minutes*60;
  club.Advance(1800,.05);club.Save();
  Verify(state.form!=old&&state.round==2&&state.students.Count<=1,"trend rollover");
  LoadDresses(path);
  Verify(club.partner==pets[2]&&club.state.found==15&&club.state.level==3&&club.state.foil==12,"progress reloaded");
  using(var f=new CultureClub.Gazette(club)){
   f.Choose(club.partner);f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-16000,-16000);
   f.Show();Application.DoEvents();
   using(var shot=new Bitmap(f.Width,f.Height)){
    f.DrawToBitmap(shot,new Rectangle(Point.Empty,shot.Size));shot.Save("work/ClubPanel.png",ImageFormat.Png);
   }
   f.TryOn(0);f.TryOn(2);Verify(pets[2].Variant==3,"switch owned variant");
   pets[2].CycleMember(3);Verify(pets[2].Variant==0,"manual override");
  }
  QuickDress("",null);Verify(!club.active&&club.partner==null&&pets.All(p=>p.Member==CelKind.None),"no costume no activity");
  QuickDress(look.id,look);Verify(club.partner==pets[2],"remember choice");
  club.Save();File.WriteAllText(file,"{}");LoadDresses(path);
  Verify(club.locked&&File.ReadAllText(file)=="{}","protect damage");
  log.AppendLine("Club spread, all partner traits, 4 novelties, construction tiers, manual priority, reload and corrupt-file guard PASS");
 }
}
