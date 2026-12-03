namespace Tetris.UI
{
    partial class MainForm
    {
        // Required designer variable.
        private System.ComponentModel.IContainer components = null;

        // Clean up any resources being used.
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        // Required method for Designer support - do not modify the contents of this method with the code editor.
        private void InitializeComponent()
        {
            SuspendLayout();
            // 
            // MainForm
            // 
            // 布局全部在 MainForm.LayoutUi 里按 ClientSize 实时计算，
            // 这里用 Dpi 缩放（96 = 100%），避免 Font 缩放把窗口整体缩小。
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(17, 19, 27);
            ClientSize = new Size(880, 660);
            MinimumSize = new Size(700, 560);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "俄罗斯方块 · Tetris";
            ResumeLayout(false);
        }

        #endregion
    }
}
