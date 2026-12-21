using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace SpadeA
{
    /// <summary>
    /// 红果短剧 Spade-A 解密工具类（.NET Framework 4.7.2）。
    /// 逐字移植自 hongguo-open-player 的 hongguo.js / app-source.js。
    /// 覆盖：Spade-A 密钥派生（Web/App 双通道）、URL 的 AES-CBC 解密、视频样本的 AES-128-CTR 解密。
    /// 说明：.NET Framework 4.7.2 的 Aes 不支持 CTR 模式，AES-CTR 用 ECB 单块加密 + 计数器 XOR 手动实现。
    /// </summary>
    public static class SpadeADecryptor
    {
        private static readonly Encoding Latin1 = Encoding.GetEncoding("ISO-8859-1");

        // decryptSpadeUrl 中拼接 SHA-512 的固定常量（来自 app-source.js）
        private static readonly byte[] UrlConstants = HexToBytes(
            "4dd4c2e6b83162090e52b3c7a6733ba41cb2462b829ab58a196b39db57177524f49baf7f08e8d68d26a72e37c1a95a2f1f05a51892aef2949732b62a38aadd58");

        // ===== Base64 解码 =====

        /// <summary>FFmpeg 兼容 Base64 解码（移植自 hongguo.js avBase64Decode）。</summary>
        public static byte[] AvBase64Decode(string s)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
            var table = new int[128];
            for (int t = 0; t < 128; t++) table[t] = -1;
            for (int t = 0; t < chars.Length; t++) table[chars[t]] = t;

            var dst = new List<byte>();
            int idx = 0;
            while (idx + 4 <= s.Length)
            {
                var vals = new List<int>();
                bool ok = true;
                for (int j = 0; j < 4; j++)
                {
                    int c = s[idx + j];
                    if (c < 128 && table[c] >= 0) vals.Add(table[c]);
                    else { ok = false; break; }
                }
                if (!ok)
                {
                    int acc = 0;
                    foreach (var val in vals) acc = (acc << 6) | val;
                    if (vals.Count == 3) { dst.Add((byte)((acc >> 10) & 0xff)); dst.Add((byte)((acc >> 2) & 0xff)); }
                    else if (vals.Count == 2) { dst.Add((byte)((acc >> 4) & 0xff)); }
                    break;
                }
                int v = (vals[0] << 18) | (vals[1] << 12) | (vals[2] << 6) | vals[3];
                dst.Add((byte)((v >> 16) & 0xff));
                dst.Add((byte)((v >> 8) & 0xff));
                dst.Add((byte)(v & 0xff));
                idx += 4;
            }
            return dst.ToArray();
        }

        /// <summary>宽松 Base64 解码（自动补 padding），用于 App 通道与 URL 密文。</summary>
        private static byte[] Base64DecodeLenient(string s)
        {
            s = (s ?? "").Trim();
            int pad = (4 - s.Length % 4) % 4;
            if (pad > 0) s = s + new string('=', pad);
            return Convert.FromBase64String(s);
        }

        // ===== Spade-A 密钥派生 =====

        /// <summary>Web 通道：spade_a(标准 Base64) -> 16 字节 AES-128 密钥（移植自 hongguo.js deriveKey）。</summary>
        public static byte[] DeriveKey(string spadeA)
        {
            if (string.IsNullOrEmpty(spadeA)) return null;
            byte[] buf = AvBase64Decode(spadeA);
            int L = buf.Length;
            if (L < 3) return null;

            int key0 = buf[0] ^ buf[1] ^ buf[2];
            int x27 = key0 - 0x30;
            int w22 = L - key0 + 0x2f;
            if (x27 < 2 || w22 < 2 || w22 > L - 1) return null;

            byte[] x21 = new byte[w22];
            Array.Copy(buf, 1, x21, 0, w22);
            int w11 = 0x55, w12 = 0xfa, w10 = 0xeb;
            for (int i = 0; i < x21.Length; i++)
            {
                int w13 = x21[i];
                int pc = PopCount(i);
                int w14 = (i & 1) == 0 ? w12 : w11;
                if ((i & 1) == 1) w11 = w13; else w12 = w13;
                int w13Xor = w14 ^ x21[i];
                int w14Sub = w10 - pc;
                x21[i] = (byte)((w14Sub + w13Xor) & 0xff);
            }

            int c0 = x21[0];
            int hval;
            if (0x30 <= c0 && c0 <= 0x39) hval = c0 - 0x30;
            else if (0x61 <= c0 && c0 <= 0x7a) hval = c0 - 0x57;
            else return null;

            int w9 = w22 - hval;
            if (w9 < 2) return null;
            string strA = Encoding.ASCII.GetString(x21, 1, w9 - 1);
            if (strA.Length != 32) return null;
            try { return HexToBytes(strA); }
            catch { return null; }
        }

        /// <summary>App 通道：spade_a(URL-safe Base64) -> 16 字节 AES-128 密钥（移植自 app-source.js deriveContentKey）。</summary>
        public static byte[] DeriveContentKey(string value)
        {
            string s = (value ?? "").Replace("-", "+").Replace("_", "/");
            byte[] raw = Base64DecodeLenient(s);
            if (raw.Length < 3) throw new ArgumentException("spade_a too short");

            int v8 = raw.Length - (raw[0] ^ raw[1] ^ raw[2]) + 47;
            v8 = Math.Min(v8, raw.Length - 1);
            if (v8 < 33) throw new ArgumentException("spade_a key length invalid");

            byte[] work = new byte[v8];
            Array.Copy(raw, 1, work, 0, v8);
            int a = 85, b = 246;
            for (int i = 0; i < v8; i++)
            {
                int old = work[i];
                int previous = (i & 1) == 1 ? a : b;
                if ((i & 1) == 1) a = old; else b = old;
                int pop = PopCount(i);
                work[i] = (byte)((-21 - pop + (previous ^ old)) & 255);
            }

            string hex = Encoding.ASCII.GetString(work, 1, 32);
            if (!System.Text.RegularExpressions.Regex.IsMatch(hex, "^[0-9a-f]{32}$"))
                throw new ArgumentException("App key format invalid");
            return HexToBytes(hex);
        }

        // ===== 视频样本 AES-128-CTR 解密 =====

        /// <summary>
        /// AES-128-CTR 解密单个 Sample（移植自 hongguo.js decryptSample）。
        /// nonce 为 8 字节，后补 8 字节 0 组成 16 字节 IV/计数器。
        /// </summary>
        public static byte[] DecryptSample(byte[] key, byte[] nonce, byte[] cipher)
        {
            byte[] counter = new byte[16];
            Array.Copy(nonce, 0, counter, 0, Math.Min(nonce.Length, 8));
            return AesCtrXor(key, counter, cipher);
        }

        /// <summary>
        /// 手动 AES-128-CTR：对每个 16 字节计数器块做 ECB 加密得到 keystream，再与数据 XOR。
        /// 计数器按大端 +1 递增（与 OpenSSL/Node aes-128-ctr 一致）。
        /// </summary>
        private static byte[] AesCtrXor(byte[] key, byte[] counter, byte[] data)
        {
            byte[] result = new byte[data.Length];
            byte[] ctr = (byte[])counter.Clone();
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                using (var enc = aes.CreateEncryptor())
                {
                    for (int off = 0; off < data.Length; off += 16)
                    {
                        byte[] keystream = enc.TransformFinalBlock(ctr, 0, 16);
                        int n = Math.Min(16, data.Length - off);
                        for (int i = 0; i < n; i++) result[off + i] = (byte)(data[off + i] ^ keystream[i]);
                        IncrementCounter(ctr);
                    }
                }
            }
            return result;
        }

        private static void IncrementCounter(byte[] ctr)
        {
            for (int i = ctr.Length - 1; i >= 0; i--)
            {
                if (ctr[i] < 0xff) { ctr[i]++; return; }
                ctr[i] = 0;
            }
        }

        // ===== URL 解密（AES-128-CBC） =====

        /// <summary>
        /// 解密被 key_seed 保护的播放地址（移植自 app-source.js decryptSpadeUrl）。
        /// seed 为 key_seed 的 Base64 解码字节；内部做两轮 SHA-512 派生 AES-CBC 密钥/IV。
        /// </summary>
        public static string DecryptSpadeUrl(string value, byte[] seed)
        {
            string encoded = value ?? "";
            if (encoded.Length == 0) return "";
            byte[] raw = Base64DecodeLenient(encoded);
            if (raw.Length < 5) throw new ArgumentException("spade URL ciphertext too short");
            if (raw[0] != 0xa8 || raw[2] != 0x01 || raw[3] != 0x00) throw new ArgumentException("spade URL header format error");

            int cipherLength = (raw.Length - 4) / 16 * 16;
            if (cipherLength == 0) throw new ArgumentException("spade URL ciphertext has no complete block");

            byte[] h1 = Sha512(seed);
            byte[] h2 = Sha512(Concat(h1, UrlConstants));
            byte[] key = new byte[16]; Array.Copy(h2, 0, key, 0, 16);
            byte[] iv = new byte[16]; Array.Copy(h2, 16, iv, 0, 16);

            byte[] cipherData = new byte[cipherLength];
            Array.Copy(raw, 4, cipherData, 0, cipherLength);
            byte[] plaintext = AesCbcDecryptNoPad(key, iv, cipherData);

            // 去除 PKCS7 填充
            if (plaintext.Length > 0)
            {
                int padding = plaintext[plaintext.Length - 1];
                if (padding >= 1 && padding <= 16 && padding <= plaintext.Length)
                    plaintext = SubArray(plaintext, 0, plaintext.Length - padding);
            }
            // 去除尾部零字节
            while (plaintext.Length > 0 && plaintext[plaintext.Length - 1] == 0)
                plaintext = SubArray(plaintext, 0, plaintext.Length - 1);
            return Encoding.UTF8.GetString(plaintext);
        }

        // ===== 辅助方法 =====

        private static int PopCount(int i)
        {
            int count = 0;
            while (i > 0) { count += i & 1; i >>= 1; }
            return count;
        }

        private static byte[] HexToBytes(string hex)
        {
            if (hex.Length % 2 != 0) throw new FormatException("invalid hex length");
            byte[] result = new byte[hex.Length / 2];
            for (int i = 0; i < result.Length; i++)
            {
                int hi = HexVal(hex[2 * i]);
                int lo = HexVal(hex[2 * i + 1]);
                if (hi < 0 || lo < 0) throw new FormatException("invalid hex char");
                result[i] = (byte)((hi << 4) | lo);
            }
            return result;
        }

        private static int HexVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        private static byte[] Sha512(byte[] data)
        {
            using (var sha = SHA512.Create()) return sha.ComputeHash(data);
        }

        private static byte[] AesCbcDecryptNoPad(byte[] key, byte[] iv, byte[] data)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.None;
                using (var dec = aes.CreateDecryptor())
                    return dec.TransformFinalBlock(data, 0, data.Length);
            }
        }

        private static byte[] Concat(params byte[][] arrays)
        {
            int total = 0;
            foreach (var a in arrays) total += a.Length;
            var result = new byte[total];
            int pos = 0;
            foreach (var a in arrays) { Array.Copy(a, 0, result, pos, a.Length); pos += a.Length; }
            return result;
        }

        private static byte[] SubArray(byte[] src, int start, int len)
        {
            var result = new byte[len];
            Array.Copy(src, start, result, 0, len);
            return result;
        }
    }
}
