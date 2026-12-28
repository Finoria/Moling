using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.IO;

// A snapshot is a cast list and game poses. It contains no screen pixels or file names.
public sealed class Portrait {
 public int[] ids,styles,sizes,pins,coats,members;
 public string[] outfits;
 public int keeper=-1;
 public string date;
 public int surprise=-1;
 internal Portrait Copy(){
  var c=(Portrait)MemberwiseClone();c.members=members==null?null:members.ToArray();c.outfits=outfits==null?null:outfits.ToArray();c.coats=coats==null?null:coats.ToArray();c.pins=pins==null?null:pins.ToArray();c.ids=ids.ToArray();c.styles=styles.ToArray();c.sizes=sizes.ToArray();return c;
 }
}
public partial class Society {
 public List<Portrait> album=new List<Portrait>();
}
partial class World {
 Point frameStart;
 bool tracingBox,mouseHeld,askPhoto;
 double nextPicture,cardUntil;
 int extra=-1;
 readonly Pet card=new Pet{lake=true};
 Portrait lastPic;
 Bitmap proof;
 Form gallery;
 bool ClearBox(Rectangle rect){
  rect.Inflate(Math.Max(35,Desktop.size),Math.Max(42,Desktop.size));
  return !avoid.Any(pt=>rect.Contains(pt));
 }
 static Rectangle Between(Point a,Point b){
  return Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X)+1,Math.Max(a.Y,b.Y)+1);
 }
 bool PhotoCandidate(Pet p,double t){
  return !p.busy&&!p.held&&p!=pressed&&!p.flying&&!p.recycled&&!p.playing&&!p.invited&&p.island==null&&p.placed&&!indoors.Contains(p)&&
         p.mode!=0&&p.eatEnd<=t&&p.runEnd<=t&&(testing||p.win.Exposed);
 }
 void FrameGesture(Point mouse,bool desk,bool down,double t){
  bool ok=desk&&pressed==null&&held==null&&!observe&&paper==null&&!Shifted&&t>=nextPicture&&cardUntil<=t&&porter==null&&moment==null;
  if(!ok)tracingBox=false;
  if(ok&&down&&!mouseHeld){frameStart=mouse;tracingBox=true;}
  if(!down&&mouseHeld&&tracingBox){
   tracingBox=false;
   var rect=Between(frameStart,mouse);
   if(rect.Width>46&&rect.Height>29&&ClearBox(rect)&&
     Sprite.ClearAt(new Point(rect.Left,rect.Bottom-1))&&Sprite.ClearAt(new Point(rect.Right-1,rect.Top)))
    Arrange(t,rect,false);
  }
  mouseHeld=down;
 }
 bool Arrange(double t,Rectangle area,bool called){
  var mid=SafePoint(new Point(area.Left+area.Width/2,area.Top+area.Height/2),Area,147);
  var group=pets.Where(a=>PhotoCandidate(a,t)&&(called||area.Contains(a.point))).OrderBy(a=>Distance(mid,a.point)).Take(called?5:6).ToList();
  if(group.Count<2)return false;
  if(called)mid=SafePoint(new Point((int)group.Average(p=>p.point.X),(int)group.Average(p=>p.point.Y)),Area,147);
  group=group.OrderBy(p=>p.point.X).ToList();
  // Return to the same spots in a reunion, including the grown-up in the corner.
  var old=city.album.LastOrDefault(a=>a.ids.Length==group.Count&&group.All(p=>a.ids.Contains(p.index)));
  if(old!=null)group=group.OrderBy(p=>Array.IndexOf(old.ids,p.index)).ToList();
  extra=-1;
  var child=pets.Where(a=>a.Little&&!group.Contains(a)&&PhotoCandidate(a,t)&&Distance(a.point,mid)<315)
   .OrderBy(a=>Distance(a.point,mid)).FirstOrDefault();
  if(child!=null){extra=child.index;group.Add(child);}
  else if(old!=null)extra=old.surprise;
  StartScene(Incident.Photo,t,mid,group.ToArray());askPhoto=false;
  nextPicture=t+12;cardUntil=0;return true;
 }
 void LineUp(SmallScene s,double t,double dt){
  double u=s.Progress(t);bool ready=true;int count=s.cast.Length-(extra>=0?1:0);
  for(int j=0;j<s.cast.Length;j++){
   var a=s.cast[j];a.posing=true;bool peek=extra==a.index;
   int dx=peek?count*20:(int)((j-(count-1)*.5)*39);
   var pt=Offset(s.at,dx,peek?21:j%2*5);
   a.activity=peek?"挤到最边上抢镜":"找个位置拍合照";
   if(peek&&s.age<.7){ready=false;continue;}
   if(!Approach(a,pt,s.at,dt)){ready=false;continue;}
   a.Act(peek?Gesture.Peek:PhotoPose(a.index),u,Offset(s.at,0,37));
  }
  if(s.phase==0){if(ready)s.Next(t);return;}
  if(u<.95)return;
  if(s.phase==1){
   lastPic=new Portrait{members=s.cast.Select(p=>(int)p.Member).ToArray(),outfits=s.cast.Select(p=>p.dress==null?null:p.dress.id).ToArray(),coats=s.cast.Select(p=>p.mind.coat).ToArray(),pins=s.cast.Select(p=>p.ChosenPin(t)).ToArray(),keeper=city.cursorBuddy?city.arrowKeeper:-1,ids=s.cast.Select(p=>p.index).ToArray(),styles=s.cast.Select(a=>(int)a.gesture).ToArray(),
    sizes=s.cast.Select(a=>(int)(53+47*a.Growth(DateTime.UtcNow.Ticks))).ToArray(),date=DateTime.Now.ToString("yyyy.MM.dd   HH:mm"),surprise=extra};
   if(proof!=null)proof.Dispose();proof=Develop(lastPic);
   card.point=SafePoint(Offset(s.at,0,94),Area,115);cardUntil=t+18;card.win.RefreshInk();
   foreach(var p in s.cast){p.joy=t+4;p.land=t;}
   s.Next(t);return;
  }
  if(u>1.7)EndScene(t);
 }
 static Gesture PhotoPose(int id){
  return new[]{Gesture.Peek,Gesture.Ask,Gesture.Wave,Gesture.Watch,Gesture.Shy,Gesture.Grin,Gesture.Duck,Gesture.Rub}[id%8];
 }
 void SetUpAlbum(ToolStripMenuItem menu){
  menu.DropDownItems.Add("叫大家来合照",null,(o,e)=>{askFruit=false;askPhoto=true;nextMoment=0;});
  menu.DropDownItems.Add("打开小相册",null,(o,e)=>OpenAlbum());
  card.paint=(g,t)=>{
   if(proof==null)return;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.FillRectangle(Brushes.White,-80,-59,160,118);g.DrawImage(proof,-79,-57,158,101);
   using(var f=new Font("Microsoft YaHei UI",11,FontStyle.Bold,GraphicsUnit.Pixel))
    g.DrawString("点一下收藏  ♡",f,Brushes.Teal,-37,42);
  };
  card.win.MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left)Keep();};
 }
 void PaintCard(Point mouse,double t,bool desk){
  if(proof==null||cardUntil<=t||Editing||paused||porter!=null||paper!=null){card.win.Hide();return;}
  card.win.PaintAt(card,t,true);
  bool hover=Math.Abs(mouse.X-card.point.X)<79&&Math.Abs(mouse.Y-card.point.Y)<59;
  if(card.win.Visible&&desk&&hover&&Control.MouseButtons==MouseButtons.None)card.win.Hit(true);
 }
 void Keep(){
  if(lastPic==null||city.album.Contains(lastPic))return;
  if(city.album.Count>=48){OpenAlbum();return;}
  city.album.Add(lastPic);cardUntil=0;card.win.Hide();
  var p=pets[lastPic.ids[0]];p.loveUntil=clock.Elapsed.TotalSeconds+2;
  Note(p,null,"合照","和"+string.Join("、",lastPic.ids.Skip(1).Select(i=>pets[i].Nick))+"拍了合照，你把它收进了相册",0,15,0,true);Save(true);
 }
 static void LabelAt(Graphics g,string label,float x,float y,int size,Color color,bool heavy){
  using(var font=new Font("Microsoft YaHei UI",size,heavy?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var brush=new SolidBrush(color))g.DrawString(label,font,brush,x,y);
 }
 static void Glint(Graphics g,float x,float y,float r,Brush b){
  g.FillPolygon(b,new[]{new PointF(x,y-r),new PointF(x+r*.25f,y-r*.22f),new PointF(x+r*.8f,y),new PointF(x+r*.25f,y+r*.22f),
   new PointF(x,y+r),new PointF(x-r*.25f,y+r*.22f),new PointF(x-r*.8f,y),new PointF(x-r*.25f,y-r*.22f)});
 }
 Bitmap Develop(Portrait photo){
  var b=new Bitmap(640,408);
  using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(255,253,246));
   var save=g.Save();g.SetClip(new Rectangle(17,17,606,319));
   using(var sky=new LinearGradientBrush(new Rectangle(0,0,640,340),Color.FromArgb(163,220,222),Color.FromArgb(255,251,210),90f))g.FillRectangle(sky,0,0,640,345);
   using(var sun=new SolidBrush(Color.FromArgb(255,233,159)))g.FillEllipse(sun,458,42,126,126);
   foreach(int x in new[]{-31,345,525}){
    int y=x==345?125:70;
    g.FillEllipse(Brushes.FloralWhite,x+35,y+12,136,27);g.FillEllipse(Brushes.FloralWhite,x+54,y-3,66,37);g.FillEllipse(Brushes.FloralWhite,x+93,y-17,58,51);
   }
   using(var hill=new SolidBrush(Color.FromArgb(140,205,176))){
    g.FillEllipse(hill,-170,156,624,316);g.FillEllipse(hill,185,131,618,346);
    hill.Color=Color.FromArgb(196,227,163);g.FillEllipse(hill,-110,191,900,380);
    hill.Color=Color.FromArgb(249,237,199);g.FillEllipse(hill,-114,246,854,324);
   }
   for(int j=0;j<23;j++){
    int x=39+j*25,y=202+(j*29%37);
    g.FillEllipse(Brushes.FloralWhite,x,y,7,6);g.FillEllipse(Brushes.SandyBrown,x+3,y,3,3);
   }
   foreach(var pt in new[]{new Point(68,141),new Point(305,60),new Point(526,109),new Point(372,89)})Glint(g,pt.X,pt.Y,10,Brushes.White);
   int n=photo.ids.Length-(photo.surprise>=0?1:0);
   float dist=Math.Min(145,(photo.surprise>=0?450f:484f)/Math.Max(1,n-1)),zoom=Math.Min(3.45f,dist/41f);
   for(int i=0;i<photo.ids.Length;i++){
    int id=photo.ids[i];bool peek=photo.surprise==id;
    float x=peek?578:320+(i-(n-1)*.5f)*dist-(photo.surprise>=0?17:0);
    float y=peek?306:225+(i%2)*13;
    int outfit=photo.coats!=null&&i<photo.coats.Length?photo.coats[i]:0;
    DressPattern savedLook=null;
    if(outfits!=null&&photo.outfits!=null&&i<photo.outfits.Length&&photo.outfits[i]!=null)
     if(!outfits.items.TryGetValue(photo.outfits[i],out savedLook))
      outfits.items.TryGetValue(DressPattern.CurrentId(photo.outfits[i]),out savedLook);
    var a=new Pet{index=id,mode=1,dress=savedLook,coat=outfit,ink=Costume.Tone(outfit),scale=photo.sizes[i]/100.0,posing=true,
     photoPin=photo.pins!=null&&i<photo.pins.Length?photo.pins[i]:0,hasArrow=photo.keeper==id};
    try{
     var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(zoom,zoom);
     if(photo.members!=null&&i<photo.members.Length)a.RestoreMember(photo.members[i]);
     a.Act((Gesture)photo.styles[i],1.1,new Point(x<320?5:-5,18));a.Pose(5,Point.Empty);
     a.lookY=-.65f;a.Draw(g,5+i*.32);g.Restore(state);
    }finally{a.win.Dispose();}
   }
   for(int i=0;i<5;i++){
    int x=41+117*i,y=302-i%2*7;
    g.DrawLine(Pens.SeaGreen,x,y,x+8,y+10);g.FillEllipse(Brushes.MediumSeaGreen,x+4,y+4,10,5);
    g.FillEllipse(Brushes.Coral,x-4,y-3,8,8);g.FillEllipse(Brushes.Gold,x-2,y-1,4,4);
   }
   g.Restore(save);
   LabelAt(g,string.Join("  ",photo.ids.Select(i=>pets[i].Nick)),24,351,n>4?16:19,Color.FromArgb(34,63,64),true);
   LabelAt(g,photo.date,462,359,16,Color.FromArgb(76,112,107),false);
  }
  return b;
 }
 void OpenAlbum(){
  if(gallery!=null&&!gallery.IsDisposed){gallery.Close();}
  var view=new Form{Text="墨灵的小相册",Icon=Program.Badge,ClientSize=new Size(688,509),BackColor=Color.FromArgb(227,237,231),MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterScreen};
  gallery=view;
  var preview=new PictureBox{Bounds=new Rectangle(24,20,640,408),SizeMode=PictureBoxSizeMode.Zoom};view.Controls.Add(preview);
  var count=new Label{Bounds=new Rectangle(23,448,180,40),Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.DarkSlateGray};view.Controls.Add(count);
  var list=city.album.ToList();if(lastPic!=null&&!list.Contains(lastPic))list.Add(lastPic);
  if(list.Count==0){
   preview.Controls.Add(new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Microsoft YaHei UI",17,GraphicsUnit.Pixel),ForeColor=Color.DarkSlateGray,
    Text="从桌面空白处拖一个框，圈进至少两只墨灵。\n避开文件和图标，等它们站好。\n\n点一下小相纸，就能把这一刻留下来。"});
   view.Show();return;
  }
  int at=list.Count-1;
  Func<string,int,int,Button> button=(name,x,width)=>{
   var a=new Button{Text=name,Bounds=new Rectangle(x,448,width,38),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(43,113,99),ForeColor=Color.White,Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel)};
   a.FlatAppearance.BorderSize=0;view.Controls.Add(a);return a;
  };
  var prev=button("‹",195,50);var next=button("›",251,50);var keep=button("",315,126);var export=button("另存为 PNG",451,131);var close=button("关 闭",592,72);
  Action refresh=()=>{
   if(preview.Image!=null)preview.Image.Dispose();preview.Image=Develop(list[at]);
   var known=city.album.Contains(list[at]);
   count.Text=(at+1)+" / "+list.Count+"    "+(known?"已收藏":city.album.Count>=48?"相册已满":"最新一张");
   keep.Text=known?"移出相册":"收 藏";keep.Enabled=known||city.album.Count<48;
   prev.Enabled=next.Enabled=list.Count>1;
  };
  prev.Click+=(o,e)=>{at=(at+list.Count-1)%list.Count;refresh();};
  next.Click+=(o,e)=>{at=(at+1)%list.Count;refresh();};
  keep.Click+=(o,e)=>{
   if(city.album.Contains(list[at])){
    if(MessageBox.Show(view,"要从小相册移除这张照片吗？","墨灵",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    if(list[at]==lastPic){lastPic=null;cardUntil=0;}
    city.album.Remove(list[at]);list.RemoveAt(at);Save(true);
    if(list.Count==0){view.Close();return;}at=Math.Min(at,list.Count-1);
   }else{city.album.Add(list[at]);Save(true);if(lastPic==list[at])cardUntil=0;}
   refresh();
  };
  export.Click+=(o,e)=>{
   using(var dialog=new SaveFileDialog{Filter="PNG 图片|*.png",FileName="墨灵合照-"+(at+1)+".png"})
    if(dialog.ShowDialog(view)==DialogResult.OK)try{preview.Image.Save(dialog.FileName,System.Drawing.Imaging.ImageFormat.Png);}
    catch(Exception ex){MessageBox.Show(view,ex.Message,"照片没能存下");}
  };
  close.Click+=(o,e)=>view.Close();view.FormClosed+=(o,e)=>{if(preview.Image!=null)preview.Image.Dispose();};refresh();view.Show();
 }
}
