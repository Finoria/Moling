using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// A full-body procedural costume. The normal morph engine animates its outline;
// every intermediate contour receives the same lighting and facial features.
partial class Pet {
 static PointF[] celEgg;
 static PointF[] EggSilhouette(){
  if(celEgg==null)using(var p=new GraphicsPath()){
   p.AddBezier(0,-20,8.1f,-20,14.5f,-7.7f,14.5f,-.2f);
   p.AddBezier(14.5f,-.2f,14.5f,6.2f,11,10.7f,7,12.2f);
   p.AddBezier(7,12.2f,3.9f,13.3f,-3.9f,13.3f,-7,12.2f);
   p.AddBezier(-7,12.2f,-11,10.7f,-14.5f,6.2f,-14.5f,-.2f);
   p.AddBezier(-14.5f,-.2f,-14.5f,-7.7f,-8.1f,-20,0,-20);
   p.CloseFigure();celEgg=Sample(p);
  }
  return celEgg;
 }
 // Small views render directly from the costume without advancing the live morph.
 internal void MiniLook(Graphics g,double t,bool asleep){
  var oldMouth=puppetMouth;
  if(UseCel){
   float x,y,s;FamilyEyes(Member,out x,out y,out s);
   var shape=FamilyShape(Member);
   FamilyParts(g,t,Member,1,false,asleep,0);
   CelBody(g,shape,Member<=CelKind.Egg,Member==CelKind.Twirl?0:1);
   if(Member==CelKind.Twirl)TwirlBands(g,shape,1);
   FamilyParts(g,t,Member,1,true,asleep,0);
   CelFace(g,t,0,x+lookX*.24f,y,s,asleep);
  }else PuppetDraw(g,t,0,asleep);
  puppetMouth=oldMouth;
 }
 int CelForm{get{return trendForm!=CelKind.None||stageForm!=CelKind.None||dress.Kind==CelKind.Free||manualUntil>0||mode==0||held||shape==11&&icon==null?0:shape;}}
 PointF[] CelShape(){return Variant>0?VariantShape(Variant):CelForm==0?FamilyShape(Member):Outline(CelForm);}
 float CelHeight{get{return Math.Max(23,Math.Min(34,19.5f-eyeY));}}
 static Color Shade(Color a,int b,float ratio){
  float remain=1-ratio;
  return Color.FromArgb((int)(a.R*remain+((b>>16)&255)*ratio),(int)(a.G*remain+((b>>8)&255)*ratio),(int)(a.B*remain+(b&255)*ratio));
 }
 static void TintLayer(Graphics g,GraphicsPath path,SolidBrush brush,Color color,float sx,float sy,float dx,float dy){
  var layer=g.Save();g.TranslateTransform(dx,dy);g.ScaleTransform(sx,sy);
  brush.Color=color;g.FillPath(brush,path);g.Restore(layer);
 }
 void CelBody(Graphics g,PointF[] contour,bool regular,float glow=1){
  Color gold=Variant==4?Color.FromArgb(86,85,165):Variant==2?Color.FromArgb(255,250,228):
    SpringLook&&mood==Mood.受惊?Ensemble.Local.Shock:dress.Cloth;
  using(var path=new GraphicsPath())
  using(var b=new SolidBrush(Shade(gold,0x9a400e,.64f))){
   path.AddPolygon(contour);
   g.FillPath(b,path);
   var shade=g.Save();
   if(!regular||contour==skin)g.SetClip(path,CombineMode.Intersect);
   var box=path.GetBounds();
   float span=box.Height/33,wide=box.Width/29;
   float top=box.Top;
   TintLayer(g,path,b,Shade(gold,0xcd7720,.53f),.997f,.98f,-.02f*wide,top*.02f+.05f*span);
   TintLayer(g,path,b,Shade(gold,0xe2a039,.50f),.976f,.943f,-.29f*wide,top*.057f+.09f*span);
   TintLayer(g,path,b,gold,.932f,.839f,-.84f*wide,top*.161f+.15f*span);
   if(glow>0){
    int alpha=(int)(glow*255);
    if(contour==skin)g.TranslateTransform((float)lean*23,0);
    if(!regular){
     g.TranslateTransform(box.Left+box.Width*.5f,top);
     g.ScaleTransform(wide,span);g.TranslateTransform(0,20);
    }
    // Broad planes of warm reflected light, with a smaller glint on the upper left.
    using(var light=new GraphicsPath()){
     light.AddBezier(-13.4f,-2.7f,-12.3f,-11.5f,-5.6f,-19.85f,.2f,-19.85f);
     light.AddBezier(.2f,-19.85f,4.5f,-19.85f,8.8f,-15.2f,10.7f,-10.4f);
     light.AddBezier(10.7f,-10.4f,6.7f,-15.4f,2.3f,-16.3f,-.8f,-15.9f);
     light.AddBezier(-.8f,-15.9f,-8,-15.1f,-11.4f,-7.3f,-13.4f,-2.7f);
     b.Color=Color.FromArgb(alpha,Shade(gold,0xfff1b9,.57f));g.FillPath(b,light);
    }
    b.Color=Color.FromArgb(alpha,Shade(gold,0xfff9cb,.83f));
    g.FillEllipse(b,-5.6f,-18.6f,4.6f,1.25f);
    g.FillEllipse(b,-6.9f,-17.2f,1.1f,.74f);
    b.Color=Color.FromArgb(alpha,Shade(gold,0xffedab,.41f));g.FillEllipse(b,-10.1f,-7.7f,3.45f,5.65f);
    b.Color=Color.FromArgb(alpha,Shade(gold,0xffedab,.32f));g.FillEllipse(b,6.1f,-7.5f,3.6f,6f);
   }
   g.Restore(shade);
  }
 }
 void CelDraw(Graphics g,double t,float laugh,float ease,float depth){
  int form=CelForm;
  var contour=Flex(t);
  float tx=form==2?-5:0,ty=form==0?-13.5f:form==7?-12.5f:form==8?-7:form==3?0:form==2?-4:form==4?-2:form==6?-6:-3;
  float spacing=form==5?2.55f:form==2?3.2f:4.7f;
  CelKind target=form==0?Member:CelKind.None;
  if(form==0)FamilyEyes(Member,out tx,out ty,out spacing);
  if(Variant==2){ty=-4.6f;spacing=3.5f;}else if(Variant==1){ty=-18;spacing=3.1f;}
  if(parts!=target){
   formerParts=parts;formerSize=partSize;
   parts=target;
  }
  partSize=Math.Min(1,Math.Max(0,(ease-.24f)/.76f));
  float oldSize=formerSize*Math.Max(0,1-ease*1.55f);
  if(oldSize<=0){formerParts=CelKind.None;formerSize=0;}
  eyeX=startX+(tx-startX)*ease;eyeY=startY+(ty-startY)*ease;gap=startGap+(spacing-startGap)*ease;
  float x=eyeX+lookX*.27f,y=Math.Min(eyeY+lookY*.21f,8-14*depth);
  if(contour!=current)x-=(float)((eyeY-9)*lean);
  if(laugh>0&&Member!=CelKind.None){
   LaughBody(g,t,laugh,contour,x,y,depth);
   return;
  }
  float glow=form==0?ease:Math.Max(0,(-startY-12)/1.5f)*(1-ease);
  FamilyParts(g,t,formerParts,oldSize,false,mode==0,laugh);
  FamilyParts(g,t,parts,partSize,false,mode==0,laugh);
  CelBody(g,contour,form==0&&ease>=.999f&&Member<=CelKind.Egg&&Variant==0,parts==CelKind.Twirl?0:Math.Min(1,glow));
  if(Variant>0)PaintVariant(g,Variant,t,ease);
  if(formerParts==CelKind.Twirl)TwirlBands(g,contour,oldSize);
  if(parts==CelKind.Twirl)TwirlBands(g,contour,partSize);
  FamilyParts(g,t,formerParts,oldSize,true,mode==0,laugh);
  FamilyParts(g,t,parts,partSize,true,mode==0,laugh);
  CelFace(g,t,laugh,x,y,gap,mode==0);
 }
 void CelFace(Graphics g,double t,float laugh,float x,float y,float spacing,bool asleep){
  bool tiny;
  using(var matrix=g.Transform)tiny=Math.Abs(matrix.Elements[0])<1.85f;
  bool scaredFace=mood==Mood.受惊&&!asleep,sad=!asleep&&(mood==Mood.孤单||mood==Mood.哭泣||mood==Mood.气鼓鼓);
  float blink=(float)Math.Max(0,1-Math.Abs((t+index*1.83)%(3.1+index*.22)-.18)/.112);
  float shutBy=(float)Math.Max(shut,Math.Max(blink,laugh));
  if(mood==Mood.困倦||gesture==Gesture.Rub)shutBy=Math.Max(.55f,shutBy);
  float k=Math.Min(1,spacing/3.9f);
  var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(k,k);
  using(var b=new SolidBrush(dress.Edge))
  using(var pen=new Pen(Color.FromArgb(104,56,18),tiny?.88f:.36f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
   for(int sign=-1;sign<=1;sign+=2){
    float ex=sign*spacing/k;
    float r=(scaredFace?2.1f:1.79f)+(tiny?.34f:0);
    float h=r*(1.03f-shutBy);
    if(asleep||h<.43f||t<shamUntil&&(!peeking||sign<0)){
     float curve=asleep?1.05f:-1.15f;
     pen.Width=tiny?.95f:.49f;g.DrawBezier(pen,ex-r*.83f,0,ex-r*.42f,curve,ex+r*.42f,curve,ex+r*.83f,0);
    }else{
     b.Color=Shade(dress.Cloth,0xa75a13,.46f);g.FillEllipse(b,ex-r-.19f,-h-.09f,2*r+.38f,h*2+.58f);
     b.Color=Shade(dress.Edge,0x172e10,.52f);g.FillEllipse(b,ex-r,-h,2*r,2*h);
     b.Color=dress.Edge;g.FillEllipse(b,ex-r*.93f,-h*.97f,r*1.82f,1.69f*h);
     b.Color=Shade(dress.Edge,0xbcce67,.47f);g.FillEllipse(b,ex-r*.64f,-h*.89f,r*1.17f,.42f*h);
     float px=ex+lookX*.176f-sign*.125f,py=.085f+lookY*.166f;
     b.Color=Color.FromArgb(12,19,11);g.FillEllipse(b,px-r*.535f,py-h*.56f,r*1.07f,h*1.12f);
     if(!tiny)g.FillEllipse(Brushes.Ivory,px-.57f,py-h*.37f,.34f,.33f);
    }
    if(mood==Mood.气鼓鼓&&!asleep){
     pen.Width=.57f;g.DrawLine(pen,ex-sign*1.3f,-1.9f,ex+sign*1.45f,-2.88f);
    }
    if(mood==Mood.哭泣&&!asleep){
     float fall=(float)((t*1.48+.26*sign)%1);
     b.Color=Color.FromArgb(205,88,181,245);g.FillEllipse(b,ex-1.15f,1,2.3f,1);
     float dx=ex+sign*(.4f+fall*2),dy=1.3f+fall*fall*15;
     g.FillEllipse(b,dx-1,dy,2,2.55f);g.FillEllipse(Brushes.White,dx-.55f,dy+.46f,.57f,.77f);
    }
   }
   const float lip=2.76f;
   puppetMouth=new PointF(x,y+lip*k);
   if(!asleep&&(scaredFace||chewing||eatEnd>t||laugh>0)){
    float w=scaredFace?1.08f:laugh>0?3+2*laugh:2.4f;
    float h=scaredFace?2.25f:laugh>0?1.15f+laugh*(3.35f+.85f*(float)Math.Sin(t*21)):1.4f+2*(float)Math.Abs(Math.Sin(t*11));
    using(var smile=new GraphicsPath()){
     smile.AddBezier(-w,lip,w*-.42f,lip+(scaredFace?-1.4f:.7f),w*.42f,lip+(scaredFace?-1.4f:.7f),w,lip);
     smile.AddBezier(w,lip,w*.91f,lip+h,-w*.91f,lip+h,-w,lip);
     b.Color=Color.FromArgb(81,38,15);g.FillPath(b,smile);
    }
   }else{
    float curve=sad?-.96f:.57f,at=lip+(sad?.8f:0);
    pen.Width=tiny?.76f:.34f;
    if(!tiny){
     pen.Color=Shade(dress.Cloth,0xfff4c0,.7f);
     g.DrawBezier(pen,-2.75f,at-.35f,-1,at+curve-.37f,1,at+curve-.37f,2.75f,at-.35f);
    }
    pen.Color=Color.FromArgb(113,60,22);g.DrawBezier(pen,-2.9f,at,-1,at+curve,1,at+curve,2.9f,at);
   }
  }
  g.Restore(save);
 }
}
