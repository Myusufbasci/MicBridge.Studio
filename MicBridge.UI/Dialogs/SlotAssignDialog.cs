using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using MicBridge.Core.Entities;
using MicBridge.Core.Theme;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Dialogs;

/// <summary>
/// Modal dialog for assigning an <see cref="AudioTrack"/> and configuring playback behavior
/// (custom label, volume, ducking, loop, hotkey) on one of the 12 soundboard slots.
/// </summary>
public sealed class SlotAssignDialog : XtraForm
{
    private readonly SoundboardSlot _slot;
    private readonly IReadOnlyList<AudioTrack> _tracks;
    private readonly StudioPalette _palette;

    private SearchLookUpEdit _trackLookup = null!;
    private TextEdit _labelEdit = null!;
    private TrackBarControl _volumeSlider = null!;
    private LabelControl _volumeValueLabel = null!;
    private ToggleSwitch _duckingSwitch = null!;
    private ToggleSwitch _loopSwitch = null!;
    private ComboBoxEdit _hotkeyCombo = null!;

    public int? SelectedTrackId { get; private set; }
    public string? CustomLabel { get; private set; }
    public float SlotVolume { get; private set; }
    public bool TriggersDucking { get; private set; }
    public bool Loop { get; private set; }
    public string HotkeyChord { get; private set; } = string.Empty;

    public SlotAssignDialog(SoundboardSlot slot, IReadOnlyList<AudioTrack> tracks, StudioPalette palette)
    {
        _slot = slot ?? throw new ArgumentNullException(nameof(slot));
        _tracks = tracks ?? throw new ArgumentNullException(nameof(tracks));
        _palette = palette ?? StudioThemeManager.CurrentPalette;

        SelectedTrackId = slot.AudioTrackId;
        CustomLabel = slot.CustomLabel;
        SlotVolume = slot.Volume;
        TriggersDucking = slot.TriggersDucking;
        Loop = slot.Loop;
        HotkeyChord = slot.HotkeyChord;

        BuildLayout();
        PopulateValues();
    }

    private void BuildLayout()
    {
        Text = $"Slot #{_slot.SlotNumber} Ayarları ({_slot.HotkeyChord})";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(520, 430);
        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 16, 20, 16),
            ColumnCount = 2,
            RowCount = 8,
            BackColor = _palette.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); // Header
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Track lookup
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Custom label
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52)); // Volume
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Ducking
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Loop
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Hotkey
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Footer buttons

        // Header
        var headerLabel = new LabelControl
        {
            Text = $"Soundboard Slot #{_slot.SlotNumber} — Ses & Davranış Yapılandırması",
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
                ForeColor = _palette.Text,
                TextOptions = { VAlignment = VertAlignment.Center }
            }
        };
        root.Controls.Add(headerLabel, 0, 0);
        root.SetColumnSpan(headerLabel, 2);

        // Row 1: Track Lookup
        root.Controls.Add(CreateFieldLabel("Atanacak Ses"), 0, 1);

        var trackRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
        _trackLookup = new SearchLookUpEdit { Dock = DockStyle.Fill };
        _trackLookup.Properties.NullText = "(Boş Slot — Ses seçin)";
        _trackLookup.Properties.DisplayMember = nameof(TrackLookupRow.Title);
        _trackLookup.Properties.ValueMember = nameof(TrackLookupRow.Id);
        _trackLookup.Properties.AllowNullInput = DefaultBoolean.True;
        _trackLookup.Properties.ShowClearButton = true;
        _trackLookup.Properties.PopupFilterMode = PopupFilterMode.Contains;
        _trackLookup.Properties.PopupFormMinSize = new Size(440, 280);

        var popupView = _trackLookup.Properties.View;
        popupView.Columns.Clear();
        popupView.Columns.Add(new GridColumn { FieldName = nameof(TrackLookupRow.Title), Caption = "Başlık", Visible = true, VisibleIndex = 0, Width = 190 });
        popupView.Columns.Add(new GridColumn { FieldName = nameof(TrackLookupRow.CategoryName), Caption = "Kategori", Visible = true, VisibleIndex = 1, Width = 110 });
        popupView.Columns.Add(new GridColumn { FieldName = nameof(TrackLookupRow.DurationText), Caption = "Süre", Visible = true, VisibleIndex = 2, Width = 65 });
        popupView.Columns.Add(new GridColumn { FieldName = nameof(TrackLookupRow.Format), Caption = "Format", Visible = true, VisibleIndex = 3, Width = 60 });
        StudioThemeManager.StyleGridView(popupView, _palette);
        StudioThemeManager.StyleEditor(_trackLookup, _palette);

        var lookupData = _tracks.Select(t => new TrackLookupRow
        {
            Id = t.Id,
            Title = t.Title,
            CategoryName = t.Category?.Name ?? "Genel",
            DurationText = TimeSpan.FromSeconds(Math.Max(0, t.DurationSeconds)).ToString(@"mm\:ss"),
            Format = t.Format
        }).ToList();
        _trackLookup.Properties.DataSource = lookupData;

        trackRow.Controls.Add(_trackLookup);
        root.Controls.Add(trackRow, 1, 1);

        // Row 2: Custom Label
        root.Controls.Add(CreateFieldLabel("Özel Etiket"), 0, 2);
        var labelPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
        _labelEdit = new TextEdit { Dock = DockStyle.Fill };
        _labelEdit.Properties.NullValuePrompt = "Boş bırakılırsa ses başlığı kullanılır...";
        _labelEdit.Properties.MaxLength = 60;
        StudioThemeManager.StyleEditor(_labelEdit, _palette);
        labelPanel.Controls.Add(_labelEdit);
        root.Controls.Add(labelPanel, 1, 2);

        // Row 3: Slot Volume
        root.Controls.Add(CreateFieldLabel("Slot Ses Seviyesi"), 0, 3);
        var volPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        volPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        volPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54));

        _volumeSlider = new TrackBarControl
        {
            Dock = DockStyle.Fill,
            BackColor = _palette.Background
        };
        _volumeSlider.Properties.Minimum = 0;
        _volumeSlider.Properties.Maximum = 100;
        _volumeSlider.Properties.TickFrequency = 10;
        _volumeSlider.Properties.ShowLabels = false;
        StudioThemeManager.StyleTrackBar(_volumeSlider, _palette, _palette.Background);
        _volumeSlider.EditValueChanged += (_, _) => UpdateVolumeLabel();

        _volumeValueLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                ForeColor = _palette.Accent,
                TextOptions = { HAlignment = HorzAlignment.Far, VAlignment = VertAlignment.Center }
            }
        };

        volPanel.Controls.Add(_volumeSlider, 0, 0);
        volPanel.Controls.Add(_volumeValueLabel, 1, 0);
        root.Controls.Add(volPanel, 1, 3);

        // Row 4: Triggers Ducking
        root.Controls.Add(CreateFieldLabel("Mikrofon Ducking"), 0, 4);
        _duckingSwitch = new ToggleSwitch { Dock = DockStyle.Left, Width = 170 };
        _duckingSwitch.Properties.OnText = "Aktif (Mikrofonu Kıs)";
        _duckingSwitch.Properties.OffText = "Kapalı";
        StudioThemeManager.StyleToggleSwitch(_duckingSwitch, _palette, _palette.Background);
        root.Controls.Add(_duckingSwitch, 1, 4);

        // Row 5: Loop
        root.Controls.Add(CreateFieldLabel("Döngü (Loop)"), 0, 5);
        _loopSwitch = new ToggleSwitch { Dock = DockStyle.Left, Width = 170 };
        _loopSwitch.Properties.OnText = "Sürekli Çal";
        _loopSwitch.Properties.OffText = "Tek Seferlik";
        StudioThemeManager.StyleToggleSwitch(_loopSwitch, _palette, _palette.Background);
        root.Controls.Add(_loopSwitch, 1, 5);

        // Row 6: Hotkey
        root.Controls.Add(CreateFieldLabel("Klavye Kısayolu"), 0, 6);
        var hotkeyPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
        _hotkeyCombo = new ComboBoxEdit { Dock = DockStyle.Fill };
        _hotkeyCombo.Properties.TextEditStyle = TextEditStyles.Standard;
        for (var i = 1; i <= 12; i++)
        {
            _hotkeyCombo.Properties.Items.Add($"F{i}");
        }
        for (var i = 1; i <= 12; i++)
        {
            _hotkeyCombo.Properties.Items.Add($"Ctrl+F{i}");
        }
        StudioThemeManager.StyleEditor(_hotkeyCombo, _palette);
        hotkeyPanel.Controls.Add(_hotkeyCombo);
        root.Controls.Add(hotkeyPanel, 1, 6);

        // Row 7: Footer Buttons
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 42,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 6, 0, 0)
        };

        var btnSave = new SimpleButton { Text = "Kaydet", Width = 110, Height = 34 };
        StudioThemeManager.StyleButton(btnSave, _palette, isPrimary: true);
        btnSave.Click += (_, _) => CommitAndClose();

        var btnCancel = new SimpleButton { Text = "İptal", Width = 96, Height = 34 };
        StudioThemeManager.StyleButton(btnCancel, _palette);
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var btnClear = new SimpleButton { Text = "Slotu Temizle", Width = 120, Height = 34 };
        StudioThemeManager.StyleButton(btnClear, _palette, isDanger: true);
        btnClear.Click += (_, _) =>
        {
            _trackLookup.EditValue = null;
            _labelEdit.Text = string.Empty;
        };

        footer.Controls.Add(btnSave);
        footer.Controls.Add(btnCancel);
        footer.Controls.Add(btnClear);

        var footerHolder = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        footerHolder.Controls.Add(footer);
        root.Controls.Add(footerHolder, 0, 7);
        root.SetColumnSpan(footerHolder, 2);

        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(root);
    }

    private void PopulateValues()
    {
        _trackLookup.EditValue = _slot.AudioTrackId;
        _labelEdit.Text = _slot.CustomLabel ?? string.Empty;
        _volumeSlider.Value = (int)Math.Round(Math.Clamp(_slot.Volume, 0f, 1f) * 100f);
        UpdateVolumeLabel();
        _duckingSwitch.IsOn = _slot.TriggersDucking;
        _loopSwitch.IsOn = _slot.Loop;
        _hotkeyCombo.Text = string.IsNullOrWhiteSpace(_slot.HotkeyChord) ? $"F{_slot.SlotNumber}" : _slot.HotkeyChord;
    }

    private void UpdateVolumeLabel()
    {
        _volumeValueLabel.Text = $"{_volumeSlider.Value}%";
    }

    private void CommitAndClose()
    {
        SelectedTrackId = _trackLookup.EditValue is int id ? id : null;
        CustomLabel = string.IsNullOrWhiteSpace(_labelEdit.Text) ? null : _labelEdit.Text.Trim();
        SlotVolume = Math.Clamp(_volumeSlider.Value / 100f, 0f, 1f);
        TriggersDucking = _duckingSwitch.IsOn;
        Loop = _loopSwitch.IsOn;
        HotkeyChord = string.IsNullOrWhiteSpace(_hotkeyCombo.Text)
            ? $"F{_slot.SlotNumber}"
            : _hotkeyCombo.Text.Trim();

        DialogResult = DialogResult.OK;
        Close();
    }

    private LabelControl CreateFieldLabel(string text)
    {
        return new LabelControl
        {
            Text = text,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 9.5f),
                ForeColor = _palette.Secondary,
                TextOptions = { VAlignment = VertAlignment.Center }
            }
        };
    }

    private sealed class TrackLookupRow
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string CategoryName { get; init; } = string.Empty;
        public string DurationText { get; init; } = "00:00";
        public string Format { get; init; } = "WAV";
    }
}
