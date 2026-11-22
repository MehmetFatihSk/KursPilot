// Designer dosyaları "otomatik oluşturulmuş kod" sayılır; nullable bağlamı açıkça belirtilmelidir (CS8669)
#nullable enable

namespace SurucuKursu.UI;

partial class AnaForm
{
    private System.ComponentModel.IContainer? components = null;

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
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1280, 720);
        Name = "AnaForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "KursPilot – Sürücü Kursu Yönetim Sistemi";
        ResumeLayout(false);
    }
}
