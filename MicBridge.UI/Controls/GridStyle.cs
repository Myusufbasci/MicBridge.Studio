using DevExpress.Utils;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// DevExpress tablolarına ortak düz görünüm: yalnızca yatay ince çizgiler, büyük harfli soluk başlıklar,
/// seçili satırda yumuşak yeşil zemin ve solda 2 px vurgu çizgisi. Sayısal sütunlar sağa yaslı, eş aralıklı yazılır.
/// </summary>
public static class GridStyle
{
    /// <summary>Sütunu eş aralıklı (sayısal) yazı tipiyle ve sağa yaslı gösterir.</summary>
    public const string NumericTag = "num";

    /// <param name="drawContent">Hücrenin içeriğini özel çizer; true dönerse varsayılan metin çizilmez.</param>
    public static void Apply(GridControl grid, GridView view, Func<RowCellCustomDrawEventArgs, Rectangle, bool>? drawContent = null)
    {
        grid.MainView = view;
        grid.LookAndFeel.UseDefaultLookAndFeel = true;
        view.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.False;
        view.OptionsView.EnableAppearanceEvenRow = false;
        view.OptionsView.ShowFilterPanelMode = ShowFilterPanelMode.Never;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.None;
        view.OptionsFind.AlwaysVisible = false;
        view.OptionsFind.ShowFindButton = false;
        view.OptionsCustomization.AllowFilter = false;
        view.RowHeight = 36;
        view.ColumnPanelRowHeight = 32;
        view.Appearance.Empty.BackColor = StudioTheme.Surface;
        view.Appearance.Row.BackColor = StudioTheme.Surface;
        view.Appearance.Row.ForeColor = StudioTheme.Text;

        int hotRow = GridControl.InvalidRowHandle;
        view.MouseMove += (_, e) =>
        {
            var hit = view.CalcHitInfo(e.Location);
            int row = hit.InRow ? hit.RowHandle : GridControl.InvalidRowHandle;
            if (row == hotRow) return;
            int old = hotRow;
            hotRow = row;
            view.InvalidateRow(old);
            view.InvalidateRow(row);
        };
        view.MouseLeave += (_, _) =>
        {
            int old = hotRow;
            hotRow = GridControl.InvalidRowHandle;
            view.InvalidateRow(old);
        };

        view.CustomDrawColumnHeader += (_, e) =>
        {
            e.Handled = true;
            var g = e.Cache.Graphics;
            var b = e.Bounds;
            using (var back = new SolidBrush(StudioTheme.Surface2)) g.FillRectangle(back, b);
            using (var line = new Pen(StudioTheme.Border)) g.DrawLine(line, b.Left, b.Bottom - 1, b.Right, b.Bottom - 1);
            if (e.Column == null) return;

            bool numeric = IsNumeric(e.Column);
            var text = e.Column.GetCaption().ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            var font = StudioTheme.Sans(11, semibold: true);
            var area = Rectangle.FromLTRB(b.Left + Pad(e.Column), b.Top, b.Right - 8, b.Bottom);
            int textWidth = StudioTheme.MeasureText(text, font);
            if (e.Column.SortOrder != DevExpress.Data.ColumnSortOrder.None)
            {
                var icon = e.Column.SortOrder == DevExpress.Data.ColumnSortOrder.Descending ? "sort" : "sort-up";
                int iconX = numeric ? area.Right - 11 : area.Left + textWidth + 4;
                StudioIcons.Draw(g, icon, new Rectangle(iconX, b.Top, 11, b.Height), 11, StudioTheme.TextSecondary);
                if (numeric) area.Width -= 15;
            }

            StudioTheme.DrawText(g, text, font, StudioTheme.TextMuted, area,
                (numeric ? TextFormatFlags.Right : TextFormatFlags.Left) | TextFormatFlags.VerticalCenter);
        };

        view.CustomDrawCell += (_, e) =>
        {
            e.Handled = true;
            var g = e.Cache.Graphics;
            var b = e.Bounds;
            bool selected = e.RowHandle == view.FocusedRowHandle;
            var back = selected ? StudioTheme.AccentSoft : e.RowHandle == hotRow ? StudioTheme.Surface2 : StudioTheme.Surface;
            var full = new Rectangle(b.X - 1, b.Y - 1, b.Width + 2, b.Height + 2);
            using (var brush = new SolidBrush(back)) g.FillRectangle(brush, full);
            using (var line = new Pen(StudioTheme.BorderSubtle)) g.DrawLine(line, full.Left, full.Bottom - 1, full.Right, full.Bottom - 1);
            if (selected && e.Column.VisibleIndex == 0)
                using (var accent = new SolidBrush(StudioTheme.Accent)) g.FillRectangle(accent, full.Left, full.Top, 2, full.Height - 1);

            var content = Rectangle.FromLTRB(b.Left + Pad(e.Column) - 1, b.Top, b.Right - 7, b.Bottom);
            if (drawContent?.Invoke(e, content) == true) return;

            bool numeric = IsNumeric(e.Column);
            StudioTheme.DrawText(g, e.DisplayText ?? string.Empty,
                numeric ? StudioTheme.Mono(12) : StudioTheme.Sans(13),
                numeric || e.Column.Tag as string == "secondary" ? StudioTheme.TextSecondary : StudioTheme.Text,
                content, (numeric ? TextFormatFlags.Right : TextFormatFlags.Left) | TextFormatFlags.VerticalCenter);
        };

        view.FocusedRowChanged += (_, e) =>
        {
            view.InvalidateRow(e.PrevFocusedRowHandle);
            view.InvalidateRow(e.FocusedRowHandle);
        };
    }

    public static GridColumn AddColumn(GridView view, string field, string caption, int width = 0, string? tag = null)
    {
        var column = view.Columns.AddVisible(field, caption);
        column.OptionsColumn.AllowEdit = false;
        column.Tag = tag;
        if (width > 0)
        {
            column.Width = width;
            // Auto width shares the free space by these widths; a small minimum keeps every column on screen.
            column.MinWidth = Math.Min(width, 48);
        }

        return column;
    }

    private static bool IsNumeric(GridColumn column) => column.Tag as string == NumericTag;

    // The first column is indented like the mockup's 12 px table padding.
    private static int Pad(GridColumn column) => column.VisibleIndex == 0 ? 12 : 8;
}
