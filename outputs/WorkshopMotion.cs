using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

// Optional, data-only vector exposure sheet. Each pose is a limited number
// of closed paths in a 200-unit square. Times are cumulative centiseconds.
sealed class LaughMotion {
 static readonly int[] tones={
  0xb47731,0xd19648,0xe5b45c,0xf4c967,0xffdc80,0xffedae,
  0xc59c79,0xe6c9a8,0xffe8c9,0x9d7657,0x77513e,0x51382c,
  0xd89541,0x743914,0x7b4737,0xf4dfca,0x1c0f16,0xfff8e8,0x412e26,0xfdeede
 };
 sealed class Layer {
  internal int color;
  internal GraphicsPath path;
 }
 sealed class Pose {
  internal int until;
  internal Layer[] layers;
 }
 readonly Pose[] poses;
 internal int Count{get{return poses.Length;}}
 internal int Until(int i){return poses[i].until;}
 static void Require(bool condition){if(!condition)throw new InvalidDataException("Invalid vector pose");}
 internal LaughMotion(BinaryReader r){
  Require(r.ReadUInt32()==0x01564c4d);
  int count=r.ReadByte(),last=0;
  Require(count>0&&count<=80);poses=new Pose[count];
  int budget=60000;
  for(int i=0;i<count;i++){
   int until=r.ReadUInt16(),n=r.ReadByte();
   Require(until>last&&until<=356&&n>0&&n<=tones.Length);
   var pose=new Pose{until=until,layers=new Layer[n]};poses[i]=pose;last=until;
   for(int j=0;j<n;j++){
    int color=r.ReadByte(),loops=r.ReadByte();
    Require(color<tones.Length&&loops>0&&loops<=64&&(j==0?color==0:color>pose.layers[j-1].color));
    var path=new GraphicsPath(FillMode.Alternate);
    pose.layers[j]=new Layer{color=color,path=path};
    for(int k=0;k<loops;k++){
     int size=r.ReadUInt16();budget-=size;
     Require(size>=3&&size<=600&&budget>=0);
     var points=new PointF[size];
     for(int h=0;h<size;h++){
      int x=r.ReadUInt16(),y=r.ReadUInt16();
      Require(x<=1600&&y<=1600);
      points[h]=new PointF(x*.125f,y*.125f);
     }
     path.AddClosedCurve(points,color==0?.32f:.29f);
    }
   }
  }
  Require(last==356&&r.BaseStream.Position==r.BaseStream.Length);
 }
 internal static LaughMotion Load(string file){
  try{
   if(!File.Exists(file))return null;
   using(var stream=File.OpenRead(file))using(var r=new BinaryReader(stream)){
    Require(stream.Length<=256*1024);
    return new LaughMotion(r);
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
  return null;
 }
 static readonly Lazy<LaughMotion> local=new Lazy<LaughMotion>(()=>Load(Path.Combine(Application.StartupPath,"..","packs","local","laugh.mlvec")));
 internal static LaughMotion Local{get{return local.Value;}}
 internal int Frame(double seconds){
  double tick=seconds*100+1e-7;
  int i=0;while(i<poses.Length-1&&tick>=poses[i].until)i++;
  return i;
 }
 internal void DrawResident(Graphics g,double age){
  var state=g.Save();
  g.TranslateTransform(0,13);
  g.ScaleTransform(.19f,.19f);
  g.TranslateTransform(-100,-200);
  Draw(g,Frame(age));
  g.Restore(state);
 }
 internal void Draw(Graphics g,int index){
  var pose=poses[index];
  using(var brush=new SolidBrush(Color.White)){
   foreach(var layer in pose.layers){
    brush.Color=Color.FromArgb(unchecked((int)0xff000000)|tones[layer.color]);
    g.FillPath(brush,layer.path);
   }
  }
 }
}
