using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using A=LittleArt;

static class Costume {
 static readonly int[] colors={0x13121d,0x31285d,0xbf526b,0xd77536,0x197d7a,0xf9f6e8,0xffce50,0x242238,0xefe1fa,0x26655a,0x213057,0x672e52,0x2a224e};
 public static Color Tone(int id){return id>0&&id<colors.Length?A.C(colors[id]):Pet.Colors[0];}
 static float Sin(double t){return (float)Math.Sin(t);}
 static void Petal(Graphics g,float x,float y,float size,double time){
  for(int i=0;i<5;i++)A.Dot(g,A.C(0xff9ab1),x+size*Sin(i*1.257+time),y+size*Sin(i*1.257+time+1.57),size*.86f);
  A.Dot(g,A.cream,x,y,size*.74f);
 }
 public static void Detail(Graphics g,GraphicsPath path,int id,double t,bool small,bool hat){
  if(id<1||id>12)return;
  var save=g.Save();g.SetClip(path,CombineMode.Intersect);
  float wave=Sin(t*2);
  switch(id){
   case 1:case 10:case 12:
    if(id==10){
     for(int i=0;i<4;i++){
      A.Curve(g,Color.FromArgb(134,i%2==0?A.sea:A.C(0xa48dff)),2.1f,-17,10+i*1.7f,0,5+i*1.6f+wave,10,17-i*4,20,2+i*2);
     }
    }else A.Oval(g,id==12?A.C(0x7151ad):A.C(0x504e96),5,16,41,14);
    for(int k=0;k<12;k++){
     float x=k*23%30-14,y=k*13%23-12;
     if(y>-6&&y<7&&Math.Abs(x)<10)continue;
     A.Star(g,k%2==0?A.gold:A.cream,x,y,1.15f+.59f*Sin(t*3+k));
    }
    if(id==1)A.Star(g,A.gold,9,-6,2.9f+.47f*wave);break;
   case 2:
    A.Oval(g,A.C(0xffecd3),-3,-15,42,16);
    for(int j=0;j<4;j++)A.Dot(g,A.C(0xffecd3),-12+j*7,-9,2.7f+j%3*.76f);
    for(int k=0;k<6;k++)A.Dot(g,A.C(0xf68998),-12+k*5,8+k%2*3,1.18f);break;
   case 3:
    var brown=A.C(0x9e4d30);
    for(int i=-1;i<=1;i++)A.Line(g,brown,2.1f,i*4,-15,i*3,i==0?-6:-8);
    A.Oval(g,A.C(0xffdb9a),0,16,28,16);
    for(int i=-1;i<=1;i+=2)for(int j=0;j<2;j++)A.Line(g,brown,1.53f,i*16,1+5*j,i*11,2+3*j);
    break;
   case 4:
    for(int i=0;i<3;i++)for(int j=0;j<5;j++){
     float y=7+i*2.8f+wave*.7f;
     A.Curve(g,i==1?A.milk:A.C(0x80ebcc),1.3f,-20+j*9,y,-17+j*9,y-4,-16+j*9,y+4,-11+j*9,y);
    }
    A.Rim(g,A.cream,1.2f,8,-6,2.3f);A.Dot(g,A.milk,12,-2,1.2f);break;
   case 5:
    for(int i=-1;i<=1;i+=2){
     A.Oval(g,A.C(0xa58e86),i*8,-.1f,6.6f,10.5f);
     A.Oval(g,A.C(0xcdb8aa),i*7,-1,6.3f,9.2f);
    }
    A.Oval(g,A.ink,0,15,36,11);break;
   case 6:
    for(int i=-1;i<=1;i+=2){A.Oval(g,A.C(0x603b29),i*16,1,10,34);A.Oval(g,A.C(0xb87425),i*8,-14,4,10);}
    A.Oval(g,A.C(0xffedb2),0,13,16,8);break;
   case 7:
    A.Curve(g,A.C(0xe44545),5,-18,7,-4,13,6,7,20,5);
    A.Curve(g,A.C(0xffc464),.98f,-18,6,-4,12,6,6,20,4);break;
   case 8:
    A.Oval(g,A.milk,1,12,24,10);A.Dot(g,A.C(0xff97a2),-10,4,1.9f);A.Dot(g,A.C(0xff97a2),10,4,1.9f);break;
   case 9:
    A.Oval(g,A.C(0x8ac358),0,14,38,13);A.Oval(g,A.C(0x459977),-4,14,24,10);A.Dot(g,A.cream,1,10,1.2f);break;
   case 11:
    A.Poly(g,A.rose,-18,5,-11,10,-6,7,-1,10,5,8,8,5,16,8,17,17,-18,17);
    for(int i=0;i<6;i++)A.Dot(g,A.gold,-13+i*5,9+2*Sin(t*3+i),1.18f);
    A.Rim(g,A.C(0xffbd90),1,8,-8,1.8f);break;
  }
  g.Restore(save);
  if(small)return;
  if(id==7){A.Poly(g,A.rose,11,8,21,3+wave,21,9+wave,13,11);A.Dot(g,A.gold,11,8,2.3f);}
  if(hat)return;
  switch(id){
   case 2:Petal(g,7,-12.2f,2.9f,t*.18);A.Oval(g,A.sea,12,-15,6,3);break;
   case 3:
    for(int i=-1;i<=1;i+=2){
     A.Poly(g,A.milk,i*14,-6,i*12,-18,i*4,-11);
     A.Poly(g,Tone(id),i*13,-5,i*11.5f,-16,i*4,-10);
     A.Poly(g,A.C(0xffb183),i*11,-9,i*11,-13,i*8,-10);
    }break;
   case 5:
    for(int i=-1;i<=1;i+=2){A.Dot(g,A.milk,10*i,-11,5.3f);A.Dot(g,A.ink,10*i,-11,4.6f);}
    break;
   case 6:
    for(int i=-1;i<=1;i+=2){A.Line(g,A.ink,1.1f,i*3,-12,i*(6+wave),-18);A.Dot(g,A.ink,i*(6+wave),-18,1.95f);}
    break;
   case 8:
    for(int i=-1;i<=1;i+=2){
     save=g.Save();g.TranslateTransform(i*5,-11);g.RotateTransform(i*(13+wave*6));
     A.Oval(g,A.milk,0,-5.5f,7.6f,18.5f);A.Oval(g,A.C(0xf598b5),0,-7,3.1f,11);g.Restore(save);
    }break;
   case 9:
    A.Oval(g,A.milk,-1,-12,32,9.5f);A.Oval(g,A.C(0x8dca65),-1,-12,31,8);
    A.Line(g,A.leaf,2,-2,-13,-5,-18);A.Oval(g,A.C(0x4ba577),-7,-18,8,4);
    A.Dot(g,A.milk,8,-13,2);break;
   case 10:
    A.Curve(g,A.C(0x8deee4),1.4f,-15,-10,-9,-23,1,-27,7,-13);A.Star(g,A.milk,0,-20+wave,3.6f);break;
   case 11:
    A.Dot(g,A.rose,3,-13+wave,3.8f);A.Dot(g,A.gold,-1,-19-wave,2.6f);A.Dot(g,A.rose,5,-22+wave,1.55f);break;
   case 12:
    A.Dot(g,A.gold,3,-17,6);A.Dot(g,Tone(id),5,-19,4.8f);A.Star(g,A.cream,10,-16,2.2f+wave*.5f);
    break;
  }
 }
}

partial class Pet {
 public int coat,dwelling;
 public double delivered;
 public void DriftMail(Graphics g,double t){
  if(delivered<=t||mode==0||busy||held||perched||flying||seated>=0)return;
  MailIcon(g,17,-20+2*Wave(t*3),1,t);
 }
 public static void MailIcon(Graphics g,float x,float y,float zoom,double t){
  var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(zoom,zoom);g.RotateTransform(21+8*Wave(t*5));
  A.Box(g,A.milk,-6,-6,12,16,4);A.Box(g,A.sea,-5,-5,10,14,3);
  A.Box(g,A.cream,-3,-3,6,9,1);A.Heart(g,A.rose,0,1,2);
  A.Box(g,A.cream,-4,-9,8,5,1);A.Box(g,A.C(0xc3834a),-3,-11,6,4,1);
  A.Star(g,A.gold,-10,-4,3.2f+Wave(t*5));g.Restore(s);
 }
 static GraphicsPath NewGlass(int style){
  var b=new GraphicsPath();
  if(style==1){
   b.AddBezier(-39,-26,-38,-2,-65,27,-40,40);
   b.AddBezier(-40,40,-19,47,24,47,40,40);b.AddBezier(40,40,65,27,38,-2,39,-26);
  }else if(style==2){
   b.AddLine(-40,-31,-33,38);b.AddBezier(-33,38,-22,48,24,48,33,38);b.AddLine(33,38,40,-31);
  }else if(style==3){
   b.AddBezier(-56,17,-72,-54,37,-47,63,4);b.AddBezier(63,4,70,45,-45,63,-56,17);
  }else if(style==4){
   b.AddBezier(-33,-32,-57,-7,-53,17,-32,38);b.AddLine(-32,38,32,38);b.AddBezier(32,38,53,17,57,-7,33,-32);
  }else if(style==5){
   b.AddPolygon(Poly(-47,-25,47,-25,45,38,39,42,-39,42,-45,38));
  }else{b.AddEllipse(-48,-42,96,86);}
  b.CloseFigure();return b;
 }
 void HouseBack(Graphics g,double t){
  if(dwelling==1){
   for(int i=-1;i<=1;i+=2){
    A.Oval(g,A.leaf,51*i,36,35,14);A.Oval(g,A.sea,48*i,29,18,25);A.Daisy(g,57*i,30,8,t*.35);
   }
  }
  if(dwelling==2){
   A.Line(g,A.milk,9,9,-22,23,-56);A.Line(g,A.rose,6,9,-22,23,-56);
   A.Dot(g,A.gold,-37,-27,21);A.Dot(g,A.cream,-37,-27,18);
   for(int i=0;i<6;i++){
    float x=Wave(i*Math.PI/3)*11,y=Wave(i*Math.PI/3+1.57)*11;A.Dot(g,A.gold,-37+x,-27+y,5.2f);
   }
  }
  if(dwelling==3){
   float y=Wave(t*2)*4;
   A.Poly(g,A.C(0x5599b9),-43,12,-69,9,-88,-14+y,-69,-12+y,-58,-3,-57,-23+y,-43,-30+y,-42,-6);
   for(int j=0;j<3;j++){
    float x=7+13*j;
    A.Curve(g,A.C(0xb9ebfb),3,22,-25,18,-42,x,-53,x,-47);
    A.Dot(g,A.milk,x,-46+3*Wave(t*2+j),2.6f);
   }
  }
  if(dwelling==4)A.Rim(g,A.C(0x553d50),3,0,-42,14);
  if(dwelling==6){
   A.Dot(g,A.C(0x3a4a72),0,-35,23);
   for(int i=0;i<7;i++)A.Star(g,A.gold,16*Wave(i*2.4),-32-15*Wave(i*1.2),2.8f);
  }
 }
 void HouseTrim(Graphics g,double t){
  Color dark=A.C(0x273952);
  switch(dwelling){
   case 1:
    using(var roof=new GraphicsPath()){
     roof.AddBezier(-62,-19,-60,-67,55,-78,62,-19);
     roof.AddBezier(62,-19,45,-9,-48,-9,-62,-19);
     using(var edge=new Pen(A.cream,4))g.DrawPath(edge,roof);
     using(var b=new SolidBrush(A.rose))g.FillPath(b,roof);
    }
    for(int i=0;i<5;i++)A.Oval(g,A.cream,(i-2)*22,-28-13*(i%2),13,10);
    A.Oval(g,A.cream,0,-49,19,9);break;
   case 2:
    A.Box(g,A.C(0xe5ab4c),-45,-34,90,10,5);A.Box(g,A.cream,-43,-34,86,6,3);
    A.Curve(g,A.gold,4,-34,34,-17,43,18,43,34,34);
    for(int j=0;j<4;j++)A.Rim(g,A.milk,1.2f,22+j%2*5,-15+j*13+Wave(t*3+j)*3,2.8f);break;
   case 3:
    A.Dot(g,dark,47,0,4.5f);A.Dot(g,A.cream,48,-1,1.72f);A.Oval(g,A.C(0xff9aae),43,8,9,4);
    A.Oval(g,A.C(0x6ab7d1),-22,35,33,15);A.Curve(g,A.cream,3,-40,28,-23,29,-13,46,2,38);break;
   case 4:
    foreach(int s in new[]{-1,1}){
     A.Curve(g,A.C(0xd75847),3,s*24,-33,s*39,-16,s*37,24,s*24,38);
     A.Box(g,dark,-35,s<0?-37:35,70,9,4);
     A.Star(g,A.gold,s*45,5+Wave(t*2+s*3)*6,7);
    }
    A.Box(g,A.gold,-13,40,26,5,2);A.Line(g,A.rose,4,0,44,0,54);break;
   case 5:
    A.Box(g,dark,-55,37,110,9,4);A.Box(g,A.C(0xa25c54),-52,37,104,4,2);
    for(int s=-1;s<=1;s+=2){
     A.Line(g,A.C(0xa75750),6,s*46,-24,s*46,37);
     A.Line(g,dark,1.5f,s*60,-27,s*60,-11);A.Oval(g,A.rose,s*60,-8,12,16);
     A.Box(g,A.gold,s*60-5,-11,10,4,2);
    }
    A.Poly(g,dark,-71,-31,-40,-32,0,-54,40,-32,71,-31,45,-18,-45,-18);
    A.Curve(g,A.C(0xe79cae),3,-66,-29,-41,-20,35,-20,66,-29);
    A.Dot(g,A.gold,0,-54,4.2f);
    for(int i=0;i<5;i++)A.Dot(g,A.C(0xffb7ca),-26+Wave(i*1.257f)*5,-35+Wave(i*1.257f+1.57)*5,4);
    break;
   case 6:
    A.Box(g,dark,-36,36,72,10,4);A.Box(g,A.gold,-35,38,70,2.8f,1);
    var s2=g.Save();g.RotateTransform(-18+3*Wave(t));
    using(var p=new Pen(A.gold,3))g.DrawArc(p,-70,-15,140,30,329,242);
    A.Dot(g,A.C(0xed8f83),58,9,8);A.Star(g,A.cream,-49,11,8);
    g.Restore(s2);A.Dot(g,A.gold,0,-42,11);A.Dot(g,dark,4,-45,9);
    A.Star(g,A.milk,7,-40,4);break;
  }
 }
}
