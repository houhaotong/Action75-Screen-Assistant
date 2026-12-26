using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Approximate the lensed far disk and the foreground gas as separate flows.
// Cache geometry and spectral colors; only the gas moves between frames.
sealed class BlackHole {
 const int W=210,H=200,N=512;
 static readonly BlackHole[] styles=new BlackHole[3];
 static readonly float[] gas=MakeGas();
 struct Sample {
  public int back,front;
  public float arch,band,light,shadow;
 }
 readonly Sample[] map=new Sample[W*H];
 readonly int[] pixels=new int[W*H],palette=new int[1024];
 readonly Bitmap frame=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
 long last=-1;
 static double Bell(double x){return Math.Exp(-x*x);}
 static double Unit(double x){return Math.Max(0,Math.Min(1,x));}
 static float[] MakeGas(){
  var rng=new Random(752);
  var field=new float[N*N];
  for(int scale=64;scale>=1;scale/=2){
   var noise=new float[N*N];
   for(int i=0;i<noise.Length;i++)noise[i]=(float)(rng.NextDouble()-.5);
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){
    int a=x/scale,b=y/scale;
    float u=x%scale/(float)scale,v=y%scale/(float)scale;
    int next=(a+1)%(N/scale),row=(b+1)%(N/scale);
    field[y*N+x]+=(float)Math.Pow(scale,.18)*(
     (1-v)*((1-u)*noise[b*N+a]+u*noise[b*N+next])+
     v*((1-u)*noise[row*N+a]+u*noise[row*N+next]));
   }
  }
  for(int i=0;i<field.Length;i++)field[i]=(float)Math.Exp(field[i]*.62);
  return field;
 }
 static int UV(double u,double v){return (((int)v&511)<<9)|((int)u&511);}
 BlackHole(int style){
  bool red=style==2,blue=style==1;
  double radius=red?35:40;
  for(int i=0;i<palette.Length;i++){
   double v=i/160.0;
   int r=(int)(255*(1-Math.Exp(-v*(blue?1.03:2.2))));
   int g=(int)(255*(1-Math.Exp(-v*(red?.36:blue?1.25:1.02))));
   int b=(int)(255*(1-Math.Exp(-v*(red?.09:blue?2.2:.46))));
   palette[i]=(r<<16)|(g<<8)|b;
  }
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){
   double u=x+.5-W/2,v=y+.5-H/2,r=Math.Sqrt(u*u+v*v),a=Math.Atan2(v,u);
   double edge=Unit((105-Math.Abs(u))/19)*Unit((98-Math.Abs(v))/20);
   double beam=1-(red?.77:.42)*u/Math.Max(1,r);
   double warp=1.4*Math.Sin(a*5+r*.25)+.65*Math.Sin(a*11-r*.45);
   double d=r-radius;
   double h=red?29:blue?13:8;
   double disk=v-h*Math.Sqrt(Math.Max(0,1-u*u/11200));
   double width=red?13:blue?5:2.1;
   double bend=Math.Sqrt(u*u+v*v*(1+.65*Bell(v/23)))-radius;
   double arch=red?Bell((d-14)/17)*1.18:
    (v<0?1:.07)*(.9*Bell((bend-13)/9)+.31*Bell((bend-22)/17));
   double band=Bell(disk/width)*1.45+.42*Bell(disk/(width*2.2));
   double flare=(red?.38:1.9)*Bell(d/.85)+.28*Bell(d/3)+.12*Bell((d-13)/24);
   double fade=Unit((d+1)/3);
   double glow=Bell(disk/(width*3))*.12*(red?fade:1);
   map[y*W+x]=new Sample{
    back=UV(a*N/(2*Math.PI)+d*2,3.4*(d+warp)),
    front=UV(u*1.7+disk*2,3.8*disk+2*Math.Sin(u*.075+disk*.35)+.0007*u*u),
    arch=(float)(arch*beam*edge*fade),
    band=(float)(band*edge*(1-u/220)*(red?Unit((d+4)/12):1)),
    light=(float)((flare*beam+glow)*edge),
    shadow=(float)(Unit((99-r)/41)*edge)
   };
  }
 }
 static float Flow(int uv,int shift){
  return gas[(uv&~511)|((uv+shift)&511)];
 }
 void Render(long tick){
  int t=(int)(tick%512);
  for(int i=0;i<pixels.Length;i++){
   var p=map[i];
   float energy=p.light+p.arch*Flow(p.back,t*2)+p.band*Flow(p.front,-t*3);
   int rgb=palette[Math.Min(1023,(int)(energy*160))];
   int alpha=Math.Max((int)(p.shadow*255),Math.Max(rgb>>16,rgb&255));
   pixels[i]=(alpha<<24)|rgb;
  }
  var bits=frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,frame.PixelFormat);
  try{Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);}finally{frame.UnlockBits(bits);}
  last=tick;
 }
 public static void Draw(Graphics g,int style,double time){
  lock(styles){
   var fx=styles[style]??(styles[style]=new BlackHole(style));
   long tick=(long)(time*30);
   if(tick!=fx.last)fx.Render(tick);
   g.DrawImage(fx.frame,-W/2,-H/2,W,H);
  }
 }
}
