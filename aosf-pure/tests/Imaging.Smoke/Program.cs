using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text;
using Aosf.QrReader.PureCore;
class Program
{
    static void Check(bool b,string message){if(!b)throw new Exception(message);}
    static bool[,] Load(string name){var lines=File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixtures",name+".txt")).Skip(3).ToArray();var a=new bool[lines.Length,lines.Length];for(int y=0;y<lines.Length;y++)for(int x=0;x<lines.Length;x++)a[y,x]=lines[y][x]=='1';return a;}
    static byte[,] Canvas(int w,int h){var a=new byte[h,w];for(int y=0;y<h;y++)for(int x=0;x<w;x++)a[y,x]=230;return a;}
    static void Paint(byte[,] a,bool[,] q,int left,int top,int scale,bool rotate=false){int n=q.GetLength(0);for(int y=0;y<n*scale;y++)for(int x=0;x<n*scale;x++){int r=y/scale,c=x/scale;a[top+y,left+x]=(rotate?q[n-1-c,r]:q[r,c])?(byte)20:(byte)230;}}
    static int Main(){try{
        var v1=Load("v01-L");var v22=Load("v22-M");var bytes=new byte[]{0x41,0,0xff,0x42};
        Check(MatrixDecoder.Decode(v1).Bytes.SequenceEqual(bytes),"v1 baseline bytes");
        var damaged=(bool[,])v1.Clone();damaged[20,20]=!damaged[20,20];
        var fixedQr=MatrixDecoder.Decode(damaged);
        Check(fixedQr.ErrorsCorrected==1&&fixedQr.Bytes.SequenceEqual(bytes),"RS repair");
        Check(MatrixDecoder.Decode(fixedQr.RepairedMatrix).ErrorsCorrected==0,"Rebuilt QR");
        var a=Canvas(420,200);Paint(a,v1,22,25,5);Paint(a,v1,245,32,5,true);var found=ImageReader.Scan(a);Check(found.Count==2&&found.All(q=>q.Result.Bytes.SequenceEqual(bytes)),"Multi-symbol/rotation failed");
        var b=Canvas(500,500);Paint(b,v22,30,30,4);var large=ImageReader.Scan(b);Check(large.Count==1&&large[0].Result.Version==22&&large[0].Result.Bytes.SequenceEqual(bytes),"Version 22 failed");
        Check(ImageReader.Scan(Canvas(100,100)).Count==0,"Blank image false positive");
        var c=new CancellationTokenSource();c.Cancel();bool canceled=false;try{ImageReader.Scan(a,false,c.Token);}catch(OperationCanceledException){canceled=true;}Check(canceled,"Cancellation failed");
        string plain="AOSF2|SYNTHETIC|Hello";Check(QrPayload.Decode(Encoding.UTF8.GetBytes(plain)).Text==plain,"plain payload");Check(QrPayload.Decode(Encoding.ASCII.GetBytes(Convert.ToBase64String(Encoding.UTF8.GetBytes(plain)))).Text==plain,"Base64 payload");
        string pdf=Path.Combine(Path.GetTempPath(),"aosf-image-smoke-"+Guid.NewGuid()+".pdf");try{QrPdfExporter.Export(pdf,found.Select((q,i)=>new QrExportItem(1,i+1,q.Result)).ToList());Check(File.ReadAllText(pdf).Contains("/Count 2 /Kids"),"PDF page count");bool refused=false;try{QrPdfExporter.Export(pdf,found.Select((q,i)=>new QrExportItem(1,i+1,q.Result)).ToList());}catch(IOException){refused=true;}Check(refused,"Overwrite permitted");}finally{if(File.Exists(pdf))File.Delete(pdf);}
        Console.WriteLine("PASS: raw bytes, RS repair, multi-symbol, repeated payload, rotation, v22, blank, cancellation, Base64 and QR-only PDF export.");return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
