using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Windows.Data.Pdf;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Aosf.QrReader.PureCore;

namespace Aosf.QrReader
{
    public sealed class ScannedQr
    {
        public int PageNumber {get;}
        public int Index {get;}
        public ImageReadResult Read {get;}
        public DecodedPayload Payload {get{return Read.Payload;}}
        public byte[] Bytes {get{return Read.Result.Bytes;}}
        public string FormType {get;}
        public string UniqueId {get;}
        internal ScannedQr(int page,int index,ImageReadResult read)
        {
            PageNumber=page;Index=index;Read=read;
            if(Payload.Format!=PayloadFormat.UnknownBinary){
                var parts=Payload.Text.Split(new[]{'|'},3);
                if(parts.Length>=2&&(parts[0]=="AOSF2"||parts[0]=="AccountOpeningCorporate")){FormType=parts[0];UniqueId=parts[1];}
            }
        }
    }
    public sealed class PageScan
    {
        public int PageNumber {get;}
        public int Width {get;}
        public int Height {get;}
        public double WidthPoints {get;}
        public double HeightPoints {get;}
        public IReadOnlyList<ScannedQr> Codes {get;}
        internal PageScan(int page,RenderedPage rendered,IReadOnlyList<ImageReadResult> results)
        {
            PageNumber=page;Width=rendered.Bitmap.Width;Height=rendered.Bitmap.Height;
            WidthPoints=rendered.WidthPoints;HeightPoints=rendered.HeightPoints;
            Codes=results.Select((q,i)=>new ScannedQr(page,i+1,q)).ToList().AsReadOnly();
        }
    }
    public sealed class FileScanResult
    {
        public string FileName {get;}
        public IReadOnlyList<PageScan> Pages {get;}
        public IReadOnlyList<ScannedQr> Codes {get;}
        public IReadOnlyList<string> Warnings {get;}
        public IReadOnlyList<string> UniqueIds {get;}
        internal string PathName {get;}
        internal byte[] Hash {get;}
        internal bool AllowAosf {get;}
        internal bool DynamicXfa {get;}
        internal FileScanResult(string path,byte[] hash,List<PageScan> pages,bool xfa,bool allowAosf)
        {
            PathName=path;FileName=Path.GetFileName(path);Hash=hash;AllowAosf=allowAosf;DynamicXfa=xfa;
            Pages=pages.AsReadOnly();Codes=pages.SelectMany(p=>p.Codes).ToList().AsReadOnly();
            UniqueIds=Codes.Select(c=>c.UniqueId).Where(s=>s!=null).Distinct().ToList().AsReadOnly();
            var warnings=new List<string>();
            if(xfa)warnings.Add("XFA terdeteksi; gunakan PDF statis dari Acrobat. / XFA detected; use a static PDF from Acrobat.");
            if(Codes.Count==0)warnings.Add("Tidak ada QR terverifikasi / No verified QR found.");
            if(UniqueIds.Count>1)warnings.Add("Beberapa ID formulir / Multiple form IDs.");
            if(pages.Any(p=>p.Codes.Count==0))warnings.Add("Ada halaman tanpa QR terverifikasi / Some pages have no verified QR.");
            Warnings=warnings.AsReadOnly();
        }
    }
    internal sealed class RenderedPage:IDisposable
    {
        internal Bitmap Bitmap;
        internal double WidthPoints,HeightPoints;
        internal RenderedPage(Bitmap bitmap,double w,double h){Bitmap=bitmap;WidthPoints=w;HeightPoints=h;}
        public void Dispose(){Bitmap.Dispose();}
    }
    internal sealed class PageSource:IDisposable
    {
        readonly MemoryStream stream;
        readonly IRandomAccessStream random;
        readonly PdfDocument pdf;
        readonly Image image;
        readonly bool multiple;
        internal bool IsPdf {get{return pdf!=null;}}
        internal bool DynamicXfa {get;}
        internal int Count {get;}
        internal PageSource(byte[] data)
        {
            stream=new MemoryStream(data,false);
            try{
                if(Encoding.ASCII.GetString(data,0,Math.Min(data.Length,1024)).Contains("%PDF-")){
                    string marker=Encoding.ASCII.GetString(data);
                    DynamicXfa=marker.Contains("/NeedsRendering true")||marker.Contains("/NeedsRendering\ntrue")||marker.Contains("/XFA");
                    random=stream.AsRandomAccessStream();pdf=PdfDocument.LoadFromStreamAsync(random).AsTask().GetAwaiter().GetResult();
                    Count=checked((int)pdf.PageCount);
                }else{
                    image=Image.FromStream(stream,true,true);multiple=image.FrameDimensionsList.Contains(FrameDimension.Page.Guid);
                    Count=multiple?image.GetFrameCount(FrameDimension.Page):1;
                }
                if(Count<1||Count>500)throw new InvalidDataException("Unsupported page count (1-500).");
            }catch{Dispose();throw;}
        }
        internal RenderedPage Render(int index,int dpi)
        {
            if(pdf!=null){
                using(var page=pdf.GetPage((uint)index))using(var output=new InMemoryRandomAccessStream()){
                    double w=page.Size.Width*dpi/96.0,h=page.Size.Height*dpi/96.0;
                    double scale=Math.Min(1,Math.Sqrt(15000000.0/(w*h)));
                    var options=new PdfPageRenderOptions{DestinationWidth=(uint)Math.Max(1,Math.Floor(w*scale)),DestinationHeight=(uint)Math.Max(1,Math.Floor(h*scale)),BitmapEncoderId=BitmapEncoder.BmpEncoderId};
                    page.RenderToStreamAsync(output,options).AsTask().GetAwaiter().GetResult();output.Seek(0);
                    using(Stream src=output.AsStream())using(var drawn=new Bitmap(src)){
                        var copy=new Bitmap(drawn.Width,drawn.Height,PixelFormat.Format24bppRgb);
                        using(var g=Graphics.FromImage(copy)){g.Clear(Color.White);g.DrawImageUnscaled(drawn,0,0);}
                        return new RenderedPage(copy,page.Size.Width*.75,page.Size.Height*.75);
                    }
                }
            }
            if(multiple)image.SelectActiveFrame(FrameDimension.Page,index);
            double factor=Math.Min(1,Math.Sqrt(15000000.0/((double)image.Width*image.Height)));
            int iw=Math.Max(1,(int)(image.Width*factor)),ih=Math.Max(1,(int)(image.Height*factor));
            var b=new Bitmap(iw,ih,PixelFormat.Format24bppRgb);
            using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.DrawImage(image,new Rectangle(0,0,iw,ih));}
            double dx=image.HorizontalResolution,dy=image.VerticalResolution;if(!(dx>=10&&dx<=2400))dx=96;if(!(dy>=10&&dy<=2400))dy=96;
            return new RenderedPage(b,image.Width*72.0/dx,image.Height*72.0/dy);
        }
        public void Dispose(){if(image!=null)image.Dispose();if(random!=null)random.Dispose();stream.Dispose();}
    }
    public static class QrFileReader
    {
        public const int DetailDpi=300;
        internal static byte[] Load(string path){var info=new FileInfo(path);if(!info.Exists)throw new FileNotFoundException("Source missing.");if(info.Length>128000000)throw new InvalidDataException("Maximum input size is 128 MB.");return File.ReadAllBytes(path);}
        internal static byte[] Digest(byte[] data){using(var h=SHA256.Create())return h.ComputeHash(data);}
        public static FileScanResult ReadFile(string path){return ReadFile(path,CancellationToken.None);}
        public static FileScanResult ReadFile(string path,CancellationToken ct){return ReadFile(path,true,ct,null);}
        public static FileScanResult ReadFile(string path,bool allowAosf,CancellationToken ct,Action<int,int> progress)
        {
            path=Path.GetFullPath(path);var data=Load(path);var pages=new List<PageScan>();
            using(var source=new PageSource(data)){
                for(int i=0;i<source.Count;i++){
                    ct.ThrowIfCancellationRequested();
                    using(var page=source.Render(i,DetailDpi)){var found=ImageReader.Scan(page.Bitmap,allowAosf,ct);pages.Add(new PageScan(i+1,page,found));}
                    if(progress!=null)progress(i+1,source.Count);
                }
                return new FileScanResult(path,Digest(data),pages,source.DynamicXfa,allowAosf);
            }
        }
    }
}
