using System;
using System.Linq;
using System.Threading;
using Aosf.QrReader.Imaging;
class Program {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static bool[,] Fixture(){string[] rows=@"111111101111101111111
100000101101101000001
101110100111001011101
101110100101101011101
101110101000101011101
100000101010001000001
111111101010101111111
000000001111000000000
111001101111111110011
001001000000000000000
100010111010001001111
011111010010100011110
010111111110001000011
000000001111011101100
111111100111110110001
100000101001011101000
101110100011111111101
101110100000000000000
101110101010001001011
100000101000100010000
111111101100001001101".Split('\n');var a=new bool[21,21];for(int y=0;y<21;y++)for(int x=0;x<21;x++)a[y,x]=rows[y][x]=='1';return a;}
 static bool Same(bool[,] a,bool[,] b){if(a.GetLength(0)!=b.GetLength(0)||a.GetLength(1)!=b.GetLength(1))return false;for(int y=0;y<a.GetLength(0);y++)for(int x=0;x<a.GetLength(1);x++)if(a[y,x]!=b[y,x])return false;return true;}
 static byte[,] Canvas(int w,int h){var a=new byte[h,w];for(int y=0;y<h;y++)for(int x=0;x<w;x++)a[y,x]=230;return a;}
 static void Paint(byte[,] a,bool[,] q,int left,int top,int scale,bool rotate=false){int n=q.GetLength(0);for(int y=0;y<n*scale;y++)for(int x=0;x<n*scale;x++){int r=y/scale,c=x/scale;a[top+y,left+x]=(rotate?q[n-1-c,r]:q[r,c])?(byte)20:(byte)230;}}
 static int Main(){var q=Fixture();var a=Canvas(420,200);Paint(a,q,22,25,5);Paint(a,q,245,32,5,true);
 var found=ImageDetector.Scan(a,m=>Same(m,q));Check(found.Count==2,"Expected two identical-payload symbols with different locations");Check(found.All(f=>Same(f.Matrix,q)),"Matrix mismatch");
 Check(ImageDetector.Scan(Canvas(100,100),m=>Same(m,q)).Count==0,"Blank false positive");
 var c=new CancellationTokenSource();c.Cancel();bool cancelled=false;try{ImageDetector.Scan(a,m=>Same(m,q),c.Token);}catch(OperationCanceledException){cancelled=true;}Check(cancelled,"Cancellation");
 Console.WriteLine("PASS: two symbols, 90 degree rotation, matrix identity, blank and cancellation");return 0;}
}
