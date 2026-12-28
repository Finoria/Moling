using System;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Globalization;

static class DeskFiles {
 public const string Images="图片|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff;*.webp";
 public const string Videos="视频|*.mp4;*.mov;*.webm;*.avi;*.mkv;*.wmv;*.m4v;*.mpg";
 public static readonly string Media=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Moling","Tools","ffmpeg-9.1","ffmpeg.exe");
 public static string Ext(string file){return Path.GetExtension(file).ToLowerInvariant();}
 public static bool Kind(string file,string filter){return filter.Split('|')[1].Split(';').Contains("*"+Ext(file));}
 public static string Group(string file){
  if(Kind(file,Images))return "图片";
  if(Kind(file,Videos))return "视频";
  switch(Ext(file)){
   case ".docx":case ".pdf":case ".xls":case ".xlsx":case ".doc":case ".txt":case ".md":case ".ppt":case ".pptx":case ".csv":return "文档";
   case ".mp3":case ".wav":case ".flac":case ".m4a":case ".ogg":return "音频";
   case ".rar":case ".7z":case ".zip":case ".gz":return "压缩包";
   default:return "其他";
  }
 }
 public static string Free(string desired){
  if(!File.Exists(desired)&&!Directory.Exists(desired))return desired;
  var folder=Path.GetDirectoryName(desired);var stem=Path.GetFileNameWithoutExtension(desired);
  for(int i=2;i<=9999;i++){
   string dst=Path.Combine(folder,stem+" ("+i+")"+Path.GetExtension(desired));
   if(!File.Exists(dst)&&!Directory.Exists(dst))return dst;
  }throw new IOException("同名文件太多");
 }
 public static string Output(string desired,Action<string> create){
  string tmp=Path.Combine(Path.GetDirectoryName(desired),".moling-"+Guid.NewGuid().ToString("N")+Ext(desired));
  try{create(tmp);if(new FileInfo(tmp).Length==0)throw new IOException("没有生成有效文件");
   var dest=Free(desired);File.Move(tmp,dest);return dest;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void Video(string source,string target,string options,CancellationToken ct){
  if(!File.Exists(Media))throw new IOException("请先在项目根目录执行 .\\outputs\\组件.ps1 -Video 安装视频组件。");
  var start=new ProcessStartInfo{FileName=Media,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8,
   Arguments="-nostdin -hide_banner -loglevel error -n -protocol_whitelist file -threads 3 -i \""+source+"\" "+options+" -threads 3 \""+target+"\""};
  using(var process=Process.Start(start)){
   var errors=process.StandardError.ReadToEndAsync();
   while(!process.WaitForExit(125)){
    if(ct.IsCancellationRequested){
     try{process.Kill();}catch(InvalidOperationException){}process.WaitForExit();ct.ThrowIfCancellationRequested();
    }
   }
   ct.ThrowIfCancellationRequested();
   if(process.ExitCode!=0)throw new InvalidDataException("转换失败 "+errors.Result.Substring(0,Math.Min(240,errors.Result.Length)));
  }
 }
 public static Bitmap Open(string path,CancellationToken ct){
  string temp=null;
  try{
   if(Ext(path)==".webp"){
    temp=Path.Combine(Path.GetTempPath(),"Moling-"+Guid.NewGuid().ToString("N")+".png");
    Video(path,temp,"-frames:v 1",ct);path=temp;
   }
   using(var source=Image.FromFile(path)){
    DeskImages.CheckSize(source.Width,source.Height);
    if(source.PropertyIdList.Contains(274)){
     int n=source.GetPropertyItem(274).Value[0];
     if(n>=2&&n<=8)source.RotateFlip(new[]{RotateFlipType.RotateNoneFlipNone,RotateFlipType.RotateNoneFlipNone,RotateFlipType.RotateNoneFlipX,RotateFlipType.Rotate180FlipNone,RotateFlipType.Rotate180FlipX,RotateFlipType.Rotate90FlipX,RotateFlipType.Rotate90FlipNone,RotateFlipType.Rotate270FlipX,RotateFlipType.Rotate270FlipNone}[n]);
    }
    return new Bitmap(source);
   }
  }finally{if(temp!=null&&File.Exists(temp))File.Delete(temp);}
 }
 static void Jpeg(Image input,Stream target,int quality){
  using(var white=new Bitmap(input.Width,input.Height,PixelFormat.Format24bppRgb))
  using(var options=new EncoderParameters(1)){
   using(var g=Graphics.FromImage(white)){g.Clear(Color.White);g.DrawImageUnscaled(input,0,0);}
   options.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,(long)quality);
   white.Save(target,ImageCodecInfo.GetImageEncoders().First(i=>i.MimeType=="image/jpeg"),options);
  }
 }
 public static void ConvertFile(string src,string dst,string kind,int q,int width,int seconds,CancellationToken ct){
  switch(kind){
   case "MP4":case "MKV":Video(src,dst,"-map 0:v:0 -map 0:a? -vf \"pad=ceil(iw/2)*2:ceil(ih/2)*2\" -pix_fmt yuv420p -c:v libx264 -crf 22 -preset veryfast -c:a aac",ct);return;
   case "WebM":Video(src,dst,"-map 0:v:0 -map 0:a? -c:v libvpx-vp9 -row-mt 1 -cpu-used 5 -crf 33 -b:v 0 -c:a libopus",ct);return;
   case "GIF":Video(src,dst,"-t "+seconds+" -filter_complex \"[0:v]trim=duration="+seconds+",fps=12,scale="+width+":-1:flags=lanczos,split[a][b];[a]palettegen[p];[b][p]paletteuse\" -loop 0",ct);return;
   case "WebP":Video(src,dst,"-frames:v 1 -c:v libwebp -quality "+q+(width>0?" -vf \"scale=min("+width+"\\,iw):-1\"":""),ct);return;
  }
  using(var image=Open(src,ct)){
   int w=width>0?Math.Min(image.Width,width):image.Width;
   using(var resized=w==image.Width?null:DeskImages.Scale(image,w,Math.Max(1,(int)Math.Round((double)w*image.Height/image.Width)))){
    var b=resized??image;
    if(kind=="JPG"){using(var f=File.Create(dst))Jpeg(b,f,q);}
    else b.Save(dst,kind=="BMP"?ImageFormat.Bmp:ImageFormat.Png);
   }
  }
 }
 public static void Join(string[] files,string output,bool vertical,CancellationToken ct){
  int w=0,h=0;
  foreach(string path in files){
   ct.ThrowIfCancellationRequested();using(var image=Open(path,ct)){
    w=vertical?Math.Max(w,image.Width):w+image.Width;h=vertical?h+image.Height:Math.Max(h,image.Height);
    DeskImages.CheckSize(w,h);
   }
  }
  using(var b=new Bitmap(w,h))using(var g=Graphics.FromImage(b)){
   int pos=0;foreach(string path in files){
    ct.ThrowIfCancellationRequested();using(var image=Open(path,ct)){
     g.DrawImageUnscaled(image,vertical?(w-image.Width)/2:pos,vertical?pos:(h-image.Height)/2);
     pos+=vertical?image.Height:image.Width;
    }
   }b.Save(output,ImageFormat.Png);
  }
 }
 // Each picture is a single JPEG XObject on a page of the same aspect ratio.
 public static void Pdf(string[] inputs,string path,CancellationToken ct){
  using(var stream=File.Create(path)){
   var offsets=new List<long>();
   Action<string> put=text=>{var b=Encoding.ASCII.GetBytes(text);stream.Write(b,0,b.Length);};
   Action<string> obj=text=>{offsets.Add(stream.Position);put(offsets.Count+" 0 obj\n"+text+"\nendobj\n");};
   put("%PDF-1.4\n");obj("<< /Type /Catalog /Pages 2 0 R >>");
   obj("<< /Type /Pages /Count "+inputs.Length+" /Kids ["+string.Join(" ",Enumerable.Range(0,inputs.Length).Select(i=>(3+3*i)+" 0 R"))+"] >>");
   foreach(string file in inputs){
    ct.ThrowIfCancellationRequested();
    using(var b=Open(file,ct))using(var jpeg=new MemoryStream()){
     Jpeg(b,jpeg,91);int n=offsets.Count+1;
     double scale=Math.Min(.75,1440.0/Math.Max(b.Width,b.Height));
     string dim=(b.Width*scale).ToString("0.###",CultureInfo.InvariantCulture)+" "+(b.Height*scale).ToString("0.###",CultureInfo.InvariantCulture);
     obj("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 "+dim+"] /Resources << /XObject << /I "+(n+2)+" 0 R >> >> /Contents "+(n+1)+" 0 R >>");
     var wh=dim.Split(' ');string command="q "+wh[0]+" 0 0 "+wh[1]+" 0 0 cm /I Do Q";
     obj("<< /Length "+command.Length+" >>\nstream\n"+command+"\nendstream");
     offsets.Add(stream.Position);
     put(offsets.Count+" 0 obj\n<< /Type /XObject /Subtype /Image /Width "+b.Width+" /Height "+b.Height+" /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "+jpeg.Length+" >>\nstream\n");
     jpeg.Position=0;jpeg.CopyTo(stream);put("\nendstream\nendobj\n");
    }
   }
   long start=stream.Position;put("xref\n0 "+(offsets.Count+1)+"\n0000000000 65535 f \n");
   foreach(long at in offsets)put(at.ToString("D10")+" 00000 n \n");
   put("trailer\n<< /Size "+(offsets.Count+1)+" /Root 1 0 R >>\nstartxref\n"+start+"\n%%EOF\n");
  }
 }
 static void Transfer(Stream input,Stream output,long limit,CancellationToken ct){
  byte[] buf=new byte[81920];int n;
  while((n=input.Read(buf,0,buf.Length))>0){
   ct.ThrowIfCancellationRequested();if((limit-=n)<0)throw new InvalidDataException("压缩包大小异常");output.Write(buf,0,n);
  }
 }
 public static bool Link(string name){return (File.GetAttributes(name)&FileAttributes.ReparsePoint)!=0;}
 static IEnumerable<string> Walk(string dir,CancellationToken ct,bool strict){
  var left=new Stack<string>();left.Push(dir);
  while(left.Count>0){
   ct.ThrowIfCancellationRequested();var next=left.Pop();string[] names;
   try{if(Link(next)){if(strict)throw new IOException("无法打包链接目录");continue;}names=Directory.GetFileSystemEntries(next);}
   catch(UnauthorizedAccessException){if(strict)throw;continue;}catch(IOException){if(strict)throw;continue;}
   foreach(var name in names){
    ct.ThrowIfCancellationRequested();FileAttributes attr;
    try{attr=File.GetAttributes(name);}catch(IOException){if(strict)throw;continue;}catch(UnauthorizedAccessException){if(strict)throw;continue;}
    if((attr&FileAttributes.ReparsePoint)!=0){if(strict)throw new IOException("请移除目录链接后打包");continue;}
    if((attr&FileAttributes.Directory)!=0)left.Push(name);else yield return name;
   }
  }
 }
 public static void Zip(string[] inputs,string dst,CancellationToken ct){
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  using(var zip=ZipFile.Open(dst,ZipArchiveMode.Create,Encoding.UTF8)){
   foreach(string src in inputs){
    string name=Path.GetFileName(src);bool folder=Directory.Exists(src);
    if(string.IsNullOrWhiteSpace(name)||Link(src))throw new IOException("请选择普通文件或文件夹");
    if(folder)zip.CreateEntry(name+"/");
    foreach(string file in folder?Walk(src,ct,true):new[]{src}){
     if(string.Equals(dst,file,StringComparison.OrdinalIgnoreCase))continue;
     string rel=(folder?name+file.Substring(src.Length):name).Replace('\\','/');
     if(!names.Add(rel))throw new IOException("存在同名文件，请分开打包。");
     var entry=zip.CreateEntry(rel);
     using(var read=File.OpenRead(file))using(var write=entry.Open())Transfer(read,write,long.MaxValue,ct);
    }
   }
  }
 }
 static bool BadPart(string name){return string.IsNullOrWhiteSpace(name)||name.EndsWith(".")||name.EndsWith(" ")||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
   System.Text.RegularExpressions.Regex.IsMatch(name,@"^(?:con|prn|aux|nul|com\d|lpt\d)(?:\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);}
 public static string Extract(string zipPath,string desired,CancellationToken ct){
  string stage=Path.Combine(Path.GetDirectoryName(desired),".unpack-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  try{
   using(var zip=ZipFile.OpenRead(zipPath)){
    long remain=4L<<30;
    if(zip.Entries.Count>10000)throw new InvalidDataException("这个 ZIP 包含超过一万个项目，请用专业解压工具。");
    foreach(var entry in zip.Entries){
     ct.ThrowIfCancellationRequested();
     string name=entry.FullName.Replace('/','\\');bool dir=name.EndsWith("\\");
     var parts=name.TrimEnd('\\').Split('\\');
     if(parts.Any(BadPart)||(remain-=entry.Length)<0)throw new InvalidDataException("不安全的路径或解压后超过 4 GB，已停止。");
     string path=Path.GetFullPath(Path.Combine(stage,string.Join("\\",parts)));
     if(!path.StartsWith(stage+"\\",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("路径越界");
     Directory.CreateDirectory(dir?path:Path.GetDirectoryName(path));if(dir)continue;
     using(var input=entry.Open())using(var output=new FileStream(path,FileMode.CreateNew)){
      Transfer(input,output,entry.Length,ct);if(output.Length!=entry.Length)throw new InvalidDataException("文件不完整");
     }
    }
   }
   string dst=Free(desired);Directory.Move(stage,dst);return dst;
  }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
 }
 public static Dictionary<string,string> Plan(string[] src,string prefix){
  var moves=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  var targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  for(int i=0;i<src.Length;i++){
   var file=src[i];if(!File.Exists(file)||Link(file))throw new IOException("只支持普通文件");
   string folder=Path.GetDirectoryName(file),name=Path.GetFileName(file);
   if(prefix==null){folder=Path.Combine(folder,Group(file));if(Directory.Exists(folder)&&Link(folder))throw new IOException("分类目录是链接，已停止。");}
   else name=prefix+(i+1).ToString("D3")+Path.GetExtension(file);
   if(BadPart(name))throw new ArgumentException("无效的文件名");
   var output=Path.Combine(folder,name);
   if(string.Equals(file,output,StringComparison.OrdinalIgnoreCase))continue;
   if(!targets.Add(output)||File.Exists(output)||Directory.Exists(output))throw new IOException("新位置已被占用，请换一个前缀或移开同名文件。\n"+output);
   moves.Add(file,output);
  }return moves;
 }
 public static void Move(Dictionary<string,string> plan,CancellationToken ct){
  var done=new Stack<KeyValuePair<string,string>>();
  try{
   foreach(var item in plan){ct.ThrowIfCancellationRequested();var folder=Path.GetDirectoryName(item.Value);
    Directory.CreateDirectory(folder);if(Link(folder)||Link(item.Key))throw new IOException("发现链接，已停止搬运。");
    File.Move(item.Key,item.Value);done.Push(item);
   }
  }catch{
   var unable=new List<string>();
   foreach(var item in done){try{File.Move(item.Value,item.Key);}catch{unable.Add(item.Value);}}
   if(unable.Count!=0)throw new IOException("部分文件无法归还，请检查\n"+string.Join("\n",unable));
   throw;
  }
 }
 static string Fingerprint(string name,CancellationToken ct){
  using(var stream=File.OpenRead(name))using(var hash=SHA256.Create()){
   int n;byte[] bytes=new byte[81920];
   while((n=stream.Read(bytes,0,bytes.Length))>0){ct.ThrowIfCancellationRequested();hash.TransformBlock(bytes,0,n,bytes,0);}
   hash.TransformFinalBlock(bytes,0,0);return Convert.ToBase64String(hash.Hash);
  }
 }
 static bool Contains(string file,string query){
  if(!".txt .csv .xml .json .html .md .rtf .htm .log .srt .ini .cs .js .py .ts .css .yaml .yml .sql .cpp .h .ps1 .toml".Split(' ').Contains(Ext(file)))return false;
  var info=new FileInfo(file);if(info.Length>4194304)return false;
  byte[] bytes=File.ReadAllBytes(file);
  string content;
  if(bytes.Length>=2&&bytes[0]==255&&bytes[1]==254)content=Encoding.Unicode.GetString(bytes);
  else try{content=new UTF8Encoding(false,true).GetString(bytes);}catch(DecoderFallbackException){content=Encoding.GetEncoding(936).GetString(bytes);}
  return content.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
 }
 public static List<string> Find(string folder,string query,CancellationToken ct){
  var result=new List<string>();var sizes=new Dictionary<long,List<string>>();
  int count=0;
  foreach(var file in Walk(folder,ct,false)){
   if(++count>100000)throw new IOException("超过十万个文件，请缩小搜索范围。");
   try{
    if(query!=null){if(Contains(file,query))result.Add(file);if(result.Count==500)break;}
    else{long size=new FileInfo(file).Length;if(!sizes.ContainsKey(size))sizes[size]=new List<string>();sizes[size].Add(file);}
   }catch(UnauthorizedAccessException){}catch(IOException){}
  }
  if(query==null){
   foreach(var same in sizes.Values.Where(v=>v.Count>1)){
    var checks=new Dictionary<string,List<string>>();
    foreach(var file in same){
     try{string key=Fingerprint(file,ct);if(!checks.ContainsKey(key))checks[key]=new List<string>();checks[key].Add(file);}
     catch(UnauthorizedAccessException){}catch(IOException){}
    }
    foreach(var group in checks.Values.Where(v=>v.Count>1)){result.AddRange(group.Take(500-result.Count));if(result.Count>=500)return result;}
   }
  }return result;
 }
}

partial class Workshop {
 static readonly string[] fileOps={"图片转换","图片压缩","图片拼接","图片转 PDF","视频转换","视频转 GIF","压缩 ZIP","解压 ZIP","批量改名","文件分类","重复查找","内容搜索"};
 void DropFiles(string[] paths){
  paths=paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
  Page("交给墨灵","已接到 "+paths.Length+" 项 · "+Path.GetFileName(paths[0]),Trade.搬运工);
  var row=desk.Row(308);bool singles=paths.All(File.Exists);
  Action<string> add=n=>desk.Button(row,n,()=>FileTool(n,paths),159,false,44);
  if(singles&&paths.All(x=>DeskFiles.Kind(x,DeskFiles.Images))){
   add("图片转换");add("图片压缩");add("图片拼接");add("图片转 PDF");
   desk.Button(row,"墨灵印章",()=>Stamps(paths[0]),159,false,44);
   desk.Button(row,"提取配色",()=>PaletteFile(paths[0]),159,false,44);
  }
  if(singles&&paths.All(x=>DeskFiles.Kind(x,DeskFiles.Videos))){add("视频转换");add("视频转 GIF");}
  if(singles&&paths.All(x=>DeskFiles.Ext(x)==".zip"))add("解压 ZIP");
  add("压缩 ZIP");if(singles){add("批量改名");add("文件分类");}
  desk.Button(row,"装进口袋",()=>{KeepFiles(paths);Pocket();},159,true,44);
  if(singles){
   desk.Button(row,"放入收纳箱",()=>Shelve(paths),159,false,44);
   desk.Button(row,"寄给未来",()=>NewAlarm("墨灵邮局",paths[0]),159,false,44);
  }
 }
 bool FileTool(string name,string[] supplied){
  if(!fileOps.Contains(name))return false;
  if(name=="内容搜索"||name=="重复查找"){
   string folder=Folder("选择要检查的文件夹");if(folder==null)return true;
   bool dup=name=="重复查找";string q=dup?null:Ask("搜索文本、代码、CSV 等纯文本文件中的内容");
   if(!dup&&string.IsNullOrWhiteSpace(q))return true;
   Page(name,dup?"同大小再比较内容摘要，同组相邻。只列出文件，不自动删除。":"搜索 4 MB 以内的常见文本文件。跳过链接和无权访问的文件。",Trade.图书管理员);
   Run(Trade.图书管理员,"正在翻找",ct=>DeskFiles.Find(folder,q,ct),list=>Results(list.ToArray(),Trade.图书管理员,true));return true;
  }
  bool image=name.StartsWith("图片"),video=name.StartsWith("视频"),zip=name=="压缩 ZIP",unzip=name=="解压 ZIP";
  if(supplied==null&&zip){
   Page(name,"可以选择多个文件，也可以打包一个文件夹。",Trade.搬运工);
   var buttons=desk.Row();desk.Button(buttons,"选择文件",()=>{var a=Files();if(a.Length>0)FileTool(name,a);});
   desk.Button(buttons,"选择文件夹",()=>{var p=Folder("整包压缩");if(p!=null)FileTool(name,new[]{p});});return true;
  }
  var files=supplied??Files(image?DeskFiles.Images:video?DeskFiles.Videos:unzip?"压缩包|*.zip":"所有文件|*.*");
  if(files.Length==0)return true;
  if(name=="批量改名"||name=="文件分类"){
   string prefix=name=="批量改名"?Ask("新前缀 · 后面会依次加 001、002 … 保留扩展名","作品-"):null;
   if(prefix==null&&name=="批量改名")return true;
   var plan=DeskFiles.Plan(files,prefix);
   Page(name,"请先核对所有新路径。将移动原件，遇到冲突会停止并尝试回退。",Trade.搬运工);
   var preview=desk.List(246);foreach(var x in plan)preview.Items.Add(Path.GetFileName(x.Key)+"   →   "+x.Value);
   var r=desk.Row();
   if(plan.Count>0)desk.Button(r,"确认移动 "+plan.Count+" 项",()=>{
    if(!Confirm("实际移动以上 "+plan.Count+" 个文件？不会覆盖已有文件。"))return;
    Run(Trade.搬运工,"正在搬运",ct=>{DeskFiles.Move(plan,ct);return plan.Values.ToArray();},outcomes=>{
     Results(outcomes,Trade.搬运工,false);
     desk.Button(desk.Row(),"撤销本次搬运",()=>{
      if(!Confirm("将刚才移动的文件恢复到原路径？"))return;
      DeskFiles.Move(plan.ToDictionary(x=>x.Value,x=>x.Key),CancellationToken.None);Home();desk.End("已归还",false);
     },148);
    });
   },197,true);else desk.End("文件都已经在目标位置。",false);
   return true;
  }
  var trade=image?Trade.印刷师:video?Trade.工程师:Trade.搬运工;
  bool gif=name=="视频转 GIF",join=name=="图片拼接",pdf=name=="图片转 PDF",compress=name=="图片压缩";
  Page(name,image?"同名自动编号。图片取首帧，转为 JPG 时透明处铺白。":"新文件放在首个原件旁边，同名自动编号。",trade);
  var order=desk.List(104);DeskPanel.DescribeFile(order);foreach(var p in files)order.Items.Add(p);order.SelectedIndex=0;
  if(files.Length>1){
   var a=desk.Row();
   Action<int> move=d=>{int i=order.SelectedIndex;if(i<0||i+d<0||i+d>=order.Items.Count)return;var old=order.Items[i];order.Items.RemoveAt(i);order.Items.Insert(i+d,old);order.SelectedIndex=i+d;};
   desk.Button(a,"上移",()=>move(-1),90);desk.Button(a,"下移",()=>move(1),90);
  }
  var types=join?new[]{"竖向","横向"}:pdf?new[]{"PDF"}:gif?new[]{"GIF"}:video?new[]{"MP4","MKV","WebM"}:image?compress?new[]{"JPG","WebP"}:new[]{"PNG","JPG","WebP","BMP"}:new[]{"ZIP"};
  var row=desk.Row();var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=102};combo.Items.AddRange(types);combo.SelectedIndex=0;row.Controls.Add(combo);
  Func<int,int,int,NumericUpDown> number=(min,max,value)=>{var n=new NumericUpDown{Minimum=min,Maximum=max,Width=76,Value=value};row.Controls.Add(n);return n;};
  NumericUpDown param=null,width=null;
  if(gif||image&&!pdf&&!join){
   row.Controls.Add(new Label{Text=gif?"前几秒":"质量",TextAlign=ContentAlignment.MiddleLeft,Width=58,Height=26});
   param=number(1,gif?120:100,gif?8:compress?74:92);
   row.Controls.Add(new Label{Text=gif?"宽度":"上限宽度",Width=72,Height=26,TextAlign=ContentAlignment.MiddleLeft});
   width=number(gif?64:0,gif?1280:12000,gif?480:0);
   desk.Label(gif?"截取开头一段，12 帧每秒，最大 120 秒。":"宽度 0 保留原尺寸。质量仅用于 JPG 和 WebP。");
  }
  if((video||image)&&!File.Exists(DeskFiles.Media))desk.Label("视频与 WebP 需先运行 outputs\\组件.ps1 -Video");
  var buttons2=desk.Row();
  desk.Button(buttons2,"开始处理",()=>{
   string kind=(string)combo.SelectedItem;var paths=order.Items.Cast<string>().ToArray();
   int opt=param==null?90:(int)param.Value,w=width==null?0:(int)width.Value;
   string dir=Path.GetDirectoryName(paths.First());
   Run(trade,name,ct=>{
    var outputs=new List<string>();
    if(pdf||join||zip){
     var dest=Path.Combine(dir,(pdf?"图片集.pdf":join?"拼接.png":"墨灵打包.zip"));
     outputs.Add(DeskFiles.Output(dest,tmp=>{if(pdf)DeskFiles.Pdf(paths,tmp,ct);else if(join)DeskFiles.Join(paths,tmp,kind=="竖向",ct);else DeskFiles.Zip(paths,tmp,ct);}));
    }else foreach(string path in paths){
     ct.ThrowIfCancellationRequested();string stem=Path.Combine(dir,Path.GetFileNameWithoutExtension(path));
     outputs.Add(unzip?DeskFiles.Extract(path,stem+"-解压",ct):DeskFiles.Output(stem+"-"+name+"."+kind.ToLowerInvariant(),tmp=>DeskFiles.ConvertFile(path,tmp,kind,opt,w,opt,ct)));
    }
    return outputs.ToArray();
   },arr=>{Results(arr,trade,false);desk.action=name;});
  },144,true);return true;
 }
 void Results(string[] files,Trade role,bool matches){
  Page(matches?"查找结果":"完成交付",matches?"双击定位。最多显示 500 个结果，跳过无法读取的项目。":"双击定位到文件。还可以把结果交给墨灵带到别的窗口。",role);
  var box=desk.List(206);DeskPanel.DescribeFile(box);box.Items.AddRange(files);
  if(files.Length==0){desk.End("没有找到匹配的文件。",false);return;}
  box.SelectedIndex=0;var r=desk.Row();
  Action show=()=>{if(box.SelectedItem!=null)Locate((string)box.SelectedItem);};
  desk.Button(r,"打开位置",show,115,true);box.DoubleClick+=(s,e)=>Guard(show);
  desk.Button(r,"复制路径",()=>Copy((string)box.SelectedItem),109);
  desk.Button(r,"装进口袋",()=>{KeepFiles(new[]{(string)box.SelectedItem});Pocket();},109);
  if(files.Length>1&&files.Length<=32)desk.Button(r,"全部装入",()=>{KeepFiles(files);Pocket();},110);
  Done(role,(matches?"找到 ":"已完成 ")+files.Length+" 项");
 }
}
