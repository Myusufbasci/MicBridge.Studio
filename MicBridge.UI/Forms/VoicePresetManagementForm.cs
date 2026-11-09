using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;

namespace MicBridge.UI.Forms;

/// <summary>Ses efektlerini listeler; ekleme, düzenleme, silme ve motora uygulama işlemlerini sunar.</summary>
public class VoicePresetManagementForm : BaseStudioForm
{
    private sealed record PresetRow(
        int Id, string Name, bool AiGenerated, double Pitch, double Gate, double Low, double Mid, double High, double Limiter, string Description);

    private readonly AppServices _services;
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();

    /// <summary>Pencere açıkken en az bir efekt eklendi, değişti veya silindiyse true.</summary>
    public bool Changed { get; private set; }

    /// <summary>"Uygula" ile motora uygulanan efekt; uygulanmadıysa null.</summary>
    public VoicePreset? AppliedPreset { get; private set; }

    public VoicePresetManagementForm(AppServices services)
    {
        _services = services;
        Text = "Ses Presetleri";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(860, 460);
        MinimumSize = new Size(700, 340);

        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.ColumnAutoWidth = true;
        _view.OptionsFind.AlwaysVisible = true;
        _view.OptionsFind.FindNullPrompt = "Efekt ara...";
        _view.Columns.AddVisible(nameof(PresetRow.Name), "Ad");
        var ai = _view.Columns.AddVisible(nameof(PresetRow.AiGenerated), "AI Üretimi");
        ai.MinWidth = ai.MaxWidth = 80;
        AddNumber(nameof(PresetRow.Pitch), "Perde (st)");
        AddNumber(nameof(PresetRow.Gate), "Kapı (dB)");
        AddNumber(nameof(PresetRow.Low), "Bas (dB)");
        AddNumber(nameof(PresetRow.Mid), "Orta (dB)");
        AddNumber(nameof(PresetRow.High), "Tiz (dB)");
        AddNumber(nameof(PresetRow.Limiter), "Limiter (dB)");
        _view.Columns.AddVisible(nameof(PresetRow.Description), "Açıklama");
        _view.DoubleClick += async (_, _) =>
        {
            var hit = _view.CalcHitInfo(_grid.PointToClient(MousePosition));
            if (hit.InRow) await EditSelectedAsync();
        };

        var add = new SimpleButton { Text = "Yeni", Width = 90, Location = new Point(12, 12) };
        var edit = new SimpleButton { Text = "Düzenle", Width = 90, Location = new Point(110, 12) };
        var delete = new SimpleButton { Text = "Sil", Width = 90, Location = new Point(208, 12) };
        var apply = new SimpleButton { Text = "Uygula", Width = 110, Location = new Point(316, 12) };
        var close = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel, Width = 90, Dock = DockStyle.Right };
        add.Click += async (_, _) => await EditAsync(null);
        edit.Click += async (_, _) => await EditSelectedAsync();
        delete.Click += async (_, _) => await DeleteAsync(SelectedRow);
        apply.Click += async (_, _) => await ApplySelectedAsync();
        CancelButton = close;

        var buttons = new PanelControl { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(12) };
        buttons.Controls.AddRange(new Control[] { close, add, edit, delete, apply });

        Controls.Add(_grid);
        Controls.Add(buttons);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await RunSafeAsync(LoadAsync);
    }

    private PresetRow? SelectedRow => _view.GetFocusedRow() as PresetRow;

    private void AddNumber(string field, string caption)
    {
        var column = _view.Columns.AddVisible(field, caption);
        column.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        column.DisplayFormat.FormatString = "0.0";
    }

    private async Task LoadAsync()
    {
        int? selectedId = SelectedRow?.Id;
        await using var scope = _services.CreateScope();
        var rows = (await scope.Presets.GetAllAsync()).OrderBy(p => p.PresetName)
            .Select(p => new PresetRow(p.Id, p.PresetName, p.IsAiGenerated, p.PitchShiftSemitones, p.GateThresholdDb,
                p.EqLowGainDb, p.EqMidGainDb, p.EqHighGainDb, p.LimiterThresholdDb, p.Description ?? string.Empty))
            .ToList();
        _grid.DataSource = rows;
        var match = rows.FirstOrDefault(r => r.Id == selectedId);
        if (match != null)
            _view.FocusedRowHandle = _view.FindRow(match);
    }

    private Task EditSelectedAsync()
    {
        if (SelectedRow != null) return EditAsync(SelectedRow);
        ShowInfo("Önce listeden bir ses efekti seçin.");
        return Task.CompletedTask;
    }

    // The dialog reopens with the user's input when the service refuses it (for example a duplicate name).
    private async Task EditAsync(PresetRow? existing)
    {
        VoicePreset? draft = null;
        if (existing != null)
            await RunSafeAsync(async () =>
            {
                await using var scope = _services.CreateScope();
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
                await using (var scope = _services.CreateScope())
                {
                    if (existing == null)
                        await scope.Presets.AddAsync(target);
                    else
                        await scope.Presets.UpdateAsync(target);
                }
                saved = true;
                Changed = true;
                await LoadAsync();
            });
            if (saved) return;

            // Keep what the user typed for the next attempt.
            draft ??= new VoicePreset();
            try { dialog.ApplyTo(draft); } catch (EntityValidationException) { }
        }
    }

    private async Task DeleteAsync(PresetRow? row)
    {
        if (row == null)
        {
            ShowInfo("Önce listeden bir ses efekti seçin.");
            return;
        }

        var answer = XtraMessageBox.Show(this, $"'{row.Name}' ses efekti silinsin mi?", "Ses Efekti Sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        await RunSafeAsync(async () =>
        {
            await using (var scope = _services.CreateScope())
                await scope.Presets.DeleteAsync(row.Id);
            Changed = true;
            await LoadAsync();
        });
    }

    private async Task ApplySelectedAsync()
    {
        if (SelectedRow is not { } row)
        {
            ShowInfo("Önce listeden bir ses efekti seçin.");
            return;
        }

        await RunSafeAsync(async () =>
        {
            await using var scope = _services.CreateScope();
            var preset = await scope.Presets.GetByIdAsync(row.Id) ?? throw new EntityNotFoundException(nameof(VoicePreset), row.Id);
            _services.Engine.ApplyVoicePreset(preset);
            AppliedPreset = preset;
            DialogResult = DialogResult.OK;
        });
    }
}
