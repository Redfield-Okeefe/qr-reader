using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Aosf.QrReader.Imaging
{
    public sealed class ImageQr
    {
        public bool[,] Matrix { get; private set; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Size { get; private set; }
        public string Sampling { get; private set; }
        public double[] Corners { get { return (double[])corners.Clone(); } }
        readonly double[] corners; // TL, TR, BR, BL; x,y in source image pixels
        internal ImageQr(bool[,] matrix,double x,double y,double size,string sampling,double[] geometry)
        { Matrix=matrix; X=x; Y=y; Size=size; Sampling=sampling; corners=(double[])geometry.Clone(); }
    }
    // Coordinates: grayscale[y,x], matrix[row,column]. No external QR/image dependency.
    public static partial class ImageDetector
    {
        sealed class P { internal double X,Y,M; internal int Hits; }
        sealed class Triple { internal P A,B,C; internal double Score; }
        static double Dist(P a,P b){double x=a.X-b.X,y=a.Y-b.Y;return Math.Sqrt(x*x+y*y);}
        static bool Ratio(int[] r,out double m)
        {
            m=r.Sum()/7.0; if(m<1.4)return false;
            for(int i=0;i<5;i++)if(Math.Abs(r[i]-(i==2?3:1)*m)>(i==2?1.5:.8)*m)return false;
            return true;
        }
        static bool Cross(bool[,] b,int x,int y,bool vertical,out double center,out double module)
        {
            center=module=0;int limit=vertical?b.GetLength(0):b.GetLength(1),p=vertical?y:x;
            Func<int,bool> at=i=>vertical?b[i,x]:b[y,i];
            if(p<0||p>=limit||!at(p))return false;
            int[] r=new int[5];int l=p,h=p+1;
            while(l>=0&&at(l)){r[2]++;l--;}while(h<limit&&at(h)){r[2]++;h++;}
            center=(l+h)/2.0;
            for(int i=1;i>=0;i--){bool black=i==0;while(l>=0&&at(l)==black){r[i]++;l--;}}
            for(int i=3;i<=4;i++){bool black=i==4;while(h<limit&&at(h)==black){r[i]++;h++;}}
            if(l<0||h>=limit)return false;
            return Ratio(r,out module);
        }
        static List<P> Find(bool[,] b,CancellationToken ct)
        {
            int h=b.GetLength(0),w=b.GetLength(1);var points=new List<P>();
            for(int y=0;y<h;y++){
                ct.ThrowIfCancellationRequested();int[] runs=new int[5];int count=0,start=0;bool black=b[y,0];
                for(int x=1;x<=w;x++){
                    if(x<w&&b[y,x]==black)continue;
                    if(count<5)runs[count++]=x-start;else{Array.Copy(runs,1,runs,0,4);runs[4]=x-start;}
                    double m;
                    if(black&&count==5&&Ratio(runs,out m)){
                        int cx=(int)Math.Round(x-runs[4]-runs[3]-(runs[2]+1)/2.0);double cy,my,xx,mx;
                        if(cx>=0&&cx<w&&Cross(b,cx,y,true,out cy,out my)&&Math.Abs(my-m)<m*.7){
                            int iy=(int)Math.Round(cy);
                            if(iy>=0&&iy<h&&Cross(b,cx,iy,false,out xx,out mx)&&Math.Abs(mx-my)<my*.7){
                                double scale=(mx+my)/2;var p=points.FirstOrDefault(q=>Math.Abs(q.X-xx)<2*scale&&Math.Abs(q.Y-cy)<2*scale&&Math.Abs(q.M-scale)<scale*.6);
                                if(p!=null){int n=++p.Hits;p.X+=(xx-p.X)/n;p.Y+=(cy-p.Y)/n;p.M+=(scale-p.M)/n;}
                                else if(points.Count<512)points.Add(new P{X=xx,Y=cy,M=scale,Hits=1});
                            }
                        }
                    }
                    if(x<w){black=b[y,x];start=x;}
                }
            }
            return points.Where(p=>p.Hits>=2).OrderByDescending(p=>p.Hits/Math.Max(1,p.M)).Take(72).ToList();
        }
        static IEnumerable<Triple> Triples(List<P> p)
        {
            var list=new List<Triple>();
            for(int i=0;i<p.Count;i++)for(int j=0;j<p.Count;j++)for(int k=j+1;k<p.Count;k++){
                if(i==j||i==k)continue;P a=p[i],b=p[j],c=p[k];double u=Dist(a,b),v=Dist(a,c),m=(a.M+b.M+c.M)/3;
                if(Math.Min(u,v)<12*m||Math.Max(u,v)>190*m||Math.Abs(u-v)>Math.Min(u,v)*.38)continue;
                if(new[]{a.M,b.M,c.M}.Max()>new[]{a.M,b.M,c.M}.Min()*1.7)continue;
                double dot=((b.X-a.X)*(c.X-a.X)+(b.Y-a.Y)*(c.Y-a.Y))/(u*v);if(Math.Abs(dot)>.32)continue;
                if((b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X)<0){P t=b;b=c;c=t;}
                list.Add(new Triple{A=a,B=b,C=c,Score=Math.Abs(dot)+Math.Abs(u-v)/Math.Max(u,v)});
            }
            return list.OrderBy(t=>t.Score).Take(2500);
        }
        static bool SampleAt(bool[,] b,double x,double y,out bool value)
        {int ix=(int)Math.Round(x),iy=(int)Math.Round(y);value=false;if(ix<0||iy<0||ix>=b.GetLength(1)||iy>=b.GetLength(0))return false;value=b[iy,ix];return true;}
        static bool[,] Sample(bool[,] b,Triple t,int n,double dx,double dy)
        {
            var a=t.A;double ux=(t.B.X-a.X)/(n-7),uy=(t.B.Y-a.Y)/(n-7),vx=(t.C.X-a.X)/(n-7),vy=(t.C.Y-a.Y)/(n-7);
            var matrix=new bool[n,n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                double s=x-3.0,r=y-3.0,weight=(s/(n-7))*(r/(n-7));bool bit;
                if(!SampleAt(b,a.X+s*ux+r*vx+weight*dx,a.Y+s*uy+r*vy+weight*dy,out bit))return null;matrix[y,x]=bit;
            }
            return matrix;
        }
        static double Timing(bool[,] a)
        {
            int n=a.GetLength(0),hits=0,total=0;for(int i=8;i<n-8;i++){if(a[6,i]==(i%2==0))hits++;if(a[i,6]==(i%2==0))hits++;total+=2;}return hits/(double)total;
        }
        // Bottom-right alignment search: local 5x5 template. Full projective and all-alignment grid are later phases.
        static bool Corner(bool[,] b,Triple t,int n,out double dx,out double dy)
        {
            dx=dy=0;if(n<25)return false;double ux=(t.B.X-t.A.X)/(n-7),uy=(t.B.Y-t.A.Y)/(n-7),vx=(t.C.X-t.A.X)/(n-7),vy=(t.C.Y-t.A.Y)/(n-7);
            double s=n-10,px=t.A.X+s*(ux+vx),py=t.A.Y+s*(uy+vy);int best=21;double bestDistance=double.MaxValue;
            for(int j=-6;j<=6;j++)for(int i=-6;i<=6;i++){
                double ox=(i*ux+j*vx)/2,oy=(i*uy+j*vy)/2;int score=0;
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++){bool v;if(SampleAt(b,px+ox+x*ux+y*vx,py+oy+x*uy+y*vy,out v)&&v==(Math.Max(Math.Abs(x),Math.Abs(y))!=1))score++;}
                double d=i*i+j*j;if(score>best||score==best&&d<bestDistance){best=score;bestDistance=d;dx=ox;dy=oy;}
            }
            if(best<23)return false;double weight=Math.Pow(s/(n-7),2);dx/=weight;dy/=weight;return true;
        }
        static bool[,] Threshold(byte[,] gray,bool local,CancellationToken ct)
        {
            int h=gray.GetLength(0),w=gray.GetLength(1);var b=new bool[h,w];int[] histogram=new int[256];foreach(byte v in gray)histogram[v]++;
            long sum=0;for(int i=0;i<256;i++)sum+=(long)i*histogram[i];long left=0;int count=0,threshold=127;double best=-1;
            for(int i=0;i<255;i++){count+=histogram[i];left+=(long)i*histogram[i];int other=h*w-count;if(count==0||other==0)continue;double d=left/(double)count-(sum-left)/(double)other;double score=(double)count*other*d*d;if(score>best){best=score;threshold=i;}}
            if(!local){for(int y=0;y<h;y++){ct.ThrowIfCancellationRequested();for(int x=0;x<w;x++)b[y,x]=gray[y,x]<=threshold;}return b;}
            var sat=new long[h+1,w+1];for(int y=0;y<h;y++){ct.ThrowIfCancellationRequested();long row=0;for(int x=0;x<w;x++){row+=gray[y,x];sat[y+1,x+1]=sat[y,x+1]+row;}}
            int r=Math.Max(12,Math.Min(64,Math.Min(w,h)/32));for(int y=0;y<h;y++)for(int x=0;x<w;x++){int l=Math.Max(0,x-r),t=Math.Max(0,y-r),rr=Math.Min(w,x+r+1),bb=Math.Min(h,y+r+1);double mean=(sat[bb,rr]-sat[t,rr]-sat[bb,l]+sat[t,l])/(double)((rr-l)*(bb-t));b[y,x]=gray[y,x]<Math.Min(245,mean-12);}
            return b;
        }
        // The caller MUST validate candidate matrices with a real QR decoder (BCH, RS, payload).
        // Results are distinct by location, not payload. Equal payloads at different positions survive.
        public static IReadOnlyList<ImageQr> Scan(byte[,] gray,Func<bool[,],bool> validate,CancellationToken ct=default(CancellationToken))
        {
            if(gray==null||validate==null)throw new ArgumentNullException();int h=gray.GetLength(0),w=gray.GetLength(1);if(h<21||w<21||(long)h*w>16000000)throw new ArgumentException("Unsupported image dimensions (max 16 MP)");
            var output=new List<ImageQr>();
            foreach(bool local in new[]{false,true}){
                ct.ThrowIfCancellationRequested();var b=Threshold(gray,local,ct);var points=Find(b,ct);
                foreach(var t in Triples(points)){
                    ct.ThrowIfCancellationRequested();double u=Dist(t.A,t.B),v=Dist(t.A,t.C),m=(t.A.M+t.B.M+t.C.M)/3,size=(u+v)/2,cx=(t.B.X+t.C.X)/2,cy=(t.B.Y+t.C.Y)/2;
                    if(output.Any(q=>Math.Abs(q.X-cx)<.25*size&&Math.Abs(q.Y-cy)<.25*size&&Math.Abs(q.Size-size)<.35*size))continue;
                    int ver=(int)Math.Round((size/m-10)/4);
                    foreach(int n in Dimensions(b,t,17+4*ver)){
                        ct.ThrowIfCancellationRequested();
                        var affine=Affine(t,n);
                        var a=SampleMapped(b,n,affine,ct);
                        if(a!=null&&Timing(a)>=.65&&validate(a)){
                            output.Add(new ImageQr(a,cx,cy,size,n!=17+4*ver?"Dimension recovery":local?"Adaptive / Affine":"Global / Affine",Corners(affine,n)));break;
                        }
                        Warp projective;
                        bool hasProjective=TryProjective(b,t,n,out projective);
                        if(hasProjective){
                            a=SampleMapped(b,n,projective,ct);
                            if(a!=null&&Timing(a)>=.65&&validate(a)){
                                output.Add(new ImageQr(a,cx,cy,size,"Projective recovery",Corners(projective,n)));break;
                            }
                        }
                        // Missing corner must not suppress the other recovery strategies.
                        var grid=RefineGrid(b,t,n,hasProjective?projective:affine,ct);
                        if(grid!=null){
                            a=SampleMapped(b,n,grid,ct);
                            if(a!=null&&Timing(a)>=.65&&validate(a)){
                                output.Add(new ImageQr(a,cx,cy,size,"Multi-alignment recovery",Corners(grid,n)));break;
                            }
                        }
                        // Retain Phase 4 fallback for locally warped grids.
                        double dx,dy;
                        if(Corner(b,t,n,out dx,out dy)){
                            var fallback=Bilocal(t,n,dx,dy);a=SampleMapped(b,n,fallback,ct);
                            if(a!=null&&Timing(a)>=.65&&validate(a)){
                                output.Add(new ImageQr(a,cx,cy,size,"Alignment recovery",Corners(fallback,n)));break;
                            }
                        }
                    }
                    if(output.Count>=100)return output.AsReadOnly();
                }
            }
            return output.OrderBy(q=>q.Y).ThenBy(q=>q.X).ToList().AsReadOnly();
        }
    }
}
