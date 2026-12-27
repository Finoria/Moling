using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;

partial class World {
 double storySecond;
 static readonly Point absent=new Point(-500,-500);
 static World NewStory(int n){
  var w=new World(true,n);w.sandbox=true;w.homes.Clear();w.apps.Clear();
  w.homes.Add(new Site{home=true,id="violet",pos=new Point(116,164)});
  w.homes.Add(new Site{home=true,id="jade",pos=new Point(697,359)});
  w.apps.Add(new Site{id="star",pos=new Point(427,275)});
  w.land=new Meadow(814,546);
  var soil=w.land;
  foreach(var pt in new[]{new Point(135,388),new Point(204,397),new Point(269,395),new Point(184,428)})soil.Stamp(pt,63,(byte)(pt.X<160?3:pt.X<240?5:6));
  foreach(var pt in new[]{new Point(487,124),new Point(553,111),new Point(605,138),new Point(662,125),new Point(722,113)})soil.Stamp(pt,64,1);
  w.Rebuild();
  w.city.grow[3]=34;w.city.grow[5]=27;w.city.grow[6]=44;
  w.city.bottles["violet"]=w.city.bottles["jade"]=1;
  w.city.stores[0].food=new[]{5,0};w.city.stores[1].food=new[]{0,5};
  w.nextParty=42;w.city.marketAt=11;
  foreach(var p in w.pets){
   int k=p.mind.clan;
   p.homeId=w.homes[k].id;
   p.point=new Point(62+(p.index*223)%683,72+(p.index*137)%387);
   p.px=p.point.X;p.py=p.point.Y;p.placed=true;p.mode=1;p.ink=Pet.Colors[0];
   p.mind.hunger=16+(p.index*7)%34;
   p.fatigue=p.index*11%54;
   p.alone=(p.index*17)%90;
   p.mind.bored=44+p.index*13%43;
  }
  w.pets[1].mind.hunger=68;
  return w;
 }
 void StoryStep(double dt,Point mouse){
  double t=storySecond+=dt;
  Nearby(t);Minds(t,dt,mouse!=absent,mouse);
  LifeStep(t,dt,false,mouse);
  Gather(t,dt);RoomsTick(t,dt);Social(t,dt);Families(t,dt);
  foreach(var p in pets)if(!indoors.Contains(p)){
   if(pets.Length<=100||((int)(25*t)+p.index)%4==0){React(p,t,pets.Length>100?4*dt:dt,mouse,false,mouse!=absent);Immerse(p,dt);}
  }
 }
 public static void StoryMode(){
  var w=NewStory(12);
  try{using(var view=new Daybook(w))Application.Run(view);}
  finally{w.ExitThreadCore();}
 }
 sealed class Daybook:Form {
  const int W=1160,H=696;
  World w;
  public Pet chosen;
  Timer tick=new Timer{Interval=30};
  Stopwatch elapsed=Stopwatch.StartNew();
  int speed=1;
  readonly int[] rates={1,4,12};
  double debt;
  Point pointer=absent;
  readonly Bitmap grass=new Bitmap(814,546);
  readonly Pet[] houses={new Pet(),new Pet()};
  readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
  readonly Color ink=Color.FromArgb(32,65,63),jade=Color.FromArgb(32,124,107),muted=Color.FromArgb(88,114,106),cream=Color.FromArgb(249,250,241);
  readonly Color[] shore={Color.FromArgb(115,81,153),Color.FromArgb(21,126,117)};
  readonly List<Fact> rows=new List<Fact>();
  string toast="";
  DateTime toastUntil;
  public Daybook(World world){
   w=world;chosen=w.pets[1];DoubleBuffered=true;KeyPreview=true;Icon=Program.Badge;
   Text="墨灵  ·  两岸手记     独立社会沙盘";
   StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(220,231,213);
   var a=Screen.PrimaryScreen.WorkingArea;
   float z=Math.Min(1.3f,Math.Min((a.Width-60f)/W,(a.Height-80f)/H));
   ClientSize=new Size((int)(W*z),(int)(H*z));MinimumSize=new Size(700,460);
   Garden();
   tick.Tick+=(s,e)=>{
    double dt=Math.Min(.14,elapsed.Elapsed.TotalSeconds);elapsed.Restart();
    if(WindowState==FormWindowState.Minimized)return;
    if(!w.paused){
     debt+=dt*rates[speed];
     while(debt>=.04){w.StoryStep(.04,pointer);debt-=.04;}
    }
    Invalidate();
   };
   Shown+=(s,e)=>{elapsed.Restart();tick.Start();};
  }
  protected override void Dispose(bool disposing){
   if(disposing){
    tick.Dispose();grass.Dispose();foreach(var b in houses)b.win.Dispose();
    foreach(var font in fonts.Values)font.Dispose();fonts.Clear();
   }
   base.Dispose(disposing);
  }
  static Color RGB(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
  void Garden(){
   using(var g=Graphics.FromImage(grass)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var wash=new LinearGradientBrush(new Point(0,0),new Point(814,546),RGB(0xe3efc8),RGB(0xb5dba2)))g.FillRectangle(wash,0,0,814,546);
    using(var path=new GraphicsPath()){
     path.AddBezier(100,162,242,151,298,302,423,277);
     path.AddBezier(423,277,520,260,575,390,703,360);path.StartFigure();
     path.AddBezier(431,278,483,259,498,185,614,137);path.StartFigure();
     path.AddBezier(378,278,325,296,351,387,231,410);
     using(var p=new Pen(Color.FromArgb(95,246,232,181),43))g.DrawPath(p,path);
     using(var p=new Pen(Color.FromArgb(130,255,235,188),29))g.DrawPath(p,path);
    }
    var rng=new Random(75);
    for(int j=0;j<760;j++){
     int x=rng.Next(814),y=rng.Next(546);
     if(j%9==0)Bloom(g,x,y,.5f+(float)rng.NextDouble()*.6f);
     else{
      var c=j%3==0?Color.FromArgb(112,255,255,211):Color.FromArgb(88,100,165,95);
      Oval(g,c,x,y,5,2,-50);Oval(g,c,x+3,y,4,2,42);
     }
    }
    for(int j=0;j<67;j++){
     int x=j%2==0?rng.Next(814):j%3==0?0:814,y=j%2==1?rng.Next(546):j%4==0?0:546;
     Oval(g,Color.FromArgb(94,95,157,96),x,y+7,60,35);
     Oval(g,RGB(0x9bcd89),x,y,60,31);Oval(g,RGB(0xb1db8a),x-8,y-4,36,22);
    }
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    Facade(g,15,3,62,112);Facade(g,15,806,526,118);Facade(g,15,41,521,96);Facade(g,15,785,20,73);
    for(int j=0;j<9;j++){double angle=j*Math.PI*2/9;Oval(g,RGB(0xe6c88c),427+29*(float)Math.Cos(angle),276+22*(float)Math.Sin(angle),13,9);}
    PointF[] star=new PointF[10];
    for(int j=0;j<10;j++){double z=j*Math.PI/5;float r=j%2==0?22:11;star[j]=new PointF(427+r*(float)Math.Sin(z),275-r*(float)Math.Cos(z));}
    using(var pen=new Pen(Color.White,6){LineJoin=LineJoin.Round})g.DrawPolygon(pen,star);
    g.FillPolygon(Brushes.Gold,star);
   }
  }
  public void BakeLandscape(System.IO.Stream stream){
   using(var map=new Bitmap(814,546)){
    using(var g=Graphics.FromImage(map)){
     g.DrawImageUnscaled(grass,0,0);
     foreach(var tile in w.terrain){
      var saved=g.Save();g.TranslateTransform(tile.point.X,tile.point.Y);
      tile.Draw(g,0);g.Restore(saved);
     }
     foreach(var home in w.homes)Facade(g,0,home.pos.X,home.pos.Y,72);
    }
    map.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
   }
  }
  float Zoom{get{return Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H);}}
  Point ClientMap(Point at){
   float z=Zoom;return new Point((int)((at.X-(ClientSize.Width-W*z)/2)/z),(int)((at.Y-(ClientSize.Height-H*z)/2)/z));
  }
  void Print(Graphics g,string text,int x,int y,int px,Color color,bool bold=false){
   int id=bold?-px:px;Font f;
   if(!fonts.TryGetValue(id,out f))fonts[id]=f=new Font("Microsoft YaHei UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
   using(var brush=new SolidBrush(color))g.DrawString(text,f,brush,x,y);
  }
  static void Box(Graphics g,int x,int y,int width,int height,int r,Color c){
   using(var shape=new GraphicsPath())using(var b=new SolidBrush(c)){
    int d=2*r;shape.AddArc(x,y,d,d,180,90);shape.AddArc(x+width-d,y,d,d,270,90);
    shape.AddArc(x+width-d,y+height-d,d,d,0,90);shape.AddArc(x,y+height-d,d,d,90,90);shape.CloseFigure();g.FillPath(b,shape);
   }
  }
  void Button(Graphics g,string s,int x,int y,int width,bool active){
   Box(g,x,y,width,36,10,active?jade:RGB(0xe5eee1));
   Print(g,s,x+(width-s.Sum(c=>c<128?8:14))/2-2,y+7,14,active?Color.White:ink,true);
  }
  void PaintMap(Graphics g){
   var state=g.Save();g.TranslateTransform(17,75);g.SetClip(new Rectangle(0,0,814,546));
   using(var edge=new GraphicsPath()){
    edge.AddArc(0,0,28,28,180,90);edge.AddArc(786,0,28,28,270,90);
    edge.AddArc(786,518,28,28,0,90);edge.AddArc(0,518,28,28,90,90);edge.CloseFigure();g.SetClip(edge,CombineMode.Intersect);
   }
   g.DrawImage(grass,0,0,814,546);
   foreach(var tile in w.terrain){
    var tileState=g.Save();g.TranslateTransform(tile.point.X,tile.point.Y);
    tile.Draw(g,w.storySecond);g.Restore(tileState);
   }
   if(w.Pumping())w.Pipe(g,w.storySecond,Offset(w.Place(1).At(),0,18),Offset(w.Place(12).At(),0,18));
   foreach(var b in w.city.town){
    var stamp=g.Save();g.TranslateTransform(b.x,b.y);w.DrawStreet(g,b,w.storySecond);g.Restore(stamp);
   }
   for(int k=0;k<2;k++){
    var at=w.homes[k].pos;var house=houses[k];house.sleepers=w.indoors.Count(p=>p.mind.clan==k);
    var s=g.Save();g.TranslateTransform(at.X,at.Y);house.Bottle(g,w.storySecond);g.Restore(s);
    var bin=w.city.stores[k];
    Box(g,at.X-85,at.Y+55,170,48,11,Color.FromArgb(239,255,254,243));
    Print(g,Shore(k)+"    果蔬 "+bin.food[0]+"    鲜鱼 "+bin.food[1],at.X-73,at.Y+60,13,shore[k],true);
    Print(g,(bin.speaker<0?"代表待选":"代表 "+w.pets[bin.speaker].Nick)+"    瓶中 "+house.sleepers+" 只",at.X-73,at.Y+80,12,muted);
   }
   if(w.underway&&w.party<3){
    var mark=g.Save();g.TranslateTransform(w.arena.X,w.arena.Y);w.scene.Props(g,w.storySecond);g.Restore(mark);
   }
   SkyWash(g);
   foreach(var resident in w.pets)if(!w.indoors.Contains(resident))w.JoinedInk(g,resident,w.storySecond,Point.Empty);
   var labels=new List<Rectangle>();
   foreach(var p in w.pets.OrderBy(p=>p.point.Y)){
    if(w.indoors.Contains(p))continue;
    var s=g.Save();g.TranslateTransform(p.point.X,p.point.Y);
    if(chosen==p){
     using(var line=new Pen(Color.White,5))g.DrawEllipse(line,-23,4,46,17);
     using(var line=new Pen(shore[p.mind.clan],2))g.DrawEllipse(line,-23,4,46,17);
    }
    p.Draw(g,w.storySecond);g.Restore(s);
   }
   foreach(var p in w.pets.OrderByDescending(a=>chosen==a)){
    if(w.indoors.Contains(p))continue;
    int x=p.point.X,y=p.point.Y;
    foreach(int off in new[]{0,-26,26,-49,49}){
     var tag=new Rectangle(x+off-21,y+19,42,19);
     if(tag.Left<0||tag.Right>814||tag.Bottom>546||labels.Any(r=>r.IntersectsWith(tag)))continue;
     if(chosen!=p&&w.pets.Any(q=>!w.indoors.Contains(q)&&tag.IntersectsWith(new Rectangle(q.point.X-15,q.point.Y-11,30,23))))continue;
     labels.Add(tag);Box(g,tag.X,tag.Y,42,19,8,chosen==p?shore[p.mind.clan]:Color.FromArgb(210,255,255,246));
     Print(g,p.Nick,tag.X+7,tag.Y,12,chosen==p?Color.White:shore[p.mind.clan],true);break;
    }
   }
   if(w.writingQuestion||w.modelUntil>w.storySecond){
    var stamp=g.Save();g.TranslateTransform(w.board.point.X,w.board.point.Y);w.DrawLetter(g,w.storySecond);g.Restore(stamp);
   }
   if(DateTime.UtcNow<toastUntil){
    int length=Math.Min(752,toast.Length*14+35);Box(g,(814-length)/2,492,length,36,14,Color.FromArgb(235,255,254,237));
    Print(g,toast,(814-length)/2+16,500,13,ink,true);
   }
   g.Restore(state);
  }
  public int season;
  readonly string[] skies={"随时钟","暮色","小雨","花风"};
  void SkyWash(Graphics g){
   double darkness=season==1?.86:season==2?.21:season==3?0:w.Dusk;
   double t=w.storySecond;
   if(darkness>.04){
    using(var veil=new SolidBrush(Color.FromArgb((int)(118*darkness),28,43,102)))g.FillRectangle(veil,0,0,814,546);
    foreach(var building in w.city.town){
     var s=g.Save();g.TranslateTransform(building.x,building.y);
     w.Glow(g,building,t,darkness);g.Restore(s);
    }
    for(int i=0;i<46;i++){
     float x=(float)(18+i*147%777+Math.Sin(t*.32+i)*10),y=(float)(23+i*137%491+Math.Cos(t*.51+i)*8);
     int alpha=(int)(darkness*116*(1+Math.Sin(t*1.5+i)));
     Oval(g,Color.FromArgb(alpha/3,255,246,147),x,y,9,9);Oval(g,Color.FromArgb(alpha,255,255,170),x,y,3,3);
    }
   }
   if(season==2){
    using(var drop=new Pen(Color.FromArgb(157,229,251,255),1.5f)){
     for(int i=0;i<97;i++){
      float y=(float)((t*289+i*131)%566-10),x=(float)((i*137+8140-t*69%814)%814);
      g.DrawLine(drop,x,y,x-2,y+9);
      if(w.land.At((int)x,(int)y)==1)g.DrawEllipse(drop,x-6,y,12,4);
     }
    }
   }else{
    for(int i=0;i<(season==3?47:12);i++){
     float x=(float)((i*183+t*22)%840-10),y=(float)((t*15+i*197+20*Math.Sin(i+t*1.2))%589-20);
     Oval(g,Color.FromArgb(211,255,225,224),x,y,7,3,40*(float)Math.Sin(t*3+i));
    }
   }
  }
  void Meter(Graphics g,string label,double value,int x,int y,int c){
   Print(g,label+"   "+(int)value,x,y,13,muted);
   Box(g,x+3,y+24,109,7,3,RGB(0xe3eadd));int len=(int)(Limit(value)*1.09);
   if(len>5)Box(g,x+3,y+24,len,7,3,RGB(c));
  }
  static string Short(string s,int len){return s.Length>len?s.Substring(0,len-1)+"…":s;}
  public void Render(Graphics g){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.Clear(cream);
   Box(g,17,17,40,38,13,jade);
   Oval(g,RGB(0xfffbed),37,36,26,21);Oval(g,jade,33,35,3,6);Oval(g,jade,41,35,3,6);
   Print(g,"墨灵  ·  两岸手记",67,15,22,ink,true);
   Print(g,"独立沙盘    "+w.pets.Length+" 只居民    "+TimeSpan.FromSeconds(w.storySecond).ToString(@"hh\:mm\:ss"),268,24,14,muted);
   Print(g,(w.city.pact?"互助约定":"两岸信任")+"   "+(int)w.city.accord,566,22,15,jade,true);
   Button(g,w.poorSeason?"恢复丰收":"模拟歉收",728,18,103,w.poorSeason);
   Button(g,w.paused?"继续":"暂停",851,18,76,w.paused);
   for(int i=0;i<3;i++)Button(g,rates[i]+"×",941+i*66,18,59,speed==i);
   Box(g,14,72,820,552,17,RGB(0xd6e4cf));
   PaintMap(g);
   var p=chosen;var m=p.mind;
   Box(g,849,75,294,192,17,RGB(0xeaf0e3));
   Print(g,p.Nick,867,89,23,ink,true);
   Print(g,Shore(m.clan)+"  /  "+p.Trait+(p.delegateMark?"  /  代表":""),941,99,13,shore[m.clan],true);
   Print(g,Short((p.activity??"刚刚醒来")+"   ·   "+p.mood,18),867,130,15,ink,true);
   Meter(g,"饥饿",Math.Max(0,m.hunger),867,160,0xe29458);Meter(g,"疲劳",p.fatigue,1000,160,0x8273b6);
   Print(g,Short(w.SelfReport(p).Split('\n')[0].Trim(),19),867,210,13,muted);
   Print(g,(m.trade<0?"自由居民":posts[m.trade])+"   ·   "+outlooks[m.outlook]+"   ·   "+m.lessons+" 次上课",867,234,12,jade,true);
   Print(g,"刚刚发生",851,284,18,ink,true);
   Print(g,w.writingQuestion?"写信给你":w.party>=0?events[w.party]+(w.underway?"中":"集合中"):"史官在记录",1030,291,13,jade,true);
   rows.Clear();
   foreach(var f in w.city.facts.AsEnumerable().Reverse().Take(6)){
    int y=322+rows.Count*50;rows.Add(f);
    string time=TimeSpan.FromSeconds(f.time).ToString(@"mm\:ss");
    Print(g,time+"   #"+f.id+"   "+(f.kind??"见闻")+(f.link>0?"    ← #"+f.link:""),859,y,12,shore[w.pets[f.who].mind.clan],true);
    Print(g,Short(w.pets[f.who].Nick+" "+f.text,20),859,y+18,13,ink);
   }
   if(rows.Count==0)Print(g,"还没有人回来报信。",859,334,14,muted);
   Button(g,"摸摸头",17,640,91,false);Button(g,"投喂一颗",117,640,102,false);Button(g,"召集舞会",229,640,105,false);
   Button(g,"请它写信",344,640,105,w.writingQuestion);Button(g,skies[season],459,640,86,season!=0);
   Button(g,"文具城 "+w.city.town.Count(b=>b.Open())+"/14",555,640,131,false);Button(g,"博物馆",696,640,135,false);
   Button(g,"两岸议事",850,640,131,false);Button(g,"因果手记",993,640,149,true);
  }
  protected override void OnPaint(PaintEventArgs e){
   float z=Zoom;var g=e.Graphics;g.TranslateTransform((ClientSize.Width-W*z)/2,(ClientSize.Height-H*z)/2);g.ScaleTransform(z,z);
   Render(g);
  }
  protected override void OnMouseMove(MouseEventArgs e){var pt=ClientMap(e.Location);pointer=new Rectangle(17,75,814,546).Contains(pt)?Offset(pt,-17,-75):absent;}
  protected override void OnMouseLeave(EventArgs e){pointer=absent;}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space)w.paused=!w.paused;}
  void Say(string s){toast=s;toastUntil=DateTime.UtcNow.AddSeconds(3.3);}
  public void ClickAt(int x,int y){
   var pt=new Point((int)((ClientSize.Width-W*Zoom)/2+x*Zoom),(int)((ClientSize.Height-H*Zoom)/2+y*Zoom));
   OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,pt.X,pt.Y,0));
  }
  protected override void OnMouseDown(MouseEventArgs e){
   var pt=ClientMap(e.Location);int x=pt.X,y=pt.Y;
   if(y>=18&&y<54){
    if(x>=728&&x<831){
     w.poorSeason=!w.poorSeason;
     Say(w.poorSeason?"歉收期间，农田和水池的产量降低，库存仍然保留。":"农田和水池的产量已恢复。");
    }
    if(x>=851&&x<927)w.paused=!w.paused;
    for(int j=0;j<3;j++)if(x>=941+66*j&&x<1000+66*j)speed=j;
   }else if(y>=640&&y<676){
    if(x>=850&&x<=1142){w.Inspect(chosen);w.tabs.SelectedIndex=x<990?4:5;}
    else if(x>=696&&x<831)w.Museum(chosen);
    else if(x>=555&&x<686){w.Inspect(chosen);w.tabs.SelectedIndex=7;}
    else if(x>=459&&x<545){season=(season+1)%4;Say("光影预览  ·  "+skies[season]+"    不改变作息");}
    else if(x>=344&&x<449){if(!w.CallQuestion(w.storySecond))Say("请等集会结束，至少三只墨灵有空时再写信。");}
    else if(x>=229&&x<334){
     if(w.paused||w.party>=0||!w.Call(3,w.storySecond,true))Say("先等大家空闲、醒来，或恢复时间。");
    }else if(x>=17&&x<219){
     if(w.indoors.Contains(chosen)||w.paused)Say("等它醒来，或让时间继续。");
     else if(x<117)w.Pat(chosen,w.storySecond);
     else if(chosen.eatEnd<=w.storySecond){
      w.ObserveReward(chosen,w.storySecond);chosen.biteFrom=new Point(12,-13);chosen.joy=w.storySecond+5;chosen.eatEnd=w.storySecond+Pet.Swallow;chosen.bites++;
      if(chosen.trialEnd>w.storySecond)chosen.paid=true;
      w.Event(chosen,"吃到了鼠标灰",0,20);
     }
    }
   }else if(y>=322&&y<622&&x>=850&&x<=1143){
    int n=(y-322)/50;if(n<rows.Count){chosen=w.pets[rows[n].who];if(e.Clicks>=2){w.FollowFact(rows[n].id);return;}}
   }else if(x>16&&x<831&&y>=75&&y<621){
    var target=Offset(pt,-17,-75);
    var lot=w.city.town.Find(b=>Distance(target,b.At())<38);
    if(lot!=null){
     Say(districts[lot.kind]+"  ·  "+(lot.Open()?benefits[lot.kind]:"施工中"));
     if(e.Clicks>=2){w.Inspect(chosen);w.tabs.SelectedIndex=7;return;}
    }
    var q=w.pets.Where(a=>!w.indoors.Contains(a)).OrderBy(a=>Distance(a.point,target)).FirstOrDefault();
    if(q!=null&&Distance(q.point,target)<42)chosen=q;
    else foreach(var home in w.homes)if(Distance(home.pos,target)<60)chosen=w.indoors.FirstOrDefault(a=>a.homeId==home.id)??chosen;
   }
   if(e.Clicks>=2&&y>=75&&y<622||x>=849&&x<=1143&&y>=75&&y<267){w.Inspect(chosen);w.tabs.SelectedIndex=0;}
   Invalidate();
  }
 }
}
