using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using Aosf.QrReader;
class Program
{
    static void Check(bool yes,string s){if(!yes)throw new Exception(s);}
    static bool[,] Load(){var lines=File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixtures","v01-L.txt")).Skip(3).ToArray();var m=new bool[21,21];for(int y=0;y<21;y++)for(int x=0;x<21;x++)m[y,x]=lines[y][x]=='1';return m;}
    static Bitmap Render(bool damaged,bool twice)
    {
        var b=new Bitmap(800,600);var q=Load();if(damaged)q[20,20]=!q[20,20];
        using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.DrawString("Synthetic AOSF form - no customer data",SystemFonts.DefaultFont,Brushes.Black,30,25);
            for(int y=0;y<21;y++)for(int x=0;x<21;x++)if(q[y,x])g.FillRectangle(Brushes.Black,80+x*10,100+y*10,10,10);
            if(twice)for(int y=0;y<21;y++)for(int x=0;x<21;x++)if(q[y,x])g.FillRectangle(Brushes.Black,470+x*10,100+y*10,10,10);
        }return b;
    }
    [STAThread] static int Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"aosf-doc-"+Guid.NewGuid());Directory.CreateDirectory(dir);
        try{
            byte[] bytes={65,0,255,66};
            Check(Base64Tool.Decode("SGVsbG8=").SequenceEqual(new byte[]{72,101,108,108,111}),"Base64");
            Check(Base64Tool.Decode("-_8").SequenceEqual(new byte[]{251,255}),"Base64URL");
            string source=Path.Combine(dir,"source.pdf"),output=Path.Combine(dir,"export.pdf"),report=Path.Combine(dir,"report.pdf");
            using(var stream=File.Create(source))using(var writer=new StaticPdfWriter(stream,2)){
                using(var b=Render(true,true))writer.Page(b,384,288,CancellationToken.None);
                using(var b=Render(false,false))writer.Page(b,384,288,CancellationToken.None);writer.Finish();
            }
            var result=QrFileReader.ReadFile(source);
            Check(result.Pages.Count==2&&result.Codes.Count==3&&result.Codes.All(q=>q.Bytes.SequenceEqual(bytes)),"Original PDF scan");
            Check(result.Codes[0].Code.Bytes.SequenceEqual(bytes)&&result.Codes[0].Code.Points.Length==3,"Compatibility facade");
            Check(result.Pages[0].Codes.Count==2&&result.Pages[0].Codes.All(q=>q.Read.Recovered),"Recovery count");
            byte[] original=File.ReadAllBytes(source);
            DocumentExporter.ExportRepairedPdf(output,result,CancellationToken.None);
            var reread=QrFileReader.ReadFile(output,false,CancellationToken.None,null);
            Check(reread.Pages.Count==2&&reread.Codes.Count==3&&reread.Codes.All(q=>q.Bytes.SequenceEqual(bytes)&&q.Read.Result.ErrorsCorrected==0),"Repaired PDF round trip");
            Check(File.ReadAllBytes(source).SequenceEqual(original),"Original was changed");
            DocumentExporter.ExportVerifiedQr(report,result);
            var rep=QrFileReader.ReadFile(report);Check(rep.Pages.Count==3&&rep.Codes.Count==3&&rep.Codes.All(q=>q.Bytes.SequenceEqual(bytes)),"QR-only PDF roundtrip");
            bool refuse=false;try{DocumentExporter.ExportRepairedPdf(source,result,CancellationToken.None);}catch(IOException){refuse=true;}Check(refuse,"Overwrite protection");
            File.AppendAllText(source,"\n% altered");refuse=false;try{DocumentExporter.ExportRepairedPdf(Path.Combine(dir,"unsafe.pdf"),result,CancellationToken.None);}catch(InvalidDataException){refuse=true;}Check(refuse,"Source hash protection");
            Console.WriteLine("PASS: Windows PDF render, 2 pages/3 QR, duplicate payload, RS recovery, repaired PDF re-scan, QR-only PDF re-scan, source integrity, Base64 and overwrite protection.");return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}finally{Directory.Delete(dir,true);}
    }
}
