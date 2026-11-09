namespace MicBridge.UI.Forms;

partial class MainStudioRibbonForm
{
    private System.ComponentModel.IContainer components = null;
    private DevExpress.XtraBars.Ribbon.RibbonControl ribbonControl;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageLive;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageSoundboard;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageLibrary;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageAi;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageReports;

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
        this.components = new System.ComponentModel.Container();
        this.ribbonControl = new DevExpress.XtraBars.Ribbon.RibbonControl();
        this.pageLive = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageSoundboard = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageLibrary = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageAi = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.pageReports = new DevExpress.XtraBars.Ribbon.RibbonPage();
        ((System.ComponentModel.ISupportInitialize)(this.ribbonControl)).BeginInit();
        this.SuspendLayout();
        // 
        // ribbonControl
        // 
        this.ribbonControl.ExpandCollapseItem.Id = 0;
        this.ribbonControl.Items.AddRange(new DevExpress.XtraBars.BarItem[] {
            this.ribbonControl.ExpandCollapseItem
        });
        this.ribbonControl.Location = new System.Drawing.Point(0, 0);
        this.ribbonControl.MaxItemId = 1;
        this.ribbonControl.Name = "ribbonControl";
        this.ribbonControl.Pages.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPage[] {
            this.pageLive,
            this.pageSoundboard,
            this.pageLibrary,
            this.pageAi,
            this.pageReports
        });
        this.ribbonControl.Size = new System.Drawing.Size(1200, 160);
        // 
        // pageLive
        // 
        this.pageLive.Name = "pageLive";
        this.pageLive.Text = "Canlı Stüdyo";
        // 
        // pageSoundboard
        // 
        this.pageSoundboard.Name = "pageSoundboard";
        this.pageSoundboard.Text = "Soundboard";
        // 
        // pageLibrary
        // 
        this.pageLibrary.Name = "pageLibrary";
        this.pageLibrary.Text = "Kütüphane";
        // 
        // pageAi
        // 
        this.pageAi.Name = "pageAi";
        this.pageAi.Text = "AI Asistanı";
        // 
        // pageReports
        // 
        this.pageReports.Name = "pageReports";
        this.pageReports.Text = "Raporlar";
        // 
        // MainStudioRibbonForm
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 16F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(1200, 750);
        this.Controls.Add(this.ribbonControl);
        this.Name = "MainStudioRibbonForm";
        this.Ribbon = this.ribbonControl;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "MicBridge Studio";
        ((System.ComponentModel.ISupportInitialize)(this.ribbonControl)).EndInit();
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
