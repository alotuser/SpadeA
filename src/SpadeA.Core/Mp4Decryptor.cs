using System;
using System.Collections.Generic;
using System.Text;

namespace SpadeA
{
    /// <summary>MP4 Box 节点。</summary>
    public class Mp4Box
    {
        public string Typ;
        public int Off;
        public int Size;
        public int Hdr;
        public List<Mp4Box> Children;
    }

    /// <summary>
    /// CENC-AES-CTR 加密 MP4 的解密与容器重写（移植自 hongguo.js）。
    /// 输入完整加密 MP4，输出解密并去除 sinf/schm 等加密标记的标准 MP4。
    /// </summary>
    public static class Mp4Decryptor
    {
        private static readonly string[] ContainerTypes = { "moov", "trak", "mdia", "minf", "stbl", "edts", "dinf", "udta" };
        private static readonly string[] EncryptedSampleBoxes = { "senc", "saio", "saiz", "sgpd", "sbgp" };
        private static readonly Encoding Latin1 = Encoding.GetEncoding("ISO-8859-1");

        /// <summary>解密完整 MP4 并重建 moov（内存版）。</summary>
        public static byte[] DecryptMp4Buffer(byte[] input, byte[] key)
        {
            byte[] data = (byte[])input.Clone();
            int total = data.Length;
            var top = ParseBoxes(data, 0, total, 0);
            Mp4Box moov = FindBox(top, "moov") ?? throw new Exception("no moov box found in MP4");
            var trackInfo = Mp4TrackInfo(data, top, total);
            bool encrypted = HasSampleEncryption(top);
            foreach (var t in trackInfo)
                if (t.Encrypted || t.Ivs.Count > 0) { encrypted = true; break; }
            if (encrypted && (key == null || key.Length != 16)) throw new Exception("Invalid CENC key");

            foreach (var ti in trackInfo)
            {
                for (int i = 0; i < ti.Offs.Length; i++)
                {
                    int off = ti.Offs[i];
                    int sz = ti.Sizes[i];
                    if (off + sz > total) throw new Exception("MP4 sample exceeds file bounds");
                    if (i < ti.Ivs.Count)
                    {
                        byte[] nonce = new byte[8];
                        Array.Copy(ti.Ivs[i], 0, nonce, 0, 8);
                        byte[] cipher = new byte[sz];
                        Array.Copy(data, off, cipher, 0, sz);
                        byte[] plain = SpadeADecryptor.DecryptSample(key, nonce, cipher);
                        Array.Copy(plain, 0, data, off, plain.Length);
                    }
                }
            }

            var order = new List<Mp4Box>(top);
            int firstMedia = IndexOfType(order, "mdat");
            if (firstMedia >= 0 && order.IndexOf(moov) > firstMedia)
            {
                order.Remove(moov);
                order.Insert(firstMedia, moov);
            }
            byte[] newMoov = RebuildMoov(data, moov.Off, moov.Size, top, order, null);
            var outList = new List<byte>();
            foreach (var box in order)
            {
                if (box.Typ == "moov") outList.AddRange(newMoov);
                else outList.AddRange(SubArray(data, box.Off, box.Size));
            }
            return outList.ToArray();
        }

        // ===== Box 解析 =====

        public static List<Mp4Box> ParseBoxes(byte[] data, int start, int end, int depth)
        {
            if (depth > 32) throw new Exception("MP4 box nesting exceeds limit");
            var boxes = new List<Mp4Box>();
            int off = start;
            while (off + 8 <= end)
            {
                int size = ReadU32BE(data, off);
                string typ = Latin1.GetString(data, off + 4, 4);
                int hdr = 8;
                if (size == 1)
                {
                    if (off + 16 > end) throw new Exception("Truncated MP4 box header");
                    size = (int)ReadU64BE(data, off + 8);
                    hdr = 16;
                }
                else if (size == 0) size = end - off;
                if (size < hdr || off + size > end) throw new Exception("Invalid MP4 box size");

                List<Mp4Box> children = null;
                if (Array.IndexOf(ContainerTypes, typ) >= 0)
                    children = ParseBoxes(data, off + hdr, off + size, depth + 1);

                boxes.Add(new Mp4Box { Typ = typ, Off = off, Size = size, Hdr = hdr, Children = children });
                off += size;
            }
            if (off != end) throw new Exception("Truncated MP4 box");
            return boxes;
        }

        private static Mp4Box FindBox(List<Mp4Box> boxes, string type)
        {
            if (boxes == null) return null;
            foreach (var b in boxes) if (b.Typ == type) return b;
            return null;
        }

        private static int IndexOfType(List<Mp4Box> boxes, string type)
        {
            for (int i = 0; i < boxes.Count; i++) if (boxes[i].Typ == type) return i;
            return -1;
        }

        // ===== 加密判定 =====

        /// <summary>CENC / Spade-A 加密相关 box 类型。</summary>
        private static readonly string[] EncryptionMarkerTypes = { "senc", "sinf", "schm", "saiz", "saio", "tenc", "pssh" };

        /// <summary>
        /// 判断 MP4 是否为加密文件（Spade-A / CENC）。
        /// 判定依据：stsd 中出现 encv/enca 保护样本描述，或 moov 内出现 senc/sinf/schm/saiz/saio/tenc/pssh。
        /// marker 返回命中的标记（如 "senc/sinf/schm/saiz/saio/tenc/encv/enca"），未加密返回 null。
        /// </summary>
        public static bool IsEncrypted(byte[] input, out string marker)
        {
            marker = null;
            var top = ParseBoxes(input, 0, input.Length, 0);
            Mp4Box moov = FindBox(top, "moov");
            if (moov == null) throw new Exception("no moov box found in MP4");

            var hits = new List<string>();
            foreach (var box in WalkBox(moov))
            {
                if (Array.IndexOf(EncryptionMarkerTypes, box.Typ) >= 0 && !hits.Contains(box.Typ))
                    hits.Add(box.Typ);
                if (box.Typ == "stsd")
                {
                    foreach (var entryType in StsdEntryTypes(input, box))
                        if ((entryType == "encv" || entryType == "enca") && !hits.Contains(entryType))
                            hits.Add(entryType);
                }
            }
            marker = hits.Count == 0 ? null : string.Join("/", hits.ToArray());
            return hits.Count > 0;
        }

        /// <summary>列出 stsd 中样本描述条目的类型（avc1 / hvc1 / mp4a / encv / enca…）。</summary>
        private static List<string> StsdEntryTypes(byte[] data, Mp4Box stsd)
        {
            var types = new List<string>();
            int count = ReadU32BE(data, stsd.Off + 12);
            int p = stsd.Off + 16;
            for (int i = 0; i < count; i++)
            {
                if (p + 8 > stsd.Off + stsd.Size) break;
                int size = ReadU32BE(data, p);
                if (size < 8 || p + size > stsd.Off + stsd.Size) break;
                types.Add(Latin1.GetString(data, p + 4, 4));
                p += size;
            }
            return types;
        }

        private static bool HasSampleEncryption(List<Mp4Box> boxes)
        {
            foreach (var box in boxes)
                if (box.Typ == "senc" || (box.Children != null && HasSampleEncryption(box.Children))) return true;
            return false;
        }

        private static IEnumerable<Mp4Box> WalkBox(Mp4Box box)
        {
            if (box.Children != null)
                foreach (var c in box.Children)
                    foreach (var x in WalkBox(c)) yield return x;
            yield return box;
        }

        // ===== Track 信息 =====

        private class TrackInfo
        {
            public int[] Sizes;
            public int[] Offs;
            public List<byte[]> Ivs = new List<byte[]>();
            public Mp4Box Stco;
            public bool Encrypted;
        }

        private static List<TrackInfo> Mp4TrackInfo(byte[] data, List<Mp4Box> top, int total)
        {
            foreach (var b in top)
                if (b.Typ == "moof") throw new Exception("Fragmented MP4 is not supported");

            var stbls = new List<Mp4Box>();
            foreach (var b in WalkBoxList(top)) if (b.Typ == "stbl") stbls.Add(b);

            var trackInfo = new List<TrackInfo>();
            int sampleBudget = 0;
            foreach (var stbl in stbls)
            {
                var stsz = FindBox(stbl.Children, "stsz");
                var stco = FindBox(stbl.Children, "stco") ?? FindBox(stbl.Children, "co64");
                var stsc = FindBox(stbl.Children, "stsc");
                var senc = FindBox(stbl.Children, "senc");
                var stsd = FindBox(stbl.Children, "stsd");

                bool enc = false;
                if (stsd != null)
                {
                    int cursor = stsd.Off + 16;
                    int count = ReadU32BE(data, stsd.Off + 12);
                    for (int i = 0; i < count; i++)
                    {
                        if (cursor + 8 > stsd.Off + stsd.Size) throw new Exception("Truncated MP4 sample description");
                        int size = ReadU32BE(data, cursor);
                        if (size < 8 || cursor + size > stsd.Off + stsd.Size) throw new Exception("Invalid MP4 sample description");
                        string type = Latin1.GetString(data, cursor + 4, 4);
                        if (type == "encv" || type == "enca") enc = true;
                        cursor += size;
                    }
                }
                if (enc && (stsz == null || stco == null || stsc == null || senc == null))
                    throw new Exception("Unsupported encrypted MP4 track layout");
                if (stsz == null || stco == null || stsc == null) continue;

                int ss = ReadU32BE(data, stsz.Off + 12);
                int n = ReadU32BE(data, stsz.Off + 16);
                sampleBudget += n;
                if (sampleBudget > 100000) throw new Exception("MP4 sample count exceeds budget");
                if (n > 100000 || (ss == 0 && 20 + n * 4 > stsz.Size)) throw new Exception("Invalid MP4 sample sizes");

                int[] sizes = new int[n];
                if (ss == 0)
                    for (int i = 0; i < n; i++) sizes[i] = ReadU32BE(data, stsz.Off + 20 + i * 4);

                int nc = ReadU32BE(data, stco.Off + 12);
                int chunkStride = stco.Typ == "co64" ? 8 : 4;
                if (16 + nc * chunkStride > stco.Size) throw new Exception("Invalid MP4 chunk offsets");
                var chunkOffs = new int[nc];
                for (int i = 0; i < nc; i++)
                {
                    int position = stco.Off + 16 + i * chunkStride;
                    chunkOffs[i] = chunkStride == 8 ? (int)ReadU64BE(data, position) : ReadU32BE(data, position);
                }

                int ns = ReadU32BE(data, stsc.Off + 12);
                if (16 + ns * 12 > stsc.Size) throw new Exception("Invalid MP4 sample-to-chunk table");
                var stscTab = new int[ns, 3];
                for (int i = 0; i < ns; i++)
                {
                    stscTab[i, 0] = ReadU32BE(data, stsc.Off + 16 + i * 12);
                    stscTab[i, 1] = ReadU32BE(data, stsc.Off + 20 + i * 12);
                    stscTab[i, 2] = ReadU32BE(data, stsc.Off + 24 + i * 12);
                }

                var ivs = new List<byte[]>();
                if (senc != null)
                {
                    int sc = ReadU32BE(data, senc.Off + 12);
                    if (ReadU32BE(data, senc.Off + 8) != 0 || sc != n || senc.Size != 16 + sc * 8)
                        throw new Exception("Unsupported CENC encryption layout (requires full samples and 8-byte IVs)");
                    for (int i = 0; i < sc; i++)
                        ivs.Add(SubArray(data, senc.Off + 16 + i * 8, 8));
                }

                if (n > 0 && (stscTab.GetLength(0) == 0 || stscTab[0, 0] != 1)) throw new Exception("Invalid first MP4 chunk");

                var chunkSpc = new Dictionary<int, int>();
                for (int i = 0; i < stscTab.GetLength(0); i++)
                {
                    int fc = stscTab[i, 0];
                    int spc = stscTab[i, 1];
                    int nxt = (i + 1 < stscTab.GetLength(0)) ? stscTab[i + 1, 0] : (nc + 1);
                    for (int ci = fc - 1; ci < nxt - 1; ci++) chunkSpc[ci] = spc;
                }

                var sampleOffs = new List<int>();
                int si = 0;
                for (int ci = 0; ci < nc; ci++)
                {
                    int off = chunkOffs[ci];
                    int spc = chunkSpc.ContainsKey(ci) ? chunkSpc[ci] : 1;
                    for (int s = 0; s < spc; s++)
                    {
                        if (si >= n) break;
                        sampleOffs.Add(off);
                        off += sizes[si];
                        si++;
                    }
                }
                if (si != n) throw new Exception("MP4 sample-to-chunk count mismatch");

                trackInfo.Add(new TrackInfo { Sizes = sizes, Offs = sampleOffs.ToArray(), Ivs = ivs, Stco = stco, Encrypted = enc });
            }
            return trackInfo;
        }

        private static IEnumerable<Mp4Box> WalkBoxList(List<Mp4Box> boxes)
        {
            if (boxes == null) yield break;
            foreach (var b in boxes)
                foreach (var x in WalkBox(b)) yield return x;
        }

        // ===== moov 重建 =====

        private static byte[] RebuildMoov(byte[] data, int moovOff, int moovSize, List<Mp4Box> top, List<Mp4Box> order, Func<int, int, int> relocate)
        {
            Mp4Box moovBox = FindBox(top, "moov") ?? throw new Exception("no moov box");
            Mp4Box Clone(Mp4Box box)
            {
                return new Mp4Box
                {
                    Typ = box.Typ, Off = box.Off, Size = box.Size, Hdr = box.Hdr,
                    Children = box.Children == null ? null : new List<Mp4Box>(box.Children.ConvertAll(Clone))
                };
            }

            void Prune(Mp4Box box)
            {
                if (box.Children == null) return;
                var keep = new List<Mp4Box>();
                foreach (var c in box.Children)
                {
                    if (Array.IndexOf(EncryptedSampleBoxes, c.Typ) >= 0) continue;
                    Prune(c);
                    keep.Add(c);
                }
                box.Children = keep;
            }

            var tree = Clone(moovBox);
            Prune(tree);

            var patches = new Dictionary<int, byte[]>();
            foreach (var b in WalkBox(tree))
            {
                if (b.Typ != "stsd") continue;
                int content = b.Off + 8;
                int count = ReadU32BE(data, content + 4);
                int p = content + 8;
                var entries = new List<byte[]>();
                for (int i = 0; i < count; i++)
                {
                    int esize = ReadU32BE(data, p);
                    string etyp = Latin1.GetString(data, p + 4, 4);
                    if (etyp == "encv" || etyp == "enca")
                    {
                        int hdrSize = etyp == "encv" ? 78 : 28;
                        var children = ParseBoxes(data, p + 8 + hdrSize, p + esize, 0);
                        string newType;
                        if (etyp == "enca")
                        {
                            if (ReadU16BE(data, p + 16) != 0) throw new Exception("Unsupported audio sample entry version");
                            var sinf = FindBox(children, "sinf");
                            var frma = sinf == null ? null : FindBox(ParseBoxes(data, sinf.Off + sinf.Hdr, sinf.Off + sinf.Size, 0), "frma");
                            newType = frma != null && frma.Size == frma.Hdr + 4
                                ? Latin1.GetString(data, frma.Off + frma.Hdr, 4) : null;
                            if (newType == null || Array.IndexOf(new[] { "mp4a", "ac-3", "ec-3", "Opus", "fLaC" }, newType) < 0)
                                throw new Exception("Unsupported protected audio codec");
                        }
                        else
                        {
                            var sinf = FindBox(children, "sinf");
                            var frma = sinf == null ? null : FindBox(ParseBoxes(data, sinf.Off + sinf.Hdr, sinf.Off + sinf.Size, 0), "frma");
                            string original = frma != null && frma.Size == frma.Hdr + 4
                                ? Latin1.GetString(data, frma.Off + frma.Hdr, 4) : null;
                            bool avc = children != null && children.Exists(c => c.Typ == "avcC");
                            bool hevc = children != null && children.Exists(c => c.Typ == "hvcC");
                            newType = original ?? (avc && !hevc ? "avc1" : hevc && !avc ? "hvc1" : null);
                            if (newType == null || Array.IndexOf(new[] { "avc1", "avc3", "hvc1", "hev1" }, newType) < 0
                                || (newType.StartsWith("avc") ? !avc || hevc : !hevc || avc))
                                throw new Exception("无法确定加密视频的原始编码（codec），请更换片源重试。");
                        }
                        var entry = new byte[8 + hdrSize];
                        WriteU32BE(entry, 0, 0);
                        var tb = Latin1.GetBytes(newType);
                        Array.Copy(tb, 0, entry, 4, tb.Length);
                        Array.Copy(data, p + 8, entry, 8, hdrSize);

                        var entryExtra = new List<byte>();
                        foreach (var child in children)
                            if (child.Typ != "sinf") entryExtra.AddRange(SubArray(data, child.Off, child.Size));
                        var fullEntry = new List<byte>(entry);
                        fullEntry.AddRange(entryExtra);
                        byte[] fullEntryArr = fullEntry.ToArray();
                        WriteU32BE(fullEntryArr, 0, fullEntryArr.Length);
                        entries.Add(fullEntryArr);
                    }
                    else entries.Add(SubArray(data, p, esize));
                    p += esize;
                }
                var stsdHdr = new byte[16];
                Array.Copy(data, b.Off, stsdHdr, 0, 16);
                WriteU32BE(stsdHdr, 12, entries.Count);
                var fullStsdList = new List<byte>(stsdHdr);
                foreach (var e in entries) fullStsdList.AddRange(e);
                byte[] fullStsd = fullStsdList.ToArray();
                WriteU32BE(fullStsd, 0, fullStsd.Length);
                patches[b.Off] = fullStsd;
            }

            byte[] Serialize(Mp4Box box)
            {
                if (box.Children == null)
                    return patches.ContainsKey(box.Off) ? patches[box.Off] : SubArray(data, box.Off, box.Size);
                var bodyList = new List<byte>();
                foreach (var c in box.Children) bodyList.AddRange(Serialize(c));
                byte[] body = bodyList.ToArray();
                var hdrb = new byte[box.Hdr];
                Array.Copy(data, box.Off, hdrb, 0, box.Hdr);
                if (box.Hdr == 8) WriteU32BE(hdrb, 0, 8 + body.Length);
                else { WriteU32BE(hdrb, 0, 1); WriteU64BE(hdrb, 8, (ulong)(16 + body.Length)); }
                var outList = new List<byte>(hdrb);
                outList.AddRange(body);
                return outList.ToArray();
            }

            byte[] first = Serialize(tree);
            var destinations = new Dictionary<int, int>();
            int destination = 0;
            foreach (var box in order)
            {
                destinations[box.Off] = destination;
                destination += box.Typ == "moov" ? first.Length : box.Size;
            }
            foreach (var b in WalkBox(tree))
            {
                if (b.Typ != "stco" && b.Typ != "co64") continue;
                int count = ReadU32BE(data, b.Off + b.Hdr + 4);
                int stride = b.Typ == "co64" ? 8 : 4;
                if (b.Hdr + 8 + count * stride > b.Size) throw new Exception("Invalid MP4 chunk table");
                for (int i = 0; i < count; i++)
                {
                    int position = b.Off + b.Hdr + 8 + i * stride;
                    long old = stride == 8 ? (long)ReadU64BE(data, position) : ReadU32BE(data, position);
                    if (relocate != null)
                    {
                        int updatedReloc = relocate((int)old, first.Length);
                        if (stride == 8) WriteU64BE(data, position, (ulong)updatedReloc);
                        else WriteU32BE(data, position, updatedReloc);
                        continue;
                    }
                    Mp4Box source = null;
                    foreach (var box in top)
                        if (old >= box.Off && old < box.Off + box.Size) { source = box; break; }
                    if (source == null) throw new Exception("Invalid MP4 chunk offset");
                    int updated = (int)old + destinations[source.Off] - source.Off;
                    if (stride == 8) WriteU64BE(data, position, (ulong)updated);
                    else WriteU32BE(data, position, updated);
                }
            }
            return Serialize(tree);
        }

        // ===== 读写辅助 =====

        private static int ReadU32BE(byte[] d, int off)
        {
            return ((d[off] & 0xff) << 24) | ((d[off + 1] & 0xff) << 16) | ((d[off + 2] & 0xff) << 8) | (d[off + 3] & 0xff);
        }

        private static long ReadU64BE(byte[] d, int off)
        {
            long hi = ReadU32BE(d, off) & 0xffffffffL;
            long lo = ReadU32BE(d, off + 4) & 0xffffffffL;
            return (hi << 32) | lo;
        }

        private static ushort ReadU16BE(byte[] d, int off)
        {
            return (ushort)(((d[off] & 0xff) << 8) | (d[off + 1] & 0xff));
        }

        private static void WriteU32BE(byte[] d, int off, int v)
        {
            d[off] = (byte)((v >> 24) & 0xff);
            d[off + 1] = (byte)((v >> 16) & 0xff);
            d[off + 2] = (byte)((v >> 8) & 0xff);
            d[off + 3] = (byte)(v & 0xff);
        }

        private static void WriteU64BE(byte[] d, int off, ulong v)
        {
            for (int i = 0; i < 8; i++) d[off + i] = (byte)((v >> (56 - i * 8)) & 0xff);
        }

        private static byte[] SubArray(byte[] src, int start, int len)
        {
            var result = new byte[len];
            Array.Copy(src, start, result, 0, len);
            return result;
        }
    }
}
