using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using Aosf.QrReader.Imaging;

namespace Aosf.QrReader.PureCore
{
    public sealed class ImageReadResult
    {
        public ImageQr Location {get;private set;}
        public MatrixResult Result {get;private set;}
        public DecodedPayload Payload {get;private set;}
        public bool Recovered {get{return Result.ErrorsCorrected>0||Result.AosfVersionRepair||Location.Sampling.IndexOf("recovery",StringComparison.OrdinalIgnoreCase)>=0;}}
        public string Method {get{return Recovered?"Pemulihan / Recovery":"Langsung / Direct";}}
        internal ImageReadResult(ImageQr location,MatrixResult result){Location=location;Result=result;Payload=QrPayload.Decode(result.Bytes);}
    }
    public static class ImageReader
    {
        public static IReadOnlyList<ImageReadResult> Scan(byte[,] gray,bool allowAosfV19Repair=false,CancellationToken ct=default(CancellationToken))
        {
            var results=ImageDetector.Scan(gray,m=>{try{MatrixDecoder.Decode(m,allowAosfV19Repair);return true;}catch(FormatException){return false;}},ct);
            var list=new List<ImageReadResult>();foreach(var q in results){ct.ThrowIfCancellationRequested();list.Add(new ImageReadResult(q,MatrixDecoder.Decode(q.Matrix,allowAosfV19Repair)));}return list.AsReadOnly();
        }
        public static IReadOnlyList<ImageReadResult> Scan(Bitmap image,bool allowAosfV19Repair=false,CancellationToken ct=default(CancellationToken))
        {
            if(image==null)throw new ArgumentNullException("image");if((long)image.Width*image.Height>16000000)throw new ArgumentException("Max 16 MP");
            using(var rgb=new Bitmap(image.Width,image.Height,PixelFormat.Format24bppRgb)){
                using(var g=Graphics.FromImage(rgb)){g.Clear(Color.White);g.DrawImageUnscaled(image,0,0);}
                var pixels=new byte[rgb.Height,rgb.Width];var data=rgb.LockBits(new Rectangle(0,0,rgb.Width,rgb.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                try{var row=new byte[rgb.Width*3];for(int y=0;y<rgb.Height;y++){ct.ThrowIfCancellationRequested();Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);for(int x=0;x<rgb.Width;x++){int p=x*3;pixels[y,x]=(byte)((29*row[p]+150*row[p+1]+77*row[p+2]+128)>>8);}}}finally{rgb.UnlockBits(data);}
                return Scan(pixels,allowAosfV19Repair,ct);
            }
        }
    }
}
