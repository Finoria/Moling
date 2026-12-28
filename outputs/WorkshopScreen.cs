using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.Foundation;
using Point=System.Drawing.Point;
using Size=System.Drawing.Size;
using Bitmap=System.Drawing.Bitmap;
using PixelFormat=System.Drawing.Imaging.PixelFormat;

static class DeskImages {
 public static Bitmap ScreenGrab(Rectangle r){
  CheckSize(r.Width,r.Height);
  var image=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb);
  try{using(var g=Graphics.FromImage(image))g.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);return image;}
  catch{image.Dispose();throw;}
 }
 public static void CheckSize(int w,int h){
  if(w<1||h<1||w>32000||h>32000||(long)w*h>42000000)throw new ArgumentException("图片过大，单边最多 32000 像素，总计最多 4200 万像素。");
 }
 public static Bitmap Scale(Image input,int width,int height){
  CheckSize(width,height);var b=new Bitmap(width,height);
  using(var g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   using(var wrap=new ImageAttributes()){wrap.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(input,new Rectangle(0,0,width,height),0,0,input.Width,input.Height,GraphicsUnit.Pixel,wrap);}
  }return b;
 }
 public static string Hex(Color c){return "#"+(c.ToArgb()&0xffffff).ToString("X6");}
 public static string RGB(Color c){return "RGB("+c.R+", "+c.G+", "+c.B+")";}
 // Small signatures narrow down the candidate shifts. Reject an uncertain match,
 // especially when a white page or a stationary header fills the selection.
 static byte[] Rows(Bitmap b,int start,int height){
  const int samples=48;
  var data=b.LockBits(new Rectangle(0,start,b.Width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  try{
   var rows=new byte[height*samples];
   for(int y=0;y<height;y++)for(int i=0;i<samples;i++){
    int p=y*data.Stride+4*(int)((.04+.92*(i+.5)/samples)*b.Width);
    rows[y*samples+i]=(byte)((Marshal.ReadByte(data.Scan0,p)+2*Marshal.ReadByte(data.Scan0,p+1)+Marshal.ReadByte(data.Scan0,p+2))>>2);
   }return rows;
  }finally{b.UnlockBits(data);}
 }
 public static int Shift(Bitmap previous,Bitmap next){
  int h=next.Height;if(previous.Width!=next.Width||h>previous.Height||h<60)return -1;
  byte[] a=Rows(previous,previous.Height-h,h),b=Rows(next,0,h);
  double best=12;int found=-1;
  int min=Math.Max(32,h/6);
  for(int shift=0;shift<=h-min;shift++){
   int length=h-shift,step=Math.Max(1,length/90);int error=0,count=0,texture=0;
   for(int row=0;row<length-1;row+=step){
    int j=row*48,k=(row+shift)*48;
    for(int col=0;col<48;col++,j++,k++){
     error+=Math.Abs(a[k]-b[j]);if(Math.Abs(a[k]-a[k+48])>16)texture++;count++;
    }
    if(count>800&&error>count*best*2)break;
   }
   if(count==0||texture<6)continue;
   double diff=(double)error/count+shift*.65/h;
   if(diff<best){best=diff;found=shift;}
  }
  return found;
 }
 public static Bitmap Append(Bitmap previous,Bitmap next,int shift){
  if(shift<=0||shift>next.Height||previous.Width!=next.Width)throw new ArgumentException("滚动距离无效");
  int h=previous.Height+shift;CheckSize(previous.Width,h);
  var joined=new Bitmap(previous.Width,h);
  using(var g=Graphics.FromImage(joined)){
   g.DrawImageUnscaled(previous,0,0);
   g.DrawImage(next,new Rectangle(0,previous.Height,next.Width,shift),0,next.Height-shift,next.Width,shift,GraphicsUnit.Pixel);
  }return joined;
 }
 // WinMDs on the machine are used directly, so no SDK or IPC with a shell is needed.
 static T Await<T>(IAsyncOperation<T> op){
  var sw=Stopwatch.StartNew();
  try{
   while(op.Status==AsyncStatus.Started){
    if(sw.ElapsedMilliseconds>45000){op.Cancel();throw new TimeoutException("本机识别超时");}
    System.Threading.Thread.Sleep(12);
   }
   return op.GetResults();
  }finally{if(op.Status!=AsyncStatus.Started)op.Close();}
 }
 public static string Ocr(Bitmap source,bool english=false){
  var lang=OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(l=>l.LanguageTag.StartsWith(english?"en":"zh"));
  var engine=lang==null?OcrEngine.TryCreateFromUserProfileLanguages():OcrEngine.TryCreateFromLanguage(lang);
  if(engine==null)throw new InvalidOperationException("请先在 Windows 语言选项中安装光学字符识别组件。");
  var max=OcrEngine.MaxImageDimension;
  double scale=Math.Min(source.Height<500?2:1,(double)max/Math.Max(source.Width,source.Height));
  using(var image=Scale(source,Math.Max(1,(int)(source.Width*scale)),Math.Max(1,(int)(source.Height*scale))))
  using(var bytes=new MemoryStream())using(var stream=new InMemoryRandomAccessStream()){
   image.Save(bytes,ImageFormat.Png);
   using(var writer=new DataWriter(stream)){writer.WriteBytes(bytes.ToArray());Await(writer.StoreAsync());writer.DetachStream();}
   stream.Seek(0);
   var decoder=Await(BitmapDecoder.CreateAsync(stream));
   using(var pixels=Await(decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore))){
    var output=Await(engine.RecognizeAsync(pixels));
    var text=string.Join(Environment.NewLine,output.Lines.Select(l=>l.Text));
    return Regex.Replace(text,@"(?<=[\u3400-\u9fff]) +(?=[\u3400-\u9fff，。！？])","");
   }
  }
 }
 public static Bitmap QR(string text){
  if(string.IsNullOrWhiteSpace(text)||System.Text.Encoding.UTF8.GetByteCount(text)>1800)throw new ArgumentException("二维码需要 1 到 1800 字节的文字。");
  var w=new ZXing.BarcodeWriter{Format=ZXing.BarcodeFormat.QR_CODE,Options=new ZXing.QrCode.QrCodeEncodingOptions{CharacterSet="UTF-8",Width=540,Height=540,Margin=4}};
  return w.Write(text);
 }
 public static string Decode(Bitmap image){
  var reader=new ZXing.BarcodeReader{AutoRotate=true};
  reader.Options.TryHarder=true;reader.Options.PossibleFormats=new List<ZXing.BarcodeFormat>{ZXing.BarcodeFormat.QR_CODE};
  var code=reader.Decode(image);
  if(code==null)throw new InvalidDataException("没找到二维码，请保留四周白边并重新框选。");return code.Text;
 }
}

sealed class InkSelect:Form {
 readonly Bitmap shot;
 readonly string mode;
 readonly Timer beat=new Timer{Interval=50};
 Point start,at;
 bool dragging;
 public Rectangle area;
 public Color sample;
 public InkSelect(Bitmap image,Rectangle rect,string kind){
  shot=image;mode=kind;DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;Bounds=rect;Cursor=Cursors.Cross;KeyPreview=true;at=PointToClient(System.Windows.Forms.Cursor.Position);
  beat.Tick+=(s,e)=>{if(dragging||IsPoint)Invalidate(new Rectangle(at.X-235,at.Y-200,470,400));};beat.Start();
 }
 bool IsPoint{get{return mode=="屏幕取色"||mode=="放大镜";}}
 protected override void OnKeyDown(KeyEventArgs e){
  if(e.KeyCode==Keys.Escape){DialogResult=DialogResult.Cancel;Close();}
  if(e.KeyCode==Keys.Enter&&IsPoint)Choose();
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left){DialogResult=DialogResult.Cancel;Close();return;}
  start=at=e.Location;if(IsPoint){Choose();return;}dragging=true;Capture=true;
 }
 void Choose(){sample=shot.GetPixel(Math.Min(shot.Width-1,Math.Max(0,at.X)),Math.Min(shot.Height-1,Math.Max(0,at.Y)));DialogResult=DialogResult.OK;Close();}
 protected override void OnMouseUp(MouseEventArgs e){
  if(!dragging)return;dragging=Capture=false;
  MoveBox(e.Location);
  if(area.Width>3&&area.Height>3){DialogResult=DialogResult.OK;Close();}
 }
 void MoveBox(Point pos){
  at=new Point(Math.Max(0,Math.Min(shot.Width,pos.X)),Math.Max(0,Math.Min(shot.Height,pos.Y)));
  area=Rectangle.FromLTRB(Math.Min(start.X,at.X),Math.Min(start.Y,at.Y),Math.Max(start.X,at.X),Math.Max(start.Y,at.Y));Invalidate();
 }
 protected override void OnMouseMove(MouseEventArgs e){if(dragging||IsPoint)MoveBox(e.Location);}
 protected override void OnPaint(PaintEventArgs e){
  Graphics g=e.Graphics;g.DrawImageUnscaled(shot,0,0);g.SmoothingMode=SmoothingMode.AntiAlias;
  int left=Math.Min(Width-251,Math.Max(0,at.X+(at.X>Width-272?-250:24))),top=Math.Min(Height-215,Math.Max(0,at.Y+20));
  if(IsPoint){
   var c=shot.GetPixel(Math.Min(shot.Width-1,at.X),Math.Min(shot.Height-1,at.Y));
   var box=new Rectangle(left,top,220,202);g.FillRectangle(Brushes.DarkSlateGray,box);
   int r=mode=="放大镜"?34:10;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
   g.DrawImage(shot,new Rectangle(left+32,top+4,155,155),at.X-r,at.Y-r,r*2+1,r*2+1,GraphicsUnit.Pixel);
   g.DrawRectangle(Pens.OrangeRed,left+106,top+78,7,7);
   ToolArt.Blob(g,left+23,top+178,1,c,ToolArt.Time);
   g.DrawString(DeskImages.Hex(c)+"  "+c.R+" "+c.G+" "+c.B,DeskPanel.Body,Brushes.White,left+45,top+169);
   return;
  }
  using(var dim=new SolidBrush(Color.FromArgb(96,12,21,29))){
   var old=g.Save();if(dragging)g.ExcludeClip(area);
   g.FillRectangle(dim,ClientRectangle);g.Restore(old);
  }
  if(dragging){
   using(var ink=new Pen(Color.Aquamarine,2)){ink.DashStyle=DashStyle.Dash;ink.DashOffset=(float)(ToolArt.Time*8);g.DrawRectangle(ink,area);}
   foreach(var x in new[]{area.Left,area.Right})foreach(var y in new[]{area.Top,area.Bottom})
    ToolArt.Blob(g,x,y,.84f,Color.Black,ToolArt.Time,x==area.Left?2:-2);
  }
  string info=dragging?area.Width+" × "+area.Height+"    放开选取":mode+"    拖动框选  ·  Esc 取消";
  g.FillRectangle(Brushes.DarkSlateGray,left,top,249,34);g.DrawString(info,DeskPanel.Body,Brushes.White,left+9,top+7);
 }
 protected override void Dispose(bool d){if(d)beat.Dispose();base.Dispose(d);}
}

partial class Workshop {
 bool captureActive;
 Form roller;
 Bitmap strip;
 Rectangle scrollRect;
 Label scrollLabel;
 readonly List<Form> folded=new List<Form>();
 bool ScreenTool(string name){
  switch(name){
   case "区域截图":case "滚动长截图":case "屏幕取色":case "截图翻译":case "文字提取":case "识别二维码":Capture(name);return true;
   case "放大镜":
    desk.Hide();lens=new InkLens();Watch(lens);lens.Show();Done(Trade.摄影师,"放大镜跟随鼠标，按 Esc 或 Ctrl+Alt+M 结束");return true;
   case "生成二维码":
    var input=Ask("生成二维码 · 仅在本机编码","",true);
    if(input!=null)Picture(DeskImages.QR(input),"生成二维码",Trade.工程师,false);
    return true;
  }return false;
 }
 void Fold(){
  folded.Clear();
  foreach(Form f in Application.OpenForms.Cast<Form>().ToArray())
   if(f.Visible&&(f is Sprite||f==desk||children.Contains(f))){if(!(f is Sprite))folded.Add(f);f.Hide();}
  world.capturing=true;
 }
 void Unfold(bool show){
  captureActive=world.capturing=false;
  foreach(var f in folded)if(!f.IsDisposed&&(show||f!=desk))f.Show();
  folded.Clear();
 }
 InkLens lens;
 async void Capture(string mode,bool instant=false){
  if(lens!=null&&!lens.IsDisposed)lens.Close();
  if(shutdown.HasValue&&automatic&&(shutdown.Value-DateTime.Now).TotalMinutes<=2){Tip("临近自动关机，请先取消关机计划再截图。");return;}
  if(captureActive||task!=null){desk.End("请先结束当前任务。",true);return;}
  captureActive=true;
  try{
   Fold();await System.Threading.Tasks.Task.Delay(190);if(closed)return;
   Rectangle screen=SystemInformation.VirtualScreen;
   using(var full=DeskImages.ScreenGrab(screen))
   using(var f=new InkSelect(full,screen,mode)){
    if(f.ShowDialog()!=DialogResult.OK){Unfold(true);return;}
    if(mode=="屏幕取色"){
     Unfold(false);
     if(instant){string hex=DeskImages.Hex(f.sample);Copy(hex);Done(Trade.调色师,"已复制 "+hex);return;}
     ColorPage(f.sample);return;
    }
    var crop=full.Clone(f.area,PixelFormat.Format32bppArgb);
    if(mode=="滚动长截图"){
     if(crop.Height<80||crop.Width<60){crop.Dispose();throw new InvalidOperationException("请框选至少 60 × 80 像素的正文区域。");}
     scrollRect=f.area;scrollRect.Offset(screen.Location);strip=crop;StartRoll();return;
    }
    Unfold(false);
    if(mode=="区域截图"&&instant){using(crop){Copy(crop);Done(Trade.摄影师,"已复制截图 "+crop.Width+" × "+crop.Height);}return;}
    if(mode=="区域截图")Picture(crop,"区域截图",Trade.摄影师,true);
    else ReadPicture(crop,mode,false);
   }
  }catch(Exception e){StopScroll(false);Unfold(true);Error(e);}
 }
 void ReadPicture(Bitmap crop,string mode,bool english){
  bool qr=mode=="识别二维码";
  Page(mode,"本机处理 · 识别后可编辑，链接不会自动打开。",Trade.翻译官);
  desk.ImageBox(crop,105);
  var snapshot=new Bitmap(crop);
  Run(Trade.翻译官,"正在识别",ct=>{using(snapshot)return qr?DeskImages.Decode(snapshot):DeskImages.Ocr(snapshot,english);},text=>{
   var again=new Bitmap(crop);
   Page(mode,mode=="截图翻译"?"检查原文后再选择目标语言，只有你确认的文字会交给浏览器。":"本机识别 · 可修正后复制、收藏或交给浏览器翻译。",Trade.翻译官);
   desk.ImageBox(again,86);
   var edit=desk.Input(text,true,140);var row=desk.Row();
   desk.Button(row,"复制文字",()=>{Copy(edit.Text);desk.End("已复制",false);},112,true);
   if(!qr)desk.Button(row,english?"中英识别":"英文识别",()=>ReadPicture(new Bitmap(again),mode,!english),110);
   desk.Button(row,"放进口袋",()=>{KeepText(edit.Text);Pocket();},104);
   desk.Button(row,"重新框选",()=>Capture(mode),102);
   var row2=desk.Row();
   desk.Button(row2,"译为中文",()=>Translate(edit.Text,"zh-CN"));
   desk.Button(row2,"译为英文",()=>Translate(edit.Text,"en"));
   desk.Button(row2,"译为日文",()=>Translate(edit.Text,"ja"));
   if(text.Length!=0)Done(Trade.翻译官,"已读出 "+text.Length+" 个字符");else desk.End("没有识别到文字，试试另一种语言。",true);
  });
 }
 void Translate(string text,string target){
  if(string.IsNullOrWhiteSpace(text))return;
  if(text.Length>1800)throw new ArgumentException("每次请选取不超过 1800 个字符。");
  if(!Confirm("用默认浏览器打开 Google 翻译？\n仅发送当前文本框里的文字，浏览器历史记录可能包含这些文字。截图不会发送。"))return;
  Process.Start("https://translate.google.com/?sl=auto&tl="+target+"&text="+Uri.EscapeDataString(text)+"&op=translate");
  Done(Trade.翻译官,"已交给默认浏览器翻译");
 }
 void Picture(Bitmap image,string name,Trade craft,bool copy){
  Page(name,"可复制、存为 PNG 或装进口袋，画面不包含选框和工坊动画。",craft);
  desk.ImageBox(image,246);
  var row=desk.Row();desk.Button(row,"复制",()=>{Copy(image);desk.End("已复制图片",false);},100,true);
  desk.Button(row,"另存 PNG",()=>SaveImage(image,name),116);
  desk.Button(row,"放进口袋",()=>{KeepImage(image);Pocket();},113);
  desk.Button(row,"提取配色",()=>Palette(image),116);
  if(copy)Copy(image);
  Done(craft,image.Width+" × "+image.Height+(copy?"  ·  已复制到剪贴板":"  ·  已生成"));
 }
 void SaveImage(Bitmap image,string title){
  using(var d=new SaveFileDialog{FileName=title+"-"+DateTime.Now.ToString("MMdd-HHmmss")+".png",Filter="PNG|*.png",OverwritePrompt=true}){
   if(d.ShowDialog(desk)==DialogResult.OK){image.Save(d.FileName,ImageFormat.Png);desk.End("保存于 "+d.FileName,false);}
  }
 }
 void ColorPage(Color color){
  Page("屏幕取色","点色值复制。也可以让刚才选中的墨灵染色三分钟。",Trade.调色师);
  desk.dye=color;
  var b=desk.Button(desk.Row(108),DeskImages.Hex(color)+"     "+DeskImages.RGB(color),()=>Copy(DeskImages.Hex(color)),498,false,96);
  b.BackColor=color;b.ForeColor=color.GetBrightness()<.58?Color.White:Color.Black;
  var row=desk.Row();
  desk.Button(row,"复制 RGB",()=>{Copy(DeskImages.RGB(color));desk.End("已复制 RGB",false);});
  desk.Button(row,"喂给墨灵",()=>Dye(color));
  desk.Button(row,"收藏颜色",()=>SavePalette(new[]{color}));
  desk.Button(row,"再取一个",()=>Capture("屏幕取色"),106);
  Copy(DeskImages.Hex(color));Done(Trade.调色师,"已复制 "+DeskImages.Hex(color));
 }
 void Dye(Color c){if(beside){desk.End("墨灵还在旧版桌面上，请先从旧版托盘退出。",true);return;}var p=Done(Trade.调色师,"染上了 "+DeskImages.Hex(c));if(p!=null){p.stain=c;p.stainTo=world.Now+180;}}
 void StartRoll(){
  roller=new Form{ShowInTaskbar=false,TopMost=true,StartPosition=FormStartPosition.Manual,FormBorderStyle=FormBorderStyle.FixedToolWindow,ClientSize=new Size(422,98),Text="滚动长截图 · 框内向下滚动，每次保留约半屏重叠",Font=DeskPanel.Body};
  var a=Screen.FromRectangle(scrollRect).WorkingArea;roller.Location=new Point(a.Left+(a.Width-430)/2,a.Bottom-148);
  scrollLabel=new Label{Text="已取首屏  ·  滚动后 Ctrl+Alt+S 追加，Ctrl+Alt+M 完成",Bounds=new Rectangle(9,5,402,39)};
  roller.Controls.Add(scrollLabel);
  desk.Button(roller,"追加下一屏",Roll,128,true).Location=new Point(10,52);
  desk.Button(roller,"完成并复制",()=>StopScroll(true),130).Location=new Point(146,52);
  desk.Button(roller,"取消",()=>StopScroll(false),108).Location=new Point(290,52);
  roller.FormClosed+=(s,e)=>{if(roller!=null)StopScroll(false);};roller.Show();
 }
 void LongKey(int id){if(roller!=null&&roller.Visible){if(id==1)Roll();if(id==0)StopScroll(true);}}
 async void Roll(){
  if(roller==null||!roller.Visible)return;
  var current=roller;current.Hide();
  try{
   await System.Threading.Tasks.Task.Delay(170);
   if(roller!=current||closed)return;
   using(var next=DeskImages.ScreenGrab(scrollRect)){
    int shift=DeskImages.Shift(strip,next);
    if(shift<=0){scrollLabel.Text=shift==0?"画面没变，向下滚动后再追加。":"没有找到重叠，向上滚回一些再试。";return;}
    var merged=DeskImages.Append(strip,next,shift);strip.Dispose();strip=merged;
    scrollLabel.Text="增加 "+shift+" 像素   ·   当前高度 "+strip.Height+"，可继续下滚";
   }
  }catch(Exception e){scrollLabel.Text=e.Message;}
  finally{if(roller==current&&!closed)current.Show();}
 }
 void StopScroll(bool finish){
  var window=roller;roller=null;if(window!=null&&!window.IsDisposed)window.Dispose();
  var image=strip;strip=null;Unfold(!finish);
  if(image!=null){if(finish)Picture(image,"滚动长截图",Trade.摄影师,true);else image.Dispose();}
 }
}

sealed class InkLens:Form {
 readonly Timer clock=new Timer{Interval=50};
 readonly Bitmap pixels=new Bitmap(153,111,PixelFormat.Format32bppRgb);
 int zoom=3;
 bool initial=true;
 public InkLens(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;DoubleBuffered=true;TopMost=true;
  StartPosition=FormStartPosition.Manual;ClientSize=new Size(308,255);KeyPreview=true;
  BackColor=Color.FromArgb(29,54,55);ForeColor=Color.White;
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  MouseWheel+=(s,e)=>zoom=Math.Max(2,Math.Min(8,zoom+Math.Sign(e.Delta)));
  MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right||e.Y>222)Close();};
  clock.Tick+=(s,e)=>Sample();Sample();clock.Start();
 }
 void Sample(){
  var p=System.Windows.Forms.Cursor.Position;var bounds=Screen.FromPoint(p).Bounds;
  if(!initial&&Bounds.Contains(p))return;
  var location=new Point(p.X+Width+95<bounds.Right?p.X+90:p.X-Width-90,Math.Max(bounds.Top,Math.Min(bounds.Bottom-Height,p.Y-119)));
  if(!initial&&Bounds.IntersectsWith(new Rectangle(p.X-77,p.Y-56,154,112))){Location=location;return;}
  initial=false;Location=location;
  try{using(var g=Graphics.FromImage(pixels)){g.Clear(Color.Black);var area=new Rectangle(p.X-76,p.Y-55,153,111);
    var src=Rectangle.Intersect(area,bounds);
    if(src.Width>0&&src.Height>0)g.CopyFromScreen(src.Location,new Point(src.X-area.X,src.Y-area.Y),src.Size,CopyPixelOperation.SourceCopy);}}
  catch(System.ComponentModel.Win32Exception){return;}
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
  int w=306/zoom,h=222/zoom;
  g.DrawImage(pixels,new Rectangle(1,1,306,222),76-w/2,55-h/2,w,h,GraphicsUnit.Pixel);
  g.SmoothingMode=SmoothingMode.AntiAlias;ToolArt.Blob(g,21,236,1,Color.Black,ToolArt.Time);
  g.DrawString(zoom+"×   移入滚轮缩放   ·   点此结束",DeskPanel.Body,Brushes.White,43,226);
 }
 protected override void Dispose(bool d){if(d){clock.Dispose();pixels.Dispose();}base.Dispose(d);}
}
