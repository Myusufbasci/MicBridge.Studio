using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.Core.Dtos;
using MicBridge.UI.Controls;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Pages;

/// <summary>"Ayarlar" sayfası: çıkış ve mikrofon aygıtı, mikser seviyeleri, genel kısayollar (salt okunur) ve veritabanı yolu.</summary>
public sealed class SettingsPage : StudioPage
{
    private const int CardGap = 16;
    private const int RowLabelWidth = 120;

    /// <summary>Açılır kutuda gösterilen aygıt; Info null ise varsayılan çıkış veya "mikrofon yok".</summary>
    private sealed record DeviceItem(AudioDeviceInfo? Info, string EmptyText)
    {
        public override string ToString() => Info == null ? EmptyText : Info.IsVirtualCable ? $"{Info.Name} (sanal kablo)" : Info.Name;
    }

    private readonly ComboBoxEdit _output = new();
    private readonly ComboBoxEdit _input = new();
    private readonly StudioButton _refresh = new() { Kind = StudioButtonKind.Ghost, Text = "Aygıtları yenile", Height = 28, TextFont = StudioTheme.Sans(12) };
    private readonly StudioSlider _master = new();
    private readonly StudioSlider _microphone = new();
    private readonly StudioSlider _ducking = new();
    private readonly TextEdit _database = new();
    private Rectangle _devicesCard, _mixerCard, _hotkeysCard, _databaseCard;
    private bool _binding;

    public SettingsPage(StudioController controller) : base(controller, "Ayarlar")
    {
        foreach (var combo in new[] { _output, _input })
        {
            combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            combo.Properties.AutoHeight = false;
            combo.Height = 32;
        }

        _output.EditValueChanged += (_, _) =>
        {
            if (!_binding && _output.EditValue is DeviceItem item) Controller.SelectOutput(item.Info);
        };
        _input.EditValueChanged += (_, _) =>
        {
            if (!_binding && _input.EditValue is DeviceItem item) Controller.SelectInput(item.Info);
        };
        _refresh.CanvasColor = StudioTheme.Surface;
        _refresh.FitWidth();
        _refresh.Click += (_, _) => Controller.RefreshDevices();

        foreach (var slider in new[] { _master, _microphone, _ducking })
        {
            slider.Properties.Minimum = 0;
            slider.Properties.Maximum = 100;
            slider.CanvasColor = StudioTheme.Surface;
        }

        _master.ValueChanged += (_, _) => { if (!_binding) Controller.MasterVolume = _master.Value / 100f; };
        _microphone.ValueChanged += (_, _) => { if (!_binding) Controller.MicrophoneVolume = _microphone.Value / 100f; };
        _ducking.ValueChanged += (_, _) => { if (!_binding) Controller.DuckingAmount = _ducking.Value / 100f; };

        _database.Properties.ReadOnly = true;
        _database.Properties.BorderStyle = BorderStyles.NoBorder;
        _database.Properties.Appearance.Font = StudioTheme.Mono(12);
        _database.Properties.Appearance.ForeColor = StudioTheme.TextSecondary;
        _database.Properties.Appearance.BackColor = StudioTheme.Surface;
        _database.Text = controller.Services.DatabasePath;

        controller.RouteChanged += (_, _) => BindDevices();
        controller.MixerChanged += (_, _) => BindMixer();
        Controls.AddRange(new Control[] { _output, _input, _refresh, _master, _microphone, _ducking, _database });
    }

    public override void OnActivated()
    {
        BindDevices();
        BindMixer();
    }

    protected override void LayoutPage()
    {
        int columnWidth = (Width - PadLeft - PadRight - CardGap) / 2;
        int x2 = PadLeft + columnWidth + CardGap;
        _devicesCard = new Rectangle(PadLeft, ContentTop, columnWidth, 176);
        _mixerCard = new Rectangle(PadLeft, _devicesCard.Bottom + CardGap, columnWidth, 176);
        _hotkeysCard = new Rectangle(x2, ContentTop, columnWidth, 48 + 36 * Math.Max(4, Controller.Hotkeys.Count));
        _databaseCard = new Rectangle(x2, _hotkeysCard.Bottom + CardGap, columnWidth, 84);

        int fieldX = _devicesCard.X + 16 + RowLabelWidth;
        int fieldWidth = _devicesCard.Right - 16 - fieldX;
        _output.Bounds = new Rectangle(fieldX, _devicesCard.Y + 44, fieldWidth, 32);
        _input.Bounds = new Rectangle(fieldX, _devicesCard.Y + 88, fieldWidth, 32);
        _refresh.Location = new Point(fieldX - 8, _devicesCard.Y + 132);

        int sliderWidth = fieldWidth - 48;
        _master.Bounds = new Rectangle(fieldX, _mixerCard.Y + 44, sliderWidth, 28);
        _microphone.Bounds = new Rectangle(fieldX, _mixerCard.Y + 84, sliderWidth, 28);
        _ducking.Bounds = new Rectangle(fieldX, _mixerCard.Y + 124, sliderWidth, 28);

        _database.Bounds = new Rectangle(_databaseCard.X + 16, _databaseCard.Y + 44, _databaseCard.Width - 32, 24);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        foreach (var card in new[] { _devicesCard, _mixerCard, _hotkeysCard, _databaseCard })
            StudioTheme.FillBox(g, card, StudioTheme.Surface, StudioTheme.Border, StudioTheme.Radius);

        DrawSectionLabel(g, "Ses aygıtları", _devicesCard.X + 16, _devicesCard.Y + 16);
        RowLabel(g, "Çıkış", _devicesCard, _output.Top, 32);
        RowLabel(g, "Mikrofon", _devicesCard, _input.Top, 32);
        if (Controller.OutputProblem is { } problem)
            StudioTheme.DrawText(g, problem, StudioTheme.Sans(12), StudioTheme.Amber,
                new Rectangle(_refresh.Right + 8, _refresh.Top, _devicesCard.Right - 16 - _refresh.Right - 8, 28), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        DrawSectionLabel(g, "Mikser", _mixerCard.X + 16, _mixerCard.Y + 16);
        SliderRow(g, "Master", _master, $"{_master.Value}");
        SliderRow(g, "Mikrofon", _microphone, $"{_microphone.Value}");
        SliderRow(g, "Ducking", _ducking, $"{StudioTheme.FormatDucking(_ducking.Value)} dB");

        DrawSectionLabel(g, "Kısayollar", _hotkeysCard.X + 16, _hotkeysCard.Y + 16);
        int y = _hotkeysCard.Y + 44;
        foreach (var binding in Controller.Hotkeys)
        {
            var font = StudioTheme.Mono(11);
            int w = StudioTheme.MeasureText(binding.Chord, font) + 12;
            var kbd = new Rectangle(_hotkeysCard.X + 16, y + 4, w, 20);
            StudioTheme.FillBox(g, kbd, StudioTheme.Surface2, StudioTheme.Border, StudioTheme.RadiusXs);
            StudioTheme.DrawText(g, binding.Chord, font, StudioTheme.TextSecondary, kbd, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            StudioTheme.DrawText(g, binding.Action, StudioTheme.Sans(13), StudioTheme.Text, new Rectangle(_hotkeysCard.X + 132, y, 200, 28));
            if (!binding.Registered)
                StudioTheme.DrawText(g, "başka uygulamada", StudioTheme.Sans(12), StudioTheme.Amber,
                    new Rectangle(_hotkeysCard.X, y, _hotkeysCard.Width - 16, 28), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            y += 36;
        }

        DrawSectionLabel(g, "Veritabanı", _databaseCard.X + 16, _databaseCard.Y + 16);
    }

    private static void RowLabel(Graphics g, string text, Rectangle card, int top, int height) =>
        StudioTheme.DrawText(g, text, StudioTheme.Sans(13), StudioTheme.TextSecondary, new Rectangle(card.X + 16, top, RowLabelWidth, height));

    private void SliderRow(Graphics g, string name, StudioSlider slider, string value)
    {
        RowLabel(g, name, _mixerCard, slider.Top, slider.Height);
        StudioTheme.DrawText(g, value, StudioTheme.Mono(12), StudioTheme.TextMuted,
            new Rectangle(slider.Right + 8, slider.Top, _mixerCard.Right - 16 - slider.Right - 8, slider.Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private void BindDevices()
    {
        _binding = true;
        try
        {
            Fill(_output, Controller.OutputDevices, "Varsayılan çıkış", Controller.SelectedOutput);
            Fill(_input, Controller.InputDevices, "Mikrofon yok", Controller.SelectedInput);
        }
        finally
        {
            _binding = false;
        }

        Invalidate();
    }

    private static void Fill(ComboBoxEdit combo, IReadOnlyList<AudioDeviceInfo> devices, string emptyText, AudioDeviceInfo? selected)
    {
        combo.Properties.Items.Clear();
        var empty = new DeviceItem(null, emptyText);
        combo.Properties.Items.Add(empty);
        foreach (var d in devices) combo.Properties.Items.Add(new DeviceItem(d, emptyText));
        combo.EditValue = combo.Properties.Items.Cast<DeviceItem>().FirstOrDefault(i => i.Info?.Id == selected?.Id) ?? empty;
    }

    private void BindMixer()
    {
        _binding = true;
        try
        {
            _master.Value = (int)Math.Round(Controller.MasterVolume * 100);
            _microphone.Value = (int)Math.Round(Controller.MicrophoneVolume * 100);
            _ducking.Value = (int)Math.Round(Controller.DuckingAmount * 100);
        }
        finally
        {
            _binding = false;
        }

        Invalidate(_mixerCard);
    }
}
