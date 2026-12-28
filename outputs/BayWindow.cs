using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using A=LittleArt;

partial class World {
 sealed partial class BayWindow:Form {
  const int W=1000,H=650;
  readonly World world;
  readonly bool demo;
  readonly Rod rod;
  readonly Random gameRng;
  readonly Timer paintTimer=new Timer{Interval=16};
  readonly Stopwatch clock=Stopwatch.StartNew();
  readonly Pet actor=new Pet{index=2,mode=1},house=new Pet{sleepers=3},model=new Pet{index=2,mode=1};
  readonly Color ink=A.C(0x173e43),jade=A.C(0x147965),mist=A.C(0xe4efe8),soft=A.C(0x5d7975),paper=A.C(0xfffcf4);
  readonly Color[] tierColors={A.C(0x277d75),A.C(0x815299),A.C(0xb16627)};
  readonly string[] tabs={"去钓鱼","鱼图鉴","收藏柜"};
  readonly Rectangle mainButton=new Rectangle(765,548,205,66);
  readonly Rectangle useButton=new Rectangle(660,527,282,46);
  readonly Rectangle fitting=new Rectangle(449,141,146,35);
  bool HasCloset{get{return page==2&&category==0&&!demo&&world.Wardrobe!=null;}}
  readonly Rectangle resetButton=new Rectangle(660,582,282,34);
  readonly Rectangle prev=new Rectangle(659,467,42,42),next=new Rectangle(901,467,42,42);
  int page,category,chosen,who,species,sky=-1;
  readonly Rectangle leftGuide=new Rectangle(33,94,37,36),rightGuide=new Rectangle(194,94,37,36);
  Pet Guide{get{return world.pets[book.guide];}}
  double t=1,then,noticeUntil;
  string notice="";
  Point pointer=absent;
  Bitmap bg;
  bool keys,held,checking,reading,info;
  readonly Rectangle how=new Rectangle(447,90,148,36),dismiss=new Rectangle(392,512,216,46);
  readonly Rectangle envelope=new Rectangle(648,111,306,202),reward=new Rectangle(389,89,376,63);
  int NewMail{
   get{
    if(rod.phase==Angling.Caught&&rod.bonus>=0)return rod.bonus;
    if(!demo&&world.sparkleEnd>world.clock.Elapsed.TotalSeconds&&world.announced>=0&&(book.unseen&(1<<world.announced))!=0)return world.announced;
    return -1;
   }
  }
  Cabinet book{get{return world.stash;}}
  bool Suspended{get{return !demo&&(world.hidden||world.paused);}}
  int Hour{get{return checking?previewHour:DateTime.Now.Hour;}}
  int previewHour=14;
  float Fit{get{return Math.Max(.01f,Math.Min(ClientSize.Width/(float)W,ClientSize.Height/(float)H));}}
  Pet Target{get{return world.pets[who];}}
  static float S(double n){return (float)Math.Sin(n);}
  static string Measure(int mm){return (mm/10.0).ToString("0.0")+" 厘米";}
  public BayWindow(World w,bool temporary,Random source=null){
   world=w;demo=temporary;gameRng=source??w.fortune;rod=new Rod(gameRng);
   Text=demo?"墨灵 · 玻璃湾  /  独立试玩，不存档":"墨灵 · 玻璃湾  /  钓鱼与收藏";
   Icon=Program.Badge;DoubleBuffered=true;KeyPreview=true;StartPosition=FormStartPosition.CenterScreen;
   AutoScaleMode=AutoScaleMode.None;MinimumSize=new Size(618,432);
   var b=Screen.PrimaryScreen.WorkingArea;double f=Math.Min(1,Math.Min((b.Width-52.0)/W,(b.Height-90.0)/H));
   ClientSize=new Size((int)(W*f),(int)(H*f));
   if(book.guide>=world.pets.Length)book.guide=0;
   if(Guide.recycled)SwitchGuide(1);
   who=book.guide;
   Resize+=(s,e)=>Invalidate();
   Shown+=(s,e)=>{then=clock.Elapsed.TotalSeconds;if(!checking)paintTimer.Start();};
   paintTimer.Tick+=(s,e)=>{
    double now=clock.Elapsed.TotalSeconds;double dt=Math.Max(0,Math.Min(.1,now-then));then=now;
    if(WindowState==FormWindowState.Minimized){paintTimer.Interval=200;return;}
    paintTimer.Interval=page==0?16:tank?24:48;Step(dt);Invalidate();
   };
   Deactivate+=(s,e)=>LetGo();
   MouseCaptureChanged+=(s,e)=>{if(!Capture&&held)LetGo();};
  }
  protected override void Dispose(bool disposing){
   if(disposing&&!IsDisposed){
    paintTimer.Dispose();if(bg!=null)bg.Dispose();if(glassBg!=null)glassBg.Dispose();
    house.win.Dispose();actor.win.Dispose();model.win.Dispose();
   }
   base.Dispose(disposing);
  }
  void LetGo(){held=keys=false;rod.Release();if(Capture)Capture=false;}
  public void Go(int n){
   LetGo();page=n;noticeUntil=0;reading=tank=info=false;
   if(page==1&&rod.phase==Angling.Caught)species=rod.kind;
   if(page==2&&book.unseen!=0){
    int k=book.latest;
    if(k<0||(book.unseen&(1<<k))==0)k=Enumerable.Range(0,24).Last(i=>(book.unseen&(1<<i))!=0);
    SelectItem(k);
   }
   Invalidate();
  }
  void SelectItem(int id){
   reading=false;chosen=id;category=Loot.Category(id);noticeUntil=0;
   if((book.unseen&(1<<id))!=0){
    book.unseen&=~(1<<id);
    if(!demo)world.Status();
   }
  }
  void Step(double dt){
   t+=dt;
   if(demo&&!checking)book.seconds+=dt;
   if(tank&&!Suspended)pool.Advance(dt);
   if(page==0&&!Suspended&&rod.Advance(dt)){
    species=rod.kind;rod.newSpecies=book.fish[species]==0;
    rod.record=book.RecordFish(species,rod.mm);
    if(rod.newSpecies){
     world.Event(Guide,"和你一起在玻璃湾第一次钓到了"+Rod.Fish[species],0,11);
     if(book.Species()==Loot.FishCount)world.Record(Guide.Nick+"和你集齐了玻璃湾的十二种鱼，小小潜水员出发了。");
    }
    rod.bonus=demo?book.Roll(FindReason.Fishing,gameRng,Guide):world.Lucky(FindReason.Fishing,Guide);
    if(rod.bonus>=0)who=book.guide;
    else world.Save(true);
   }
  }
  void SwitchGuide(int delta){
   int total=world.pets.Length;
   for(int i=0;i<total;i++){
    book.guide=(book.guide+total+delta)%total;
    if(!Guide.recycled){who=book.guide;break;}
   }
  }
  void ChangeWho(int delta){
   for(int j=0;j<world.pets.Length;j++){
    who=(who+world.pets.Length+delta)%world.pets.Length;if(!Target.recycled)return;
   }
  }
  void Message(string text){notice=text;noticeUntil=t+2.6;}
  Point Map(Point p){
   float f=Fit;
   return new Point((int)((p.X-(ClientSize.Width-W*f)/2)/f),(int)((p.Y-(ClientSize.Height-H*f)/2)/f));
  }
  static Rectangle Tab(int n){return new Rectangle(292+n*133,15,125,42);}
  static Rectangle Filter(int n){return new Rectangle(32+n*139,141,131,35);}
  Rectangle Cell(int n){
   bool fish=page==1,large=!fish&&category!=0;
   return large?new Rectangle(29+n%3*196,189+n/3*205,185,192):
    new Rectangle(29+n%4*147,(fish?143:189)+n/4*(fish?150:136),137,fish?139:126);
  }
  int Capacity{get{return page==1||category==0?12:6;}}
  bool Water(Point at){return new Rectangle(360,231,605,220).Contains(at);}
  void ActionAt(Point pt){
   for(int i=0;i<3;i++)if(Tab(i).Contains(pt)){Go(i);return;}
   if(info){info=false;return;}
   if(page==2&&how.Contains(pt)){info=true;noticeUntil=0;return;}
   if(page==0){
    if(Suspended){Message("先在托盘继续运行并显示墨灵");return;}
    if(!rod.Active&&NewMail>=0&&reward.Contains(pt)){
     int item=NewMail;Go(2);SelectItem(item);reading=true;return;
    }
    if(!rod.Active){
     if(leftGuide.Contains(pt)||rightGuide.Contains(pt)){
      SwitchGuide(leftGuide.Contains(pt)?-1:1);return;
     }
     if(Water(pt)||mainButton.Contains(pt)){
      bool aim=Water(pt);rod.Cast(aim?pt.X:gameRng.Next(465,863),aim?pt.Y:gameRng.Next(258,403),Hour,world.weather);
      book.casts++;noticeUntil=0;
     }
    }else if(pt.Y>75)rod.Press();
    return;
   }
   if(page==1&&tankButton.Contains(pt)){
    if(book.Species()==0){Message("先钓到一条鱼，水族箱就会开放");return;}
    tank=!tank;noticeUntil=0;
    if(tank)pool.Populate(book);return;
   }
   if(tank){
    if(!tankArea.Contains(pt)||Suspended)return;
    int id=pool.Hit(pt);
    if(id>=0){species=id;tank=false;}
    else pool.Feed(pt);
    return;
   }
   if(HasCloset&&fitting.Contains(pt)){world.DressUp(Target);return;}
   if(page==2)for(int i=0;i<3;i++)if(Filter(i).Contains(pt)){SelectItem(Loot.Start(i));return;}
   for(int j=0;j<Capacity;j++)if(Cell(j).Contains(pt)){
    if(page==1){species=j;noticeUntil=0;}else SelectItem(Loot.Start(category)+j);return;
   }
   if(page==2&&envelope.Contains(pt)&&book.Has(chosen)){
    bool open=!reading;SelectItem(chosen);reading=open;return;
   }
   if(page==2&&category==0){
    if(prev.Contains(pt)){ChangeWho(-1);return;}
    if(next.Contains(pt)){ChangeWho(1);return;}
   }
   if(page==1){
    if(useButton.Contains(pt)&&book.fish[species]>0){
     book.pond=book.pond==species?-1:species;
     world.HideShoal();world.nextShoal=0;
     Message(book.pond==-1?"鱼群回到了玻璃湾":demo?"试玩只在本窗口中预览":"鱼群会去建好的宽阔水池");
     world.Save(true);
    }
    return;
   }
   try{
   if(useButton.Contains(pt)){
    if(!book.Has(chosen)){Message("可以试穿预览，获得藏品后才能使用");return;}
    if(world.Dress(chosen,Target)){
     Message(category==0?"已给"+Target.Nick+"换装":category==1?"已换好文件夹里的瓶屋":"下一竿就能用上它");
     world.Save(true);
    }else Message("这只墨灵暂时不在家");
   }else if(resetButton.Contains(pt)){
    world.ResetDress(category,Target);Message("已换回最初的样子");world.Save(true);
   }
   }catch(System.IO.IOException){Message("衣柜保存失败，原装扮已保留");}
   catch(UnauthorizedAccessException){Message("无法写入衣柜，原装扮已保留");}
  }
  protected override void OnMouseDown(MouseEventArgs e){
   if(e.Button!=MouseButtons.Left)return;
   pointer=Map(e.Location);ActionAt(pointer);
   if(page==0&&rod.down){held=true;Capture=true;}
   Invalidate();
  }
  protected override void OnMouseMove(MouseEventArgs e){
   pointer=Map(e.Location);bool over=false;
   for(int i=0;i<3;i++)over|=Tab(i).Contains(pointer)||page==2&&Filter(i).Contains(pointer);
   if(page==0)over|=mainButton.Contains(pointer)||Water(pointer)||!rod.Active&&(leftGuide.Contains(pointer)||rightGuide.Contains(pointer))||!rod.Active&&NewMail>=0&&reward.Contains(pointer)||rod.Active&&pointer.Y>=76;
   else if(tank)over|=tankButton.Contains(pointer)||tankArea.Contains(pointer);
   else{
    over|=page==1&&tankButton.Contains(pointer);
    for(int j=0;j<Capacity;j++)over|=Cell(j).Contains(pointer);
    over|=useButton.Contains(pointer)||page==2&&(book.Has(chosen)&&envelope.Contains(pointer)||resetButton.Contains(pointer)||category==0&&(prev.Contains(pointer)||next.Contains(pointer)));
   }
   if(info||page==2&&how.Contains(pointer)||HasCloset&&fitting.Contains(pointer))over=true;
   Cursor=over?Cursors.Hand:Cursors.Default;
  }
  protected override void OnMouseLeave(EventArgs e){pointer=absent;}
  protected override void OnMouseUp(MouseEventArgs e){if(e.Button==MouseButtons.Left)LetGo();}
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Escape){
    if(info)info=false;else if(tank)tank=false;else Close();return;
   }
   if(e.KeyValue>=49&&e.KeyValue<=51){Go(e.KeyValue-49);return;}
   if(e.KeyCode==Keys.Space&&!keys&&page==0){keys=true;ActionAt(new Point(mainButton.X+50,mainButton.Y+9));}
  }
  protected override void OnKeyUp(KeyEventArgs e){if(e.KeyCode==Keys.Space)LetGo();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float f=Fit;
   g.Clear(paper);g.TranslateTransform((ClientSize.Width-W*f)*.5f,(ClientSize.Height-H*f)*.5f);g.ScaleTransform(f,f);
   Render(g);
  }
  static void TextAt(Graphics g,string label,float x,float y,int size,Color color,bool bold=false){
   LabelAt(g,label,x,y,size,color,bold);
  }
  static void Center(Graphics g,string label,float x,float y,int size,Color color,bool bold=false){
   using(var font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
   using(var brush=new SolidBrush(color))
   using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
    g.DrawString(label,font,brush,new PointF(x,y),format);
  }
  void Button(Graphics g,Rectangle r,string label,bool active,bool disabled=false){
   Color bgc=disabled?A.C(0xe9eae5):active?jade:mist;
   if(!disabled&&r.Contains(pointer))bgc=active?A.C(0x105e53):A.C(0xcce9df);
   A.Box(g,bgc,r.X,r.Y,r.Width,r.Height,Math.Min(18,r.Height/2));
   Center(g,label,r.X+r.Width/2,r.Y+r.Height/2,r.Height>55?20:16,disabled?soft:active?paper:jade,true);
  }
  void Render(Graphics g){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   A.Box(g,paper,0,0,W,H,0);
   WaterArt.Fish(g,2,55,38,.75f,t,false);
   TextAt(g,"玻璃湾",94,16,26,ink,true);
   if(demo)TextAt(g,"试玩",188,26,14,soft);
   for(int i=0;i<3;i++)Button(g,Tab(i),tabs[i],page==i);
   if(book.unseen!=0)A.Dot(g,A.rose,Tab(2).Right-9,18,5.4f);
   if(demo)TextAt(g,"独立试玩   ·   退出不保存",768,25,16,soft,true);
   else{
    Center(g,book.seconds<360000?"陪伴  "+book.TimeLabel():"陪伴  "+(int)(book.seconds/3600)+" 小时",800,36,15,soft,true);
    A.Star(g,A.gold,913,36,10);TextAt(g,book.Count()+" / 24",926,25,15,ink,true);
   }
   if(page==0)Fishing(g);
   else if(tank)TankView(g);
   else Catalog(g);
   if(info)Chances(g);
   if(t<noticeUntil){
    A.Box(g,ink,307,83,386,42,21);Center(g,notice,500,104,16,A.cream,true);
   }
  }
  void Item(Graphics g,int id,float x,float y,float z,bool big){
   var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(z,z);
   int category=Loot.Category(id),local=Loot.Local(id);
   if(category==0){
    model.dress=null;model.coat=local;model.ink=Costume.Tone(local);model.lookX=big?1.6f*S(t*1.2):0;model.lookY=big?.9f*S(t):0;
    model.squish=.028*S(t*3+id);model.mood=big?Mood.开心:Mood.平静;model.Draw(g,t+id*.17);
   }else if(category==1){
    house.dwelling=local;house.sleepers=big?3:1;house.visitor=big;
    house.Bottle(g,t);
   }else{
    A.Oval(g,A.C(0xbbe7e3),0,8,41,11);
    A.Oval(g,A.C(0x93d7d9),0,8,29,6);
    WaterArt.Bob(g,local,0,3,1,t);
   }
   g.Restore(s);
  }
  void Catalog(Graphics g){
   bool fish=page==1;
   A.Box(g,A.C(0xf2f4e9),0,74,W,H-74,0);
   TextAt(g,fish?"水下居民":"玩家收藏柜",29,89,26,ink,true);
   TextAt(g,fish?book.Species()+" / 12 种    ·    钓到 "+book.fish.Sum(n=>(long)n)+" 条":book.Count()+" / 24 件    ·    选择任意一件预览",191,100,15,soft);
   if(fish)Button(g,tankButton,"我的水族箱",true,book.Species()==0);
   else Button(g,how,"怎么获得？",false);
   if(HasCloset)Button(g,fitting,"打开试衣间",true);
   if(!fish)for(int i=0;i<3;i++){
    Button(g,Filter(i),Loot.Categories[i],category==i);
    if(Enumerable.Range(Loot.Start(i),i==0?12:6).Any(k=>(book.unseen&(1<<k))!=0))A.Dot(g,A.rose,Filter(i).Right-6,145,4.5f);
   }
   for(int i=0;i<Capacity;i++){
    Rectangle r=Cell(i);int id=fish?i:Loot.Start(category)+i;
    bool selected=fish?species==i:chosen==id,owned=fish?book.fish[i]>0:book.Has(id);
    int x=r.X+r.Width/2,y=r.Y+r.Height/2;
    if(selected)A.Box(g,jade,r.Left-2,r.Top-2,r.Width+4,r.Height+4,18);
    A.Box(g,r.Contains(pointer)||selected?A.C(0xe5f6ed):paper,r.Left,r.Top,r.Width,r.Height,17);
    if(fish){
     if(owned)WaterArt.Fish(g,i,x,y-10,1.33f,t,false);
     else{
      A.Oval(g,A.C(0xd9e8df),x,y-8,62,33);
      A.Poly(g,A.C(0xd9e8df),x-24,y-8,x-42,y-23,x-42,y+6);
      Center(g,"?",x,y-9,20,soft,true);
     }
     Center(g,owned?Rod.Fish[i]:"未遇见",x,r.Bottom-24,16,owned?ink:soft,true);
     if(i==book.pond)A.Dot(g,A.sea,r.Right-13,r.Top+13,5);
    }else{
     float zoom=category==0?1.78f:category==1?.95f:2.87f;
     Item(g,id,x,y-5,zoom,false);
     Center(g,Loot.Names[id],x,r.Bottom-19,15,owned?ink:soft,true);
     if(owned){
      A.Star(g,(book.unseen&(1<<id))!=0?A.rose:A.gold,r.Left+17,r.Top+16,8);
     }else Lock(g,r.Left+16,r.Top+15);
     for(int j=0;j<=Loot.Tiers[id];j++)A.Dot(g,tierColors[Loot.Tiers[id]],r.Right-12-j*7,r.Y+16,2.7f);
    }
   }
   A.Box(g,paper,630,94,342,532,24);
   A.Box(g,fish?A.C(0xc8ebe7):A.C(0xf7e7cb),648,111,306,202,19);
   for(int i=0;i<8;i++){
    int u=670+i*43%268,v=143+i*79%151;
    if(fish)A.Rim(g,A.milk,1.5f,u,v+S(t+i)*4,3+i%5);
    else A.Star(g,A.milk,u,v,4+S(t*2+i)*2);
   }
   if(fish){
    bool owned=book.fish[species]>0;
    if(owned)WaterArt.Fish(g,species,805+9*S(t*1.2),210+5*S(t*2),3.3f,t,false);
    else Center(g,"?",801,206,56,soft,true);
    TextAt(g,owned?Rod.Fish[species]:"一条没见过的鱼",656,329,24,ink,true);
    if(owned){
     TextAt(g,"钓到 "+book.fish[species]+" 条    ·    最长 "+Measure(book.best[species]),656,378,16,jade,true);
     TextAt(g,Rod.Lore[species],656,420,14,soft);
     TextAt(g,"初遇于一起度过的第 "+(1+(book.first[species]-1)/60)+" 分钟",656,465,14,soft);
    }else{
     TextAt(g,"试试改变落点，或换个时间来。",656,381,16,soft);
     TextAt(g,species>=9?"远水区更容易遇到它。":species==3||species==7?"它喜欢右侧的水草。":"它偶尔会在浮漂附近出现。",656,418,15,soft);
    }
    Button(g,useButton,book.pond==species?"召回这群鱼":demo?"试玩放养":"放进桌面水池",true,!owned);
    Center(g,"同种最多三条，图鉴记录会保留",800,598,14,soft);
   }else{
    bool owned=book.Has(chosen);
    if(owned&&reading)ReadLetter(g);
    else{
     Item(g,chosen,801,owned?204:215,category==0?4.5f:category==1?1.56f:4.6f,true);
     if(owned)LetterTab(g,"拆开瓶中信");
    }
    TextAt(g,Loot.Names[chosen],654,327,24,ink,true);
    TextAt(g,Loot.Ranks[Loot.Tiers[chosen]],900,337,15,tierColors[Loot.Tiers[chosen]],true);
    if(owned){
     TextAt(g,Loot.Via[book.via[chosen]]+"  ·  第 "+((book.found[chosen]-1)/60+1)+" 分钟找到",654,377,15,jade,true);
     TextAt(g,category==0?"换装后，小相册也会记住这身打扮。":category==1?"打开有人居住的桌面文件夹看看。":"下次抛竿时，水面会换上它。",654,410,15,soft);
    }else{
     TextAt(g,"藏在漂流瓶里，尚未获得",654,375,16,soft,true);
     TextAt(g,"钓到鱼 2%   ·   桌面玩具 2.5%",654,406,14,soft);
     TextAt(g,"陪伴每满 3 分钟 4%   ·   不会重复",654,430,14,soft);
    }
    int worn=category==0?(Target.dress==null?Target.mind.coat:-1):category==1?book.house:book.bobber;
    if(category==0){
     Button(g,prev,"‹",false);Button(g,next,"›",false);
     string label=Target.dress==null?Target.Trait:Target.dress.name;
     Center(g,Target.Nick+"  ·  "+(label.Length>7?label.Substring(0,7)+"…":label),801,487,15,ink,true);
    }else Center(g,category==1?"所有文件夹瓶屋":"玩家钓鱼浮漂",801,488,16,ink,true);
    Button(g,useButton,!owned?"预览中":worn==Loot.Local(chosen)?"正在使用":category==0?"给它换上":category==1?"换成这种房子":"使用浮漂",true,!owned);
    Button(g,resetButton,"恢复默认",false);
   }
  }
  void Chances(Graphics g){
   A.Box(g,Color.FromArgb(128,ink),0,74,W,H-74,0);
   A.Box(g,paper,196,111,608,473,26);
   Pet.MailIcon(g,257,161,2.33f,t);
   TextAt(g,"漂流瓶从哪里来？",301,138,25,ink,true);
   TextAt(g,"每次只会找到一件还没有的收藏。",302,179,16,soft);
   int[] reasons={1,2,3,4};
   string[] titles={"陪伴满 3 分钟","钓到一条鱼","完成桌面玩具","摸头或收下墨果"};
   string[] hint={"暂停、隐藏或闲置超过 90 秒时停表","脱钩或断线没有奖励","每 45 秒最多一次机会","两种互动共享 90 秒冷却"};
   for(int i=0;i<reasons.Length;i++){
    float y=222+51*i;
    if(i%2==0)A.Box(g,mist,228,y,542,43,13);
    TextAt(g,titles[i],243,y+10,16,ink,true);
    TextAt(g,(Loot.Chance((FindReason)reasons[i])*100).ToString("0.#")+"%",402,y+10,16,jade,true);
    TextAt(g,hint[i],481,y+11,14,soft);
   }
   TextAt(g,"抽中之后，稀有、珍贵、传说每件的相对权重是 8、4、1。",241,436,16,ink,true);
   TextAt(g,demo?"这里是独立试玩，只有钓鱼有机会。请到桌面正式版保存收藏。":
    book.Count()==24?"所有漂流瓶都到家了。点亮的藏品可以反复使用。":
    "距离下次陪伴抽取还差 "+(int)Math.Ceiling(180-book.remainder)+" 秒。每次独立抽取，没有保底。",241,470,15,soft);
   Button(g,dismiss,"知道了",true);
  }
  void LetterTab(Graphics g,string caption){
   A.Box(g,envelope.Contains(pointer)?ink:jade,811,275,132,30,15);
   A.Box(g,paper,826,284,17,12,2);
   A.Line(g,jade,1.4f,826,285,834,291);A.Line(g,jade,1.4f,834,291,843,285);
   Center(g,caption,890,290,13,paper,true);
  }
  void ReadLetter(Graphics g){
   A.Box(g,A.C(0xfff4d9),648,111,306,202,19);
   for(int j=0;j<3;j++)A.Line(g,A.C(0xe8d6b8),1,668,176+37*j,932,176+37*j);
   Pet.MailIcon(g,914,145,1.82f,t);
   TextAt(g,"给屏幕那一边的你",670,132,17,jade,true);
   var text=Loot.Notes[chosen].Split('|');
   for(int i=0;i<2;i++)TextAt(g,text[i],670,186+i*37,16,ink);
   TextAt(g,"来自 "+(book.sender[chosen]??"墨灵们"),670,279,15,soft,true);
   LetterTab(g,"看看收藏");
  }
  void Lock(Graphics g,int x,int y){
   A.Rim(g,soft,1.52f,x,y-1,3.5f);A.Box(g,soft,x-5,y-1,10,8,2);A.Dot(g,paper,x,y+2,1.2f);
  }


  void Fishing(Graphics g){
   bool night=AfterDark(Hour);
   int style=night?2:Hour>=16||Hour<8?1:0;
   if(bg==null||style!=sky){
    if(bg!=null)bg.Dispose();sky=style;
    bg=new Bitmap(W,520,PixelFormat.Format32bppPArgb);
    using(var canvas=Graphics.FromImage(bg))Shore(canvas);
   }
   var scene=g.Save();g.SetClip(new Rectangle(0,74,W,437));
   g.DrawImage(bg,new Rectangle(0,0,W,520),0,0,W,520,GraphicsUnit.Pixel);
   for(int j=0;j<31;j++){
    float px=320+j*241%663+S(t*1.4+j)*7,py=248+j*71%252;
    A.Line(g,Color.FromArgb(89,A.milk),1.9f,px-7,py,px+7+j%3*9,py);
   }
   for(int i=0;i<6;i++){
    float flx=365+(float)((i*371+t*(8+i*2.63))%630),fly=265+33*i+8*S(i+t);
    var s=g.Save();g.TranslateTransform(flx,fly);float z=.6f+i%3*.21f;g.ScaleTransform(z,z);
    Color tone=Color.FromArgb(65,19,76,92);
    A.Oval(g,tone,0,0,47,16);A.Poly(g,tone,-14,0,-32,-8+S(t*5)*3,-32,9+S(t*5)*3);g.Restore(s);
   }
   if(night){
    for(int j=0;j<24;j++)A.Star(g,A.cream,33+j*401%935,82+j*79%112,1.94f+1.7f*S(t*2+j));
    for(int i=0;i<8;i++)A.Glow(g,A.gold,44+i*53%237+S(t*.8+i)*22,209+S(t*.9+i*7)*75,2.5f+S(t*3+i));
   }
   if(world.weather==1||world.weather==4){
    for(int i=0;i<72;i++){
     float fly=74+(float)((t*235+i*i*23)%430),flx=i*137%1000;
     A.Line(g,Color.FromArgb(131,A.milk),1,flx,fly,flx-4,fly+10);
    }
   }
   var state=rod.phase;
   bool pulling=state==Angling.Pull,bite=state==Angling.Bite;
   float bounce=pulling?S(t*12)*3:0;
   float rodX=pulling?297+(float)rod.effort*28:357,rodY=pulling?136+bounce:170+S(t*2)*3;
   if(state==Angling.Cast){
    float lift=(float)Math.Sin(Math.PI*Math.Min(1,rod.age/.54));rodX-=144*lift;rodY-=46*lift;
   }
   A.Curve(g,A.ink,7,226,342,282,262,rodX-41,rodY+(pulling?-29:18),rodX,rodY);
   A.Curve(g,A.C(0xbd8250),3.5f,226,342,282,262,rodX-41,rodY+(pulling?-29:18),rodX,rodY);
   A.Dot(g,A.gold,rodX,rodY,4.2f);
   double cast=state==Angling.Cast?Math.Min(1,rod.age/.54):1;
   float x=rod.x,y=rod.y+(float)rod.Dip()+1.6f*S(t*3);
   if(pulling){x+=(float)((336-rod.x)*rod.progress+S(t*4)*23);y+=(float)((366-rod.y)*rod.progress)+S(t*8)*4;}
   if(state==Angling.Cast){x=(float)(rodX+(x-rodX)*cast);y=(float)(rodY+(y-rodY)*cast-98*Math.Sin(Math.PI*cast));}
   if(!rod.Active){x=rodX+12*S(t*2);y=rodY+64;}
   A.Curve(g,Color.FromArgb(183,ink),2.75f,rodX,rodY,rodX+(x-rodX)*.15f,rodY+57,x,y-47,x,y-8);
   A.Curve(g,A.milk,1.4f,rodX,rodY,rodX+(x-rodX)*.15f,rodY+57,x,y-47,x,y-8);
   if(bite||pulling||state==Angling.Wait){
    for(int j=0;j<3;j++){
     float u=(float)((t*(pulling?1.58:.68)+j*.333)%1),r=10+u*(bite?47:33);
     using(var pen=new Pen(Color.FromArgb((int)(198*(1-u)),A.milk),1.85f))g.DrawEllipse(pen,x-r,y+5-r*.26f,r*2,r*.52f);
    }
   }
   if(pulling){
    var fish=g.Save();g.TranslateTransform(x+32,y+12);g.RotateTransform(12*S(t*14));
    WaterArt.Fish(g,rod.kind,0,0,.91f,t*3,true);
    A.Oval(g,Color.FromArgb(102,75,182,185),0,4,86,22);
    g.Restore(fish);
   }
   WaterArt.Bob(g,book.bobber,x,y,1.03f,t);
   if(bite){
    A.Dot(g,A.cream,x,y-60,24);A.Dot(g,A.rose,x,y-60,21);Center(g,"!",x,y-61,29,A.milk,true);
    A.Poly(g,A.cream,x-6,y-38,x+6,y-38,x,y-30);
   }
   if(Water(pointer)&&!rod.Active){
    using(var dash=new Pen(A.milk,2){DashStyle=DashStyle.Dot})g.DrawEllipse(dash,pointer.X-25,pointer.Y-9,50,18);
   }
   var p=g.Save();g.TranslateTransform(204,313+bounce);
   g.ScaleTransform(3.54f,3.54f);
   actor.CopyLook(Guide);actor.coat=Guide.mind.coat;actor.ink=Costume.Tone(actor.coat);actor.lookX=2;actor.lookY=bite?-1.55f:.39f;
   actor.mood=state==Angling.Caught?Mood.开心:bite?Mood.受惊:state==Angling.Miss?Mood.害羞:Mood.好奇;
   actor.hop=state==Angling.Caught&&rod.age<1?Math.Abs(6*S(rod.age*6.2)):0;
   actor.squish=pulling?.09*S(t*9):.023*S(t*3);actor.Draw(g,t);g.Restore(p);
   A.Line(g,A.C(0x7f4e35),10,228,341,261,292);A.Dot(g,A.cream,249,321,13);A.Dot(g,jade,249,321,9);A.Dot(g,A.gold,254,317,4);
   if(!rod.Active){
    A.Box(g,Color.FromArgb(238,paper),33,94,198,36,18);
    Button(g,leftGuide,"‹",false);Button(g,rightGuide,"›",false);
    Center(g,Guide.Nick+" 陪钓",131,112,15,ink,true);
   }
   if(state==Angling.Caught)CatchCard(g);
   if(!rod.Active&&NewMail>=0){
    A.Box(g,reward.Contains(pointer)?A.C(0xffdf93):A.C(0xffefbb),389,89,376,63,20);
    Pet.MailIcon(g,424,120,1.83f,t);
    Center(g,"漂流瓶里装着「"+Loot.Names[NewMail]+"」   ›",587,120,19,ink,true);
   }
   if(Suspended){
    A.Box(g,Color.FromArgb(109,ink),0,74,1000,437,0);
    A.Box(g,paper,282,259,436,69,23);Center(g,"请先在托盘继续运行并显示墨灵",500,293,21,ink,true);
   }
   g.Restore(scene);
   A.Box(g,paper,0,511,W,H-511,0);
   string title="挑一处水面，抛下鱼线",sub="点击水面选落点，也可以按空格抛竿。",button="抛  竿";
   switch(state){
    case Angling.Cast:title="鱼线飞出去了";sub="等浮漂稳住，让鱼儿靠近。";button="抛竿中";break;
    case Angling.Wait:title="看着浮漂，先别急";sub="轻轻一晃是试探。看到红色叹号时，按住左键或空格。";button="等鱼咬钩";break;
    case Angling.Bite:title="咬钩了！";sub="现在按住左键或空格，开始收线。";button="按住提竿";break;
    case Angling.Pull:title="按住收线，松开缓一缓";button=rod.down?"松开减力":"按住收线";break;
    case Angling.Miss:title=rod.reason;sub="换个地方再试试，鱼还在。";button="再来一竿";break;
    case Angling.Caught:title=rod.bonus>=0?"鱼背上挂着一只漂流瓶！":rod.newSpecies?"新朋友住进鱼图鉴了":rod.record?"比你之前钓到的都要长！":"又钓到一条"+Rod.Fish[rod.kind];
     sub=rod.bonus>=0?"点上方的漂流瓶，可以去收藏柜看看。":"在鱼图鉴里，可以把它放进桌面上的水池。";button="再来一竿";break;
   }
   if(pulling){
    TextAt(g,title,31,544,19,ink,true);TextAt(g,"拉力进红区就松手",31,586,15,soft);
    Bar(g,"收线",297,555,rod.progress,jade,false);Bar(g,"拉力",297,599,rod.tension,rod.tension>.73?A.rose:A.gold,true);
   }else{
    TextAt(g,title,31,538,23,ink,true);TextAt(g,sub,31,583,16,soft);
   }
   Button(g,mainButton,button,true,Suspended||state==Angling.Wait||state==Angling.Cast);
  }
  void Bar(Graphics g,string text,int x,int y,double value,Color color,bool stress){
   TextAt(g,text,x,y-12,16,ink,true);x+=52;
   A.Box(g,mist,x,y-7,342,14,7);
   if(stress)A.Box(g,A.C(0xfbd5c3),x+260,y-7,82,14,7);
   A.Box(g,color,x,y-7,(float)(342*Math.Min(1,value)),14,7);
   if(stress)A.Line(g,A.rose,2,x+260,y-11,x+260,y+11);
  }
  void CatchCard(Graphics g){
   int id=rod.kind;
   float shift=38*(float)Math.Pow(Math.Max(0,1-rod.age/.33),2);
   var save=g.Save();g.TranslateTransform(0,shift);
   A.Box(g,Color.FromArgb(49,ink),391,171,373,303,27);A.Box(g,paper,387,165,373,303,27);
   A.Box(g,A.C(0xd2f1e7),402,180,343,154,19);
   for(int j=0;j<10;j++)A.Star(g,A.milk,426+j*101%308,191+j*37%128,5+S(t*4+j)*2);
   WaterArt.Fish(g,id,580,256+5*S(t*3),2.62f,t,false);
   TextAt(g,Rod.Fish[id],410,348,23,ink,true);TextAt(g,Measure(rod.mm),616,351,17,jade,true);
   TextAt(g,rod.newSpecies?"第一次遇见":rod.record?"刷新长度纪录":"累计 "+book.fish[id]+" 条",411,388,15,A.C(0xbd693b),true);
   TextAt(g,Rod.Lore[id],410,422,14,soft);
   g.Restore(save);
  }
  void Shore(Graphics g){
   bool night=sky==2;
   g.SmoothingMode=SmoothingMode.AntiAlias;
   int[] top={0x96d9e2,0xf5bcac,0x192f56},end={0xfff2c7,0xffe2af,0x898cbc};
   using(var grad=new LinearGradientBrush(new Rectangle(0,74,W,180),A.C(top[sky]),A.C(end[sky]),90f))g.FillRectangle(grad,0,74,W,180);
   A.Dot(g,Color.FromArgb(44,A.cream),773,161,71);A.Dot(g,Color.FromArgb(77,A.milk),773,161,57);
   A.Dot(g,night?A.milk:A.C(0xffec99),773,161,43);
   if(night)A.Dot(g,A.C(0x4d608c),758,148,39);
   for(int j=0;j<5;j++){
    float x=41+j*205,y=157+(j%3)*14;
    Color cloud=night?A.C(0x64769c):A.C(0xfffbe2);
    A.Oval(g,cloud,x,y,120,16);A.Dot(g,cloud,x-6,y-11,21);A.Dot(g,cloud,x+24,y-6,13);
   }
   int[] ridge=night?new[]{0x65779a,0x445c7c,0x264365}:new[]{0xbadfc3,0x7fbcac,0x4d9589};
   for(int i=0;i<3;i++){
    for(int j=0;j<8;j++){
     float x=j*156-114+i*43,h=74-17*i+21*S(j*41+i*33);
     A.Oval(g,A.C(ridge[i]),x,256,322,h*2);
     if(i==2)for(int n=0;n<9;n++)A.Oval(g,A.C(ridge[i]),x+13*n-52,263-h,17,21+15*S(n*4+j));
    }
   }
   using(var sea=new LinearGradientBrush(new Rectangle(0,231,W,287),A.C(night?0x5e809f:0x85d4cb),A.C(night?0x213858:0x329cab),90f))g.FillRectangle(sea,0,231,W,289);
   for(int i=0;i<65;i++){
    float x=i*471%1017,y=232+i*149%278;
    A.Line(g,Color.FromArgb(65,A.cream),1+i%3,x,y,x+15+i*481%68,y);
   }
   for(int i=0;i<19;i++){
    int j=i*353%45;float y=235+i*4;
    A.Line(g,Color.FromArgb(163-4*i,A.cream),3,740+j,y,785+j,y);
   }
   // A half-submerged patch of reeds and a row of lily pads mark the eastern shallows.
   for(int i=0;i<2;i++){
    var s=g.Save();if(i==1){g.TranslateTransform(1000,0);g.ScaleTransform(-1,1);}
    for(int j=0;j<9;j++){
     float x=22+j*23,y=470+13*S(j*2+i);
     A.Oval(g,A.C(night?0x214854:0x338274),x,y+3,57,15);A.Oval(g,A.C(night?0x40676b:0x7cc681),x,y,56,12);
     if(j%4==3){
      for(int k=-1;k<=1;k++){var f=g.Save();g.TranslateTransform(x,y);g.RotateTransform(k*47);A.Oval(g,k==0?A.cream:A.C(0xf9a3a1),0,-10,14,21);g.Restore(f);}
      A.Dot(g,A.gold,x,y-5,5);
     }
    }
    for(int j=0;j<12;j++){
     var f=g.Save();g.TranslateTransform(j*7,528);g.RotateTransform(j*5-21);float h=81+j*53%77;
     A.Oval(g,A.C(night?0x244959:j%2==0?0x417f68:0x6bad73),0,-h/2,17,h);
     if(j%4==0)A.Oval(g,A.C(night?0xb88557:0xb67248),0,-h,11,38);g.Restore(f);
    }
    g.Restore(s);
   }
   Color wood=A.C(night?0xad7c67:0xdca570),edge=A.C(night?0x795052:0x9f6748);
   A.Oval(g,Color.FromArgb(76,A.ink),129,400,467,52);
   for(int j=0;j<4;j++){
    int x=14+j*92;
    A.Box(g,edge,x-14,360,25,68,7);
    A.Box(g,wood,x-14,360,11,66,5);
    A.Oval(g,Color.FromArgb(92,A.milk),x-2,427,55,6);
   }
   A.Box(g,edge,-10,352,325,52,7);
   for(int i=0;i<3;i++){
    int y=335+17*i;A.Box(g,wood,-22,y,339+i*8,15,4);
    for(int j=0;j<8;j++)A.Line(g,Color.FromArgb(80,A.cream),2,17+37*j,y+7,32+37*j,y+7);
   }
   for(int i=0;i<2;i++){
    int x=54+239*i;
    A.Box(g,edge,x-17,318,34,58,7);A.Oval(g,wood,x,318,34,12);
    A.Oval(g,A.C(0xf1c392),x,318,24,6);
    for(int j=0;j<2;j++)A.Box(g,A.C(0xfed7a4),x-20,335+j*7,40,6,3);
   }
   A.Box(g,night?jade:A.C(0x49826f),25,59,21,288,8);
   for(int j=0;j<30;j++){
    float x=-45+j*67%272,y=61+j*83%65;
    A.Dot(g,A.C(night?(j%2==0?0x244963:0x37616d):(j%2==0?0x438c75:0x76b76b)),x,y,27+j%5*6);
   }
   A.Line(g,ink,2,102,111,102,199);var st=g.Save();g.TranslateTransform(102,208);g.ScaleTransform(2.6f,2.6f);A.Token(g,4,0);g.Restore(st);
  }
 }
}
