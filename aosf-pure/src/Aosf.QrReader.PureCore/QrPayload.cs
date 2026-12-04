using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Aosf.QrReader.PureCore
{
    // AOSF format detection is heuristic; the original bytes are always retained.
    public enum PayloadFormat { PlainText, Deflate, Base64Deflate, UnknownBinary, Base64Text }
    public sealed class DecodedPayload
    {
        public DecodedPayload(PayloadFormat format,string text,byte[] qrBytes,int textBytes)
        { Format=format; Text=text; QrBytes=(byte[])qrBytes.Clone(); TextBytes=textBytes; }
        public PayloadFormat Format {get;}
        public string Text {get;}
        public byte[] QrBytes {get;}
        public int TextBytes {get;}
    }
    public static class QrPayload
    {
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        static string Text(byte[] b){if(b==null)return null;try{var s=Utf8.GetString(b);return s.All(c=>!char.IsControl(c)||c=='\t'||c=='\r'||c=='\n')?s:null;}catch(DecoderFallbackException){return null;}}
        static byte[] Base64(string s){if(s.Length<4||s.Length%4!=0||!s.All(c=>c>='A'&&c<='Z'||c>='a'&&c<='z'||c>='0'&&c<='9'||c=='+'||c=='/'||c=='='))return null;try{return Convert.FromBase64String(s);}catch(FormatException){return null;}}
        static byte[] Inflate(byte[] b)
        {
            using(var input=new MemoryStream(b))using(var stream=new DeflateStream(input,CompressionMode.Decompress))using(var output=new MemoryStream()){
                byte[] buf=new byte[8192];int n;
                while((n=stream.Read(buf,0,buf.Length))>0){if(output.Length+n>8*1024*1024)throw new InvalidDataException("Payload exceeds limit");output.Write(buf,0,n);}
                return output.ToArray();
            }
        }
        static byte[] TryInflate(byte[] b){if(b==null)return null;try{var a=Inflate(b);return a.Length>0?a:null;}catch(InvalidDataException){return null;}}
        public static string Decompress(byte[] compressed){return Utf8.GetString(Inflate(compressed));}
        public static DecodedPayload Decode(byte[] qrBytes)
        {
            if(qrBytes==null)throw new ArgumentNullException("qrBytes");
            string s=Text(qrBytes);
            if(s!=null){
                byte[] decoded=Base64(s),inflated=TryInflate(decoded);string z=Text(inflated);
                if(z!=null)return new DecodedPayload(PayloadFormat.Base64Deflate,z,qrBytes,inflated.Length);
                z=s.Length>=16?Text(decoded):null;
                if(z!=null)return new DecodedPayload(PayloadFormat.Base64Text,z,qrBytes,decoded.Length);
                return new DecodedPayload(PayloadFormat.PlainText,s,qrBytes,qrBytes.Length);
            }
            byte[] raw=TryInflate(qrBytes);string t=Text(raw);
            return t!=null?new DecodedPayload(PayloadFormat.Deflate,t,qrBytes,raw.Length):new DecodedPayload(PayloadFormat.UnknownBinary,BitConverter.ToString(qrBytes),qrBytes,0);
        }
    }
}
