namespace SpadeA.WinForm
{
    partial class MainForm
    {
        /// <summary>必需的设计器变量。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>清理所有正在使用的资源。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.layout = new System.Windows.Forms.TableLayoutPanel();
            this.dirRow = new System.Windows.Forms.TableLayoutPanel();
            this.dirBox = new System.Windows.Forms.TextBox();
            this.chooseBtn = new System.Windows.Forms.Button();
            this.exportRow = new System.Windows.Forms.TableLayoutPanel();
            this.concurrencyLabel = new System.Windows.Forms.Label();
            this.concurrencyBox = new System.Windows.Forms.NumericUpDown();
            this.exportBtn = new System.Windows.Forms.Button();
            this.logBox = new System.Windows.Forms.TextBox();
            this.statusLabel = new System.Windows.Forms.Label();
            this.layout.SuspendLayout();
            this.dirRow.SuspendLayout();
            this.exportRow.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.concurrencyBox)).BeginInit();
            this.SuspendLayout();
            // 
            // layout
            // 
            this.layout.ColumnCount = 1;
            this.layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.Controls.Add(this.dirRow, 0, 0);
            this.layout.Controls.Add(this.exportRow, 0, 1);
            this.layout.Controls.Add(this.logBox, 0, 2);
            this.layout.Controls.Add(this.statusLabel, 0, 3);
            this.layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.layout.Location = new System.Drawing.Point(0, 0);
            this.layout.Name = "layout";
            this.layout.RowCount = 4;
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this.layout.Size = new System.Drawing.Size(744, 451);
            this.layout.TabIndex = 0;
            // 
            // dirRow
            // 
            this.dirRow.ColumnCount = 2;
            this.dirRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.dirRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 90F));
            this.dirRow.Controls.Add(this.dirBox, 0, 0);
            this.dirRow.Controls.Add(this.chooseBtn, 1, 0);
            this.dirRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dirRow.Location = new System.Drawing.Point(3, 3);
            this.dirRow.Name = "dirRow";
            this.dirRow.RowCount = 1;
            this.dirRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.dirRow.Size = new System.Drawing.Size(738, 30);
            this.dirRow.TabIndex = 0;
            // 
            // dirBox
            // 
            this.dirBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dirBox.Location = new System.Drawing.Point(3, 3);
            this.dirBox.Name = "dirBox";
            this.dirBox.Size = new System.Drawing.Size(642, 23);
            this.dirBox.TabIndex = 0;
            // 
            // chooseBtn
            // 
            this.chooseBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this.chooseBtn.Location = new System.Drawing.Point(648, 0);
            this.chooseBtn.Margin = new System.Windows.Forms.Padding(0);
            this.chooseBtn.Name = "chooseBtn";
            this.chooseBtn.Size = new System.Drawing.Size(90, 30);
            this.chooseBtn.TabIndex = 1;
            this.chooseBtn.Text = "选择目录";
            this.chooseBtn.UseVisualStyleBackColor = true;
            this.chooseBtn.Click += new System.EventHandler(this.ChooseDir_Click);
            // 
            // exportRow
            // 
            this.exportRow.ColumnCount = 3;
            this.exportRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 60F));
            this.exportRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.exportRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.exportRow.Controls.Add(this.concurrencyLabel, 0, 0);
            this.exportRow.Controls.Add(this.concurrencyBox, 1, 0);
            this.exportRow.Controls.Add(this.exportBtn, 2, 0);
            this.exportRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.exportRow.Location = new System.Drawing.Point(3, 39);
            this.exportRow.Name = "exportRow";
            this.exportRow.RowCount = 1;
            this.exportRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.exportRow.Size = new System.Drawing.Size(738, 30);
            this.exportRow.TabIndex = 1;
            // 
            // concurrencyLabel
            // 
            this.concurrencyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.concurrencyLabel.Location = new System.Drawing.Point(3, 0);
            this.concurrencyLabel.Name = "concurrencyLabel";
            this.concurrencyLabel.Size = new System.Drawing.Size(54, 30);
            this.concurrencyLabel.TabIndex = 0;
            this.concurrencyLabel.Text = "并发数";
            this.concurrencyLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // concurrencyBox
            // 
            this.concurrencyBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.concurrencyBox.Location = new System.Drawing.Point(63, 3);
            this.concurrencyBox.Maximum = new decimal(new int[] {
            32,
            0,
            0,
            0});
            this.concurrencyBox.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.concurrencyBox.Name = "concurrencyBox";
            this.concurrencyBox.Size = new System.Drawing.Size(64, 23);
            this.concurrencyBox.TabIndex = 1;
            this.concurrencyBox.Value = new decimal(new int[] {
            7,
            0,
            0,
            0});
            // 
            // exportBtn
            // 
            this.exportBtn.Dock = System.Windows.Forms.DockStyle.Fill;
            this.exportBtn.Location = new System.Drawing.Point(130, 0);
            this.exportBtn.Margin = new System.Windows.Forms.Padding(0);
            this.exportBtn.Name = "exportBtn";
            this.exportBtn.Size = new System.Drawing.Size(608, 30);
            this.exportBtn.TabIndex = 2;
            this.exportBtn.Text = "导出";
            this.exportBtn.UseVisualStyleBackColor = true;
            this.exportBtn.Click += new System.EventHandler(this.Export_Click);
            // 
            // logBox
            // 
            this.logBox.BackColor = System.Drawing.Color.White;
            this.logBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.logBox.Font = new System.Drawing.Font("Consolas", 9F);
            this.logBox.Location = new System.Drawing.Point(3, 75);
            this.logBox.Multiline = true;
            this.logBox.Name = "logBox";
            this.logBox.ReadOnly = true;
            this.logBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.logBox.Size = new System.Drawing.Size(738, 349);
            this.logBox.TabIndex = 2;
            // 
            // statusLabel
            // 
            this.statusLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.statusLabel.Location = new System.Drawing.Point(3, 427);
            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new System.Drawing.Size(738, 24);
            this.statusLabel.TabIndex = 3;
            this.statusLabel.Text = "就绪";
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(744, 451);
            this.Controls.Add(this.layout);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Spade-A 解密工具";
            this.layout.ResumeLayout(false);
            this.layout.PerformLayout();
            this.dirRow.ResumeLayout(false);
            this.dirRow.PerformLayout();
            this.exportRow.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.concurrencyBox)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel layout;
        private System.Windows.Forms.TableLayoutPanel dirRow;
        private System.Windows.Forms.TextBox dirBox;
        private System.Windows.Forms.Button chooseBtn;
        private System.Windows.Forms.TableLayoutPanel exportRow;
        private System.Windows.Forms.Button exportBtn;
        private System.Windows.Forms.Label concurrencyLabel;
        private System.Windows.Forms.NumericUpDown concurrencyBox;
        private System.Windows.Forms.TextBox logBox;
        private System.Windows.Forms.Label statusLabel;
    }
}
