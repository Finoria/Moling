using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Forms;

// Take the pose on the UI thread, before opening the dialog. The exporter
// never captures screen pixels or requests access to a user's clipboard.
sealed class StickerMaker:Form {
 readonly Bitmap still;
 readonly TextBox caption;
 readonly PictureBox preview;
 readonly Label status;
 readonly Timer timer=new Timer{Interval=40};
 readonly Stopwatch time=new Stopwatch();
 readonly Button stillButton,gifButton;
 bool animated,saving;
 int phrase,lastFrame=-1;
 static readonly Color ink=Color.FromArgb(64,56,43),green=Color.FromArgb(26,114,92);
 public StickerMaker(Pet actor,double at){
  Text="制作表情包  ·  "+actor.Label;Icon=Program.Badge;BackColor=Color.FromArgb(255,249,231);
  FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterScreen;MinimizeBox=MaximizeBox=false;
  AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
  Font=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel);ClientSize=new Size(390,462);
  still=Snapshot(actor,at);
  preview=new PictureBox{Bounds=new Rectangle(65,14,260,260),BackColor=Color.FromArgb(190,231,215),SizeMode=PictureBoxSizeMode.Zoom};
  caption=new TextBox{Bounds=new Rectangle(23,293,254,32),MaxLength=18,TextAlign=HorizontalAlignment.Center};
  status=new Label{Bounds=new Rectangle(18,391,354,63),ForeColor=green,TextAlign=ContentAlignment.MiddleCenter};
  Controls.AddRange(new Control[]{preview,caption,status});
  AddButton(287,287,80,"换一句",()=>caption.Text=Ensemble.Local.captions[++phrase%Ensemble.Local.captions.Length]);
  stillButton=AddButton(23,340,164,"保存此刻 PNG",()=>Save(false));
  gifButton=AddButton(201,340,166,"保存大笑 GIF",()=>Save(true));
  bool motion=LaughMotion.Local!=null;
  gifButton.Enabled=motion&&File.Exists(DeskFiles.Media);
  status.Text=gifButton.Enabled?"点画面切换预览，可改字或留空。\n保存为透明背景，同名文件会自动编号。":"透明 PNG 可用。大笑 GIF 需要矢量动作包和视频组件。";
  caption.TextChanged+=(s,e)=>RefreshPreview();
  preview.Cursor=Cursors.Hand;
  preview.Click+=(s,e)=>{animated=motion&&!animated;timer.Enabled=animated;time.Restart();RefreshPreview();};
  timer.Tick+=(s,e)=>{if(Frame!=lastFrame)RefreshPreview();};
  phrase=at>=actor.laughAt&&at<actor.laughAt+3.56?5:actor.held||actor.flying?1:actor.mood==Mood.气鼓鼓?6:actor.index%5;
  caption.Text=Ensemble.Local.captions[phrase%Ensemble.Local.captions.Length];
 }
 Button AddButton(int x,int y,int w,string title,Action action){
  var b=new RoundDressButton{Text=title,FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=green,
   Bounds=new Rectangle(x,y,w,40),Cursor=Cursors.Hand};
  b.FlatAppearance.BorderColor=Color.FromArgb(130,194,160);b.Click+=(s,e)=>action();Controls.Add(b);return b;
 }
 internal static Bitmap Snapshot(Pet actor,double at){
  var b=new Bitmap(512,512);
  using(var g=Graphics.FromImage(b)){
   g.TranslateTransform(256,264);g.ScaleTransform(7.1f,7.1f);
   actor.Draw(g,at);
  }
  return b;
 }
 int Frame{get{return animated?LaughMotion.Local.Frame(time.Elapsed.TotalSeconds%3.56):-1;}}
 internal static Bitmap Render(Bitmap photo,int pose,string words){
  var b=new Bitmap(512,512);
  using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   if(pose<0)g.DrawImageUnscaled(photo,0,0);
   else{
    var save=g.Save();
    g.TranslateTransform(52,7);g.ScaleTransform(2.04f,2.04f);
    LaughMotion.Local.Draw(g,pose);g.Restore(save);
   }
   if(!string.IsNullOrWhiteSpace(words)){
    using(var font=new FontFamily("Microsoft YaHei UI"))
    using(var line=new Pen(Color.White,8){LineJoin=LineJoin.Round})
    using(var fill=new SolidBrush(ink))
    using(var path=new GraphicsPath()){
     path.AddString(words,font,(int)FontStyle.Bold,52,Point.Empty,StringFormat.GenericTypographic);
     var rect=path.GetBounds();
     float fit=Math.Min(1,474f/Math.Max(1,rect.Width));
     g.TranslateTransform(256,453);g.ScaleTransform(fit,fit);
     g.TranslateTransform(-rect.Left-rect.Width/2,-rect.Top-rect.Height/2);
     g.DrawPath(line,path);g.FillPath(fill,path);
    }
   }
  }
  return b;
 }
 void RefreshPreview(){
  lastFrame=Frame;var old=preview.Image;preview.Image=Render(still,lastFrame,caption.Text);
  if(old!=null)old.Dispose();
 }
 async void Save(bool gif){
  if(saving)return;
  using(var dialog=new SaveFileDialog{RestoreDirectory=true,Filter=gif?"GIF 动图|*.gif":"PNG 图片|*.png",FileName=gif?"捧腹大笑.gif":"桌面一刻.png",OverwritePrompt=false}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   saving=true;stillButton.Enabled=gifButton.Enabled=false;
   status.Text="正在生成表情包…";
   try{
    string path=dialog.FileName,words=caption.Text;
    if(!string.Equals(Path.GetExtension(path),gif?".gif":".png",StringComparison.OrdinalIgnoreCase))throw new IOException("扩展名与格式不一致。");
    string output;
    if(gif){
     var frames=await Frames(words,true);
     output=await Task.Run(()=>DeskFiles.Output(path,dst=>Encode(frames,dst)));
    }else using(var b=Render(still,-1,words))output=DeskFiles.Output(path,dst=>b.Save(dst,ImageFormat.Png));
    status.Text="已保存  ·  "+Path.GetFileName(output);
   }catch(Exception ex){status.Text=ex.GetBaseException().Message;}
   finally{saving=false;stillButton.Enabled=true;gifButton.Enabled=LaughMotion.Local!=null&&File.Exists(DeskFiles.Media);}
  }
 }
 // Keep the same exposure lengths as the vector action, including the last pose.
 internal static async Task<byte[][]> Frames(string words,bool yield){
  var motion=LaughMotion.Local;
  var result=new byte[motion.Count][];
  for(int i=0;i<result.Length;i++)using(var b=Render(null,i,words))using(var buffer=new MemoryStream()){
   b.Save(buffer,ImageFormat.Png);result[i]=buffer.ToArray();
   if(yield&&i%3==2)await Task.Delay(1);
  }
  return result;
 }
 internal static void Encode(byte[][] frames,string output){
  string dir=Path.Combine(Path.GetTempPath(),"moling-gif-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try{
   var script=new StringBuilder("ffconcat version 1.0\n");
   int last=0,delay=0;
   for(int i=0;i<frames.Length;i++){
    var name=i+".png";
    File.WriteAllBytes(Path.Combine(dir,name),frames[i]);
    int end=LaughMotion.Local.Until(i);delay=end-last;last=end;
    script.Append("file "+name+"\noption framerate 100\nduration "+(delay*10000)+"us\n");
   }
   File.WriteAllText(Path.Combine(dir,"frames.txt"),script.ToString(),Encoding.ASCII);
   var info=new ProcessStartInfo(DeskFiles.Media){
    WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,
    Arguments="-nostdin -v error -n -protocol_whitelist file -f concat -safe 0 -i frames.txt -filter_complex \"split[a][b];[a]palettegen=reserve_transparent=1[p];[b][p]paletteuse=dither=none:alpha_threshold=128\" -fps_mode vfr -loop 0 -final_delay "+delay+" \""+output+"\""};
   using(var p=Process.Start(info)){
    var error=p.StandardError.ReadToEndAsync();
    if(!p.WaitForExit(30000)){p.Kill();p.WaitForExit();throw new IOException("动图生成超时。");}
    if(p.ExitCode!=0)throw new IOException("动图生成失败 "+error.Result.Substring(0,Math.Min(90,error.Result.Length)));
   }
  }finally{
   for(int i=0;i<frames.Length;i++)File.Delete(Path.Combine(dir,i+".png"));
   File.Delete(Path.Combine(dir,"frames.txt"));Directory.Delete(dir);
  }
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  if(saving&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;
  base.OnFormClosing(e);
 }
 protected override void Dispose(bool disposing){
  if(disposing){timer.Dispose();if(preview.Image!=null)preview.Image.Dispose();still.Dispose();}
  base.Dispose(disposing);
 }
}
