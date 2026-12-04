using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Aosf.QrReader.PureCore;
namespace Aosf.QrReader
{
    // Common source API preserved for applications rebuilt against this assembly.
    public enum PayloadFormat { PlainText, Deflate, Base64Deflate, UnknownBinary, Base64Text }
    public sealed class DecodedPayload
    {
        readonly byte[] raw;
        public PayloadFormat Format {get;}
        public string Text {get;}
        public byte[] QrBytes {get{return (byte[])raw.Clone();}}
        public int TextBytes {get;}
        public DecodedPayload(PayloadFormat format,string text,byte[] qrBytes,int textBytes)
        {Format=format;Text=text;raw=(byte[])qrBytes.Clone();TextBytes=textBytes;}
    }
    public static class QrPayload
    {
        internal static DecodedPayload Wrap(PureCore.DecodedPayload p)
        {return new DecodedPayload((PayloadFormat)p.Format,p.Text,p.QrBytes,p.TextBytes);}
        public static DecodedPayload Decode(byte[] qrBytes){return Wrap(PureCore.QrPayload.Decode(qrBytes));}
        public static string Decompress(byte[] compressed){return PureCore.QrPayload.Decompress(compressed);}
    }
    public sealed class QrCode
    {
        readonly ImageReadResult read;
        internal QrCode(ImageReadResult r){read=r;}
        public byte[] Bytes {get{return read.Result.Bytes;}}
        public string ErrorCorrectionLevel {get{return read.Result.ErrorCorrectionLevel;}}
        public int Version {get{return read.Result.Version;}}
        public int ErrorsCorrected {get{return read.Result.ErrorsCorrected;}}
        public string Pass {get{return read.Location.Sampling;}}
        // Approximate finder centres in the historical BL, TL, TR order.
        // Exact source quadrilateral remains available through ScannedQr.Read.Location.Corners.
        public PointF[] Points {get{
            double[] c=read.Location.Corners;double t=3.5/(17+4*Version);
            Func<double,double,PointF> p=(u,v)=>new PointF((float)((1-u)*(1-v)*c[0]+u*(1-v)*c[2]+u*v*c[4]+(1-u)*v*c[6]),(float)((1-u)*(1-v)*c[1]+u*(1-v)*c[3]+u*v*c[5]+(1-u)*v*c[7]));
            return new[]{p(t,1-t),p(t,t),p(1-t,t)};
        }}
    }
    public static class QrDecoder
    {
        public static IList<QrCode> Read(Bitmap image)
        {return ImageReader.Scan(image,true).Select(r=>new QrCode(r)).ToList().AsReadOnly();}
    }
}
