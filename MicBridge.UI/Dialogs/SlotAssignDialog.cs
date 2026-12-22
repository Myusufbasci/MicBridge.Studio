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
    private SoundboardSlot _slot;
    private readonly IReadOnlyList<SoundboardSlot>? _allSlots;
    private readonly IReadOnlyList<AudioTrack> _tracks;
    private readonly StudioPalette _palette;

    private LabelControl _headerLabel = null!;
    private LookUpEdit? _slotSelector;
    private SearchLookUpEdit _trackLookup = null!;
    private TextEdit _labelEdit = null!;
    private TrackBarControl _volumeSlider = null!;
    private LabelControl _volumeValueLabel = null!;
    private ToggleSwitch _duckingSwitch = null!;
    private ToggleSwitch _loopSwitch = null!;
    private ComboBoxEdit _hotkeyCombo = null!;
    private bool _switchingSlot;

    public int SelectedSlotNumber { get; private set; }
    public int? SelectedTrackId { get; private set; }
    public string? CustomLabel { get; private set; }
    public float SlotVolume { get; private set; }
    public bool TriggersDucking { get; private set; }
    public bool Loop { get; private set; }
    public string HotkeyChord { get; private set; } = string.Empty;

    public SlotAssignDialog(
        SoundboardSlot slot,
        IReadOnlyList<AudioTrack> tracks,
        StudioPalette palette,
        IReadOnlyList<SoundboardSlot>? allSlots = null)
    {
        _slot = slot ?? throw new ArgumentNullException(nameof(slot));
        _tracks = tracks ?? throw new ArgumentNullException(nameof(tracks));
        _palette = palette ?? StudioThemeManager.CurrentPalette;
        _allSlots = allSlots is { Count: > 0 } ? allSlots : null;

        SelectedSlotNumber = slot.SlotNumber;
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
        var hasSlotPicker = _allSlots is not null;
        Text = $"Slot #{_slot.SlotNumber} Ayarları ({_slot.HotkeyChord})";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(520, hasSlotPicker ? 476 : 436);
        BackColor = _palette.Background;
        ForeColor = _palette.Text;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 16, 20, 16),
            ColumnCount = 2,
            RowCount = hasSlotPicker ? 9 : 8,
            BackColor = _palette.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Header
        if (hasSlotPicker)
        {
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Slot picker
        }
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Track lookup
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Custom label
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54)); // Volume
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Ducking
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Loop
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Hotkey
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Footer buttons

        var row = 0;

        // Header
        _headerLabel = new LabelControl
        {
            Text = $"Slot #{_slot.SlotNumber} Ayarları",
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill,
            Appearance =
            {
                Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
                ForeColor = _palette.Text,
                TextOptions = { VAlignment = VertAlignment.Center }
            }
        };
        root.Controls.Add(_headerLabel, 0, row);
        root.SetColumnSpan(_headerLabel, 2);
        row++;

        // Optional Slot Picker (so user can edit any slot 1-12 without playing a pad first)
        if (hasSlotPicker)
        {
            root.Controls.Add(CreateFieldLabel("Slot Seçimi"), 0, row);
            var slotRow = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
            _slotSelector = new LookUpEdit { Dock = DockStyle.Fill };
            var slotItems = _allSlots!
                .OrderBy(s => s.SlotNumber)
                .Select(s =>
                {
                    var label = string.IsNullOrWhiteSpace(s.CustomLabel)
                        ? (s.AudioTrack?.Title ?? "Boş Slot")
                        : s.CustomLabel;
                    return new SlotChoiceRow(s.SlotNumber, $"Slot {s.SlotNumber:00} (F{s.SlotNumber}) — {label}", s);
                })
                .ToList();
            _slotSelector.Properties.DataSource = slotItems;
            _slotSelector.Properties.DisplayMember = nameof(SlotChoiceRow.Display);
            _slotSelector.Properties.ValueMember = nameof(SlotChoiceRow.SlotNumber);
            _slotSelector.Properties.Columns.Clear();
            _slotSelector.Properties.Columns.Add(new LookUpColumnInfo(nameof(SlotChoiceRow.Display)));
            _slotSelector.Properties.ShowHeader = false;
            _slotSelector.Properties.ShowFooter = false;
            _slotSelector.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _slotSelector.Properties.DropDownRows = 12;
            StudioThemeManager.StyleEditor(_slotSelector, _palette);
            _slotSelector.EditValue = _slot.SlotNumber;
            _slotSelector.EditValueChanged += (_, _) =>
            {
                if (_switchingSlot || _slotSelector.EditValue is not int chosenNum)
                {
                    return;
                }
                var chosen = _allSlots!.FirstOrDefault(s => s.SlotNumber == chosenNum);
                if (chosen is not null)
                {
                    _switchingSlot = true;
                    try
                    {
                        _slot = chosen;
                        SelectedSlotNumber = chosen.SlotNumber;
                        PopulateValues();
                    }
                    finally
                    {
                        _switchingSlot = false;
                    }
                }
            };
            slotRow.Controls.Add(_slotSelector);
            root.Controls.Add(slotRow, 1, row);
            row++;
        }

        // Track Lookup
        root.Controls.Add(CreateFieldLabel("Atanacak Ses"), 0, row);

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
        root.Controls.Add(trackRow, 1, row);
        row++;

        // Custom Label
        root.Controls.Add(CreateFieldLabel("Özel Etiket"), 0, row);
        var labelPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
        _labelEdit = new TextEdit { Dock = DockStyle.Fill };
        _labelEdit.Properties.NullValuePrompt = "Boş bırakılırsa ses başlığı kullanılır...";
        _labelEdit.Properties.MaxLength = 60;
        StudioThemeManager.StyleEditor(_labelEdit, _palette);
        labelPanel.Controls.Add(_labelEdit);
        root.Controls.Add(labelPanel, 1, row);
        row++;

        // Slot Volume
        root.Controls.Add(CreateFieldLabel("Slot Ses Seviyesi"), 0, row);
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
        _volumeSlider.Properties.TickStyle = TickStyle.None;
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
        root.Controls.Add(volPanel, 1, row);
        row++;

        // Triggers Ducking
        root.Controls.Add(CreateFieldLabel("Mikrofon Ducking"), 0, row);
        _duckingSwitch = new ToggleSwitch { Dock = DockStyle.Left, Width = 170 };
        _duckingSwitch.Properties.OnText = "Aktif (Mikrofonu Kıs)";
        _duckingSwitch.Properties.OffText = "Kapalı";
        StudioThemeManager.StyleToggleSwitch(_duckingSwitch, _palette, _palette.Background);
        root.Controls.Add(_duckingSwitch, 1, row);
        row++;

        // Loop
        root.Controls.Add(CreateFieldLabel("Döngü (Loop)"), 0, row);
        _loopSwitch = new ToggleSwitch { Dock = DockStyle.Left, Width = 170 };
        _loopSwitch.Properties.OnText = "Sürekli Çal";
        _loopSwitch.Properties.OffText = "Tek Seferlik";
        StudioThemeManager.StyleToggleSwitch(_loopSwitch, _palette, _palette.Background);
        root.Controls.Add(_loopSwitch, 1, row);
        row++;

        // Hotkey
        root.Controls.Add(CreateFieldLabel("Klavye Kısayolu"), 0, row);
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
        root.Controls.Add(hotkeyPanel, 1, row);
        row++;

        // Footer Buttons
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
        root.Controls.Add(footerHolder, 0, row);
        root.SetColumnSpan(footerHolder, 2);

        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(root);
    }

    private void PopulateValues()
    {
        Text = $"Slot #{_slot.SlotNumber} Ayarları ({(string.IsNullOrWhiteSpace(_slot.HotkeyChord) ? $"F{_slot.SlotNumber}" : _slot.HotkeyChord)})";
        _headerLabel.Text = $"Slot #{_slot.SlotNumber} Ayarları";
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
        SelectedSlotNumber = _slot.SlotNumber;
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

    private sealed record SlotChoiceRow(int SlotNumber, string Display, SoundboardSlot Slot);

    private sealed class TrackLookupRow
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string CategoryName { get; init; } = string.Empty;
        public string DurationText { get; init; } = "00:00";
        public string Format { get; init; } = "WAV";
    }
}
