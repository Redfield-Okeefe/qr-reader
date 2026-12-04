using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace Aosf.QrReader.Imaging
{
    public static partial class ImageDetector
    {
        struct XY
        {
            internal double X,Y;
            internal XY(double x,double y){X=x;Y=y;}
            public static XY operator +(XY a,XY b){return new XY(a.X+b.X,a.Y+b.Y);}
            public static XY operator -(XY a,XY b){return new XY(a.X-b.X,a.Y-b.Y);}
            public static XY operator *(XY a,double b){return new XY(a.X*b,a.Y*b);}
            internal double Length {get{return Math.Sqrt(X*X+Y*Y);}}
        }
        delegate XY Warp(double x,double y);
        static XY Pt(P p){return new XY(p.X,p.Y);}
        static Warp Affine(Triple t,int n)
        {
            XY a=Pt(t.A),u=(Pt(t.B)-a)*(1.0/(n-7)),v=(Pt(t.C)-a)*(1.0/(n-7));
            return (x,y)=>a+u*(x-3)+v*(y-3);
        }
        static Warp Bilocal(Triple t,int n,double dx,double dy)
        {var a=Affine(t,n);return (x,y)=>a(x,y)+new XY(dx,dy)*((x-3)*(y-3)/((n-7.0)*(n-7.0)));}
        static bool[,] SampleMapped(bool[,] b,int n,Warp map,CancellationToken ct)
        {
            var result=new bool[n,n];
            for(int y=0;y<n;y++){
                ct.ThrowIfCancellationRequested();
                for(int x=0;x<n;x++){XY p=map(x,y);bool bit;if(double.IsNaN(p.X)||double.IsInfinity(p.X)||double.IsNaN(p.Y)||double.IsInfinity(p.Y)||!SampleAt(b,p.X,p.Y,out bit))return null;result[y,x]=bit;}
            }
            return result;
        }
        static double[] Corners(Warp map,int n)
        {var a=map(-.5,-.5);var b=map(n-.5,-.5);var c=map(n-.5,n-.5);var d=map(-.5,n-.5);return new[]{a.X,a.Y,b.X,b.Y,c.X,c.Y,d.X,d.Y};}
        // Timing runs supplement finder-width estimates (AOSF dimension correction).
        static IEnumerable<int> Dimensions(bool[,] b,Triple t,int estimated)
        {
            var candidates=new List<int>();
            Action<int> add=n=>{if(n>=21&&n<=177&&n%4==1&&!candidates.Contains(n))candidates.Add(n);};
            estimated=Math.Max(21,Math.Min(177,estimated));
            var map=Affine(t,estimated);
            for(int axis=0;axis<2;axis++)for(int shift=-1;shift<=1;shift++){
                XY a=axis==0?map(7.5,6+shift*.33):map(6+shift*.33,7.5);
                XY z=axis==0?map(estimated-8.5,6+shift*.33):map(6+shift*.33,estimated-8.5);
                int steps=Math.Max(1,(int)Math.Ceiling((z-a).Length*2));bool prev=false;int runs=0;
                for(int i=0;i<=steps;i++){var p=a+(z-a)*(i/(double)steps);bool value;if(!SampleAt(b,p.X,p.Y,out value))break;if(value&&!prev)runs++;prev=value;}
                add(2*runs+15);
            }
            // Try the inexpensive baseline first, then timing estimates and nearby versions.
            if(candidates.Remove(estimated)){}candidates.Insert(0,estimated);
            foreach(int d in new[]{-4,4,-8,8,-12,12})add(estimated+d);
            return candidates;
        }
        // Fit an 8-parameter homography with four correspondences. Normalize QR coordinates
        // to [0,1] before elimination to reduce conditioning problems.
        static Warp Fit(double[] u,double[] v,XY[] p,int n)
        {
            double[,] a=new double[8,9];
            for(int i=0;i<4;i++){
                double x=u[i]/(n-1),y=v[i]/(n-1),px=p[i].X,py=p[i].Y;int r=2*i;
                a[r,0]=x;a[r,1]=y;a[r,2]=1;a[r,6]=-x*px;a[r,7]=-y*px;a[r,8]=px;
                a[r+1,3]=x;a[r+1,4]=y;a[r+1,5]=1;a[r+1,6]=-x*py;a[r+1,7]=-y*py;a[r+1,8]=py;
            }
            for(int j=0;j<8;j++){
                int k=j;for(int i=j+1;i<8;i++)if(Math.Abs(a[i,j])>Math.Abs(a[k,j]))k=i;
                if(Math.Abs(a[k,j])<1e-9)return null;
                for(int i=j;i<9;i++){double tmp=a[j,i];a[j,i]=a[k,i];a[k,i]=tmp;}
                double div=a[j,j];for(int i=j;i<9;i++)a[j,i]/=div;
                for(int i=0;i<8;i++)if(i!=j){double mul=a[i,j];for(int l=j;l<9;l++)a[i,l]-=mul*a[j,l];}
            }
            var h=new double[8];for(int i=0;i<8;i++)h[i]=a[i,8];
            Warp result=(x,y)=>{x/=n-1;y/=n-1;double den=1+h[6]*x+h[7]*y;return new XY((h[0]*x+h[1]*y+h[2])/den,(h[3]*x+h[4]*y+h[5])/den);};
            // Reject poles or extreme projective parameters inside the symbol.
            foreach(double x in new[]{0.0,1.0})foreach(double y in new[]{0.0,1.0})if(1+h[6]*x+h[7]*y<.35||1+h[6]*x+h[7]*y>2.8)return null;
            return result;
        }
        static bool LocateAlignment(bool[,] b,Warp map,int x,int y,int radius,out XY center)
        {
            XY origin=map(x,y),u=map(x+1,y)-origin,v=map(x,y+1)-origin;
            center=origin;int best=0;double bestDistance=double.MaxValue;
            for(int j=-2*radius;j<=2*radius;j++)for(int i=-2*radius;i<=2*radius;i++){
                XY offset=u*(i*.5)+v*(j*.5);int score=0;
                for(int r=-2;r<=2;r++)for(int c=-2;c<=2;c++){
                    XY p=map(x+c,y+r)+offset;bool bit;
                    if(SampleAt(b,p.X,p.Y,out bit)&&bit==(Math.Max(Math.Abs(r),Math.Abs(c))!=1))score++;
                }
                double d=i*i+j*j;if(score>best||score==best&&d<bestDistance){best=score;bestDistance=d;center=origin+offset;}
            }
            return best>=24;
        }
        static bool TryProjective(bool[,] b,Triple t,int n,out Warp map)
        {
            map=null;if(n<25)return false;
            var affine=Affine(t,n);int c=n-7;XY found;
            if(!LocateAlignment(b,affine,c,c,Math.Min(10,Math.Max(3,n/12)),out found))return false;
            map=Fit(new[]{3.0,n-4.0,3.0,c},new[]{3.0,3.0,n-4.0,c},new[]{Pt(t.A),Pt(t.B),Pt(t.C),found},n);
            return map!=null;
        }
        // Alignment positions per QR Model 2. Numeric rule includes special v32 spacing.
        static int[] AlignmentPositions(int n)
        {
            int v=(n-17)/4;if(v==1)return new int[0];int count=v/7+2;
            int step=v==32?26:((v*4+count*2+1)/(2*count-2))*2;
            int[] p=new int[count];p[0]=6;for(int i=count-1,x=n-7;i>=1;i--,x-=step)p[i]=x;return p;
        }
        sealed class Anchor{internal double X,Y;internal XY Delta;}
        static Warp RefineGrid(bool[,] b,Triple t,int n,Warp baseline,CancellationToken ct)
        {
            var positions=AlignmentPositions(n);
            var anchors=new List<Anchor>{new Anchor{X=3,Y=3},new Anchor{X=n-4,Y=3},new Anchor{X=3,Y=n-4}};
            foreach(int y in positions)foreach(int x in positions){
                ct.ThrowIfCancellationRequested();
                if(x==6&&(y==6||y==n-7)||y==6&&x==n-7)continue;
                XY found;if(!LocateAlignment(b,baseline,x,y,2,out found))continue;
                anchors.Add(new Anchor{X=x,Y=y,Delta=found-baseline(x,y)});
            }
            if(anchors.Count<5)return null;
            // Interpolate local offsets by inverse-distance weighting. Finder centers
            // stay fixed; all confidently located alignments contribute.
            return (x,y)=>{
                XY sum=new XY();double weights=0;
                foreach(var anchor in anchors){
                    double dx=x-anchor.X,dy=y-anchor.Y,d=dx*dx+dy*dy;
                    if(d<1e-8)return baseline(x,y)+anchor.Delta;
                    double weight=1/(d*d);sum+=anchor.Delta*weight;weights+=weight;
                }
                return baseline(x,y)+sum*(1/weights);
            };
        }
    }
}
