using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;

// Drawn directly at the requested scale. Small jobs animate only while a tool is visible.
static class ToolArt {
 static readonly Stopwatch watch=Stopwatch.StartNew();
 public static double Time{get{return watch.Elapsed.TotalSeconds;}}
 static readonly Color dark=Color.FromArgb(31,40,47);
 public static void Blob(Graphics g,float x,float y,float size,Color ink,double t,float look=0,float squash=0){
  var saved=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size,size);
  float v=(float)Math.Sin(t*5)*.045f+squash;
  g.FillEllipse(Brushes.LightSlateGray,-12,8,24,3);
  g.TranslateTransform(0,9);g.ScaleTransform(1+v,1-v);g.TranslateTransform(0,-9);
  using(var f=new GraphicsPath()){
   f.AddBezier(-15,5,-16,-3,-11,-13,0,-13);f.AddBezier(0,-13,10,-13,15,-5,15,5);
   f.AddBezier(15,5,15,12,-15,12,-15,5);
   using(var p=new Pen(Color.White,2.8f))g.DrawPath(p,f);
   using(var b=new SolidBrush(ink==Color.Black?dark:ink))g.FillPath(b,f);
  }
  Brush eyes=ink.GetBrightness()>.63f?Brushes.Black:Brushes.White;
  float blink=t%3.5<.12?1.6f:6;
  for(int i=-1;i<=1;i+=2)g.FillEllipse(eyes,i*4.2f-1.7f+look,-1-blink/2,3.4f,blink);
  g.FillEllipse(Brushes.LightPink,-9+look,2,3,1.9f);g.FillEllipse(Brushes.LightPink,6+look,2,3,1.9f);
  g.Restore(saved);
 }
 public static void Badge(Graphics g,Trade role,float x,float y,double t){
  var saved=g.Save();g.TranslateTransform(x,y);
  using(var line=new Pen(dark,1.4f){LineJoin=LineJoin.Round})switch(role){
   case Trade.摄影师:
    g.FillRectangle(Brushes.Goldenrod,-5,-7,6,3);g.FillRectangle(Brushes.LightSeaGreen,-8,-5,16,11);
    g.DrawRectangle(line,-8,-5,16,11);g.FillEllipse(Brushes.White,-4,-4,9,9);g.FillEllipse(Brushes.DarkSlateGray,-2,-2,5,5);
    if(t%2<.25)g.DrawLines(Pens.Orange,new[]{new Point(9,-6),new Point(11,-11),new Point(12,-8),new Point(16,-10)});break;
   case Trade.调色师:
    g.FillEllipse(Brushes.Cornsilk,-9,-7,18,14);g.DrawEllipse(line,-9,-7,18,14);
    g.FillEllipse(Brushes.Tomato,-6,-3,4,4);g.FillEllipse(Brushes.Orange,-1,-5,4,4);g.FillEllipse(Brushes.Turquoise,3,-1,4,4);break;
   case Trade.搬运工:
    g.FillRectangle(Brushes.BurlyWood,-8,-7,16,14);g.DrawRectangle(line,-8,-7,16,14);g.FillRectangle(Brushes.LemonChiffon,-2,-6,4,7);break;
   case Trade.邮递员:
    g.FillRectangle(Brushes.Ivory,-9,-6,18,12);g.DrawRectangle(line,-9,-6,18,12);g.DrawLines(line,new[]{new Point(-9,-6),new Point(0,1),new Point(9,-6)});g.FillEllipse(Brushes.Coral,-2,-1,4,4);break;
   case Trade.印刷师:
    g.FillEllipse(Brushes.Firebrick,-4,-9,8,10);g.FillRectangle(Brushes.Tomato,-7,-1,14,5);g.DrawLine(line,-8,6,8,6);break;
   case Trade.翻译官:
    g.FillEllipse(Brushes.White,-9,-8,18,16);g.DrawEllipse(line,-9,-8,18,16);g.DrawString("A",SystemFonts.DefaultFont,Brushes.Teal,-6,-8);break;
   case Trade.工程师:
    g.RotateTransform((float)(t*100));for(int i=0;i<8;i++){g.RotateTransform(45);g.FillRectangle(Brushes.SteelBlue,-2,4,4,5);}
    g.FillEllipse(Brushes.SteelBlue,-7,-7,14,14);g.FillEllipse(Brushes.White,-3,-3,6,6);break;
   case Trade.图书管理员:
    g.FillRectangle(Brushes.Bisque,-7,-7,13,15);g.DrawRectangle(line,-7,-7,13,15);g.FillRectangle(Brushes.SeaGreen,-7,-7,3,15);g.DrawLine(line,-2,-3,3,-3);break;
   case Trade.钟表匠:
    g.FillEllipse(Brushes.FloralWhite,-8,-8,16,16);g.DrawEllipse(line,-8,-8,16,16);g.DrawLine(line,0,0,4,0);g.RotateTransform((float)(t*85));g.DrawLine(line,0,0,0,-6);break;
  }
  g.Restore(saved);
 }
 public static void Scene(Graphics g,Trade job,int x,int y,double t,bool busy,Color ink,string title){
  var saved=g.Save();g.TranslateTransform(x,y);g.SmoothingMode=SmoothingMode.AntiAlias;
  if(busy)t*=1.6;
  float wave=(float)Math.Sin(t*4),u=(float)(t*.54%1),rise=Math.Abs(wave);
  bool squeeze=title.Contains("压缩")||title.Contains("拼接");
  // A tiny looping vignette. Nothing here holds up the underlying operation.
  if(title=="区域截图"||title=="滚动长截图"||title=="截图翻译"){
   float w=51+11*wave,h=11+3*rise;
   using(var p=new Pen(Color.Teal,1.6f){DashStyle=DashStyle.Dash,DashOffset=u*8})g.DrawRectangle(p,-w,-h,w*2,h*2);
   if(title=="滚动长截图"){
    g.FillRectangle(Brushes.White,-22,-15,44,30);
    for(int k=0;k<4;k++)g.DrawLine(Pens.LightSeaGreen,-15,-14+((u+k*.25f)%1)*26,15,-14+((u+k*.25f)%1)*26);
    g.FillEllipse(Brushes.Tan,-25,12,50,6);
   }else Badge(g,job,0,0,t);
   foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Blob(g,w*i,h*j,.72f,ink,t+i,-i);
   g.Restore(saved);return;
  }
  if(title=="图片转换"||title=="图片压缩"||title=="图片拼接"||title=="图片转 PDF"){
   float offset=title=="图片转换"?-55+110*u:0,sz=title=="图片压缩"?.6f+.4f*rise:1;
   if(title=="图片转换")Blob(g,0,5,1.42f,ink,t,2,.2f*wave);
   for(int i=0;i<(title=="图片拼接"||title=="图片转 PDF"?2:1);i++){
    float sx=offset+(title=="图片拼接"?(i*2-1)*(13+12*rise):i*6);
    if(title=="图片转换"&&Math.Abs(sx)<14)continue;
    var card=g.Save();g.TranslateTransform(sx,3-i*rise*8);g.ScaleTransform(sz,sz);
    g.FillRectangle(Brushes.FloralWhite,-13,-13,26,27);g.DrawRectangle(Pens.DarkSlateGray,-13,-13,26,27);
    g.FillEllipse(Brushes.Orange,-9,-9,6,6);
    g.FillPolygon(i==1||sx>5?Brushes.CadetBlue:Brushes.DarkSeaGreen,new[]{new PointF(-11,9),new PointF(3,-3),new PointF(11,9)});
    g.Restore(card);
   }
   if(title!="图片转换"){
    float sx=title=="图片拼接"?41+12*rise:29*sz+6;
    Blob(g,-sx,6,1,ink,t,2,.12f*wave);Blob(g,sx,6,1,ink,t+.4,-2,.12f*wave);
   }
   g.Restore(saved);return;
  }
  if(title.Contains("ZIP")){
   float open=title.StartsWith("解")?rise:1-rise;
   g.FillRectangle(Brushes.BurlyWood,-18,0,36,17);g.DrawRectangle(Pens.DarkSlateGray,-18,0,36,17);
   g.FillRectangle(Brushes.Cornsilk,-3,0,6,10);
   foreach(int i in new[]{-1,1}){
    g.DrawLine(Pens.SaddleBrown,i*18,0,i*(2+29*open),-13*open);
    Blob(g,i*(34+26*open),7-12*open,1,ink,t+i,-i,.09f*wave);
    if(open>.25)g.FillRectangle(i<0?Brushes.White:Brushes.Coral,i*11*open-4,-19*open,9,10);
   }
   g.Restore(saved);return;
  }
  if(title=="音量调节"||title=="番茄钟"||title=="专注陪伴"){
   Blob(g,0,5,1.24f,ink,t,1,title=="音量调节"?.17f*wave:0);
   using(var headset=new Pen(Color.Teal,3)){
    g.DrawArc(headset,-18,-16,36,35,174,192);
    g.FillEllipse(Brushes.DarkCyan,-20,-3,8,14);g.FillEllipse(Brushes.DarkCyan,13,-3,8,14);
   }
   if(title=="音量调节")for(int i=0;i<5;i++)g.FillRectangle(Brushes.Teal,34+i*7,10-(float)Math.Abs(18*Math.Sin(t*5+i)),4,(float)Math.Abs(18*Math.Sin(t*5+i))+1);
   else Badge(g,Trade.钟表匠,32,8,t);
   g.Restore(saved);return;
  }
  if(title=="桌面便签"||title=="待办清单"||title=="墨灵印章"||title=="快速计算"){
   g.FillRectangle(Brushes.Cornsilk,-34,-14,68,33);
   for(int i=0;i<3;i++)g.DrawLine(Pens.Teal,-29,-7+8*i,-29+53*Math.Min(1,Math.Max(0,u*3-i)),-7+8*i);
   Blob(g,-46,6,.88f,ink,t,2);
   Badge(g,Trade.印刷师,25,-13+20*rise,t);
   if(rise>.79f)g.DrawEllipse(Pens.Coral,18,2,13,12);
   g.Restore(saved);return;
  }
  if(title.Contains("二维码")){
   for(int k=0;k<15;k++)if(k%4!=1)g.FillRectangle(Brushes.DarkSlateGray,-64+k%5*8,-9+k/5*8-(int)(4*Math.Sin(k+t*5)),6,6);
  }
  if(title.Contains("视频")){
   g.FillRectangle(Brushes.DarkSlateGray,-73,-6,143,20);
   for(int i=0;i<9;i++)g.FillRectangle(Brushes.MintCream,-72+i*15+u*10,-3,10,14);
  }
  if(job==Trade.搬运工||job==Trade.工程师||squeeze||job==Trade.印刷师){
   float distance=squeeze?29+16*rise:40+12*wave;
   Blob(g,-distance,7-4*rise,.93f,ink,t,2,.1f*wave);Blob(g,distance,7-4*rise,.88f,ink,t+1,-2,.1f*wave);
   var center=g.Save();g.ScaleTransform(squeeze?.65f+rise*.4f:1.5f,1.4f);
   Badge(g,job,0,4-6*rise,t);g.Restore(center);
  }else if(job==Trade.调色师){
   Color[] colors={Color.LightCoral,ink==Color.Black?Color.FromArgb(82,166,158):ink,Color.Goldenrod};
   for(int i=0;i<3;i++)Blob(g,(i-1)*36,6-6*Math.Abs((float)Math.Sin(t*4+i)),1,colors[i],t+i);
  }else{
   Blob(g,0,5-3*rise,1.3f,ink,t,wave*2,.06f*wave);
   Badge(g,job,22,4-5*rise,t);
   if(job==Trade.翻译官)for(int i=0;i<3;i++)g.DrawString("文",SystemFonts.DefaultFont,Brushes.Teal,-78+((u+i*.33f)%1)*51,-6);
   if(job==Trade.邮递员)Badge(g,job,-66+u*39,3-6*rise,t);
   if(job==Trade.图书管理员||job==Trade.钟表匠)Blob(g,-37,9-rise*5,.79f,ink,t+1,2);
  }
  g.Restore(saved);
 }
}
