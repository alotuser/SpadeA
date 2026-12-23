using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace SpadeA.Core
{
    /// <summary>单个文件的处理结果。</summary>
    public class ProcessResult
    {
        public string Source;
        public string Output;
        public bool Success;
        public string Message;
    }

    /// <summary>
    /// 批量解密（线程池并发）：扫描目录下 .mp4，读取同级「文件名.mp4.json」提取 spade_a，
    /// 派生 AES-128 密钥并解密，输出到「目录\out」。
    /// </summary>
    public static class SpadeAProcessor
    {
        /// <summary>默认并发数。</summary>
        public const int DefaultMaxDegree = 4;

        /// <summary>处理整个目录（默认并发）。</summary>
        public static List<ProcessResult> ProcessDirectory(string dir, Action<string> onLog)
        {
            return ProcessDirectory(dir, onLog, DefaultMaxDegree);
        }

        /// <summary>处理整个目录。maxDegree 为并发线程数；onLog 用于回传进度文本（可并发调用）。</summary>
        public static List<ProcessResult> ProcessDirectory(string dir, Action<string> onLog, int maxDegree)
        {
            var results = new List<ProcessResult>();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                Log(onLog, "目录不存在：" + dir);
                return results;
            }


            
            var di = new DirectoryInfo(Path.GetFullPath(dir));

            if (di.Parent == null)
            {
                Log(onLog, "目录为根路径，无法生成同级输出目录：" + dir);
                return results;
            }

            string outDir = Path.Combine(di.Parent.FullName, di.Name + "_out");
 
            Directory.CreateDirectory(outDir);
            Log(onLog, "输出目录：" + outDir);

            string[] mp4Files = Directory.GetFiles(dir, "*.mp4", SearchOption.AllDirectories);
            if (mp4Files.Length == 0)
            {
                Log(onLog, "目录下未找到 .mp4 文件");
                return results;
            }
            int degree = Math.Max(1, maxDegree);
            Log(onLog, "共找到 " + mp4Files.Length + " 个 .mp4 文件，并发数 " + degree);

            // 按索引槽位存放结果，保证输出顺序与文件顺序一致
            var slots = new ProcessResult[mp4Files.Length];
            for (int i = 0; i < mp4Files.Length; i++)
                slots[i] = new ProcessResult { Source = mp4Files[i] };

            var options = new ParallelOptions { MaxDegreeOfParallelism = degree };
            string rootFull = di.FullName;

            Parallel.For(0, mp4Files.Length, options, i =>
            {
                string srcFile = mp4Files[i];
                string fileDir = Path.GetDirectoryName(srcFile);

                string relativePath = GetRelativePath(rootFull, fileDir);
                string targetSubDir = Path.Combine(outDir, relativePath);

                Directory.CreateDirectory(targetSubDir);
                // 传给 ProcessOne 的输出目录改成这个子目录
                slots[i] = ProcessOne(srcFile, targetSubDir, i + 1, mp4Files.Length, onLog);
            });

            return new List<ProcessResult>(slots);
        }
        private static string GetRelativePath(string basePath, string targetPath)
        {
            Uri baseUri = new Uri(basePath + Path.DirectorySeparatorChar);
            Uri targetUri = new Uri(targetPath + Path.DirectorySeparatorChar);
            Uri relativeUri = baseUri.MakeRelativeUri(targetUri);
            return Uri.UnescapeDataString(relativeUri.ToString())
                .Replace('/', Path.DirectorySeparatorChar);
        }
        /// <summary>处理单个 .mp4：读 json -> 派生密钥 -> 解密 -> 写出。</summary>
        private static ProcessResult ProcessOne(string mp4, string outDir, int index, int total, Action<string> onLog)
        {
            string name = Path.GetFileName(mp4);
            var r = new ProcessResult { Source = mp4 };
            try
            {
                byte[] input = File.ReadAllBytes(mp4);

                // 1. 先判定是否加密：未加密的文件不需要解密，直接复制到输出目录
                string marker;
                if (!Mp4Decryptor.IsEncrypted(input, out marker))
                {
                    string copyPath = Path.Combine(outDir, name);
                    File.WriteAllBytes(copyPath, input);
                    r.Success = true;
                    r.Output = copyPath;
                    r.Message = "未加密，无需解密，已直接复制";
                }
                else
                {
                    // 2. 读取同级 json（整个文件名称 + .json）
                    string jsonPath = mp4 + ".json";
                    if (!File.Exists(jsonPath))
                    {
                        r.Success = false;
                        r.Message = "已加密（" + marker + "），但未找到对应 json：" + Path.GetFileName(jsonPath);
                    }
                    else
                    {
                        // 3. 提取 spade_a 并派生密钥
                        string spadeA = ReadSpadeA(jsonPath);
                        if (string.IsNullOrEmpty(spadeA))
                        {
                            r.Success = false;
                            r.Message = "已加密（" + marker + "），但 json 中未找到 spade_a";
                        }
                        else
                        {
                            byte[] key = SpadeADecryptor.DeriveKey(spadeA);
                            if (key == null)
                            {
                                r.Success = false;
                                r.Message = "已加密（" + marker + "），但 spade_a 密钥派生失败";
                            }
                            else
                            {
                                // 4. 解密并写出
                                byte[] output = Mp4Decryptor.DecryptMp4Buffer(input, key);
                                string outPath = Path.Combine(outDir, name);
                                File.WriteAllBytes(outPath, output);
                                r.Success = true;
                                r.Output = outPath;
                                r.Message = "已加密（" + marker + "），解密成功，输出 " + output.Length + " 字节";
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                r.Success = false;
                r.Message = "异常：" + e.Message;
            }
            Log(onLog, "[" + index + "/" + total + "] " + name + " -> " + r.Message);
            return r;
        }

        /// <summary>从 json 提取 spade_a：根 quality + video_model(嵌套 JSON 字符串) 中匹配清晰度的 encrypt_info.spade_a。</summary>
        public static string ReadSpadeA(string jsonPath)
        {
            var ser = new JavaScriptSerializer
            {
                MaxJsonLength = 64 * 1024 * 1024
            };
            var root = (Dictionary<string, object>)ser.Deserialize(File.ReadAllText(jsonPath), typeof(Dictionary<string, object>));
            string quality = Str(root["quality"]);
            object vmObj = root["video_model"];
            if (vmObj == null) return null;
            var vm = (Dictionary<string, object>)ser.Deserialize(Str(vmObj), typeof(Dictionary<string, object>));
            object listObj = vm["video_list"];
            if (!(listObj is IList)) return null;
            IList list = (IList)listObj;

            string fallback = null;
            for (int i = 0; i < list.Count; i++)
            {
                if (!(list[i] is Dictionary<string, object> it)) continue;
                string spadeA = it["encrypt_info"] is Dictionary<string, object> enc ? Str(enc["spade_a"]) : null;
                if (string.IsNullOrEmpty(spadeA)) continue;
                if (fallback == null) fallback = spadeA;
                string def = it["video_meta"] is Dictionary<string, object> meta ? Str(meta["definition"]) : null;
                if (!string.IsNullOrEmpty(quality) && def == quality) return spadeA;
            }
            return fallback;
        }

        private static void Log(Action<string> onLog, string msg)
        {
            onLog?.Invoke(msg);
        }

        private static string Str(object o) { return o == null ? "" : o.ToString(); }
    }
}
