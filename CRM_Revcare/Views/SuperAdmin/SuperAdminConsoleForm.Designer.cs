namespace CRM_Revcare_
{
    partial class PlatformAdminForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1280, 780);
            MinimumSize = new System.Drawing.Size(1060, 680);
            Name = "PlatformAdminForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "RevCare Auto Hub CRM — SuperAdmin Platform Console";
            ResumeLayout(false);
        }
    }
}
