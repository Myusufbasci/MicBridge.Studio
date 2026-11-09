using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.UI.Controls;
using MicBridge.UI.Forms;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Pages;

/// <summary>"Ses Efektleri" sayfası: mikrofon efektlerinin listesi, ekleme, düzenleme, silme, uygulama ve AI ile üretim.</summary>
public sealed class PresetsPage : StudioPage
{
    private sealed record PresetRow(
        int Id, string Name, string Source, double Pitch, double Gate, double Low, double Mid, double High, double Limiter, string Description);

    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly StudioPanel _frame = new() { FillColor = StudioTheme.Surface, Radius = StudioTheme.Radius };
    private readonly StudioButton _apply = new() { Text = "Uygula", IconName = "play" };
    private readonly StudioButton _edit = new() { Text = "Düzenle", IconName = "edit" };
    private readonly StudioButton _delete = new() { Kind = StudioButtonKind.DangerGhost, Text = "Sil" };

    public PresetsPage(StudioController controller) : base(controller, "Ses Efektleri")
    {
        AddHeaderButton("Yeni", "plus", StudioButtonKind.Accent, () => EditAsync(null));
        AddHeaderButton("AI ile üret", "spark", StudioButtonKind.Secondary, GenerateAsync);

        _grid.ViewCollection.Add(_view);
        GridStyle.Apply(_grid, _view, DrawContent);
        GridStyle.AddColumn(_view, nameof(PresetRow.Name), "Ad", 180);
        GridStyle.AddColumn(_view, nameof(PresetRow.Source), "Kaynak", 72, "secondary");
        AddNumber(nameof(PresetRow.Pitch), "Perde");
        AddNumber(nameof(PresetRow.Gate), "Kapı dB");
        AddNumber(nameof(PresetRow.Low), "Bas");
        AddNumber(nameof(PresetRow.Mid), "Orta");
        AddNumber(nameof(PresetRow.High), "Tiz");
        AddNumber(nameof(PresetRow.Limiter), "Limiter");
        GridStyle.AddColumn(_view, nameof(PresetRow.Description), "Açıklama", 0, "secondary");
        _view.DoubleClick += async (_, _) =>
        {
            var hit = _view.CalcHitInfo(_grid.PointToClient(MousePosition));
            if (hit.InRow) await EditAsync(SelectedRow);
        };
        _frame.Padding = new Padding(1);
        _grid.Dock = DockStyle.Fill;
        _frame.Controls.Add(_grid);

        foreach (var b in new[] { _apply, _edit, _delete }) b.FitWidth();
        _apply.Click += (_, _) => Apply();
        _edit.Click += async (_, _) => await EditAsync(SelectedRow);
        _delete.Click += async (_, _) => await DeleteAsync();

        controller.PresetsChanged += (_, _) => Bind();
        Controls.AddRange(new Control[] { _apply, _edit, _delete, _frame });
    }

    public override void OnActivated() => Bind();

    protected override void LayoutPage()
    {
        _apply.Location = new Point(PadLeft, ContentTop);
        _edit.Location = new Point(_apply.Right + 8, ContentTop);
        _delete.Location = new Point(_edit.Right + 8, ContentTop);
        int top = ContentTop + 32 + 12;
        _frame.Bounds = new Rectangle(PadLeft, top, Width - PadLeft - PadRight, Height - top - 16);
    }

    private PresetRow? SelectedRow => _view.GetFocusedRow() as PresetRow;

    private void AddNumber(string field, string caption)
    {
        var column = GridStyle.AddColumn(_view, field, caption, 72, GridStyle.NumericTag);
        column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        column.DisplayFormat.FormatString = "0.0";
    }

    private void Bind()
    {
        int? selectedId = SelectedRow?.Id ?? Controller.ActivePreset?.Id;
        var rows = Controller.Presets
            .Select(p => new PresetRow(p.Id, p.PresetName, p.IsAiGenerated ? "AI" : "Elle", p.PitchShiftSemitones, p.GateThresholdDb,
                p.EqLowGainDb, p.EqMidGainDb, p.EqHighGainDb, p.LimiterThresholdDb, p.Description ?? string.Empty))
            .ToList();
        _grid.DataSource = rows;
        var match = rows.FirstOrDefault(r => r.Id == selectedId);
        if (match != null) _view.FocusedRowHandle = _view.FindRow(match);

        var active = Controller.ActivePreset;
        Subtitle = $"{rows.Count} efekt · etkin: {(active == null ? "yok" : active.Id == 0 ? active.PresetName + " (kaydedilmedi)" : active.PresetName)}";
    }

    // The active preset carries a small accent marker next to its name.
    private bool DrawContent(DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e, Rectangle content)
    {
        if (e.Column.FieldName != nameof(PresetRow.Name) || _view.GetRow(e.RowHandle) is not PresetRow row) return false;
        var g = e.Cache.Graphics;
        var font = StudioTheme.Sans(13);
        int width = Math.Min(StudioTheme.MeasureText(row.Name, font) + 1, content.Width - 52);
        StudioTheme.DrawText(g, row.Name, font, StudioTheme.Text, new Rectangle(content.X, content.Y, width, content.Height));
        if (Controller.ActivePreset?.Id == row.Id)
        {
            var badge = new Rectangle(content.X + width + 8, content.Y + (content.Height - 16) / 2, 40, 16);
            StudioTheme.FillBox(g, badge, Color.Empty, StudioTheme.AccentLine, StudioTheme.RadiusXs);
            StudioTheme.DrawText(g, "etkin", StudioTheme.Sans(10), StudioTheme.AccentText, badge, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        return true;
    }

    private void Apply()
    {
        if (SelectedRow is not { } row)
        {
            Host.ShowInfo("Önce listeden bir ses efekti seçin.");
            return;
        }

        Controller.ApplyPreset(Controller.Presets.FirstOrDefault(p => p.Id == row.Id));
        _grid.Invalidate();
    }

    private Task GenerateAsync() => RunSafeAsync(async () =>
    {
        using var dialog = new AiPresetPromptDialog(Controller.Services);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.AppliedPreset is not { } preset) return;

        if (dialog.Saved)
        {
            await Controller.ReloadPresetsAsync();
            preset = Controller.Presets.FirstOrDefault(p => p.Id == preset.Id) ?? preset;
        }

        Controller.ApplyPreset(preset);
    });

    // The dialog reopens with the user's input when the service refuses it (for example a duplicate name).
    private async Task EditAsync(PresetRow? existing)
    {
        VoicePreset? draft = null;
        if (existing != null)
            await RunSafeAsync(async () =>
            {
                await using var scope = Controller.Services.CreateScope();
                draft = await scope.Presets.GetByIdAsync(existing.Id);
            });
        if (existing != null && draft == null) return;

        while (true)
        {
            using var dialog = new VoicePresetEditDialog(draft);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            bool saved = false;
            await RunSafeAsync(async () =>
            {
                var target = draft ?? new VoicePreset();
                dialog.ApplyTo(target);
                await using (var scope = Controller.Services.CreateScope())
                {
                    if (existing == null)
                        await scope.Presets.AddAsync(target);
                    else
                        await scope.Presets.UpdateAsync(target);
                }

                saved = true;
                await Controller.ReloadPresetsAsync();
            });
            if (saved) return;

            // Keep what the user typed for the next attempt.
            draft ??= new VoicePreset();
            try { dialog.ApplyTo(draft); } catch (EntityValidationException) { }
        }
    }

    private async Task DeleteAsync()
    {
        if (SelectedRow is not { } row)
        {
            Host.ShowInfo("Önce listeden bir ses efekti seçin.");
            return;
        }

        var answer = XtraMessageBox.Show(this, $"'{row.Name}' ses efekti silinsin mi?", "Ses Efekti Sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        await RunSafeAsync(async () =>
        {
            await using (var scope = Controller.Services.CreateScope())
                await scope.Presets.DeleteAsync(row.Id);
            await Controller.ReloadPresetsAsync();
        });
    }
}
