using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading;
using Timer=System.Windows.Forms.Timer;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;

public class PocketItem {
 public string kind,value,label;
 public override string ToString(){return kind+"   "+(label??(kind=="文字"?value.Replace("\r"," ").Replace("\n"," ").Substring(0,Math.Min(88,value.Length)):Path.GetFileName(value)));}
 public DataObject Pack(string root){
  var d=new DataObject();
  if(kind=="文字")d.SetText(value);
  else{
   string path=kind=="图片"?ImagePath(root):value;
   if(!File.Exists(path)&&!Directory.Exists(path))throw new FileNotFoundException("找不到原件，可能已移动。");
   d.SetFileDropList(new StringCollection{path});
   if(kind=="图片")using(var picture=Image.FromFile(path))d.SetImage(new Bitmap(picture));
  }return d;
 }
 public string ImagePath(string root){
  Guid id;
  if(!Guid.TryParseExact(Path.GetFileNameWithoutExtension(value),"N",out id)||Path.GetFileName(value)!=value||Path.GetExtension(value)!=".png")throw new InvalidDataException("无效图片记录");
  return Path.Combine(root,"Pocket",value);
 }
}
public class StoredFile {
 public string origin,path;
 public DateTime since;
 public override string ToString(){return since.ToString("yyyy-MM-dd")+"   "+origin;}
}
public sealed partial class ToolBook {
 public List<PocketItem> pocket=new List<PocketItem>();
 public List<StoredFile> box=new List<StoredFile>();
 public DateTime lastReview;
}

sealed class PocketPet:Form {
 public Action drag,open,cycle;
 public Action<IDataObject> drop;
 public Func<int> count;
 readonly Timer tick=new Timer{Interval=45};
 Point down;
 bool pressed;
 public string caption;
 public PocketPet(){
  ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;TopMost=true;StartPosition=FormStartPosition.Manual;
  BackColor=TransparencyKey=Color.Magenta;DoubleBuffered=true;Size=new Size(132,75);AllowDrop=true;
  DragEnter+=(s,e)=>Workshop.Accept(e);DragDrop+=(s,e)=>drop(e.Data);
  MouseDown+=(s,e)=>{down=e.Location;pressed=e.Button==MouseButtons.Left;};
  MouseMove+=(s,e)=>{if(pressed&&Math.Abs(down.X-e.X)+Math.Abs(down.Y-e.Y)>6){pressed=false;drag();}};
  MouseUp+=(s,e)=>{if(pressed){pressed=false;open();}else if(e.Button==MouseButtons.Right)Close();};
  MouseWheel+=(s,e)=>cycle();
  tick.Tick+=(s,e)=>{
   if(!Visible||pressed)return;
   var m=System.Windows.Forms.Cursor.Position;var a=Screen.FromPoint(m).WorkingArea;
   if(!new Rectangle(Left-75,Top-60,Width+150,Height+120).Contains(m)){
    Location=new Point(m.X+Width+31>a.Right?m.X-Width-14:m.X+16,Math.Max(a.Top,Math.Min(a.Bottom-Height,m.Y-32)));
   }
   Invalidate();
  };tick.Start();
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;double t=ToolArt.Time;
  int n=count();ToolArt.Blob(g,64,28,1.37f+Math.Min(n,8)*.067f,Color.Black,t,-2,.045f*(float)Math.Sin(t*7));
  if(n>4)ToolArt.Blob(g,27,38,.77f,Color.Black,t+1,2);
  if(n>8)ToolArt.Blob(g,100,33,.79f,Color.Black,t+2,-1);
  g.FillRectangle(Brushes.FloralWhite,3,52,126,21);
  TextRenderer.DrawText(g,n+"  "+caption,DeskPanel.Body,new Rectangle(5,52,122,21),Color.DarkSlateGray,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
 }
 protected override void Dispose(bool d){if(d)tick.Dispose();base.Dispose(d);}
}

partial class Workshop {
 PocketPet courier;
 int package;
 void StoreDrop(IDataObject item){
  if(item==null)throw new InvalidDataException("暂时没有可收藏的内容。");
  var paths=item.GetData(DataFormats.FileDrop) as string[];
  if(paths!=null&&paths.Length>0){KeepFiles(paths);return;}
  if(item.GetDataPresent(DataFormats.Bitmap)){
   using(var image=item.GetData(DataFormats.Bitmap) as Image){if(image!=null){KeepImage(image);return;}}
  }
  KeepText(item.GetData(DataFormats.UnicodeText) as string);
 }
 void KeepText(string text){
  if(string.IsNullOrWhiteSpace(text)||text.Length>60000)throw new InvalidOperationException("请提供一段不超过六万字符的文字。");
  Keep(new[]{new PocketItem{kind="文字",value=text}});
 }
 void KeepImage(Image image){
  DeskImages.CheckSize(image.Width,image.Height);
  var it=new PocketItem{kind="图片",label="图片  "+image.Width+" × "+image.Height+"   ·   "+DateTime.Now.ToString("MM/dd HH:mm"),value=Guid.NewGuid().ToString("N")+".png"};
  var path=it.ImagePath(root);Directory.CreateDirectory(Path.GetDirectoryName(path));
  image.Save(path,ImageFormat.Png);
  try{Keep(new[]{it});}catch{if(!data.pocket.Contains(it))File.Delete(path);throw;}
 }
 void KeepFiles(string[] paths){Keep(paths.Select(p=>new PocketItem{kind=Directory.Exists(p)?"目录":"文件",value=p}).ToArray());}
 void Keep(PocketItem[] items){
  if(data.pocket.Count+items.Length>64)throw new InvalidOperationException("口袋最多装 64 项，请先取出一些。");
  data.pocket.InsertRange(0,items);
  try{Save();}catch{data.pocket.RemoveRange(0,items.Length);throw;}
  package=0;SyncPet();Done(Trade.搬运工,"装好了 "+items.Length+" 项");
 }
 void SyncPet(){
  if(courier==null||courier.IsDisposed)return;
  if(data.pocket.Count==0){courier.Close();return;}
  package=Math.Max(0,package)%data.pocket.Count;courier.caption=data.pocket[package].ToString();
 }
 void DragPackage(Control sender,PocketItem item,bool copy){
  var d=item.Pack(root);
  try{if(copy)Clipboard.SetDataObject(d,true,4,60);else sender.DoDragDrop(d,DragDropEffects.Copy);}
  finally{if(item.kind=="图片"){var image=d.GetImage();if(image!=null)image.Dispose();}}
 }
 void FollowPackage(int index){
  if(index<0||index>=data.pocket.Count)return;
  package=index;
  if(courier==null||courier.IsDisposed){
   courier=new PocketPet{Location=Cursor.Position};
   courier.count=()=>data.pocket.Count;
   courier.drag=()=>Guard(()=>DragPackage(courier,data.pocket[package],false));
   courier.open=()=>Guard(()=>Pocket());courier.cycle=()=>{package++;SyncPet();};
   courier.drop=item=>Guard(()=>StoreDrop(item));Watch(courier);
  }
  SyncPet();desk.Hide();courier.Show();
 }
 void Pocket(bool clips=false){
  Page(clips?"剪贴板收藏":"墨灵口袋","只有主动加入的内容才会留在本机。可从列表拖出，双击复制。",Trade.搬运工);
  var box=desk.List(157);
  foreach(var item in data.pocket)box.Items.Add(item);if(box.Items.Count>0)box.SelectedIndex=Math.Min(package,box.Items.Count-1);
  Point from=Point.Empty;bool pressed=false;
  box.MouseDown+=(s,e)=>{pressed=e.Button==MouseButtons.Left&&box.IndexFromPoint(e.Location)>=0;from=e.Location;};
  box.MouseUp+=(s,e)=>pressed=false;
  box.MouseMove+=(s,e)=>{if(pressed&&Math.Abs(from.X-e.X)+Math.Abs(from.Y-e.Y)>8){
   pressed=false;Guard(()=>DragPackage(box,(PocketItem)box.SelectedItem,false));}};
  Action copy=()=>{if(box.SelectedIndex<0)return;DragPackage(box,(PocketItem)box.SelectedItem,true);desk.End("已复制",false);};
  box.DoubleClick+=(s,e)=>Guard(copy);
  var actions=desk.Row();
  desk.Button(actions,"收藏剪贴板",()=>{StoreDrop(Clipboard.GetDataObject());Pocket(true);},142,true);
  desk.Button(actions,"装文件",()=>{var arr=Files();if(arr.Length!=0){KeepFiles(arr);Pocket();}},93);
  desk.Button(actions,"装目录",()=>{var path=Folder("装入目录");if(path!=null){KeepFiles(new[]{path});Pocket();}},91);
  desk.Button(actions,"装文字",()=>{var text=Ask("文字或链接","",true);if(text!=null){KeepText(text);Pocket();}},95);
  var row=desk.Row();
  desk.Button(row,"跟着鼠标",()=>FollowPackage(box.SelectedIndex),112,true);
  desk.Button(row,"复制",copy,88);
  desk.Button(row,"移除",()=>{
   var x=box.SelectedItem as PocketItem;if(x==null)return;
   if((x.kind=="图片"||x.kind=="文字")&&!Confirm("移除这份本机收藏？"))return;
   data.pocket.Remove(x);Save();if(x.kind=="图片")File.Delete(x.ImagePath(root));SyncPet();Pocket(clips);
  },88);
  desk.Button(row,"查看内容",()=>{
   var x=box.SelectedItem as PocketItem;if(x==null)return;
   if(x.kind=="图片"){using(var img=Image.FromFile(x.ImagePath(root)))Picture(new Bitmap(img),"口袋图片",Trade.图书管理员,false);}
   else if(x.kind=="文字"){Page("口袋文字","内容仅保存在本机。",Trade.图书管理员);desk.Input(x.value,true,232).ReadOnly=true;desk.Button(desk.Row(),"返回口袋",()=>Pocket());}
   else Locate(x.value);
  });
  desk.Label("跟随时拖动墨灵把选中项交给其他软件。单击打开口袋，右键结束跟随。",54);
 }
 void Box(){
  Page("临时收纳箱","临时移动普通文件，每份都保留原路径。没有自动清空或到期删除。",Trade.搬运工);
  var box=desk.List(202);foreach(var x in data.box)box.Items.Add(x);if(box.Items.Count>0)box.SelectedIndex=0;
  var row=desk.Row();desk.Button(row,"收纳",()=>{var f=Files();if(f.Length>0)Shelve(f);},91,true);
  desk.Button(row,"归还原位",()=>{var x=(StoredFile)box.SelectedItem;if(x!=null&&Confirm("归还到 "+x.origin+" ？")){ReturnFile(x);Box();Done(Trade.搬运工,"已归还原位");}});
  desk.Button(row,"查看位置",()=>{if(box.SelectedIndex>=0)Locate(((StoredFile)box.SelectedItem).path);});
  desk.Button(row,"全部归还",()=>{
   if(data.box.Count==0||!Confirm("归还 "+data.box.Count+" 个文件？遇到原路径被占用会停止。"))return;
   try{foreach(var x in data.box.ToArray())ReturnFile(x);}finally{Box();}
   Done(Trade.搬运工,"全部归还");
  });
 }
 string Shelf{get{return Path.Combine(root,"Storage");}}
 void Shelve(string[] files){
  if(!Confirm("将 "+files.Length+" 份原文件暂时移到本机墨灵收纳箱？原位置会暂时空出来。请先关闭正在使用的文件。"))return;
  foreach(string f in files)PutAway(f);
  Box();Done(Trade.搬运工,"已放好 "+files.Length+" 项");
 }
 void PutAway(string file){
  string path=Path.GetFullPath(file);
  if(!File.Exists(path)||DeskFiles.Link(path)||path.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("请选择工坊之外的普通文件。");
  if(!string.Equals(Path.GetPathRoot(path),Path.GetPathRoot(root),StringComparison.OrdinalIgnoreCase))throw new IOException("为保证收纳与归还的一致性，请选择与工坊同盘的文件，其他盘可用口袋。");
  var dest=Path.Combine(Shelf,Guid.NewGuid().ToString("N"),Path.GetFileName(path));
  var x=new StoredFile{origin=path,path=dest,since=DateTime.Now};
  Directory.CreateDirectory(Path.GetDirectoryName(dest));
  data.box.Add(x);
  try{Save();File.Move(path,dest);}catch{data.box.Remove(x);Save();throw;}
 }
 void ReturnFile(StoredFile x){
  if(!Path.GetFullPath(x.path).StartsWith(Shelf+"\\",StringComparison.OrdinalIgnoreCase)||!File.Exists(x.path))throw new IOException("原件不在收纳箱中，请检查实际文件位置。");
  if(File.Exists(x.origin)||Directory.Exists(x.origin))throw new IOException("原位置已被占用，收纳箱中的原件已保留。");
  Directory.CreateDirectory(Path.GetDirectoryName(x.origin));File.Move(x.path,x.origin);data.box.Remove(x);Save();
 }
 void Review(DateTime now){
  if(data.box.Count>0&&data.lastReview.Date!=now.Date&&data.box.Any(x=>(now-x.since).TotalDays>=14)){
   data.lastReview=now;Save();Tip("有文件已寄存两周，去临时收纳箱看看是否要归还吧。");
  }
 }
 public static Color[] ColorsOf(Bitmap original){
  var map=new Dictionary<int,int[]>();
  using(var image=DeskImages.Scale(original,100,100)){
   for(int y=0;y<100;y++)for(int x=0;x<100;x++){
    var c=image.GetPixel(x,y);if(c.A<90)continue;
    int cell=(c.R>>5)*64+(c.G>>5)*8+(c.B>>5);
    int[] v;if(!map.TryGetValue(cell,out v))map[cell]=v=new int[4];v[0]++;v[1]+=c.R;v[2]+=c.G;v[3]+=c.B;
   }
  }
  var colors=new List<Color>();
  foreach(var v in map.Values.OrderByDescending(z=>z[0])){
   var c=Color.FromArgb(v[1]/v[0],v[2]/v[0],v[3]/v[0]);
   if(colors.All(p=>Math.Abs(p.R-c.R)+Math.Abs(p.G-c.G)+Math.Abs(p.B-c.B)>65))colors.Add(c);
   if(colors.Count==6)break;
  }return colors.ToArray();
 }
 void SavePalette(Color[] colors){
  var name=Ask("为色卡起名","色卡 "+(data.palettes.Count+1));if(string.IsNullOrEmpty(name))return;
  data.palettes.Add(name.Replace('|',' ')+"|"+string.Join(" ",colors.Select(DeskImages.Hex)));Save();desk.End("已收藏色卡",false);
 }
 void PaletteFile(string src){
  Page("提取配色","正在从本机图片提取六种主要颜色。",Trade.调色师);
  Run(Trade.调色师,"墨灵正在取色",ct=>{using(var img=DeskFiles.Open(src,ct))return ColorsOf(img);},PalettePage);
 }
 void Palette(Bitmap image){PalettePage(ColorsOf(image));}
 void PalettePage(Color[] colors){
  if(colors.Length==0)throw new InvalidDataException("图片完全透明，没有可取的颜色。");
  Page("色卡家族","点小墨灵复制 HEX 色值，点下方按钮临时染色。",Trade.调色师);
  var row=desk.Row(97);var feed=desk.Row();
  foreach(var c in colors){
   var b=desk.Button(row,"",()=>{Copy(DeskImages.Hex(c));desk.dye=c;desk.End("已复制 "+DeskImages.Hex(c)+"   "+DeskImages.RGB(c),false);},77,false,85);
   b.AccessibleName=DeskImages.Hex(c);
   b.Paint+=(s,e)=>{
    var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;ToolArt.Blob(g,38,34,1.65f,c,ToolArt.Time);
    TextRenderer.DrawText(g,DeskImages.Hex(c),SystemFonts.DefaultFont,new Rectangle(1,55,75,26),Color.DarkSlateGray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   };
   desk.Button(feed,"染色",()=>Dye(c),77);
  }
  desk.refresh=()=>row.Invalidate(true);var actions=desk.Row();
  desk.Button(actions,"保存这一组",()=>SavePalette(colors));desk.Button(actions,"色卡册",PaletteList);desk.Button(actions,"全部复制",()=>Copy(string.Join(" ",colors.Select(DeskImages.Hex))));
  Done(Trade.调色师,"调出了 "+colors.Length+" 种颜色");
 }
 void PaletteList(){
  Page("色卡家族","从图片提取主色，或从屏幕吸取一个颜色。",Trade.调色师);
  var box=desk.List(180);box.Items.AddRange(data.palettes.Select(p=>p.Replace("|","    ")).ToArray());if(box.Items.Count>0)box.SelectedIndex=0;
  var row=desk.Row();desk.Button(row,"图片提色",()=>{var f=Files(DeskFiles.Images,false);if(f.Length!=0)PaletteFile(f[0]);},118,true);
  desk.Button(row,"屏幕取色",()=>Capture("屏幕取色"),108);
  desk.Button(row,"召唤色卡",()=>{if(box.SelectedIndex>=0)PalettePage(data.palettes[box.SelectedIndex].Split('|')[1].Split(' ').Select(ColorTranslator.FromHtml).ToArray());},116);
  desk.Button(row,"移除",()=>{if(box.SelectedIndex>=0&&Confirm("移除这组色卡？")){data.palettes.RemoveAt(box.SelectedIndex);Save();PaletteList();}},89);
 }
 public static Bitmap Stamp(string who,string caption,int seed){
  var image=new Bitmap(300,300,PixelFormat.Format32bppArgb);
  using(var g=Graphics.FromImage(image))
  using(var ink=new SolidBrush(Color.FromArgb(214,172,52,46)))
  using(var pen=new Pen(ink,8))
  using(var name=new Font("Microsoft YaHei UI",42,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var body=new Font("Microsoft YaHei UI",21,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(150,150);g.RotateTransform(seed%11-5);
   g.DrawEllipse(pen,-136,-136,272,272);pen.Width=2;g.DrawEllipse(pen,-125,-125,250,250);
   var random=new Random(seed);
   for(int i=0;i<30;i++){g.RotateTransform(12);if(random.Next(2)==0)g.DrawLine(pen,0,117,0,123);}
   ToolArt.Blob(g,0,-67,2.3f,ink.Color,1+random.NextDouble(),seed%3-1);
   g.DrawString(who,name,ink,new RectangleF(-111,-39,222,74),center);
   g.DrawLine(pen,-89,37,89,37);g.DrawString(caption,body,ink,new RectangleF(-108,43,216,51),center);
  }return image;
 }
 void Stamps(string source=null){
  Page("墨灵印章","刻一枚署名章，保存在印章册，可以导出透明图片或盖在图片副本上。",Trade.印刷师);
  var box=desk.List(112);box.Items.AddRange(data.stamps.Select(x=>x.Split('|')[0]+"  ·  "+x.Split('|')[1]).ToArray());
  if(box.Items.Count>0)box.SelectedIndex=box.Items.Count-1;
  var pet=chosen??world.Team[0];desk.Label("当前  "+pet.Label+"  ·  "+pet.Trait+"    从桌面右键其他墨灵可换人。");
  var row=desk.Row();
  desk.Button(row,"刻一枚",()=>{
   var caption=Ask("印文 · 最多十个字",DateTime.Now.ToString("yyyy.MM.dd"));if(string.IsNullOrWhiteSpace(caption))return;
   if(caption.Length>10)throw new ArgumentException("请把印文缩短到十个字以内。");
   var entry=pet.Nick+"|"+caption.Replace('|',' ')+"|"+unchecked(pet.index*131+pet.birth.GetHashCode()+pet.Trait.GetHashCode());
   data.stamps.Add(entry);Save();Stamps(source);Done(Trade.印刷师,"已经收入印章册");
  },109,true);
  Func<Bitmap> pick=()=>{
   if(box.SelectedIndex<0)throw new ArgumentException("请先刻一枚章。");
   var spec=data.stamps[box.SelectedIndex].Split('|');return Stamp(spec[0],spec[1],int.Parse(spec[2]));
  };
  desk.Button(row,"预览与导出",()=>Picture(pick(),"透明印章",Trade.印刷师,false),128);
  desk.Button(row,"盖在图片上",()=>{
   var file=source??Files(DeskFiles.Images,false).FirstOrDefault();if(file==null)return;
   using(var seal=pick())using(var pic=DeskFiles.Open(file,CancellationToken.None)){
    using(var g=Graphics.FromImage(pic)){
     int n=Math.Max(1,Math.Min(pic.Height,pic.Width)/4);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(seal,pic.Width-n-n/10,pic.Height-n-n/10,n,n);
    }Picture(new Bitmap(pic),"盖章副本",Trade.印刷师,false);
   }
  },128);
  desk.Button(row,"移除",()=>{if(box.SelectedIndex>=0&&Confirm("移除印章？")){data.stamps.RemoveAt(box.SelectedIndex);Save();Stamps(source);}},86);
  desk.Button(desk.Row(),"用自己的 PNG 作印章",()=>{
   string custom=Files("透明印章|*.png",false).FirstOrDefault();if(custom==null)return;
   string picture=source??Files(DeskFiles.Images,false).FirstOrDefault();if(picture==null)return;
   using(var logo=DeskFiles.Open(custom,CancellationToken.None))
   using(var target=DeskFiles.Open(picture,CancellationToken.None)){
    float scale=Math.Min(target.Width*.28f/logo.Width,target.Height*.28f/logo.Height);
    int w=Math.Max(1,(int)(logo.Width*scale)),h=Math.Max(1,(int)(logo.Height*scale));
    using(var g=Graphics.FromImage(target)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(logo,target.Width-w-target.Width/40,target.Height-h-target.Height/40,w,h);}
    Picture(new Bitmap(target),"盖章副本",Trade.印刷师,false);
   }
  },213);
  if(source!=null)desk.Label("所选图片  ·  "+Path.GetFileName(source));
 }
 void Trades(){
  var counts=data.Totals();var best=Array.IndexOf(counts,counts.Max());
  string[] towns={"光影街","彩墨村","搬运港","信笺镇","印章巷","译文馆","齿轮城","藏书湾","钟楼镇"};
  Page("手艺与文明",counts.Sum()<3?"再陪它们做几件事，看看聚落会变成什么样。":"聚落风貌  ·  "+towns[best]+"    活跃手艺  ·  "+(Trade)best,(Trade)best);
  desk.Label("同一门手艺练 3 次学成，每 6 次会找一位新手传授。右键墨灵可指定助手。",47);
  var box=desk.List(205);
  for(int i=0;i<9;i++)box.Items.Add(((Trade)i).ToString().PadRight(7)+"  "+counts[i]+" 次    "+string.Join("、",world.Team.Where(p=>p.specialty==i).Select(p=>p.Nick)));
  box.SelectedIndex=best;
  var detail=desk.Label("",69);
  Action show=()=>{int id=box.SelectedIndex;if(id<0)return;desk.job=(Trade)id;
   detail.Text=string.Join("     ",world.Team.Where(p=>data.Skills(p.index)[id]>0).Select(p=>p.Nick+"  "+data.Skills(p.index)[id]+" 次"));};
  box.SelectedIndexChanged+=(s,e)=>show();show();
 }
 bool LifeTool(string name){
  switch(name){
   case "墨灵口袋":Pocket();return true;
   case "色卡家族":PaletteList();return true;
   case "墨灵印章":Stamps();return true;
   case "临时收纳箱":Box();return true;
   case "手艺与文明":Trades();return true;
   case "偏好设置":
    Page(name,"右键桌面墨灵或从托盘进入。快捷键冲突时仍可通过菜单操作。",Trade.图书管理员);
    desk.Label("Ctrl + Alt + M  工坊     S  截图     C  取色     O  文字提取     P  口袋",46);
    if(keys.missing!="")desk.Label("被占用的快捷键 "+keys.missing);
    var r=desk.Row();
    desk.Button(r,data.disableKeys?"启用快捷键":"停用快捷键",()=>{data.disableKeys=!data.disableKeys;keys.Enable(!data.disableKeys);Save();LifeTool(name);},152);
    desk.Button(r,data.quiet?"恢复操作气泡":"静音操作气泡",()=>{data.quiet=!data.quiet;Save();LifeTool(name);},152);
    desk.Label("截图与 OCR 在本机处理。剪贴板收藏、任务与路径在此电脑保存。请勿收藏密码等敏感内容。",66);
    desk.Button(desk.Row(),"查看工坊数据",()=>{Directory.CreateDirectory(root);Process.Start("explorer.exe","\""+root+"\"");},163);
    desk.Button(desk.Row(),"ZXing.Net 许可",()=>{
     using(var stream=typeof(Workshop).Assembly.GetManifestResourceStream("ZXing-LICENSE.txt"))
     using(var read=new StreamReader(stream)){Page("ZXing.Net","© ZXing.Net contributors  ·  Apache 2.0",Trade.图书管理员);desk.Input(read.ReadToEnd(),true,318).ReadOnly=true;}
    },173);return true;
  }return false;
 }
 void StopExtras(){CancelPower();if(strip!=null)strip.Dispose();if(roller!=null)roller.Dispose();world.capturing=world.presenting=false;}
}
