using System;
namespace Aosf.QrReader.PureCore
{
    // QR Model 2 field GF(256), primitive polynomial x^8+x^4+x^3+x^2+1.
    internal static class ReedSolomon
    {
        static readonly int[] E = new int[510], L = new int[256];
        static ReedSolomon() { int x=1; for(int i=0;i<255;i++){ E[i]=E[i+255]=x; L[x]=i; x<<=1; if((x&256)!=0)x^=0x11D; } }
        static int Mul(int a,int b) { return a==0||b==0?0:E[L[a]+L[b]]; }
        static int Div(int a,int b) { if(b==0)throw new FormatException("GF division by zero"); return a==0?0:E[L[a]+255-L[b]]; }
        static int Eval(byte[] p,int x) { int v=0; foreach(byte b in p)v=Mul(v,x)^b; return v; }
        static int EvalAscending(int[] p,int degree,int x) { int v=0; for(int i=degree;i>=0;i--)v=Mul(v,x)^p[i]; return v; }
        internal static int Correct(byte[] block,int parity)
        {
            if(parity<1||block.Length>255||parity>=block.Length)throw new FormatException("Invalid RS block");
            var s=new int[parity]; bool clean=true;
            for(int i=0;i<parity;i++){s[i]=Eval(block,E[i]);clean&=s[i]==0;} if(clean)return 0;
            // Berlekamp-Massey: coefficients in increasing degree.
            var c=new int[parity+1]; var b=new int[parity+1]; c[0]=b[0]=1;
            int degree=0, gap=1, last=1;
            for(int k=0;k<parity;k++){
                int delta=s[k]; for(int i=1;i<=degree;i++)delta^=Mul(c[i],s[k-i]);
                if(delta==0){gap++;continue;}
                var prior=(int[])c.Clone(); int factor=Div(delta,last);
                for(int i=0;i+gap<c.Length;i++)c[i+gap]^=Mul(factor,b[i]);
                if(2*degree<=k){degree=k+1-degree;b=prior;last=delta;gap=1;}else gap++;
            }
            if(degree==0||2*degree>parity)throw new FormatException("RS correction capacity exceeded");
            // Chien search; solve first degree syndrome equations for magnitudes over GF(256).
            var pos=new int[degree]; var roots=new int[degree]; int found=0;
            for(int i=0;i<block.Length;i++){
                int power=block.Length-1-i; int x=E[power];
                if(EvalAscending(c,degree,E[255-power])!=0)continue;
                if(found==degree)throw new FormatException("Too many roots");pos[found]=i;roots[found++]=x;
            }
            if(found!=degree)throw new FormatException("RS locator roots not found");
            var a=new int[degree,degree+1];
            for(int j=0;j<degree;j++){int pow=1;for(int i=0;i<degree;i++){a[i,j]=pow;pow=Mul(pow,roots[j]);}}
            for(int i=0;i<degree;i++)a[i,degree]=s[i];
            for(int j=0;j<degree;j++){
                int pivot=j;while(pivot<degree&&a[pivot,j]==0)pivot++;
                if(pivot==degree)throw new FormatException("Singular RS system");
                for(int k=j;k<=degree;k++){int tmp=a[j,k];a[j,k]=a[pivot,k];a[pivot,k]=tmp;}
                int d=a[j,j];for(int k=j;k<=degree;k++)a[j,k]=Div(a[j,k],d);
                for(int i=0;i<degree;i++)if(i!=j){int m=a[i,j];for(int k=j;k<=degree;k++)a[i,k]^=Mul(m,a[j,k]);}
            }
            for(int i=0;i<degree;i++)block[pos[i]]^=(byte)a[i,degree];
            for(int i=0;i<parity;i++)if(Eval(block,E[i])!=0)throw new FormatException("RS verification failed");
            return degree;
        }
    }
}
