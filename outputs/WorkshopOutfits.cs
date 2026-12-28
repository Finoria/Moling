using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text;
using System.Text.RegularExpressions;

// A pack is a small data record. No archive extraction, code, URLs or external resources.
sealed class DressPattern {
 public int format {get;set;}
 public string id {get;set;}
 public string name {get;set;}
 public string cut {get;set;}
 public string fabric {get;set;}
 public string trim {get;set;}
 public string action {get;set;}
 public string texture {get;set;}
 public string rig {get;set;}
 [ScriptIgnore] public OutfitPuppet Puppet;
 [ScriptIgnore] internal CelKind Kind;
 [ScriptIgnore] public bool FullBody{get{return cut=="cel"||Kind!=CelKind.None||Puppet!=null;}}
 const int PackLimit=1024*1024;
 [ScriptIgnore] public Color Cloth,Edge;
 public override string ToString(){return name;}
 internal static string CurrentId(string key){
  switch(key){
   case "local-egg":case "local-frog":case "local-point":case "local-heart":case "local-twirl":return key+"-cel";
   default:return key;
  }
 }
 public void Check(){
  Kind=CelKind.None;
  switch(cut){
   case "cel-family":Kind=CelKind.Free;break;
   case "cel-frog":Kind=CelKind.Frog;break;
   case "cel-point":Kind=CelKind.Point;break;
   case "cel-heart":Kind=CelKind.Heart;break;
   case "cel-twirl":Kind=CelKind.Twirl;break;
   case "cel":if(id=="local-egg-cel")Kind=CelKind.Egg;break;

  }
  bool validCut=cut=="shell"||cut=="hood"||cut=="cel"||Kind!=CelKind.None;
  if((format!=1&&format!=2)||!Regex.IsMatch(id??"",@"\A[a-z][a-z0-9-]{0,39}\z")||
     !Regex.IsMatch(name??"",@"\A[\p{L}\p{Nd} ·_-]{1,18}\z")||string.IsNullOrWhiteSpace(name)||
     (format==1?!validCut||texture!=null||rig!=null:cut!="puppet"||texture==null||texture.Length>PackLimit||rig==null||rig.Length>4096)||
     (action!="wobble"&&action!="leap"&&(format!=2||action!="point"&&action!="heart"))||
     !Regex.IsMatch(fabric??"",@"\A#[a-fA-F0-9]{6}\z")||!Regex.IsMatch(trim??"",@"\A#[a-fA-F0-9]{6}\z"))
   throw new InvalidDataException("装扮格式不对，请检查版本、款式、动作和颜色。");
  // Migrate the five retired photo packs before decoding any pixels.
  if(format==2&&CurrentId(id)!=id){
   string style=id.Substring(6);
   id=CurrentId(id);format=1;texture=rig=null;Puppet=null;
   cut=style=="egg"?"cel":"cel-"+style;
   if(name.Length<=12)name+=" · 赛璐璐";
   action=style=="frog"?"leap":"wobble";
   fabric="#F7D175";trim="#66913F";
   Check();return;
  }
  Cloth=ColorTranslator.FromHtml(fabric);Edge=ColorTranslator.FromHtml(trim);
  if(format==2&&Puppet==null)Puppet=new OutfitPuppet(rig,texture);
 }
 public static DressPattern Read(string file){
  if(!string.Equals(Path.GetExtension(file),".moling",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("请选用 .moling 装扮包。");
  string raw=DressBook.ReadBounded(file,PackLimit);
  Dictionary<string,object> fields;
  try{fields=new JavaScriptSerializer{MaxJsonLength=PackLimit,RecursionLimit=3}.Deserialize<Dictionary<string,object>>(raw);}
  catch(ArgumentException){throw new InvalidDataException("装扮包 JSON 格式有误。");}
  catch(InvalidOperationException){throw new InvalidDataException("无法读取装扮参数。");}
  string[] keys={"format","id","name","cut","fabric","trim","action"};
  if(fields!=null&&fields.ContainsKey("format")&&object.Equals(fields["format"],2))
   keys=keys.Concat(new[]{"rig","texture"}).ToArray();
  else if(Encoding.UTF8.GetByteCount(raw)>8192)throw new InvalidDataException("参数装扮超过 8 KiB。");
  if(fields==null||fields.Count!=keys.Length||keys.Any(k=>!fields.ContainsKey(k))||!(fields["format"] is int)||keys.Skip(1).Any(k=>!(fields[k] is string)))
   throw new InvalidDataException("请检查装扮包的版本及字段。");
  var item=new DressPattern{format=(int)fields["format"],id=(string)fields["id"],name=(string)fields["name"],
   cut=(string)fields["cut"],fabric=(string)fields["fabric"],trim=(string)fields["trim"],action=(string)fields["action"]};
  if(item.format==2){item.rig=(string)fields["rig"];item.texture=(string)fields["texture"];}
  item.Check();return item;
 }
}

sealed class DressBook {
 const int BookLimit=8*1024*1024;
 public Dictionary<string,DressPattern> items=new Dictionary<string,DressPattern>();
 public Dictionary<string,string> worn=new Dictionary<string,string>();
 public List<string> disabled=new List<string>();
 // null follows personal outfits, "" shows base skins. A single change during
 // group wear edits that pet's own look without disturbing the rest of the team.
 public string uniform;
 public List<string> individual=new List<string>();
 public void Group(string id){
  if(!string.IsNullOrEmpty(id)){
   if(!items.ContainsKey(id))throw new InvalidDataException("请先导入装扮。");
   disabled.Remove(id);
  }
  uniform=id;individual.Clear();
 }
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=BookLimit,RecursionLimit=8};}
 internal static string ReadBounded(string path,int limit){
  using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
   if(stream.Length>limit||stream.Length<2)throw new InvalidDataException("文件大小超出限制。");
   using(var reader=new StreamReader(stream,new UTF8Encoding(false,true)))return reader.ReadToEnd();
  }
 }
 public static DressBook Load(string path){
  if(path==null||!File.Exists(path))return new DressBook();
  var b=Json().Deserialize<DressBook>(ReadBounded(path,BookLimit));
  if(b==null||b.items==null||b.worn==null||b.disabled==null||b.individual==null||(!string.IsNullOrEmpty(b.uniform)&&!b.items.ContainsKey(b.uniform))||b.items.Count>64||b.items.Any(p=>p.Value==null||p.Value.id!=p.Key))throw new InvalidDataException("装扮记录损坏。");
  foreach(var item in b.items.Values)item.Check();
  var old=b.items.Where(pair=>pair.Key!=pair.Value.id).ToArray();
  foreach(var pair in old){
   string from=pair.Key,to=pair.Value.id;
   b.items.Remove(from);
   bool exists=b.items.ContainsKey(to);
   if(!exists)b.items.Add(to,pair.Value);
   bool off=b.disabled.Remove(from);
   if(off&&!exists)b.disabled.Add(to);
   if(b.uniform==from)b.uniform=to;
   foreach(string key in b.worn.Where(x=>x.Value==from).Select(x=>x.Key).ToList())b.worn[key]=to;
  }
  if(old.Length!=0)b.Save(path);
  return b;
 }
 public DressBook Copy(){
  return new DressBook{items=new Dictionary<string,DressPattern>(items),worn=new Dictionary<string,string>(worn),disabled=disabled.ToList(),uniform=uniform,individual=individual.ToList()};
 }
 public void Install(DressPattern d){
  d.Check();
  if(!items.ContainsKey(d.id)&&items.Count>=64)throw new InvalidDataException("衣柜已满，请先移除一套。");
  items[d.id]=d;
 }
 public void Remove(string id){
  foreach(string key in worn.Where(v=>v.Value==id).Select(v=>v.Key).ToList())worn.Remove(key);
  if(uniform==id)Group(null);
  disabled.Remove(id);items.Remove(id);
 }
 public void Save(string path){
  if(path==null)return;
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   var bytes=Encoding.UTF8.GetBytes(Json().Serialize(this));
   if(bytes.Length>BookLimit)throw new IOException("装扮记录过大。");
   File.WriteAllBytes(temp,bytes);
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static string Key(Pet p){return p.index+"-"+p.birth;}
 public string Assigned(Pet p){
  string key=Key(p),id;
  if(uniform!=null&&!individual.Contains(key))return uniform.Length==0?null:uniform;
  return worn.TryGetValue(key,out id)?id:null;
 }
 public void Wear(Pet p,string id){
  if(id==null)worn.Remove(Key(p));
  else{if(!items.ContainsKey(id))throw new InvalidDataException("请先导入装扮。");disabled.Remove(id);worn[Key(p)]=id;}
  if(uniform!=null&&!individual.Contains(Key(p)))individual.Add(Key(p));
 }
 public void Apply(Pet[] team){foreach(var p in team)ApplyOne(p);}
 public void ApplyOne(Pet p){
   string id=Assigned(p);DressPattern d=null;
   if(id!=null&&!disabled.Contains(id))items.TryGetValue(id,out d);
   if(p.dress==d)return;
   p.dress=d;p.laughAt=-50;p.lastDressTap=-50;p.win.RefreshInk();
 }
}

partial class World {
 DressBook outfits;
 FittingRoom closet;
 string dressPath;
 bool dressLocked;
 void LoadDresses(string path){
  if(club!=null){club.Dispose();club=null;}
  dressPath=path;
  try{outfits=DressBook.Load(path);outfits.Apply(pets);}
  catch(Exception ex){dressLocked=true;outfits=new DressBook();Program.LogError("装扮",ex);}
  if(path!=null&&!dressLocked&&Ensemble.Local!=null&&Ensemble.Local.culture!=null)
   club=new CultureClub(this,Ensemble.Local.culture,Path.Combine(Path.GetDirectoryName(path),"Culture","progress.json"));
 }
 internal void CommitDress(DressBook next){
  if(dressLocked)throw new IOException("装扮记录读取失败，原件已保留，本次未写入。");
  next.Save(dressPath);StopAct();outfits=next;next.Apply(pets);
  if(club!=null)club.Sync();
  if(table!=null&&!table.IsDisposed)table.Invalidate();
  if(closet!=null&&!closet.IsDisposed)closet.SyncBook();
 }
 readonly Dictionary<string,DressPattern> sampleCache=new Dictionary<string,DressPattern>();
 internal IEnumerable<DressPattern> DressSamples(){
  var folder=Path.GetFullPath(Path.Combine(Application.StartupPath,"..","packs"));
  var paths=new List<string>();
  try{
   string local=Path.Combine(folder,"local");
   if(Directory.Exists(local))paths.AddRange(Directory.EnumerateFiles(local,"*.moling").OrderBy(x=>x,StringComparer.Ordinal).Take(16));
  }catch(IOException){}catch(UnauthorizedAccessException){}
  paths.Add(Path.Combine(folder,"晴天蛋.moling"));paths.Add(Path.Combine(folder,"荷叶小雨衣.moling"));
  var used=new HashSet<string>();
  var samples=new List<DressPattern>();
  foreach(var path in paths)try{
   var file=new FileInfo(path);if(!file.Exists)continue;
   string key=path+"|"+file.Length+"|"+file.LastWriteTimeUtc.Ticks;
   DressPattern d;
   if(!sampleCache.TryGetValue(key,out d))sampleCache[key]=d=DressPattern.Read(path);
   used.Add(key);samples.Add(d);
  }catch(Exception ex){if(!testing)Program.LogError("试衣样品",ex);}
  foreach(string stale in sampleCache.Keys.Where(k=>!used.Contains(k)).ToList())sampleCache.Remove(stale);
  return samples;
 }
 ToolStripMenuItem DressMenu(){
  var root=new ToolStripMenuItem("快速换装"){Name="outfits"};
  root.DropDownItems.Add("试衣间…");
  root.DropDownOpening+=(s,e)=>{
   var entries=root.DropDownItems;
   while(entries.Count>0)entries[0].Dispose();
   entries.Add("打开试衣间…",null,(a,b)=>DressUp());
   if(outfits==null)return;
   entries.Add(new ToolStripSeparator());
   entries.Add(new ToolStripMenuItem("恢复各自搭配",null,(a,b)=>QuickDress(null,null)){Checked=outfits.uniform==null});
   entries.Add(new ToolStripMenuItem("全员脱下",null,(a,b)=>QuickDress("",null)){Checked=outfits.uniform==""&&outfits.individual.Count==0});
   var choices=DressSamples().Concat(outfits.items.Values).GroupBy(d=>d.id).Select(group=>group.Last()).ToArray();
   if(choices.Length>0)entries.Add(new ToolStripSeparator());
   foreach(var choice in choices){
    var d=choice;
    string suffix=outfits.disabled.Contains(d.id)?"（启用）":outfits.uniform==d.id&&outfits.individual.Count>0?"（有单独搭配）":"";
    entries.Add(new ToolStripMenuItem("全员 · "+d.name+suffix,null,(a,b)=>QuickDress(d.id,d)){
     Checked=outfits.uniform==d.id&&outfits.individual.Count==0&&!outfits.disabled.Contains(d.id)});
   }
  };
  return root;
 }
 void QuickDress(string id,DressPattern d){
  try{
   var next=outfits.Copy();if(d!=null)next.Install(d);
   next.Group(id);CommitDress(next);
  }catch(Exception ex){
   if(testing)throw;
   MessageBox.Show(ex.Message,"换装失败",MessageBoxButtons.OK,MessageBoxIcon.Warning);
  }
 }
 void UseBaseCoat(Pet pet){
  if(outfits==null||outfits.Assigned(pet)==null)return;
  var next=outfits.Copy();next.Wear(pet,null);CommitDress(next);
 }
 internal DressBook Wardrobe{get{return outfits;}}
 internal void DressUp(Pet selected=null,string path=null){
  if(outfits==null)return;
  if(closet==null||closet.IsDisposed)closet=new FittingRoom(this,testing);
  closet.Pick(selected,path);
  if(!closet.Visible)closet.Show();
  closet.WindowState=FormWindowState.Normal;closet.Activate();
 }
 public static void DressDemo(){
  var w=new World(true,9);
  try{
   w.LoadDresses(null);
   using(var room=new FittingRoom(w,true))Application.Run(room);
  }finally{w.ExitThreadCore();}
 }
 void DressTap(Pet actor,Point point,double now){
  if(actor.dress==null||actor.mode==0)return;
  var area=SystemInformation.DoubleClickSize;
  if(now>=actor.lastDressTap&&now-actor.lastDressTap<=SystemInformation.DoubleClickTime/1000.0&&
     Math.Abs(actor.lastDressPoint.X-point.X)<=Math.Max(4,area.Width/2)&&Math.Abs(actor.lastDressPoint.Y-point.Y)<=Math.Max(4,area.Height/2)){
   actor.lastDressTap=-50;
   if(now-actor.laughAt>=actor.LaughDelay){
    actor.patUntil=now;
    if(actor.inEnsemble){StopAct();CostumeRipple(actor,now);}else Giggles(actor,now);
   }
  }else{actor.lastDressTap=now;actor.lastDressPoint=point;}
 }
 // Schedule once per double tap. No polling or additional desktop animation timer.
 int Giggles(Pet lead,double now){
  lead.laughAt=now;lead.win.RefreshInk();
  var queue=new Queue<Pet>();queue.Enqueue(lead);
  int count=1;
  while(queue.Count>0&&count<16){
   var from=queue.Dequeue();
   foreach(var p in pets){
    if(p==from||p.recycled||p.mode==0||!p.placed||p.held||p.flying||p.busy||p.invited||p.playing||p.perched||
      p.inCup||p.island!=lead.island||p.scribe||indoors.Contains(p)||p.cry>now||p.angry>now||p.scared>now||p.eatEnd>now||
      now-p.laughAt<p.LaughDelay||Distance(p.point,from.point)>135||!testing&&!p.win.Exposed)continue;
    p.laughAt=from.laughAt+.24+.035*(p.index%5);
    if(p.laughAt-now<1.35)queue.Enqueue(p);
    if(++count==16)break;
   }
  }
  return count;
 }
}

partial class Pet {
 DressPattern outfit;
 internal DressPattern dress{
  get{return outfit;}
  set{if(outfit==value)return;outfit=value;ResetMember();}
 }
 internal double lastDressTap=-50,laughAt=-50;
 internal Point lastDressPoint;
 bool InSuit{get{return dress!=null;}}
 internal bool FullLook{get{return dress!=null&&dress.FullBody;}}
 internal double LaughDelay{get{return Member==CelKind.None?3.2:3.65;}}
 float Giggle(double t){
  double length=Member==CelKind.None?2.15:3.56;
  if(t>=laughAt+length||t<laughAt||mode==0||held||flying||cry>t||angry>t||scared>t||eatEnd>t)return 0;
  if(Member!=CelKind.None&&LaughMotion.Local!=null)return 1;
  return (float)Math.Min(1,Math.Min((t-laughAt)*(Member==CelKind.None?6:4.2),(laughAt+length-t)*3.6));
 }
 void DressPose(Graphics g,double t,float laugh){
  if(laugh>0){
   if(Member!=CelKind.None)return;
   double u=t-laughAt;
   float beat=(float)Math.Sin(u*24)*laugh;
   float lift=dress!=null&&dress.action=="leap"?8:3;
   g.TranslateTransform(beat*1.4f,12-lift*Math.Max(0,beat));
   g.RotateTransform(beat*6);g.ScaleTransform(1+beat*.067f,1-beat*.067f);g.TranslateTransform(0,-12);
  }else if(InSuit){
   if(held){g.TranslateTransform(0,2);g.ScaleTransform(.89f,1.15f);}
   else if(!flying&&mode!=0){
    float angle=(float)(Math.Min(1,Math.Abs(pace))*Math.Sin(t*8+index)*(dress.action=="wobble"?10:4));
    g.TranslateTransform(0,12);g.RotateTransform(angle);g.TranslateTransform(0,-12);
   }
  }
 }
 // Reuse the resident's existing shape interpolation and contact deformation.
 static PointF[] eggContour;
 PointF[] DressShape(){
  if(UseCel)return CelShape();
  if(dress.cut!="shell")return Outline(0);
  if(eggContour==null)using(var p=new GraphicsPath()){
   p.AddBezier(0,-17,8,-17,15,-5,15,2);
   p.AddBezier(15,2,15,10,9,13,0,13);
   p.AddBezier(0,13,-9,13,-15,10,-15,2);
   p.AddBezier(-15,2,-15,-5,-8,-17,0,-17);
   p.CloseFigure();eggContour=Sample(p);
  }
  return eggContour;
 }
 void DressDetail(Graphics g,GraphicsPath path,double t){
  var d=dress;bool egg=d.cut=="shell";
  Color cloth=scared>t?Color.LightGray:d.Cloth,edge=scared>t?Color.DarkGray:d.Edge;
  using(var outer=new SolidBrush(cloth))
  using(var border=new SolidBrush(edge))
  using(var lining=new SolidBrush(Color.FromArgb(38,34,47)))
  using(var shine=new Pen(Color.White,1.5f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   var saved=g.Save();g.SetClip(path,CombineMode.Intersect);
   g.FillEllipse(border,-22,7,44,15);
   g.FillEllipse(lining,-12,-8,24,18);
   if(egg){
    g.FillPolygon(Brushes.FloralWhite,Poly(-25,9,-14,5,-9,9,-5,6,0,10,5,6,10,9,14,5,25,10,22,22,-22,22));
    g.FillEllipse(border,-4,-15,3,2);g.FillEllipse(border,1,-13,2,2);
    g.DrawLine(shine,-9,-9,-7,-11);
   }else{
    g.FillEllipse(border,-19,-21,38,15);g.FillEllipse(outer,-19,-22,38,14);
    g.DrawLine(shine,-6,-10,-3,-11);
   }
   g.Restore(saved);
   if(!egg){
    for(int sign=-1;sign<=1;sign+=2){
     float x=sign*9.2f,y=-11.7f+(float)Math.Sin(t*5)*.6f;
     g.FillEllipse(Brushes.White,x-5.4f,y-5.4f,10.8f,10.8f);
     g.FillEllipse(outer,x-4.2f,y-4.2f,8.4f,8.4f);
     using(var stitch=new Pen(edge,1.3f))g.DrawArc(stitch,x-2,y-1,4,3,190,160);
    }
    g.FillEllipse(Brushes.Gold,-2.5f,8,5,4.5f);
   }
   if(egg&&!King&&ChosenPin(t)<=0){
    var leaf=g.Save();g.TranslateTransform(0,path.GetBounds().Top+1);g.RotateTransform((float)Math.Sin(t*6)*9);
    g.FillEllipse(Brushes.White,-6,-5,7,5);g.FillEllipse(Brushes.White,-.8f,-6,8,6);
    using(var a=new SolidBrush(Color.FromArgb(69,168,120))){
     g.FillEllipse(a,-5.5f,-4,5.7f,3.6f);g.FillEllipse(a,0,-5,6,4.5f);
    }
    g.Restore(leaf);
   }
  }
 }
 void LaughFace(Graphics g,float x,float y,double t){
  float h=3.5f+2.2f*(float)Math.Abs(Math.Sin((t-laughAt)*12));
  g.FillEllipse(Brushes.White,x-3.6f,y+2.6f,7.2f,h);
  g.FillEllipse(Brushes.LightCoral,x-2.3f,y+h*.6f+2.5f,4.6f,h*.45f);
  using(var accent=new Pen(Color.FromArgb(245,167,55),2){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   for(int sign=-1;sign<=1;sign+=2)g.DrawLine(accent,17*sign,-8,21*sign,-11);
  }
 }
}

sealed class RoundDressButton:Button {
 internal Color canvas=Color.Empty;
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  g.Clear(canvas.IsEmpty?Parent.BackColor:canvas);float d=Height-3;
  using(var path=new GraphicsPath()){
   path.AddArc(1,1,d,d,90,180);path.AddArc(Width-d-2,1,d,d,270,180);path.CloseFigure();
   bool hot=Enabled&&ClientRectangle.Contains(PointToClient(Cursor.Position));
   using(var b=new SolidBrush(!Enabled?Color.FromArgb(241,237,222):hot?Color.FromArgb(255,222,126):BackColor))g.FillPath(b,path);
   using(var pen=new Pen(Focused?Color.Goldenrod:FlatAppearance.BorderColor,Focused?2:1))g.DrawPath(pen,path);
  }
  TextRenderer.DrawText(g,Text,Font,ClientRectangle,!Enabled?Color.FromArgb(150,143,125):Enabled&&ClientRectangle.Contains(PointToClient(Cursor.Position))?Color.SaddleBrown:ForeColor,
   TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
 }
}

// The preview uses detached drawing models. Looking at a pack is never an install.
sealed class FittingRoom:Form {
 readonly World world;
 readonly bool demo;
 readonly Button person,patterns;
 int petIndex,packIndex;
 readonly Label status=new Label(),worn=new Label();
 readonly Button toggle,remove,wear,restore,acts;
 readonly List<DressPattern> catalog=new List<DressPattern>();
 readonly Pet[] models={new Pet{index=2,mode=1},new Pet{index=1,mode=1},new Pet{index=5,mode=1}};
 readonly Timer ticker=new Timer{Interval=33};
 readonly float zoom;
 readonly Font heading,body,small;
 readonly Color dark=Color.FromArgb(62,65,52),mint=Color.FromArgb(30,119,100);
 readonly string folder=Path.GetFullPath(Path.Combine(Application.StartupPath,"..","packs"));

 DressPattern pending;
 int Px(float x){return (int)Math.Round(x*zoom);}
 Rectangle Box(int x,int y,int w,int h){return new Rectangle(Px(x),Px(y),Px(w),Px(h));}
 Pet Target{get{return world.Team[petIndex];}}
 DressPattern Selected{get{return catalog.Count==0?null:catalog[packIndex];}}
 void Choose(bool pickPet){
  Button button=pickPet?person:patterns;
  var list=new ContextMenuStrip{Font=body,MinimumSize=new Size(button.Width,0),BackColor=BackColor,ForeColor=dark};
  list.Closed+=(s,e)=>{if(IsDisposed||!IsHandleCreated)list.Dispose();else BeginInvoke((Action)(()=>list.Dispose()));};
  for(int i=0;i<(pickPet?world.Team.Length:catalog.Count);i++){
   int id=i;
   var p=pickPet?world.Team[i]:null;
   string text=pickPet?p.Label+"  "+p.Trait+(p.recycled?" · 已回收":""):catalog[i].name+"  ·  "+catalog[i].id;
   var option=new ToolStripMenuItem(text){Checked=i==(pickPet?petIndex:packIndex),Padding=new Padding(0,Px(5),0,Px(5))};
   option.Click+=(s,e)=>{
    if(pickPet){
     petIndex=id;
     int wornIndex=catalog.FindIndex(d=>d.id==world.Wardrobe.Assigned(Target));
     if(pending==null&&wornIndex>=0)packIndex=wornIndex;
    }else packIndex=id;
    RefreshChoice();
   };
   list.Items.Add(option);
  }
  list.Show(button,new Point(0,button.Height));
 }
 public FittingRoom(World owner,bool preview){
  world=owner;demo=preview;AutoScaleMode=AutoScaleMode.None;
  var screen=Screen.FromPoint(Cursor.Position).WorkingArea;
  using(var g=CreateGraphics())zoom=Math.Min(g.DpiX/96f,Math.Min((screen.Height-65)/475f,(screen.Width-24)/580f));
  zoom=Math.Max(.8f,zoom);
  heading=new Font("Microsoft YaHei UI",Px(22),FontStyle.Bold,GraphicsUnit.Pixel);
  body=new Font("Microsoft YaHei UI",Px(14),FontStyle.Regular,GraphicsUnit.Pixel);
  small=new Font("Microsoft YaHei UI",Px(12),FontStyle.Regular,GraphicsUnit.Pixel);
  Text=preview?"墨灵装扮 · 独立试玩":"墨灵试衣间 · 桌面换装";Icon=Program.Badge;BackColor=Color.FromArgb(255,250,236);
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(Px(580),Px(475));DoubleBuffered=true;KeyPreview=true;
  if(!demo&&Ensemble.Local!=null)acts=ButtonAt(Ensemble.Local.title+" ▾",151,14,127,()=>OpenActs());
  restore=ButtonAt("恢复各自搭配",287,14,136,()=>RestoreLooks());
  ButtonAt("导入装扮包",431,14,125,()=>Browse());
  person=ButtonAt("",24,251,260,()=>Choose(true));
  patterns=ButtonAt("",296,251,260,()=>Choose(false));
  person.AccessibleName="选择墨灵";patterns.AccessibleName="选择装扮";
  LabelAt(worn,24,290,532,30);worn.Font=small;
  wear=ButtonAt("穿给这只",24,323,125,()=>ApplyLook(false,false),true);
  ButtonAt("全员换装",160,323,125,()=>ApplyLook(true,false));
  ButtonAt("这只脱下",296,323,125,()=>ApplyLook(false,true));
  ButtonAt("全员脱下",431,323,125,()=>ApplyLook(true,true));
  ButtonAt("试试大笑接力",24,370,183,()=>Laugh());
  toggle=ButtonAt("停用这套",218,370,164,()=>Switch());
  remove=ButtonAt("移出衣柜",392,370,164,()=>Forget());
  LabelAt(status,24,413,532,54);
  ticker.Tick+=(s,e)=>{if(Visible&&WindowState!=FormWindowState.Minimized)Invalidate(Box(22,58,536,160));};
  VisibleChanged+=(s,e)=>ticker.Enabled=Visible;
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  MouseClick+=(s,e)=>{
   if(e.Button!=MouseButtons.Left||!Box(24,60,532,155).Contains(e.Location)||(ModifierKeys&Keys.Control)==0)return;
   int j=e.X<Px(220)?1:e.X>Px(355)?2:0;
   models[j].CycleMember(ToolArt.Time+1);
  };
  MouseDoubleClick+=(s,e)=>{if((ModifierKeys&Keys.Control)==0&&Box(24,60,532,155).Contains(e.Location))Laugh();};
  AllowDrop=true;
  DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
  DragDrop+=(s,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null&&files.Length==1)Pick(Target,files[0]);else Say("请一次拖入一套装扮。",true);};
  Pick(preview?world.Team[2]:null,null);
 }
 void LabelAt(Label c,int x,int y,int w,int h){
  c.Bounds=Box(x,y,w,h);c.Font=body;c.ForeColor=mint;c.TextAlign=ContentAlignment.MiddleLeft;c.UseMnemonic=false;Controls.Add(c);
 }
 Button ButtonAt(string text,int x,int y,int width,Action click,bool primary=false){
  var b=new RoundDressButton{Bounds=Box(x,y,width,37),Font=body,Text=text,UseMnemonic=false,FlatStyle=FlatStyle.Flat,ForeColor=primary?Color.White:mint,
   Cursor=Cursors.Hand,BackColor=primary?mint:Color.White};
  b.FlatAppearance.BorderColor=primary?mint:Color.FromArgb(203,222,208);
  b.Click+=(s,e)=>{try{click();}catch(Exception ex){Say(ex.GetBaseException().Message,true);}};Controls.Add(b);return b;
 }
 void Say(string text,bool error=false){status.ForeColor=error?Color.Firebrick:mint;status.Text=text;}
 void Browse(){
  using(var pick=new OpenFileDialog{Filter="墨灵装扮包|*.moling",RestoreDirectory=true}){
   if(Directory.Exists(folder))pick.InitialDirectory=folder;
   if(pick.ShowDialog(this)==DialogResult.OK)Pick(Target,pick.FileName);
  }
 }
 void Fill(DressPattern d){
  int i=catalog.FindIndex(p=>p.id==d.id);
  if(i<0)catalog.Add(d);else catalog[i]=d;
 }
 internal void Pick(Pet p,string file){
  try{
   pending=file==null?null:DressPattern.Read(file);
   Populate(p??Target??world.Team[0],pending==null?null:pending.id);
  }catch(Exception ex){Say("导入失败 · "+ex.GetBaseException().Message,true);}
 }
 void Populate(Pet p,string id){
   catalog.Clear();petIndex=Math.Max(0,Array.IndexOf(world.Team,p));
   foreach(var sample in world.DressSamples())Fill(sample);
   var book=world.Wardrobe;
   foreach(var d in book.items.Values)Fill(d);
   if(pending!=null)Fill(pending);
   if(id==null)id=book.Assigned(p);
   packIndex=Math.Max(0,catalog.FindIndex(d=>d.id==id));
  RefreshChoice();
 }
 string ShiftHint(DressPattern d){
  return (demo?"试玩 · ":"")+(d.Kind==CelKind.Free?"随活动自主变形。":"选定造型平时保持不变。")+"双击捧腹大笑，Ctrl + 单击变形 30 秒。";
 }
 void RefreshChoice(){
  var d=Selected;var book=world.Wardrobe;
  if(acts!=null)acts.Visible=Target.inEnsemble&&!Target.recycled;
  person.Text=Target.Label+"   "+Target.Trait+"    ▾";
  patterns.Enabled=d!=null;
  patterns.Text=d==null?"暂无装扮":d.name+"    ▾";
  var owned=d!=null&&book.items.ContainsKey(d.id)&&pending!=d;
  bool off=owned&&book.disabled.Contains(d.id);
  toggle.Enabled=remove.Enabled=owned;wear.Enabled=d!=null;restore.Enabled=book.uniform!=null;
  toggle.Text=off?"启用这套":"停用这套";
  string id=book.Assigned(Target);
  int coat=Target.mind.coat;
  string baseName=coat>0&&coat<=12?Loot.Names[coat-1]:"原装";
  worn.Text=(book.uniform==null?"各自搭配":book.individual.Contains(DressBook.Key(Target))?"单独搭配":"全员模式")+"   ·   "+(id!=null&&book.items.ContainsKey(id)?book.items[id].name+(book.disabled.Contains(id)?"（已停用）":""):baseName)+"      /      "+
   (d==null?"请导入 .moling 文件":(d==pending?"导入预览":!owned?"样衣":off?"已停用":"已入柜")+" · "+(d.Kind!=CelKind.None?"捧腹大笑":d.action=="point"?"指向光标":d.action=="heart"?"比心":d.action=="leap"?"弹跳大笑":"摇摆大笑"));
  foreach(var m in models)m.laughAt=-50;
  models[0].coat=coat;models[0].ink=Costume.Tone(coat);
  models[0].index=Target.index;models[0].dress=d;models[0].scribe=Target.scribe;
  models[1].dress=models[2].dress=null;
  if(d!=null&&d.Kind==CelKind.Free){
   models[1].index=Target.index+1;models[2].index=Target.index+3;
   models[1].dress=models[2].dress=d;
  }
  else if(demo&&d!=null&&d.FullBody){
   int j=1;
   foreach(var other in catalog.Where(v=>v.FullBody&&v!=d).Take(2))models[j++].dress=other;
  }
  Say(d!=null&&d.Kind!=CelKind.None?ShiftHint(d):demo?"独立试玩 · 这里的换装和导入只在本窗口生效。":d==null?"可将装扮包直接拖入这里。":"点「穿给这只」或「全员换装」应用到桌面。双击穿好装扮的墨灵试试大笑接力。");
  Invalidate();
 }
 void OpenActs(){
  var list=new ContextMenuStrip{Font=body,ForeColor=dark,BackColor=BackColor,ShowImageMargin=false};
  world.FillActMenu(list.Items,Target);
  foreach(ToolStripItem item in list.Items)item.Padding=new Padding(Px(10),Px(4),Px(10),Px(4));
  list.Closed+=(s,e)=>{if(IsDisposed||!IsHandleCreated)list.Dispose();else BeginInvoke((Action)(()=>list.Dispose()));};
  list.Show(acts,new Point(0,acts.Height));
 }
 void ApplyLook(bool all,bool clear){
  var d=Selected;if(!clear&&d==null){Say("请先选一套装扮。",true);return;}
  var b=world.Wardrobe.Copy();var pet=Target;if(pet==null)return;
  if(!clear){
   if(d==pending&&b.items.ContainsKey(d.id)&&MessageBox.Show(this,"同一编号的装扮已存在。替换后，所有穿着它的墨灵都会换成新版。","替换装扮",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
   b.Install(d);
  }
  if(all)b.Group(clear?"":d.id);else b.Wear(pet,clear?null:d.id);
  world.CommitDress(b);pending=null;Populate(pet,d==null?null:d.id);
  foreach(var model in models)model.dress=clear?null:all||model==models[0]?d:null;
  if(!clear&&d.Kind!=CelKind.None){Say((all?"全员":pet.Nick)+"已换装。"+ShiftHint(d));return;}
  Say((demo?"试玩 · ":"")+(all?"全体墨灵":pet.Nick)+(clear?"已脱下装扮。":"穿上了「"+d.name+"」。双击试试看！")+(all?"  可点「恢复各自搭配」切回个人装扮。":""));
 }
 internal void SyncBook(){
  string id=world.Wardrobe.Assigned(Target);
  Populate(Target,pending==null?id:pending.id);
  if(pending==null&&id==null)models[0].dress=null;
 }
 void RestoreLooks(){
  var b=world.Wardrobe.Copy();b.Group(null);world.CommitDress(b);
  pending=null;Populate(Target,b.Assigned(Target));
  models[0].dress=Target.dress;
  Say("已恢复每只墨灵单独选择的装扮。");
 }
 void Switch(){
  var d=Selected;if(d==null)return;
  var b=world.Wardrobe.Copy();bool resumed=b.disabled.Remove(d.id);
  if(!resumed)b.disabled.Add(d.id);
  world.CommitDress(b);RefreshChoice();
  Say(resumed?"已恢复之前的穿戴分配。":"已停用，原来的穿戴分配会保留。上方仍可试穿。");
 }
 void Forget(){
  var d=Selected;if(d==null)return;
  if(MessageBox.Show(this,"从衣柜移除这套装扮并恢复所有穿戴者？源文件将保留。","移出衣柜",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
  var b=world.Wardrobe.Copy();b.Remove(d.id);world.CommitDress(b);pending=null;Populate(Target,null);
  Say("已移除。样衣仍可通过本地装扮包重新试穿。");
 }
 void Laugh(){
  double now=ToolArt.Time+1;
  for(int i=0;i<models.Length;i++)models[i].laughAt=now+.38*i;
  Say("试衣间里的三只正在接力大笑。桌面上的墨灵不会被打扰。");
 }
 void Caption(Graphics g,string text,Font face,Color color,int x,int y,int w,int h){
  TextRenderer.DrawText(g,text,face,Box(x,y,w,h),color,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;
  Caption(g,demo?"墨灵试衣间 · 试玩":"墨灵试衣间",heading,dark,24,12,255,39);
  Caption(g,"选择墨灵",small,dark,24,223,160,28);Caption(g,"预览装扮",small,dark,296,223,180,28);
  var state=g.Save();g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=new GraphicsPath()){
   path.AddArc(24,60,36,36,180,90);path.AddArc(520,60,36,36,270,90);path.AddArc(520,179,36,36,0,90);path.AddArc(24,179,36,36,90,90);path.CloseFigure();
   g.SetClip(path,CombineMode.Intersect);
   using(var sky=new LinearGradientBrush(new Rectangle(24,60,532,155),Color.FromArgb(173,228,217),Color.FromArgb(253,248,206),90f))g.FillPath(sky,path);
   g.FillEllipse(Brushes.LemonChiffon,458,70,61,61);
   using(var hill=new SolidBrush(Color.FromArgb(149,207,170)))g.FillEllipse(hill,215,128,460,150);
   using(var grass=new SolidBrush(Color.FromArgb(187,223,164)))g.FillEllipse(grass,-95,143,710,170);
   using(var patch=new SolidBrush(Color.FromArgb(214,233,169)))g.FillEllipse(patch,-20,169,723,115);
   for(int j=0;j<10;j++){
    int x=38+(j*151)%500,y=179+(j*19)%34;
    for(int i=0;i<5;i++)g.FillEllipse(Brushes.FloralWhite,x-2+(float)Math.Sin(i*1.257)*3,y-2+(float)Math.Cos(i*1.257)*3,4,4);
    g.FillEllipse(Brushes.Orange,x-1.6f,y-1.6f,3.2f,3.2f);
   }
   double t=ToolArt.Time+1;
   for(int j=0;j<3;j++){
    var m=models[j];var snap=g.Save();
    g.TranslateTransform(j==0?290:j==1?151:419,j==0?146:154);
    g.ScaleTransform(j==0?2.73f:1.8f,j==0?2.73f:1.8f);
    m.mood=Mood.开心;m.lookX=j==0?(float)Math.Sin(t*2):j==1?1.65f:-1.65f;m.pace=j==0?.4:0;
    if(m.FullLook){
     var mouse=PointToClient(Cursor.Position);
     if(ClientRectangle.Contains(mouse)){
      float dx=mouse.X/zoom-(j==0?290:j==1?151:419),dy=mouse.Y/zoom-133;
      float norm=2.6f/(float)Math.Max(34,Math.Sqrt(dx*dx+dy*dy));
      m.lookX=dx*norm;m.lookY=dy*norm;
     }else m.lookY=0;
    }else m.lookY=0;
    m.UpdateMember(t,true);m.Draw(g,t);g.Restore(snap);
   }
  }
  g.Restore(state);
 }
 protected override void Dispose(bool disposing){
  if(disposing&&ticker!=null){ticker.Dispose();foreach(var m in models)m.win.Dispose();heading.Dispose();small.Dispose();body.Dispose();}
  base.Dispose(disposing);
 }
}
