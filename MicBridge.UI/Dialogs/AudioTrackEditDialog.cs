using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraSplashScreen;
using MicBridge.Business.AI;
using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;
using MicBridge.Core.Theme;
using MicBridge.UI.Theme;
using NAudio.Wave;

namespace MicBridge.UI.Dialogs;

/// <summary>
/// Modal dialog for adding or editing an <see cref="AudioTrack"/> with automatic audio metadata
/// detection (duration, file size, format) and one-click Gemini AI tag & category suggestion.
/// </summary>
public sealed class AudioTrackEditDialog : XtraForm
{
    private readonly IReadOnlyList<Category> _categories;
    private readonly IAiAssistantService _aiService;
    private readonly INotificationService _notifications;
    private readonly StudioPalette _palette;
    private readonly AudioTrack? _existingTrack;

    private TextEdit _titleEdit = null!;
    private ButtonEdit _filePathEdit = null!;
    private LookUpEdit _categoryLookup = null!;
    private TextEdit _tagsEdit = null!;
    private SimpleButton _aiTagButton = null!;
    private TrackBarControl _volumeSlider = null!;
    private LabelControl _volumeValueLabel = null!;
    private LabelControl _metadataLabel = null!;

    private double _detectedDurationSeconds;
    private double _detectedFileSizeKb;
    private string _detectedFormat = "WAV";

    public AudioTrack ResultTrack { get; private set; } = new();

    public AudioTrackEditDialog(
        IReadOnlyList<Category> categories,
        IAiAssistantService aiService,
        INotificationService notifications,
        StudioPalette palette,
        AudioTrack? existingTrack = null)
    {
        _categories = categories ?? throw new ArgumentNullException(nameof(categories));
        _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
        _notifications = notifications ?? throw new ArgumentNullException(nameof(notifications));
        _palette = palette ?? StudioThemeManager.CurrentPalette;
        _existingTrack = existingTrack;

        BuildLayout();
        PopulateValues();
    }

    private void BuildLayout()
    {
        Text = _existingTrack is null ? "Yeni Ses Ekle" : $"Ses Düzenle — {_existingTrack.Title}";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(580, 440);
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
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // Title banner
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // File path
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); // Metadata pill
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Track title
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); // Category
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48)); // Tags + AI button
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54)); // Default Volume
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Footer buttons

        // Row 0: Header
        var headerLabel = new LabelControl
        {
            Text = _existingTrack is null
                ? "Kütüphaneye Yeni Ses Dosyası Ekle"
                : "Ses Kaydı Bilgilerini Güncelle",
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

        // Row 1: File Path
        root.Controls.Add(CreateFieldLabel("Ses Dosyası"), 0, 1);
        var filePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
        _filePathEdit = new ButtonEdit { Dock = DockStyle.Fill };
        _filePathEdit.Properties.NullValuePrompt = "WAV veya MP3 dosyası seçin...";
        _filePathEdit.Properties.Buttons[0].Kind = ButtonPredefines.Ellipsis;
        _filePathEdit.Properties.Buttons[0].ToolTip = "Ses dosyası seç";
        _filePathEdit.ButtonClick += (_, _) => BrowseAudioFile();
        StudioThemeManager.StyleEditor(_filePathEdit, _palette);
        StudioThemeManager.StyleInlineButtonEdit(_filePathEdit.Properties, _palette);
        filePanel.Controls.Add(_filePathEdit);
        root.Controls.Add(filePanel, 1, 1);

        // Row 2: Metadata readout
        root.Controls.Add(new Panel { BackColor = Color.Transparent }, 0, 2);
        _metadataLabel = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Format: WAV  •  Süre: 00:00  •  Boyut: 0 KB",
            Appearance =
            {
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = _palette.Muted,
                TextOptions = { VAlignment = VertAlignment.Center }
            }
        };
        root.Controls.Add(_metadataLabel, 1, 2);

        // Row 3: Track Title
        root.Controls.Add(CreateFieldLabel("Ses Başlığı"), 0, 3);
        var titlePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
        _titleEdit = new TextEdit { Dock = DockStyle.Fill };
        _titleEdit.Properties.NullValuePrompt = "Örn: Zafer Alkışı, Lazer Efekti...";
        _titleEdit.Properties.MaxLength = 150;
        StudioThemeManager.StyleEditor(_titleEdit, _palette);
        titlePanel.Controls.Add(_titleEdit);
        root.Controls.Add(titlePanel, 1, 3);

        // Row 4: Category
        root.Controls.Add(CreateFieldLabel("Kategori"), 0, 4);
        var catPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };
        _categoryLookup = new LookUpEdit { Dock = DockStyle.Fill };
        _categoryLookup.Properties.DataSource = _categories;
        _categoryLookup.Properties.DisplayMember = nameof(Category.Name);
        _categoryLookup.Properties.ValueMember = nameof(Category.Id);
        _categoryLookup.Properties.NullText = "Kategori seçin...";
        _categoryLookup.Properties.Columns.Clear();
        _categoryLookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(Category.Name), "Kategori"));
        _categoryLookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(Category.Description), "Açıklama"));
        _categoryLookup.Properties.ShowHeader = false;
        StudioThemeManager.StyleEditor(_categoryLookup, _palette);
        catPanel.Controls.Add(_categoryLookup);
        root.Controls.Add(catPanel, 1, 4);

        // Row 5: Tags + AI Suggest Button
        root.Controls.Add(CreateFieldLabel("Etiketler"), 0, 5);
        var tagsRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 4)
        };
        tagsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tagsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));

        _tagsEdit = new TextEdit { Dock = DockStyle.Fill };
        _tagsEdit.Properties.NullValuePrompt = "virgülle ayırın: tepki, alkış, zafer";
        _tagsEdit.Properties.MaxLength = 400;
        StudioThemeManager.StyleEditor(_tagsEdit, _palette);

        _aiTagButton = new SimpleButton
        {
            Text = "AI Etiket Öner",
            Dock = DockStyle.Fill,
            Margin = new Padding(8, 0, 0, 0)
        };
        _aiTagButton.ImageOptions.SvgImage = StudioSvgIcons.Get("sparkle", _palette.Accent);
        _aiTagButton.ImageOptions.SvgImageSize = new Size(15, 15);
        StudioThemeManager.StyleButton(_aiTagButton, _palette);
        _aiTagButton.Click += async (_, _) => await SuggestTagsWithAiAsync();

        tagsRow.Controls.Add(_tagsEdit, 0, 0);
        tagsRow.Controls.Add(_aiTagButton, 1, 0);
        root.Controls.Add(tagsRow, 1, 5);

        // Row 6: Default Volume
        root.Controls.Add(CreateFieldLabel("Varsayılan Ses"), 0, 6);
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
        _volumeSlider.EditValueChanged += (_, _) => _volumeValueLabel.Text = $"{_volumeSlider.Value}%";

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
        root.Controls.Add(volPanel, 1, 6);

        // Row 7: Footer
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

        footer.Controls.Add(btnSave);
        footer.Controls.Add(btnCancel);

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
        if (_existingTrack is not null)
        {
            _titleEdit.Text = _existingTrack.Title;
            _filePathEdit.Text = _existingTrack.FilePath;
            _categoryLookup.EditValue = _existingTrack.CategoryId;
            _tagsEdit.Text = _existingTrack.Tags;
            _volumeSlider.Value = (int)Math.Round(Math.Clamp(_existingTrack.DefaultVolume, 0f, 1f) * 100f);
            _detectedDurationSeconds = _existingTrack.DurationSeconds;
            _detectedFileSizeKb = _existingTrack.FileSizeKb;
            _detectedFormat = _existingTrack.Format;
        }
        else
        {
            _volumeSlider.Value = 100;
            if (_categories.Count > 0)
            {
                _categoryLookup.EditValue = _categories[0].Id;
            }
        }

        _volumeValueLabel.Text = $"{_volumeSlider.Value}%";
        UpdateMetadataReadout();
    }

    private void BrowseAudioFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Ses Dosyası Seç",
            Filter = "Ses Dosyaları (*.wav;*.mp3)|*.wav;*.mp3|WAV Dosyaları (*.wav)|*.wav|MP3 Dosyaları (*.mp3)|*.mp3|Tüm Dosyalar (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _filePathEdit.Text = dialog.FileName;
        InspectAudioFileMetadata(dialog.FileName);

        if (string.IsNullOrWhiteSpace(_titleEdit.Text))
        {
            _titleEdit.Text = Path.GetFileNameWithoutExtension(dialog.FileName)
                .Replace('_', ' ')
                .Replace('-', ' ')
                .Trim();
        }
    }

    private void InspectAudioFileMetadata(string path)
    {
        try
        {
            var info = new FileInfo(path);
            _detectedFileSizeKb = info.Exists ? Math.Round(info.Length / 1024.0, 1) : 0;
            _detectedFormat = Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(_detectedFormat))
            {
                _detectedFormat = "WAV";
            }

            if (info.Exists)
            {
                try
                {
                    using var reader = new AudioFileReader(path);
                    _detectedDurationSeconds = Math.Round(reader.TotalTime.TotalSeconds, 2);
                }
                catch
                {
                    _detectedDurationSeconds = 0;
                }
            }
        }
        catch
        {
            _detectedDurationSeconds = 0;
            _detectedFileSizeKb = 0;
        }

        UpdateMetadataReadout();
    }

    private void UpdateMetadataReadout()
    {
        var duration = TimeSpan.FromSeconds(Math.Max(0, _detectedDurationSeconds));
        _metadataLabel.Text = $"Format: {_detectedFormat}  •  Süre: {duration:mm\\:ss}  •  Boyut: {_detectedFileSizeKb:0.#} KB";
    }

    private async Task SuggestTagsWithAiAsync()
    {
        var seedText = !string.IsNullOrWhiteSpace(_titleEdit.Text)
            ? _titleEdit.Text.Trim()
            : Path.GetFileNameWithoutExtension(_filePathEdit.Text ?? string.Empty);

        if (string.IsNullOrWhiteSpace(seedText))
        {
            _notifications.ShowWarning("AI Etiket Önerisi", "Önce bir ses dosyası seçin veya başlık yazın.");
            return;
        }

        var categoryNames = _categories.Select(c => c.Name).ToList();
        IOverlaySplashScreenHandle? overlay = null;
        try
        {
            _aiTagButton.Enabled = false;
            overlay = SplashScreenManager.ShowOverlayForm(this);

            var suggestion = _aiService.IsApiKeyConfigured
                ? await _aiService.SuggestTagsAsync(seedText, categoryNames)
                : GeminiAiFallback.SuggestOfflineTags(seedText, categoryNames);

            _tagsEdit.Text = suggestion.FormattedTags;

            var matchedCategory = _categories.FirstOrDefault(c =>
                c.Name.Equals(suggestion.SuggestedCategory, StringComparison.OrdinalIgnoreCase) ||
                c.Name.Contains(suggestion.SuggestedCategory, StringComparison.OrdinalIgnoreCase));
            if (matchedCategory is not null)
            {
                _categoryLookup.EditValue = matchedCategory.Id;
            }

            var modeTag = _aiService.IsApiKeyConfigured ? "Gemini AI" : "Çevrimdışı Demo";
            _notifications.ShowSuccess($"Etiket Önerisi ({modeTag})", suggestion.Rationale);
        }
        catch (AiServiceUnavailableException ex)
        {
            var fallback = GeminiAiFallback.SuggestOfflineTags(seedText, categoryNames);
            _tagsEdit.Text = fallback.FormattedTags;
            _notifications.ShowWarning("Gemini API Ulaşılamadı", $"{ex.Message} Çevrimdışı öneri uygulandı.");
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Etiket Önerisi Hatası", ex.Message);
        }
        finally
        {
            if (overlay is not null)
            {
                SplashScreenManager.CloseOverlayForm(overlay);
            }
            _aiTagButton.Enabled = true;
        }
    }

    private void CommitAndClose()
    {
        try
        {
            if (_categoryLookup.EditValue is not int categoryId || categoryId <= 0)
            {
                _notifications.ShowWarning("Eksik Bilgi", "Lütfen bir kategori seçin.");
                return;
            }

            var track = new AudioTrack
            {
                Id = _existingTrack?.Id ?? 0,
                CreatedAt = _existingTrack?.CreatedAt ?? DateTime.UtcNow,
                PlayCount = _existingTrack?.PlayCount ?? 0,
                Title = _titleEdit.Text,
                FilePath = _filePathEdit.Text,
                CategoryId = categoryId,
                Tags = _tagsEdit.Text ?? string.Empty,
                DefaultVolume = Math.Clamp(_volumeSlider.Value / 100f, 0f, 1f),
                DurationSeconds = _detectedDurationSeconds,
                FileSizeKb = _detectedFileSizeKb,
                Format = _detectedFormat
            };

            ResultTrack = track;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (MicBridgeException ex)
        {
            _notifications.ShowWarning("Doğrulama Hatası", ex.Message);
        }
        catch (Exception ex)
        {
            _notifications.ShowError("Kayıt Hatası", ex.Message);
        }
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
}
