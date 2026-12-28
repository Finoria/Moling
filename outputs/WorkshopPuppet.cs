using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using Wic=System.Windows.Media.Imaging;

// Texture coordinates live in the pack, never in desktop state. The rig is a list of
// bounded cubic outlines, face landmarks and optional pivot points, not executable code.
sealed class OutfitPuppet {
 internal readonly float[] face;
 internal readonly float unit;
 internal readonly Layer torso,part;
 internal readonly Color[] lidLight=new Color[2],lidShadow=new Color[2];
 internal readonly Color upper,lower;
 internal sealed class Layer {
  readonly Bitmap large,small;
  readonly RectangleF bounds;
  internal Layer(Bitmap atlas,float[] coords){
   if(coords.Length<8||coords.Length>302||(coords.Length-2)%6!=0)throw Invalid();
   PointF[] pts=new PointF[coords.Length/2];
   for(int i=0;i<pts.Length;i++){
    pts[i]=new PointF(coords[2*i],coords[2*i+1]);
    if(pts[i].X>atlas.Width||pts[i].Y>atlas.Height)throw Invalid();
   }
   using(var shape=new GraphicsPath()){
    shape.AddBeziers(pts);shape.CloseFigure();
    var box=shape.GetBounds();
    if(box.Width<5||box.Height<5||box.Width>320||box.Height>320)throw Invalid();
    box.Inflate(2,2);bounds=Rectangle.Ceiling(box);
    large=new Bitmap((int)bounds.Width,(int)bounds.Height,PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(large))using(var b=new TextureBrush(atlas)){
     g.SmoothingMode=SmoothingMode.AntiAlias;
     g.TranslateTransform(-bounds.X,-bounds.Y);g.FillPath(b,shape);
    }
    small=new Bitmap(Math.Max(4,large.Width/3),Math.Max(4,large.Height/3),PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(small)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.PixelOffsetMode=PixelOffsetMode.Half;
     g.DrawImage(large,0,0,small.Width,small.Height);
    }
   }
  }
  internal void Draw(Graphics g,bool tiny){g.DrawImage(tiny?small:large,bounds);}
 }
 static InvalidDataException Invalid(){return new InvalidDataException("装扮贴图或动作坐标无效。");}
 static float[] Points(string line){
  return line.Split(',').Select(item=>{
   float v;
   if(!float.TryParse(item,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v)||!(v>=0&&v<=768))throw Invalid();
   return v;
  }).ToArray();
 }
 internal OutfitPuppet(string rig,string data){
  var rows=rig.Split('|');
  if(rows.Length<2||rows.Length>3)throw Invalid();
  face=Points(rows[0]);
  // foot anchor x/y, source height, displayed height, two eye ellipses,
  // mouth x/y/width, secondary pivot x/y.
  if(face.Length!=17||face[2]<60||face[2]>320||face[3]<20||face[3]>36||
    new[]{6,7,10,11,14}.Any(i=>face[i]<3||face[i]>48))throw Invalid();
  unit=face[3]/face[2];
  var bytes=Convert.FromBase64String(data);
  if(bytes.Length<32||!(bytes[0]==137&&bytes[1]==80||bytes[0]==255&&bytes[1]==216))throw Invalid();
  using(var stream=new MemoryStream(bytes,false)){
   Wic.BitmapDecoder decoder=bytes[0]==137?(Wic.BitmapDecoder)new Wic.PngBitmapDecoder(stream,Wic.BitmapCreateOptions.DelayCreation,Wic.BitmapCacheOption.None):
    new Wic.JpegBitmapDecoder(stream,Wic.BitmapCreateOptions.DelayCreation,Wic.BitmapCacheOption.None);
   var frame=decoder.Frames[0];
   if(frame.PixelWidth>768||frame.PixelHeight>768||decoder.Frames.Count!=1)throw Invalid();
   stream.Position=0;
   using(var atlas=new Bitmap(stream)){
    if(atlas.Width!=frame.PixelWidth||atlas.Height!=frame.PixelHeight)throw Invalid();
    if(face[12]>=atlas.Width||face[13]<6||face[13]+10>=atlas.Height)throw Invalid();
    upper=atlas.GetPixel((int)face[12],(int)face[13]-6);lower=atlas.GetPixel((int)face[12],(int)face[13]+9);
    torso=new Layer(atlas,Points(rows[1]));
    for(int i=0;i<2;i++){
     int k=4+i*4,x=(int)face[k],y=(int)face[k+1],dy=(int)face[k+3]+4;
     if(x>=atlas.Width||y<dy||y+dy>=atlas.Height)throw Invalid();
     lidLight[i]=atlas.GetPixel(x,y-dy);lidShadow[i]=atlas.GetPixel(x,y+dy);
    }
    if(rows.Length==3)part=new Layer(atlas,Points(rows[2]));
   }
  }
 }
}

partial class Pet {
 int outfitSide=1;
 PointF puppetMouth;
 void PuppetDraw(Graphics g,double t,float laugh,bool sleeping=false){
  var rig=dress.Puppet;var a=rig.face;bool point=dress.action=="point",heart=dress.action=="heart",crawl=dress.action=="leap";
  float dir=1;
  if(point||crawl||heart){
   if(Math.Abs(lookX)>1.45f)outfitSide=lookX<0?-1:1;
   dir=outfitSide;
  }
  var state=g.Save();
  bool tiny;
  using(var matrix=g.Transform)tiny=Math.Abs(matrix.Elements[0])<1.65f;
  g.InterpolationMode=InterpolationMode.Bilinear;g.PixelOffsetMode=PixelOffsetMode.Half;
  float scale=rig.unit;
  g.TranslateTransform(0,13);g.ScaleTransform(dir*scale,scale);g.TranslateTransform(-a[0],-a[1]);
  puppetMouth=new PointF(dir*(a[12]-a[0])*scale,13+(a[13]-a[1])*scale);
  float swing=(float)Math.Sin(t*8+index);
  if(rig.part!=null&&point){
   var limb=g.Save();
   g.TranslateTransform(a[15],a[16]);
   g.RotateTransform(lookY*7+2*swing+laugh*6*swing);
   g.TranslateTransform(-a[15],-a[16]);rig.part.Draw(g,tiny);g.Restore(limb);
  }
  rig.torso.Draw(g,tiny);
  if(rig.part!=null&&!point){
   var limb=g.Save();
   g.TranslateTransform(a[15],a[16]);
   if(heart){
    float pulse=1+(float)(.10*Math.Pow(Math.Max(0,Math.Cos(t*5)),4))+.08f*laugh;
    g.ScaleTransform(pulse,pulse);
   }else{
    g.RotateTransform(held?-18:swing*(float)pace*10-laugh*9);
   }
   g.TranslateTransform(-a[15],-a[16]);rig.part.Draw(g,tiny);g.Restore(limb);
  }
  double blink=(t+index*1.83)%(3.1+index*.22);
  float close=Math.Max((float)shut,Math.Max(laugh*.94f,(float)Math.Max(0,1-Math.Abs(blink-.18)/.115)));
  if(mood==Mood.困倦||gesture==Gesture.Rub)close=Math.Max(.55f,close);
  if(sleeping)close=1;
  for(int i=0;i<2;i++){
   int k=4+i*4;
   float x=a[k],y=a[k+1],rx=a[k+2],ry=a[k+3];
   float lid=t<shamUntil&&(!peeking||i==0)?1:close;
   float h=ry*(1-Math.Min(1,lid));
   if(lid>.01f){
    using(var skin=new LinearGradientBrush(new PointF(x,y-ry-3),new PointF(x,y+ry+3),rig.lidLight[i],rig.lidShadow[i])){
     g.FillEllipse(skin,x-rx-1.35f,y-ry-2,2*rx+2.7f,2*ry+4);
    }
   }
   if(lid<.79f){
    if(lid>.01f)using(var iris=new SolidBrush(dress.Edge))g.FillEllipse(iris,x-rx,y-h,rx*2,h*2);
    float px=x+dir*lookX*rx*.095f,py=y+lookY*h*.09f;
    if(lid<=.01f){
     // Cover just the old pupil, preserving the texture's outer green rim.
     using(var iris=new SolidBrush(dress.Edge))g.FillEllipse(iris,x-rx*.78f,y-h*.78f,rx*1.56f,h*1.56f);
    }
    g.FillEllipse(Brushes.Black,px-rx*.56f,py-h*.56f,rx*1.12f,h*1.12f);
    if(!tiny)g.FillEllipse(Brushes.White,px-rx*.36f,py-h*.38f,rx*.19f,h*.19f);
   }else{
    using(var p=new Pen(Color.FromArgb(95,255,250,206),3.5f))g.DrawBezier(p,x-rx*.9f,y+3,x-rx*.35f,y-3,x+rx*.35f,y-3,x+rx*.9f,y+3);
    using(var p=new Pen(Color.FromArgb(78,47,9),tiny?4f:2.6f){StartCap=LineCap.Round,EndCap=LineCap.Round})
     g.DrawBezier(p,x-rx*.9f,y+1,x-rx*.35f,y+(sleeping?5:-5),x+rx*.35f,y+(sleeping?5:-5),x+rx*.9f,y+1);
   }
   if(mood==Mood.哭泣){
    float drop=(float)((t*1.55+i*.48)%1);
    using(var tear=new SolidBrush(Color.FromArgb(206,95,193,249)))g.FillEllipse(tear,x-4,y+ry+55*drop*drop,9,13);
   }
   if(mood==Mood.气鼓鼓)using(var pen=new Pen(Color.SaddleBrown,3))g.DrawLine(pen,x-rx,y-ry-(i==0?6:0),x+rx,y-ry-(i==1?6:0));
  }
  float cx=a[12],cy=a[13],w=a[14];
  if(laugh>0||chewing||eatEnd>t||mood==Mood.受惊){
   float v=laugh>0?laugh*(float)(.70+.30*Math.Abs(Math.Sin((t-laughAt)*12))):chewing?.48f:.35f;
   float r=w*(.48f+v*.32f),h=w*v*.71f+2;
   cy-=v*3;
   using(var mouth=new GraphicsPath()){
    mouth.AddBezier(cx-r,cy,cx-r*.4f,cy+3,cx+r*.4f,cy+3,cx+r,cy);
    mouth.AddBezier(cx+r,cy,cx+r*.79f,cy+h,cx-r*.79f,cy+h,cx-r,cy);
    using(var rim=new Pen(Color.FromArgb(147,210,138,56),2.4f){LineJoin=LineJoin.Round})g.DrawPath(rim,mouth);
    using(var inside=new LinearGradientBrush(new PointF(cx,cy-1),new PointF(cx,cy+h),Color.FromArgb(49,20,7),Color.FromArgb(164,70,33)))g.FillPath(inside,mouth);
    if(laugh>.3f)using(var rim=new Pen(Color.FromArgb(135,255,244,170),1.6f))
     g.DrawBezier(rim,cx-r*.73f,cy+.48f*h+1,cx-r*.45f,cy+h*.84f+1,cx+r*.45f,cy+h*.84f+1,cx+r*.73f,cy+.48f*h+1);
   }
  }else if(mood==Mood.哭泣||mood==Mood.气鼓鼓||mood==Mood.孤单){
   using(var skin=new LinearGradientBrush(new PointF(cx,cy-6),new PointF(cx,cy+9),rig.upper,rig.lower))g.FillEllipse(skin,cx-w*.54f,cy-4,w*1.08f,11);
   using(var lip=new Pen(Color.SaddleBrown,2.5f))g.DrawBezier(lip,cx-w*.4f,cy+4,cx-4,cy-2,cx+4,cy-2,cx+w*.4f,cy+4);
  }else if(tiny){
   using(var lip=new Pen(Color.FromArgb(127,88,43,12),3.4f))g.DrawBezier(lip,cx-w*.47f,cy,cx-4,cy+3,cx+4,cy+3,cx+w*.47f,cy);
  }
  if(heart){
   float s=1+(float)Math.Sin(t*5)*.08f;
   var love=g.Save();g.TranslateTransform(a[15],a[16]);g.ScaleTransform(s,s);
   using(var shape=new GraphicsPath()){
    shape.AddBezier(0,10,-22,-6,-7,-16,0,-6);shape.AddBezier(0,-6,8,-16,21,-6,0,10);
    g.FillPath(Brushes.LightCoral,shape);
   }
   g.Restore(love);
  }
  g.Restore(state);
 }
}
