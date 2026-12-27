using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public partial class Mind {
 public string secret;
 public int practices,completions;
}
partial class World {
 const int Samples=25;
 Patch paper,lesson;
 Point[] pathToWalk;
 int step,speaker,firstStep;
 double waitForPaper;
 bool completing,leftDrawing;
 Point? tip;
 readonly List<Point> stroke=new List<Point>();
 static Point OnPage(Blueprint b,Point pos){
  return new Point(Math.Max(7-b.w/2,Math.Min(b.w/2-7,pos.X-b.x)),Math.Max(7-b.h/2,Math.Min(b.h/2-7,pos.Y-b.y)));
 }
 static Point InkSpot(Blueprint b,Point onPage){return new Point(b.x+onPage.X,b.y+onPage.Y-12);}
 static void Mark(Blueprint b,Point a,Point c,int dye){
  if(a==c)return;
  b.dots.Add(a.X);b.dots.Add(a.Y);b.dots.Add(c.X);b.dots.Add(c.Y);b.dots.Add(dye);
  if(b.dots.Count>2500)b.dots.RemoveRange(0,250);
 }
 void WirePaper(Patch z){
  var win=z.tile.win;
  win.MouseDown+=(o,e)=>{
   if(e.Button!=MouseButtons.Left||!Shifted||Editing||hidden||paused||held!=null||porter!=null)return;
   BeginSign(z,Cursor.Position);
   win.Capture=true;
  };
  win.MouseMove+=(o,e)=>{if(paper==z)ExtendSign(Cursor.Position);};
  win.MouseUp+=(o,e)=>{
   if(e.Button==MouseButtons.Left&&paper==z){ExtendSign(Cursor.Position);FinishSign(clock.Elapsed.TotalSeconds);}
  };
 }
 void BeginSign(Patch z,Point at){
  CancelLesson(z);paper=z;stroke.Clear();tracingBox=false;z.sketch=stroke;ExtendSign(at);
 }
 void ExtendSign(Point pt){
  Point q=OnPage(paper.spec,pt);
  if(stroke.Count>=400||stroke.Count>0&&Distance(stroke.Last(),q)<2)return;
  stroke.Add(q);paper.tile.win.RefreshInk();
 }
 void CancelLesson(Patch z){
  if(paper==z&&paper!=null){
   paper.sketch=null;paper.tile.win.Capture=false;paper.tile.win.RefreshInk();paper=null;stroke.Clear();
  }
  if(lesson==z&&lesson!=null){
   if(moment!=null&&moment.kind==Incident.Sign)EndScene(clock.Elapsed.TotalSeconds);
   lesson=null;pathToWalk=null;
  }
 }
 static Point[] Simplify(IList<Point> points,int n){
  if(points.Count<2)return null;
  var lengths=new double[points.Count];
  for(int i=1;i<points.Count;i++)lengths[i]=lengths[i-1]+Distance(points[i-1],points[i]);
  if(lengths.Last()<14)return null;
  int j=1;var result=new Point[n];
  for(int i=0;i<n;i++){
   double d=i*lengths.Last()/(n-1);
   while(j<points.Count-1&&d>lengths[j])j++;
   double u=(d-lengths[j-1])/Math.Max(.001,lengths[j]-lengths[j-1]);
   result[i]=Offset(points[j-1],(int)Math.Round((points[j].X-points[j-1].X)*u),(int)Math.Round((points[j].Y-points[j-1].Y)*u));
  }
  return result;
 }
 // A learned stroke has fixed-size local offsets. No global mouse history is stored.
 static string Encode(Point[] path){
  return new string(path.SelectMany(a=>new[]{(char)(a.X+225),(char)(a.Y+225)}).ToArray());
 }
 static Point[] Decode(string encoded){
  if(encoded==null||encoded.Length!=2*Samples||encoded.Any(ch=>ch<100||ch>350))return null;
  var path=new Point[Samples];
  for(int i=0;i<Samples;i++)path[i]=new Point(encoded[i*2]-225,encoded[i*2+1]-225);
  return path;
 }
 static bool Match(Point[] original,Point[] sample,int cut){
  double error=0;
  for(int i=0;i<Samples;i++)error+=Distance(original[(int)Math.Round(i*cut/(Samples-1.0))],sample[i]);
  return error/Samples<=5.6&&Distance(original[cut],sample.Last())<10;
 }
 void FinishSign(double t){
  var z=paper;if(z==null)return;
  var path=Simplify(stroke,Samples);CancelLesson(z);
  if(path==null)return;
  for(int i=1;i<Samples;i++)Mark(z.spec,path[i-1],path[i],0);
  lesson=z;pathToWalk=path;waitForPaper=t;leftDrawing=false;
 }
 void PrepareLesson(double t,bool desk){
  if(lesson==null||paper!=null||pathToWalk==null)return;
  if(t-waitForPaper>60){lesson=null;pathToWalk=null;return;}
  if(!desk&&t-waitForPaper<3)leftDrawing=true;
  if(moment!=null||t-waitForPaper<1.45||!testing&&!lesson.tile.win.Exposed)return;
  var b=lesson.spec;
  var pool=pets.Where(a=>FreePet(a,t)).OrderBy(a=>Distance(a.point,lesson.tile.point)).ToArray();
  if(pool.Length==0)return;
  var teacher=pool.Where(p=>!p.Little).OrderBy(p=>p.mind.secret==null?1:0).FirstOrDefault()??pool[0];
  firstStep=0;completing=false;
  foreach(var a in pool){
   var trace=Decode(a.mind.secret);
   if(trace==null||a.mind.practices<2||a.Little)continue;
   int from=Enumerable.Range(9,8).OrderBy(j=>Distance(trace[j],pathToWalk.Last())).First();
   if(!Match(trace,pathToWalk,from))continue;
   firstStep=from;pathToWalk=trace;teacher=a;completing=true;break;
  }
  if(!completing&&leftDrawing){
   for(int i=0;i<pathToWalk.Length;i++)pathToWalk[i]=new Point(-pathToWalk[i].X,pathToWalk[i].Y);
   completing=true;
  }
  var pupil=pool.FirstOrDefault(p=>p!=teacher&&p.Little);
  StartScene(Incident.Sign,t,lesson.tile.point,pupil==null?new[]{teacher}:new[]{teacher,pupil});
  speaker=0;step=firstStep;tip=null;
 }
 static Point PersonalStroke(Blueprint b,Point q,Pet a,int j){
  double r=a.Little?4:1.5;
  return OnPage(b,new Point(b.x+q.X+(int)(r*Math.Sin(j*.62+a.index)),b.y+q.Y+(int)(r*Math.Cos(j*.85+a.index))+(a.Little?4:2)));
 }
 void CopySign(SmallScene s,double t,double dt){
  if(lesson==null||!patches.Contains(lesson)){EndScene(t);return;}
  var b=lesson.spec;var a=s.cast[speaker];
  if(s.cast.Length>1){
   var other=s.cast[1-speaker];other.activity=speaker==0?"看大墨灵怎么写":"看小家伙学会了没有";
   Approach(other,Offset(s.at,(speaker==0?1:-1)*(b.w/2+12),3),a.point,dt);
   other.Act(Gesture.Watch,s.age,a.point);
  }
  a.activity=completing?"帮你补完这一笔":speaker==0?"照着你的笔迹走一遍":"有点歪，不过学会了";
  var local=PersonalStroke(b,pathToWalk[step],a,step);Point goal=InkSpot(b,local);
  bool arrived=Approach(a,goal,goal,dt);a.Act(Gesture.Reach,s.age,goal);
  var foot=OnPage(b,Offset(a.point,0,12));
  if(tip.HasValue&&Distance(tip.Value,foot)>1.5){
   Mark(b,tip.Value,foot,a.mind.dye);lesson.tile.win.RefreshInk();tip=foot;
  }
  if(!arrived)return;
  tip=foot;
  if(++step<pathToWalk.Length)return;
  var m=a.mind;var old=Decode(m.secret);
  if(completing)m.completions++;
  if(!completing||!leftDrawing){
   var pattern=a.Little?pathToWalk.Select((p,i)=>PersonalStroke(b,p,a,i)).ToArray():pathToWalk;
   m.practices=old!=null&&Match(old,pattern,Samples-1)?m.practices+1:1;m.secret=Encode(pattern);
  }
  a.joy=t+3;a.loveUntil=t+1.55;
  Note(a,null,"暗号",completing?"悄悄补完了留在纸上的画":speaker==0?"记下了只画在纸上的暗号":"跟着"+s.lead.Nick+"写了一个歪歪扭扭的暗号",0,12,0,true);
  if(++speaker<s.cast.Length){step=firstStep;tip=null;return;}
  EndScene(t);
 }
 void EnablePaper(Point mouse){
  if(paper!=null||!Shifted||Control.MouseButtons!=MouseButtons.None||Editing||observe||porter!=null||held!=null||pressed!=null||paused)return;
  foreach(var z in patches)if(z.spec.kind==Craft.Paper&&z.tile.win.Exposed&&Math.Abs(mouse.X-z.spec.x)<z.spec.w/2-5&&Math.Abs(mouse.Y-z.spec.y)<z.spec.h/2-5&&
    !avoid.Any(q=>Near(q,mouse))){z.tile.win.Hit(true);break;}
 }
 void ClearInputs(double t){
  card.win.Hit(false);
  foreach(var z in patches)if(z.spec.kind==Craft.Paper)z.tile.win.Hit(false);
  if(paper!=null){
   if(hidden||paused||Editing||porter!=null)CancelLesson(paper);
   else if((Control.MouseButtons&MouseButtons.Left)==0)FinishSign(t);
  }
 }
}
