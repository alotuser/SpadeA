using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using SpadeA.Core;

namespace SpadeA.WinForm
{
    /// <summary>
    /// 主界面：目录输入框 + 选择按钮 + 导出按钮 + 日志区（AntdUI 风格）。
    /// 控件布局见 MainForm.Designer.cs（可在可视化设计器中编辑）。
    /// 导出时扫描目录下 .mp4，读取同级「文件名.mp4.json」提取 spade_a 派生密钥并解密，输出到「目录\out」。
    /// </summary>
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
        }

        private void ChooseDir_Click(object sender, EventArgs e)
        {
 
            using (var dlg = new FolderBrowserDialog())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    dirBox.Text = dlg.SelectedPath;
            }
 
        }

        private void Export_Click(object sender, EventArgs e)
        {
            string dir = dirBox.Text.Trim();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show( "请先选择有效的目录");
                return;
            }

            int degree = ParseDegree(concurrencyBox.Text);

            exportBtn.Enabled = false;
            chooseBtn.Enabled = false;
            concurrencyBox.Enabled = false;
            logBox.Clear();
            SetStatus("处理中…");

            var thread = new Thread(() =>
            {
                int ok = 0, fail = 0;
                try
                {
                    List<ProcessResult> results = SpadeAProcessor.ProcessDirectory(dir, msg => AppendLog(msg), degree);
                    foreach (var r in results) { if (r.Success) ok++; else fail++; }
                    AppendLog("完成：成功 " + ok + " 个，失败 " + fail + " 个");
                    SetStatus("完成：成功 " + ok + "，失败 " + fail);
                }
                catch (Exception ex)
                {
                    AppendLog("发生错误：" + ex.Message);
                    SetStatus("出错");
                }
                finally
                {
                    BeginInvoke(new Action(() =>
                    {
                        exportBtn.Enabled = true;
                        chooseBtn.Enabled = true;
                        concurrencyBox.Enabled = true;
                    }));
                }
            })
            {
                IsBackground = true
            };
            thread.Start();
        }

        /// <summary>解析并发数，非法时回退默认 4。</summary>
        private static int ParseDegree(string text)
        {
            if (int.TryParse((text ?? "").Trim(), out int v) && v >= 1 && v <= 32) return v;
            return SpadeAProcessor.DefaultMaxDegree;
        }

        private void AppendLog(string msg)
        {
            if (IsHandleCreated)
                BeginInvoke(new Action(() =>
                {
                    logBox.AppendText(msg + Environment.NewLine);
                    logBox.ScrollToCaret();
                }));
        }

        private void SetStatus(string text)
        {
            if (IsHandleCreated)
                BeginInvoke(new Action(() => { statusLabel.Text = text; }));
        }
    }
}
