using System.Text.RegularExpressions;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

public class AudioTrackService : BaseService<AudioTrack>, IAudioTrackService
{
    private const double MaxDurationSeconds = 600;

    private static readonly Dictionary<string, AudioFormat> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        [".wav"] = AudioFormat.Wav,
        [".mp3"] = AudioFormat.Mp3,
        [".ogg"] = AudioFormat.Ogg,
        [".flac"] = AudioFormat.Flac
    };

    private readonly IAudioTrackRepository _tracks;
    private readonly IRepository<Category> _categories;
    private readonly ITagRepository _tags;
    private readonly IAudioMetadataReader _metadataReader;

    public AudioTrackService(
        IAudioTrackRepository tracks,
        IRepository<Category> categories,
        ITagRepository tags,
        IAudioMetadataReader metadataReader,
        IActivityLogService activityLog) : base(tracks, activityLog)
    {
        _tracks = tracks;
        _categories = categories;
        _tags = tags;
        _metadataReader = metadataReader;
    }

    protected override string EntityLabel => "Ses";

    protected override async Task ValidateAsync(AudioTrack entity)
    {
        if (await _categories.GetByIdAsync(entity.CategoryId) == null)
            throw new EntityNotFoundException(nameof(Category), entity.CategoryId);
    }

    public async Task<AudioTrack> ImportFileAsync(string path, int categoryId)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new EntityValidationException("Dosya yolu boş olamaz.", nameof(path));
        if (!File.Exists(path))
            throw new AudioFileNotFoundException(path);

        if (!SupportedExtensions.TryGetValue(Path.GetExtension(path), out var format))
            throw new EntityValidationException("Desteklenmeyen dosya türü. Yalnızca WAV, MP3, OGG ve FLAC içe aktarılabilir.", nameof(path));

        if (await _categories.GetByIdAsync(categoryId) == null)
            throw new EntityNotFoundException(nameof(Category), categoryId);

        double seconds;
        try
        {
            seconds = _metadataReader.GetDuration(path).TotalSeconds;
        }
        catch (Exception ex) when (ex is not MicBridgeException)
        {
            throw new EntityValidationException("Ses dosyası okunamadı. Dosya bozuk veya biçimi desteklenmiyor olabilir.", ex);
        }

        if (seconds <= 0)
            throw new EntityValidationException("Ses dosyasının süresi sıfır olamaz.", nameof(path));
        if (seconds > MaxDurationSeconds)
            throw new EntityValidationException("Ses dosyası en fazla 10 dakika (600 saniye) olabilir.", nameof(path));

        var fullPath = Path.GetFullPath(path);
        var track = new AudioTrack(
            TitleFromFileName(fullPath), fullPath, seconds, new FileInfo(fullPath).Length / 1024, format, categoryId);
        await AddAsync(track);
        return track;
    }

    public async Task<List<AudioTrack>> SearchAsync(string text)
    {
        var all = await _tracks.GetAllWithDetailsAsync();
        if (string.IsNullOrWhiteSpace(text)) return all;

        var term = text.Trim().TrimStart('#');
        // Matched in memory: SQLite's LIKE is case-insensitive for ASCII only, which breaks Turkish letters.
        return all.Where(t =>
                Contains(t.Title, term) ||
                (t.Category != null && Contains(t.Category.Name, term)) ||
                t.Tags.Any(g => Contains(g.Name, term)))
            .ToList();
    }

    public async Task SetTagsAsync(int trackId, IEnumerable<string> tagNames)
    {
        ArgumentNullException.ThrowIfNull(tagNames);
        var track = await _tracks.GetByIdWithDetailsAsync(trackId) ?? throw new EntityNotFoundException(nameof(AudioTrack), trackId);

        var wanted = new List<Tag>();
        foreach (var name in tagNames.Where(n => !string.IsNullOrWhiteSpace(n)))
        {
            var tag = await _tags.GetOrCreateAsync(name);
            if (!wanted.Contains(tag)) wanted.Add(tag);
        }

        track.Tags.Clear();
        foreach (var tag in wanted) track.Tags.Add(tag);

        _tracks.Update(track);
        await _tracks.SaveChangesAsync();
        await ActivityLog.LogAsync(ActivityType.Update, "Ses etiketleri güncellendi.",
            $"{track.Title}: {string.Join(", ", wanted.Select(t => "#" + t.Name))}");
    }

    public async Task RecordPlayAsync(int trackId, string? details = null)
    {
        var track = await _tracks.GetByIdAsync(trackId) ?? throw new EntityNotFoundException(nameof(AudioTrack), trackId);
        track.PlayCount++;
        _tracks.Update(track);
        await _tracks.SaveChangesAsync();
        await ActivityLog.LogAsync(ActivityType.Play, $"'{track.Title}' çalındı.", details, track.Id);
    }

    private static bool Contains(string value, string term) => value.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static string TitleFromFileName(string path)
    {
        var raw = Path.GetFileNameWithoutExtension(path).Replace('_', ' ').Replace('-', ' ');
        var name = Regex.Replace(raw, @"\s+", " ").Trim();
        if (name.Length == 0)
            throw new EntityValidationException("Dosya adından geçerli bir başlık üretilemedi.", nameof(path));
        return name.Length > 100 ? name[..100].TrimEnd() : name;
    }
}
