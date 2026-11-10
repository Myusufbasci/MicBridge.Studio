using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using MicBridge.Business.Audio;
using MicBridge.Core.Entities;
using MicBridge.UI.Theme;

namespace MicBridge.UI.Controls;

/// <summary>
/// Kütüphanede seçili sesin ayrıntı paneli: dalga formu, dosya bilgileri, kategori ve etiket düzenleme,
/// AI etiket önerisi, favoriye atama (1/2/3), dinleme ve silme. Değişiklikleri olay olarak sayfaya iletir.
/// </summary>
public class TrackDetailPanel : XtraUserControl
{
    private const int Pad = 16;
    private const int Inner = 232;
    private static readonly Dictionary<int, AudioPeakSummary> PeakCache = new();

    private readonly WaveformStrip _wave = new() { Width = Inner };
    private readonly LookUpEdit _category = new() { Width = Inner };
    private readonly TokenEdit _tags = new() { Width = Inner };
    private readonly StudioButton _suggest = new() { Text = "AI ile etiket öner", IconName = "spark", Height = 28, TextFont = StudioTheme.Sans(12, semibold: true) };
    private readonly StudioButton[] _favorites = new StudioButton[SoundboardSlot.MaxSlotNumber];
    private readonly StudioButton _play = new() { Text = "Dinle", IconName = "play" };
    private readonly StudioButton _delete = new() { Kind = StudioButtonKind.DangerGhost, Text = "Sil" };
    private readonly Func<int, SoundboardSlot?> _favoriteLookup;
    private AudioTrack? _track;
    private bool _binding;
    private int _favoritesY, _kvY, _categoryLabelY, _tagsLabelY;

    public TrackDetailPanel(Func<int, SoundboardSlot?> favoriteLookup)
    {
        _favoriteLookup = favoriteLookup;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = StudioTheme.Surface;
        Width = 264;

        _category.Properties.ValueMember = nameof(Category.Id);
        _category.Properties.DisplayMember = nameof(Category.Name);
        _category.Properties.Columns.Add(new LookUpColumnInfo(nameof(Category.Name), "Kategori"));
        _category.Properties.ShowHeader = false;
        _category.Properties.ShowFooter = false;
        _category.Properties.NullText = "Kategori seçin";
        _category.Properties.AutoHeight = false;
        _category.Height = 32;
        _category.EditValueChanged += (_, _) =>
        {
            if (!_binding && _track != null && _category.EditValue is int id && id != _track.CategoryId)
                CategoryChanged?.Invoke(this, id);
        };

        // Manual mode lets the user create new tags; known tags are offered as suggestions.
        TagTokens.Configure(_tags, "Etiket ekle…");
        _tags.Properties.EditValueType = TokenEditValueType.String;
        // A third row would push the favourite buttons onto Dinle/Sil; more tags scroll inside the box.
        _tags.Properties.AutoHeightMode = TokenEditAutoHeightMode.RestrictedExpand;
        _tags.Properties.MaxExpandLines = 2;
        _tags.EditValueChanged += (_, _) =>
        {
            if (_binding || _track == null) return;
            var names = (_tags.EditValue as string ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            TagsChanged?.Invoke(this, names);
        };
        _tags.SizeChanged += (_, _) => PerformLayout();

        _suggest.FitWidth();
        _suggest.Click += (_, _) => SuggestTagsRequested?.Invoke(this, EventArgs.Empty);
        for (int i = 0; i < _favorites.Length; i++)
        {
            int number = i + 1;
            _favorites[i] = new StudioButton { Kind = StudioButtonKind.Segment, Text = number.ToString(), Height = 40, Width = 72 };
            _favorites[i].Click += (_, _) => FavoriteClicked?.Invoke(this, number);
        }

        _play.Click += (_, _) => PlayRequested?.Invoke(this, EventArgs.Empty);
        _delete.Click += (_, _) => DeleteRequested?.Invoke(this, EventArgs.Empty);

        Controls.AddRange(new Control[] { _wave, _category, _tags, _suggest, _play, _delete });
        Controls.AddRange(_favorites);
        ShowTrack(null);
    }

    public event EventHandler<int>? CategoryChanged;
    public event EventHandler<IReadOnlyList<string>>? TagsChanged;
    public event EventHandler? SuggestTagsRequested;
    /// <summary>Favori numarasına tıklandı: ses o favorideyse boşaltılır, değilse oraya atanır.</summary>
    public event EventHandler<int>? FavoriteClicked;
    public event EventHandler? PlayRequested;
    public event EventHandler? DeleteRequested;

    public AudioTrack? Track => _track;

    public void SetCategories(IReadOnlyList<Category> categories)
    {
        _binding = true;
        try
        {
            _category.Properties.DataSource = categories.ToList();
            _category.EditValue = _track?.CategoryId;
        }
        finally
        {
            _binding = false;
        }
    }

    public void SetKnownTags(IEnumerable<string> names)
    {
        _binding = true;
        try
        {
            foreach (var name in names)
                if (_tags.Properties.Tokens.All(t => !Equals(t.Value, name)))
                    _tags.Properties.Tokens.AddToken(name, name);
        }
        finally
        {
            _binding = false;
        }
    }

    /// <summary>Paneli verilen sesle doldurur; null boş durum gösterir.</summary>
    public void ShowTrack(AudioTrack? track)
    {
        bool sameTrack = track != null && track.Id == _track?.Id;
        _track = track;
        foreach (Control child in Controls) child.Visible = track != null;
        if (track == null)
        {
            Invalidate();
            return;
        }

        _binding = true;
        try
        {
            _category.EditValue = track.CategoryId;
            foreach (var tag in track.Tags)
                if (_tags.Properties.Tokens.All(t => !Equals(t.Value, tag.Name)))
                    _tags.Properties.Tokens.AddToken(tag.Name, tag.Name);
            var value = string.Join(",", track.Tags.Select(t => t.Name).OrderBy(n => n));
            if (!Equals(_tags.EditValue as string ?? string.Empty, value)) _tags.EditValue = value;
        }
        finally
        {
            _binding = false;
        }

        RefreshFavorites();
        if (!sameTrack) LoadPeaks(track);
        PerformLayout();
        Invalidate();
    }

    /// <summary>Favori kutularını (1/2/3) ve "Dinle/Durdur" düğmesini günceller.</summary>
    public void RefreshFavorites()
    {
        if (_track == null) return;
        foreach (var button in _favorites)
        {
            int number = int.Parse(button.Text);
            var slot = _favoriteLookup(number);
            bool mine = slot?.AudioTrackId == _track.Id;
            button.Selected = mine;
            button.SubText = mine ? "bu ses" : slot is { IsAssigned: true } ? slot.AudioTrack?.Title ?? "dolu" : "boş";
            button.ToolTip = mine ? $"Favori {number}'i boşalt" : $"Favori {number} yap";
        }
    }

    public void SetPlaying(bool playing)
    {
        if (_play.Text == (playing ? "Durdur" : "Dinle")) return;
        _play.Text = playing ? "Durdur" : "Dinle";
        _play.IconName = playing ? "stop" : "play";
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        // Layout can run from the constructor before every child exists.
        if (_favorites[^1] == null) return;
        int y = Pad + 40 + 16;
        _wave.Location = new Point(Pad, y);
        y += _wave.Height + 16;
        _kvY = y;
        y += 3 * 17 + 8 + 16;
        _categoryLabelY = y;
        _category.Location = new Point(Pad, y + 23);
        y += 23 + 32 + 16;
        _tagsLabelY = y;
        _tags.Location = new Point(Pad, y + 23);
        y += 23 + _tags.Height + 8;
        _suggest.Location = new Point(Pad, y);
        y += _suggest.Height + 16;
        _favoritesY = y;
        for (int i = 0; i < _favorites.Length; i++)
            _favorites[i].Bounds = new Rectangle(Pad + i * 80, y + 23, 72, 40);

        int bottom = Height - Pad - 32;
        _play.Bounds = new Rectangle(Pad, bottom, 112, 32);
        _delete.Bounds = new Rectangle(Pad + 120, bottom, 112, 32);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        using (var line = new Pen(StudioTheme.Border)) g.DrawLine(line, 0, 0, 0, Height);
        if (_track == null)
        {
            StudioTheme.DrawText(g, "Bir ses seçin", StudioTheme.Sans(13), StudioTheme.TextMuted, ClientRectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        Label(g, "Seçili ses", Pad);
        StudioTheme.DrawText(g, _track.Title, StudioTheme.Sans(15, semibold: true), StudioTheme.Text, new Rectangle(Pad, Pad + 18, Inner, 22));

        var keyFont = StudioTheme.Sans(12);
        var valueFont = StudioTheme.Mono(12);
        string format = _track.Format.ToString().ToUpperInvariant();
        if (PeakCache.TryGetValue(_track.Id, out var peaks)) format += $" {peaks.SampleRate / 1000.0:0.#} kHz".Replace(',', '.');
        var rows = new[]
        {
            ("Dosya", Path.GetFileName(_track.FilePath)),
            ("Süre · Boyut", $"{StudioTheme.FormatDuration(_track.DurationSeconds)} · {StudioTheme.FormatSize(_track.FileSizeKb)}"),
            ("Format", format)
        };
        for (int i = 0; i < rows.Length; i++)
        {
            int y = _kvY + i * 21;
            StudioTheme.DrawText(g, rows[i].Item1, keyFont, StudioTheme.TextMuted, new Rectangle(Pad, y, 90, 17));
            StudioTheme.DrawText(g, rows[i].Item2, valueFont, StudioTheme.TextSecondary, new Rectangle(Pad + 96, y, Inner - 96, 17), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        Label(g, "Kategori", _categoryLabelY);
        Label(g, "Etiketler", _tagsLabelY);
        Label(g, "Favoriye ata", _favoritesY);
    }

    private static void Label(Graphics g, string text, int y) =>
        TextRenderer.DrawText(g, text.ToUpper(new System.Globalization.CultureInfo("tr-TR")), StudioTheme.Sans(11, semibold: true),
            new Point(Pad, y), StudioTheme.TextMuted, TextFormatFlags.NoPadding);

    private async void LoadPeaks(AudioTrack track)
    {
        if (PeakCache.TryGetValue(track.Id, out var cached))
        {
            _wave.Peaks = cached.Peaks;
            return;
        }

        _wave.Peaks = Array.Empty<float>();
        try
        {
            var summary = await Task.Run(() => AudioPeakSummary.Read(track.FilePath, 40));
            PeakCache[track.Id] = summary;
            if (_track?.Id != track.Id || IsDisposed) return;
            _wave.Peaks = summary.Peaks;
            Invalidate();
        }
        catch (AudioDecodeException)
        {
            // A missing or unreadable file shows a flat strip; playing it reports the problem.
        }
    }
}
