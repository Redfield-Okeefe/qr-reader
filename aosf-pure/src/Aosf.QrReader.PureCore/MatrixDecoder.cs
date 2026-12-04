using System;
using System.Collections.Generic;
using System.Linq;
namespace Aosf.QrReader.PureCore
{
    public sealed class MatrixResult
    {
        public int Version { get; private set; }
        public string ErrorCorrectionLevel { get; private set; }
        public int Mask { get; private set; }
        public int ErrorsCorrected { get; private set; }
        public bool AosfVersionRepair { get; private set; }
        readonly byte[] bytes; readonly bool[,] repaired;
        public byte[] Bytes { get { return (byte[])bytes.Clone(); } }
        public bool[,] RepairedMatrix { get { return (bool[,])repaired.Clone(); } }
        internal MatrixResult(int version,int level,int mask,int errors,bool fix,byte[] data,bool[,] matrix)
        {Version=version;ErrorCorrectionLevel="LMQH"[level].ToString();Mask=mask;ErrorsCorrected=errors;AosfVersionRepair=fix;bytes=data;repaired=matrix;}
    }
    // Matrix coordinates are [row, column]. No image detection is performed here.
    public static class MatrixDecoder
    {
        static readonly int[] LevelBits={1,0,3,2};
        static int Bch(int value,int shift,int polynomial){int v=value<<shift;for(int i=30;i>=shift;i--)if((v&(1<<i))!=0)v^=polynomial<<(i-shift);return (value<<shift)|v;}
        static int Format(int level,int mask){return Bch((LevelBits[level]<<3)|mask,10,0x537)^0x5412;}
        static int VersionBits(int v){return Bch(v,12,0x1F25);}
        static int Hamming(int a,int b){int v=a^b,c=0;while(v!=0){v&=v-1;c++;}return c;}
        static int NearestFormat(int bits){int result=-1,best=4;for(int l=0;l<4;l++)for(int m=0;m<8;m++){int d=Hamming(bits,Format(l,m));if(d<best){result=l*8+m;best=d;}}return result;}
        static int NearestVersion(int bits){int result=-1,best=4;for(int v=7;v<=40;v++){int d=Hamming(bits,VersionBits(v));if(d<best){result=v;best=d;}}return result;}
        static void FormatPos(int n,int i,bool vertical,out int y,out int x){if(vertical){x=8;y=i<6?i:i<8?i+1:n-15+i;}else{y=8;x=i<8?n-i-1:i==8?7:14-i;}}
        static void ReadFormats(bool[,] a,out int f1,out int f2){int n=a.GetLength(0);f1=f2=0;for(int i=0;i<15;i++){int y,x;FormatPos(n,i,i<8,out y,out x);if(a[y,x])f1|=1<<i;FormatPos(n,i,i>=8,out y,out x);if(a[y,x])f2|=1<<i;}}
        static void Put(bool[,] a,bool[,] reserved,int y,int x,bool black){int n=a.GetLength(0);if(y<0||x<0||y>=n||x>=n)return;a[y,x]=black;reserved[y,x]=true;}
        static void Finder(bool[,] a,bool[,] r,int cy,int cx){for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){int d=Math.Max(Math.Abs(x),Math.Abs(y));Put(a,r,cy+y,cx+x,d==3||d<=1);}}
        static bool[,] FunctionMatrix(int v,int level,int mask,out bool[,] r){int n=17+4*v;var a=new bool[n,n];r=new bool[n,n];Finder(a,r,3,3);Finder(a,r,3,n-4);Finder(a,r,n-4,3);
            foreach(int y in QrTables.Alignment[v-1])foreach(int x in QrTables.Alignment[v-1]){if(r[y,x])continue;for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++)Put(a,r,y+dy,x+dx,Math.Max(Math.Abs(dy),Math.Abs(dx))!=1);}
            for(int i=8;i<n-8;i++){if(!r[6,i])Put(a,r,6,i,i%2==0);if(!r[i,6])Put(a,r,i,6,i%2==0);}
            int f=Format(level,mask);for(int i=0;i<15;i++)for(int j=0;j<2;j++){int y,x;FormatPos(n,i,j==0,out y,out x);Put(a,r,y,x,((f>>i)&1)!=0);}
            Put(a,r,n-8,8,true);if(v>=7){int b=VersionBits(v);for(int i=0;i<18;i++){int y=i/3,x=n-11+i%3;bool black=((b>>i)&1)!=0;Put(a,r,y,x,black);Put(a,r,x,y,black);}}return a;
        }
        static bool Masked(int m,int y,int x){switch(m){case 0:return (y+x)%2==0;case 1:return y%2==0;case 2:return x%3==0;case 3:return (y+x)%3==0;case 4:return (y/2+x/3)%2==0;case 5:return (y*x%2+y*x%3)==0;case 6:return (y*x%2+y*x%3)%2==0;default:return ((y+x)%2+y*x%3)%2==0;}}
        static IEnumerable<Tuple<int,int>> Positions(bool[,] r){int n=r.GetLength(0);bool up=true;for(int right=n-1;right>=1;right-=2){if(right==6)right--;for(int i=0;i<n;i++){int y=up?n-1-i:i;for(int x=right;x>=right-1;x--)if(!r[y,x])yield return Tuple.Create(y,x);}up=!up;}}
        public static MatrixResult Decode(bool[,] modules,bool allowAosfV19Repair=false)
        {
            if(modules==null)throw new ArgumentNullException("modules");int n=modules.GetLength(0);if(n!=modules.GetLength(1)||n<21||n>177||(n-17)%4!=0)throw new FormatException("Invalid QR Model 2 dimensions");int v=(n-17)/4;
            int f1,f2;ReadFormats(modules,out f1,out f2);int a=NearestFormat(f1),b=NearestFormat(f2);if(a<0&&b<0||a>=0&&b>=0&&a!=b)throw new FormatException("Invalid or conflicting format information");int f=a>=0?a:b,level=f/8,mask=f%8;
            bool fix=false;if(v>=7){int p=0,q=0;for(int i=0;i<18;i++){int y=i/3,x=n-11+i%3;if(modules[y,x])p|=1<<i;if(modules[x,y])q|=1<<i;}
                bool knownP=v==19&&p==0x13005,knownQ=v==19&&q==0x13005;
                if(!allowAosfV19Repair&&(knownP||knownQ))throw new FormatException("Known AOSF metadata error; opt in to repair");
                int vp=knownP?-1:NearestVersion(p),vq=knownQ?-1:NearestVersion(q);
                if(vp>=0&&vp!=v||vq>=0&&vq!=v)throw new FormatException("Version disagrees with dimensions");
                fix=allowAosfV19Repair&&(knownP||knownQ);
                if(vp!=v&&vq!=v&&!fix)throw new FormatException("Invalid version information");}
            bool[,] reserved;var rebuilt=FunctionMatrix(v,level,mask,out reserved);var positions=Positions(reserved).ToArray();int[] spec=QrTables.Blocks[(v-1)*4+level];var blocks=new List<byte[]>();var sizes=new List<int>();int total=0;
            for(int i=0;i<spec.Length;i+=3)for(int j=0;j<spec[i];j++){blocks.Add(new byte[spec[i+1]]);sizes.Add(spec[i+2]);total+=spec[i+1];}
            if(positions.Length<total*8||positions.Length-total*8>7)throw new FormatException("Invalid QR geometry");var words=new byte[total];for(int i=0;i<total*8;i++){int y=positions[i].Item1,x=positions[i].Item2;if(modules[y,x]^Masked(mask,y,x))words[i/8]|=(byte)(128>>(i%8));}
            var map=new List<Tuple<int,int>>();for(int i=0;i<sizes.Max();i++)for(int j=0;j<blocks.Count;j++)if(i<sizes[j])map.Add(Tuple.Create(j,i));
            int ecc=blocks[0].Length-sizes[0];for(int i=0;i<ecc;i++)for(int j=0;j<blocks.Count;j++){if(blocks[j].Length-sizes[j]!=ecc)throw new FormatException("Invalid block table");map.Add(Tuple.Create(j,sizes[j]+i));}
            if(map.Count!=words.Length)throw new FormatException("Invalid interleave map");for(int i=0;i<map.Count;i++)blocks[map[i].Item1][map[i].Item2]=words[i];
            int corrections=0;var data=new List<byte>();for(int i=0;i<blocks.Count;i++){corrections+=ReedSolomon.Correct(blocks[i],ecc);data.AddRange(blocks[i].Take(sizes[i]));}
            byte[] payload=SegmentParser.Parse(data.ToArray(),v);
            for(int i=0;i<map.Count;i++)words[i]=blocks[map[i].Item1][map[i].Item2];for(int i=0;i<positions.Length;i++){int y=positions[i].Item1,x=positions[i].Item2;bool bit=i<words.Length*8&&(words[i/8]&(128>>(i%8)))!=0;rebuilt[y,x]=bit^Masked(mask,y,x);}
            return new MatrixResult(v,level,mask,corrections,fix,payload,rebuilt);
        }
    }
}
