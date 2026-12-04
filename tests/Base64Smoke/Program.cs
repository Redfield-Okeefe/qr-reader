using System.Text;
using SmartformQR.Modern;

static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL: " + name); Console.WriteLine("PASS: " + name); }
static string Text(string s) => Base64Codec.DecodeText(Base64Codec.Decode(s), Base64Codec.GetEncoding(0));
Check(Text("SGVsbG8=") == "Hello", "standard");
Check(Text("SGVs\r\nbG8=") == "Hello", "wrapped input");
Check(Text("SGVsbG8") == "Hello", "unpadded");
Check(Base64Codec.Decode("-_8").SequenceEqual(new byte[] { 251, 255 }), "base64url / binary");
Check(Text(Convert.ToBase64String(Encoding.UTF8.GetBytes("Halo Indonesia — ✓"))) == "Halo Indonesia — ✓", "UTF-8 roundtrip");
Check(Base64Codec.DecodeText(Base64Codec.Decode("6Q=="), Base64Codec.GetEncoding(3)) == "é", "Windows-1252");
Check(Base64Codec.DecodeText(Encoding.Unicode.GetBytes("QR"), Base64Codec.GetEncoding(1)) == "QR", "UTF-16 LE");
foreach (string bad in new[] { "A", "SGVsbG8===", "a@bc", "Z=g=", "   " })
{
    bool rejected = false; try { Base64Codec.Decode(bad); } catch (FormatException) { rejected = true; }
    Check(rejected, "reject invalid input: " + bad);
}
bool invalidText = false;
try { Text("//8="); } catch (DecoderFallbackException) { invalidText = true; }
Check(invalidText, "invalid UTF-8 is not silently replaced");
