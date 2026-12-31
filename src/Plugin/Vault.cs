using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace BeatGamesCasino
{
    /// <summary>Encrypts and signs the wallet so it cannot be read or edited by hand. Any changed byte makes Open fail. Layout: version, IV, data, HMAC-SHA256.</summary>
    public static class Vault
    {
        const byte Version = 1;
        static byte[] Key(string use) { using (var h = SHA256.Create()) return h.ComputeHash(Encoding.UTF8.GetBytes(Private.WalletKey + "|" + use)); }
        static byte[] Sign(byte[] b, int n) { using (var h = new HMACSHA256(Key("sign"))) return h.ComputeHash(b, 0, n); }

        public static byte[] Seal(string text)
        {
            using (var a = Aes.Create())
            {
                a.Key = Key("lock"); a.GenerateIV(); byte[] t = Encoding.UTF8.GetBytes(text), c; using (var e = a.CreateEncryptor()) c = e.TransformFinalBlock(t, 0, t.Length);
                var o = new byte[17 + c.Length + 32]; o[0] = Version; Buffer.BlockCopy(a.IV, 0, o, 1, 16); Buffer.BlockCopy(c, 0, o, 17, c.Length); Buffer.BlockCopy(Sign(o, 17 + c.Length), 0, o, 17 + c.Length, 32); return o;
            }
        }
        /// <summary>Throws InvalidDataException if the file was edited or damaged.</summary>
        public static string Open(byte[] b)
        {
            int n = b.Length - 32; if (n < 33 || b[0] != Version) throw new InvalidDataException("not a wallet file"); byte[] s = Sign(b, n); int diff = 0; for (int i = 0; i < 32; i++) diff |= s[i] ^ b[n + i]; if (diff != 0) throw new InvalidDataException("edited or damaged");
            using (var a = Aes.Create()) { a.Key = Key("lock"); var iv = new byte[16]; Buffer.BlockCopy(b, 1, iv, 0, 16); a.IV = iv; using (var d = a.CreateDecryptor()) return Encoding.UTF8.GetString(d.TransformFinalBlock(b, 17, n - 17)); }
        }
    }
}
