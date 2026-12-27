using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;

public sealed class Episode {
 internal Episode Copy(){var c=(Episode)MemberwiseClone();c.film=film.ToList();return c;}
 public Fact fact;
 public int pen,width,height;
 public string journal,myth;
 public int[] town;
 public List<int[]> film=new List<int[]>();
 public override string ToString(){return "#"+fact.id+"   "+fact.kind+"   "+TimeSpan.FromSeconds(fact.time).ToString(@"hh\:mm\:ss");}
}
public partial class Society { public List<Episode> museum=new List<Episode>(); }
public partial class Mind {
 public List<Fact> highlights=new List<Fact>();
 public int childhood,regrets;
}
partial class World {
 readonly Queue<int[]> trail=new Queue<int[]>();
 double nextFrame,comingOfAge;
 Archive archive;
 void Frame(){
  if(pets.Length>100||paused)return;
  if(city.now>=comingOfAge){
   comingOfAge=city.now+60;
   foreach(var p in pets)if(p.birth>0&&!p.Little&&p.mind.childhood==1){
    p.mind.childhood=2;Note(p,null,"成年","长成了大墨灵，告别了幼年",0,22,0,true);
   }
  }
  if(city.now<nextFrame)return;nextFrame=city.now+.5;
  var data=Locations();trail.Enqueue(data);if(trail.Count>11)trail.Dequeue();
  for(int i=city.museum.Count-1;i>=0;i--){
   var ep=city.museum[i];if(city.now-ep.fact.time>5)break;
   if(ep.film.Count<22)ep.film.Add(data);
  }
 }
 int[] Locations(){
  var frame=new int[pets.Length*2];
  foreach(var p in pets){
   bool missing=p.recycled||p.playing||p.held;
   frame[2*p.index]=missing?-1:p.point.X;frame[2*p.index+1]=missing?-1:p.point.Y;
  }
  return frame;
 }
 void SaveHighlight(Pet p,Fact f){
  var m=p.mind;var life=m.highlights;
  if(f.kind=="拒绝"||f.kind=="流会"||f.kind=="失传")m.regrets++;
  if(life.Count>=36){
   int i=life.FindIndex(1,x=>x.kind!="出生"&&x.kind!="结伴"&&x.kind!="成年"&&x.kind!="改良");
   life.RemoveAt(i<0?1:i);
  }
  life.Add(f);
 }
 void Preserve(Fact f){
  if(pets.Length>100)return;
  var a=pets[f.who];
  SaveHighlight(a,f);
  if(f.other>=0&&f.other!=f.who)SaveHighlight(pets[f.other],f);
  if(f.kind=="出生"&&a.parentB>=0)SaveHighlight(pets[a.parentB],f);
  string name=a.Nick,shore=Shore(a.mind.clan);
  string pen,legend;
  switch(f.kind){
   case "摸头":pen="白箭向"+name+"低下头，似乎在表示亲近。";legend="据说，"+name+"曾摸到天外来客的指尖。";break;
   case "抛起":pen=name+"离地而起，落地尚能弹跳。";legend="那天，"+shore+"的风把"+name+"送到了云上。";break;
   case "来信":case "回应":pen="众人请"+name+"作证，屏幕之外也许有人。";legend="古老的"+shore+"曾把一封信递过天幕。";break;
   case "出生":pen=shore+"添了一滴新墨，唤作"+name+"。";legend="每当夜里灯火摇晃，老人就讲起"+name+"诞生的那一晚。";break;
   case "结伴":pen=name+"与"+pets[f.other].Nick+"成了一家。";legend="人们说，这两滴墨曾隔着整条河也能认出彼此。";break;
   case "落成":case "扩建":case "修复":pen=name+"在工地收了最后一件工具。"+f.text+"。";legend=shore+"流传着匠人"+name+"用一滴墨造起整条街的故事。";break;
   case "拒绝":case "流会":case "暂停互助":pen=shore+"这一天没能如愿。"+name+f.text+"。";legend="后来，"+shore+"的孩子都听过那次沉默的集会。";break;
   case "改良":case "拜师":case "失传":pen="技艺簿又添一笔。"+name+f.text+"。";legend="相传"+name+"能听懂墨水的低语，便签纸上至今留着线索。";break;
   case "分享":case "援助":case "交易":pen=name+"往来奔走，两岸仓簿又多了一笔。";legend=shore+"把那趟路叫作「一粒种子的远行」。";break;
   default:pen="记于"+shore+"。"+name+f.text+"。";legend="后来的孩子把「"+f.kind+"」编成童谣，第一句就唱到"+name+"。";break;
  }
  var room=Area;
  var ep=new Episode{fact=f,pen=historian,journal=pen,myth=legend,width=room.Width,height=room.Height,
   town=city.town.Where(b=>b.Open()).SelectMany(b=>new[]{b.kind,b.x,b.y}).ToArray(),
   film=trail.ToList()};
  ep.film.Add(Locations());city.museum.Add(ep);
  if(city.museum.Count>96)city.museum.RemoveAt(0);
  if(Has(7))Place(7).visits++;
 }
 string Biography(Pet p){
  var sb=new StringBuilder();var m=p.mind;
  sb.AppendLine(p.Label+"    "+Shore(m.clan)+"    "+p.Trait+"    "+(p.King?"巡视领地":m.trade<0?"自由居民":posts[m.trade]));
  sb.AppendLine(p.birth>0?new DateTime(p.birth,DateTimeKind.Utc).ToLocalTime().ToString("yyyy 年 M 月 d 日")+" 出生    "+(p.Little?"成长 "+(int)(100*p.Growth(DateTime.UtcNow.Ticks))+"%":"已经成年"):"初代居民    出生日期未记载");
  if(p.parentA>=0)sb.AppendLine("双亲    "+pets[p.parentA].Label+" 与 "+pets[p.parentB].Label);
  sb.AppendLine("伴侣    "+(p.mate<0?"尚未结伴":pets[p.mate].Label));
  var children=pets.Where(c=>c.parentA==p.index||c.parentB==p.index).ToArray();
  sb.AppendLine("孩子    "+(children.Length==0?"暂无":string.Join("、",children.Select(c=>c.Nick))));
  var close=m.ties.Where(r=>r.like>5).OrderByDescending(r=>r.like).Take(6);
  sb.AppendLine("亲近    "+string.Join("、",close.Select(r=>pets[r.id].Nick)));
  sb.AppendLine("成就    收成 "+p.harvest+" 次    参与营造 "+m.projects+" 次    改良 "+m.ideas+" 次    帮助伙伴 "+m.helps+" 次");
  sb.AppendLine("遗憾    经历过 "+m.regrets+" 次拒绝、流会或技艺失传"+(m.grievance>=0?"，仍介意与"+pets[m.grievance].Nick+"的分歧。":"。"));
  sb.AppendLine("\r\n生平摘记    /    世界累计时间");
  foreach(var f in m.highlights.AsEnumerable().Reverse())sb.AppendLine("#"+f.id+"    "+TimeSpan.FromSeconds(f.time).ToString(@"d\.hh\:mm\:ss")+"    "+pets[f.who].Nick+" "+f.text);
  return sb.ToString();
 }
 void Museum(Pet p,int id=0){
  if(archive==null||archive.IsDisposed)archive=new Archive(this);
  archive.Open(p,id);archive.Show();archive.BringToFront();
 }
 sealed class Archive:Form {
  readonly World w;
  readonly ListBox list=new ListBox();
  readonly ComboBox choose=new ComboBox();
  readonly TrackBar seek=new TrackBar();
  readonly Timer pulse=new Timer{Interval=125};
  readonly Button mode=new Button(),play=new Button();
  readonly Dictionary<Rectangle,Pet> nodes=new Dictionary<Rectangle,Pet>();
  bool tree,auto;
  Pet owner;
  Episode entry;
  static readonly Color ink=Color.FromArgb(31,61,62),jade=Color.FromArgb(32,122,107),paper=Color.FromArgb(249,249,239),violet=Color.FromArgb(116,80,146);
  public Archive(World world){
   w=world;Icon=Program.Badge;Text="墨灵博物馆    /    家谱与文明史";
   DoubleBuffered=true;StartPosition=FormStartPosition.CenterScreen;BackColor=paper;Font=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel);
   ClientSize=new Size(940,615);MinimumSize=new Size(800,580);
   choose.DropDownStyle=ComboBoxStyle.DropDownList;
   choose.SetBounds(18,60,212,32);list.SetBounds(18,107,212,477);list.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom;
   list.BorderStyle=BorderStyle.None;list.BackColor=Color.FromArgb(232,241,226);list.ForeColor=ink;list.IntegralHeight=false;
   seek.SetBounds(359,559,559,40);seek.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;seek.TickStyle=TickStyle.None;
   play.SetBounds(253,559,97,32);play.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;play.Text="回放";
   mode.SetBounds(750,16,166,35);mode.Anchor=AnchorStyles.Right|AnchorStyles.Top;
   foreach(var b in new[]{play,mode}){b.BackColor=jade;b.ForeColor=Color.White;b.FlatStyle=FlatStyle.Flat;}
   Controls.AddRange(new Control[]{choose,list,seek,play,mode});
   choose.SelectedIndexChanged+=(s,e)=>{if(choose.SelectedIndex>=0){bool was=tree;owner=w.pets[choose.SelectedIndex];Fill(0);Switch(was||entry==null);}};
   list.SelectedIndexChanged+=(s,e)=>{
    entry=list.SelectedItem as Episode;auto=false;play.Text="回放";
    seek.Maximum=entry==null?0:entry.film.Count-1;seek.Value=seek.Maximum;
    if(entry!=null)Switch(false);Invalidate();
   };
   seek.ValueChanged+=(s,e)=>Invalidate();
   mode.Click+=(s,e)=>Switch(!tree);
   play.Click+=(s,e)=>{auto=!auto;if(auto&&seek.Value==seek.Maximum)seek.Value=0;play.Text=auto?"暂停":"回放";};
   ResizeRedraw=true;
   pulse.Tick+=(s,e)=>{
    if(!auto||tree)return;
    if(seek.Value<seek.Maximum)seek.Value++;else{auto=false;play.Text="回放";}
   };pulse.Start();
  }
  public void VerifyControls(){
   mode.PerformClick();Verify(tree,"family graph mode");mode.PerformClick();Verify(!tree,"back to archive");
   play.PerformClick();Verify(auto&&seek.Value==0,"replay start");play.PerformClick();Verify(!auto,"replay pause");
   seek.Value=seek.Maximum/2;Refresh();
  }
  void Switch(bool family){
   tree=family;play.Visible=seek.Visible=!tree&&entry!=null;
   mode.Text=tree?"查看文明史":"查看家谱与友人";Invalidate();
  }
  protected override void Dispose(bool disposing){if(disposing)pulse.Dispose();base.Dispose(disposing);}
  public void Open(Pet p,int id){
   while(choose.Items.Count<w.pets.Length)choose.Items.Add(w.pets[choose.Items.Count].Label);
   owner=p;choose.SelectedIndex=p.index;Fill(id);Switch(entry==null);
  }
  void Fill(int id){
   list.BeginUpdate();list.Items.Clear();entry=null;
   foreach(var ev in w.city.museum.AsEnumerable().Reverse())list.Items.Add(ev);
   int ix=list.Items.Cast<Episode>().ToList().FindIndex(ep=>id!=0?ep.fact.id==id:ep.fact.who==owner.index||ep.fact.other==owner.index);
   if(list.Items.Count>0)list.SelectedIndex=Math.Max(0,ix);
   list.EndUpdate();Switch(tree);
  }
  void TextAt(Graphics g,string text,int x,int y,int size,Color c,bool bold=false){
   using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
   using(var brush=new SolidBrush(c))g.DrawString(text,f,brush,x,y);
  }
  void Node(Graphics g,Pet p,int x,int y,string label){
   var r=new Rectangle(x-46,y-23,92,51);nodes[r]=p;
   using(var line=new Pen(Color.FromArgb(181,201,182),2))g.DrawLine(line,center,new Point(x,y));
   var color=p.mind.clan==0?violet:jade;
   g.FillRectangle(Brushes.White,r);TextAt(g,label,x-21,y-20,12,color);TextAt(g,p.Nick,x-18,y-3,16,ink,true);
  }
  Point center;
  void Kin(Graphics g){
   int left=250,width=ClientSize.Width-left-25;
   center=new Point(left+width/2,302);
   var p=owner;
   TextAt(g,p.Label+"  ·  点选名字可以换人",left,75,16,jade,true);
   if(p.parentA>=0){Node(g,w.pets[p.parentA],center.X-65,154,"双亲");Node(g,w.pets[p.parentB],center.X+65,154,"双亲");}
   else TextAt(g,"初代居民",center.X-35,148,15,violet);
   if(p.mate>=0)Node(g,w.pets[p.mate],center.X+124,302,"伴侣");
   int i=0;foreach(var c in w.pets.Where(q=>q.parentA==p.index||q.parentB==p.index).Take(5))Node(g,c,left+55+i++*(width-100)/4,462,"孩子");
   int j=0;foreach(var tie in p.mind.ties.Where(t=>t.id!=p.mate&&t.like>0).OrderByDescending(t=>t.like).Take(3))Node(g,w.pets[tie.id],left+56,229+j++*65,"友人");
   Node(g,p,center.X,center.Y,"本人");
   TextAt(g,"完整亲属名单与个人经历可在观察册的「生平」页查看。",left,510,13,ink);
  }
  protected override void OnMouseClick(MouseEventArgs e){
   foreach(var kv in nodes.ToArray())if(kv.Key.Contains(e.Location)){choose.SelectedIndex=kv.Value.index;Switch(true);break;}
  }
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Render(e.Graphics);}
  public void Render(Graphics g){
   nodes.Clear();g.SmoothingMode=SmoothingMode.AntiAlias;
   TextAt(g,"墨灵博物馆",16,15,23,ink,true);
   TextAt(g,tree?"家谱    /    朋友和亲人":"三种记述    /    "+w.city.museum.Count+" 件馆藏",252,18,19,jade,true);
   if(tree&&owner!=null){Kin(g);return;}
   if(entry==null){TextAt(g,"还没有入藏的事件。",255,117,15,ink);return;}
   var f=entry.fact;
   string[] lines={w.pets[f.who].Nick+" "+f.text,w.pets[entry.pen].Nick+"记  ·  "+entry.journal,entry.myth};
   for(int i=0;i<3;i++){
    TextAt(g,new[]{"事实","史官","传说"}[i],253,73+45*i,15,i==1?violet:jade,true);
    using(var font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel))
    using(var brush=new SolidBrush(ink))g.DrawString(lines[i],font,brush,new RectangleF(309,73+45*i,ClientSize.Width-332,44));
   }
   int wMap=ClientSize.Width-288,h=ClientSize.Height-313;
   double z=Math.Min(wMap/(double)entry.width,h/(double)entry.height);
   int x=258+(int)(wMap-z*entry.width)/2,y=219+(int)(h-z*entry.height)/2;
   using(var fill=new SolidBrush(Color.FromArgb(217,235,205)))g.FillRectangle(fill,x,y,(int)(entry.width*z),(int)(entry.height*z));
   for(int i=0;i<entry.town.Length;i+=3)Facade(g,entry.town[i],x+(int)(entry.town[i+1]*z),y+(int)(entry.town[i+2]*z),(float)(76*z));
   var frame=entry.film[seek.Value];
   for(int i=0;i<frame.Length/2;i++){
    if(frame[i*2]<0)continue;
    int px=x+(int)(frame[i*2]*z),py=y+(int)(frame[i*2+1]*z);
    if(i==f.who||i==f.other){
     g.FillEllipse(i==f.who?Brushes.Gold:Brushes.Plum,px-12,py-11,24,22);TextAt(g,w.pets[i].Nick,px-12,py+10,12,ink,true);
    }
    g.FillEllipse(Brushes.Black,px-8,py-7,16,14);g.FillEllipse(Brushes.White,px-4,py-3,2,5);g.FillEllipse(Brushes.White,px+2,py-3,2,5);
   }
   TextAt(g,"事发前后的位置记录    金圈为当事者，紫圈为同伴",256,ClientSize.Height-89,13,jade);
  }
 }
 static void ArchiveCheck(){
  var w=NewStory(12);
  try{
   for(int i=0;i<690;i++)w.StoryStep(.04,absent);
   var a=w.pets[2];w.Pat(a,29);int id=w.city.serial;
   for(int i=0;i<160;i++)w.StoryStep(.04,absent);
   var ep=w.city.museum.Find(s=>s.fact.id==id);
   Verify(ep!=null&&ep.film.Count>=18&&ep.journal!=ep.myth&&w.Biography(a).Contains("摸了摸"),"three versions with film");
   using(var view=new Archive(w))using(var pic=new Bitmap(view.Width,view.Height))using(var g=Graphics.FromImage(pic)){
    view.Open(a,id);view.Show();Application.DoEvents();view.VerifyControls();view.DrawToBitmap(pic,new Rectangle(Point.Empty,pic.Size));view.Close();pic.Save("work/Museum.png");
   }
  }finally{w.ExitThreadCore();}
 }
}
