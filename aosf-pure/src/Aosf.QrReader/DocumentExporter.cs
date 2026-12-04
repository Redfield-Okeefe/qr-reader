using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using Aosf.QrReader.PureCore;

namespace Aosf.QrReader
{
    public static class DocumentExporter
    {
        // Conservative patch: axis-aligned square entirely inside detected quadrilateral.
        // Paint only the quadrilateral; no background outside is modified.
        static bool Inside(PointF[] p,double x,double y)
        {
            double sign=0;
            for(int i=0;i<4;i++){var a=p[i];var b=p[(i+1)%4];double z=(b.X-a.X)*(y-a.Y)-(b.Y-a.Y)*(x-a.X);
                if(Math.Abs(z)<.001)continue;if(sign==0)sign=Math.Sign(z);else if(Math.Sign(z)!=sign)return false;}
            return true;
        }
        static void Replace(Bitmap bitmap,ScannedQr qr)
        {
            var c=qr.Read.Location.Corners;var points=Enumerable.Range(0,4).Select(i=>new PointF((float)c[i*2],(float)c[i*2+1])).ToArray();
            if(points.Any(p=>float.IsNaN(p.X)||float.IsNaN(p.Y)||p.X<0||p.Y<0||p.X>=bitmap.Width||p.Y>=bitmap.Height))throw new InvalidDataException("QR bounds outside page.");
            var matrix=qr.Read.Result.RepairedMatrix;int n=matrix.GetLength(0);
            double cx=points.Average(p=>p.X),cy=points.Average(p=>p.Y);
            double maxSide=Math.Min(points.Max(p=>p.X)-points.Min(p=>p.X),points.Max(p=>p.Y)-points.Min(p=>p.Y));
            int pitch=(int)(maxSide/(n+8));
            while(pitch>=2){
                double r=pitch*(n+8)/2.0;
                if(Inside(points,cx-r,cy-r)&&Inside(points,cx+r,cy-r)&&Inside(points,cx+r,cy+r)&&Inside(points,cx-r,cy+r))break;
                pitch--;
            }
            if(pitch<2)throw new InvalidDataException("Not enough space for a safe reconstructed QR.");
            int side=pitch*(n+8);int left=(int)Math.Ceiling(cx-side/2.0),top=(int)Math.Ceiling(cy-side/2.0);
            if(!Inside(points,left,top)||!Inside(points,left+side,top)||!Inside(points,left+side,top+side)||!Inside(points,left,top+side))throw new InvalidDataException("Unsafe QR replacement bounds.");
            using(var g=Graphics.FromImage(bitmap)){
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.None;
                g.FillPolygon(Brushes.White,points);
                g.FillRectangle(Brushes.White,left,top,side,side);
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)if(matrix[y,x])g.FillRectangle(Brushes.Black,left+(x+4)*pitch,top+(y+4)*pitch,pitch,pitch);
            }
        }
        static void Verify(PageScan expected,PageScan actual)
        {
            if(expected.Codes.Count!=actual.Codes.Count)throw new InvalidDataException("QR count mismatch on page "+expected.PageNumber);
            var remaining=actual.Codes.ToList();
            foreach(var q in expected.Codes){
                var match=remaining.Where(z=>z.Bytes.SequenceEqual(q.Bytes)).OrderBy(z=>Distance(q,expected,z,actual)).FirstOrDefault();
                if(match==null||Distance(q,expected,match,actual)>.04)throw new InvalidDataException("QR payload/location mismatch on page "+expected.PageNumber);
                if(q.Read.Recovered&&(match.Read.Result.ErrorsCorrected!=0||match.Read.Result.AosfVersionRepair))throw new InvalidDataException("Repaired symbol still requires codeword correction.");
                remaining.Remove(match);
            }
        }
        static double Distance(ScannedQr a,PageScan ap,ScannedQr b,PageScan bp)
        {double x=a.Read.Location.X/ap.Width-b.Read.Location.X/bp.Width,y=a.Read.Location.Y/ap.Height-b.Read.Location.Y/bp.Height;return Math.Sqrt(x*x+y*y);}
        public static void ExportVerifiedQr(string path,FileScanResult result)
        {ExportVerifiedQr(path,result,CancellationToken.None);}
        public static void ExportVerifiedQr(string path,FileScanResult result,CancellationToken ct)
        {
            if(result==null||result.Codes.Count==0)throw new InvalidOperationException("No verified QR.");
            path=Path.GetFullPath(path);if(File.Exists(path))throw new IOException("Choose a new file.");
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                ct.ThrowIfCancellationRequested();
                QrPdfExporter.Export(temp,result.Codes.Select(q=>new QrExportItem(q.PageNumber,q.Index,q.Read.Result)).ToList());
                var scanned=QrFileReader.ReadFile(temp,false,ct,null);
                if(scanned.Pages.Count!=result.Codes.Count)throw new InvalidDataException("QR report page count mismatch.");
                for(int i=0;i<scanned.Pages.Count;i++){
                    var page=scanned.Pages[i];
                    if(page.Codes.Count!=1||!page.Codes[0].Bytes.SequenceEqual(result.Codes[i].Bytes)||page.Codes[0].Read.Result.ErrorsCorrected!=0)throw new InvalidDataException("QR report verification failed.");
                }
                ct.ThrowIfCancellationRequested();File.Move(temp,path);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public static void ExportRepairedPdf(string path,FileScanResult result,CancellationToken ct,Action<int,int> progress=null)
        {
            if(result==null||result.Codes.Count==0)throw new InvalidOperationException("No verified QR.");
            if(result.DynamicXfa)throw new InvalidOperationException("XFA rendering cannot be guaranteed.");
            path=Path.GetFullPath(path);if(File.Exists(path)||string.Equals(path,result.PathName,StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a new output file.");
            var sourceData=QrFileReader.Load(result.PathName);
            if(!QrFileReader.Digest(sourceData).SequenceEqual(result.Hash))throw new InvalidDataException("Source changed. Scan again.");
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var source=new PageSource(sourceData))using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var writer=new StaticPdfWriter(stream,source.Count)){
                    for(int i=0;i<source.Count;i++){
                        ct.ThrowIfCancellationRequested();var expected=result.Pages[i];
                        using(var page=source.Render(i,QrFileReader.DetailDpi)){
                            if(page.Bitmap.Width!=expected.Width||page.Bitmap.Height!=expected.Height)throw new InvalidDataException("Page geometry changed.");
                            foreach(var qr in expected.Codes.Where(q=>q.Read.Recovered))Replace(page.Bitmap,qr);
                            writer.Page(page.Bitmap,page.WidthPoints,page.HeightPoints,ct);
                        }
                        if(progress!=null)progress(i+1,source.Count*2);
                    }
                    writer.Finish();
                }
                // Re-open actual emitted PDF with Windows renderer, not just the reconstructed matrix.
                var checkedFile=QrFileReader.ReadFile(temp,false,ct,(p,n)=>{if(progress!=null)progress(n+p,2*n);});
                if(checkedFile.Pages.Count!=result.Pages.Count)throw new InvalidDataException("Page count mismatch.");
                for(int i=0;i<result.Pages.Count;i++)Verify(result.Pages[i],checkedFile.Pages[i]);
                ct.ThrowIfCancellationRequested();File.Move(temp,path);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
}
