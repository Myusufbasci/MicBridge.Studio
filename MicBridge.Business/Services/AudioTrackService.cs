using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.DTOs;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Manages the studio audio track library, file validation, search, play-count accounting, and analytics.
/// </summary>
public sealed class AudioTrackService : BaseService<AudioTrack>, IAudioTrackService
{
    public AudioTrackService(IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
    }

    public async Task<IReadOnlyList<AudioTrack>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tracks = await UnitOfWork.AudioTracks.GetAllAsync(cancellationToken).ConfigureAwait(false);
        await HydrateCategoriesAsync(tracks, cancellationToken).ConfigureAwait(false);

        return tracks
            .OrderBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<AudioTrack?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var track = await FindByIdCoreAsync(id, cancellationToken).ConfigureAwait(false);
        if (track is not null && track.Category is null && track.CategoryId > 0)
        {
            track.Category = await UnitOfWork.Categories.GetByIdAsync(track.CategoryId, cancellationToken).ConfigureAwait(false);
        }

        return track;
    }

    public async Task<IReadOnlyList<AudioTrack>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        EnsurePositiveId(categoryId, nameof(Category), nameof(AudioTrack.CategoryId));

        var tracks = await UnitOfWork.AudioTracks
            .FindAsync(t => t.CategoryId == categoryId, cancellationToken)
            .ConfigureAwait(false);

        await HydrateCategoriesAsync(tracks, cancellationToken).ConfigureAwait(false);

        return tracks
            .OrderBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<IReadOnlyList<AudioTrack>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var allTracks = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(query))
        {
            return allTracks;
        }

        var normalizedQuery = query.Trim();

        return allTracks
            .Where(t =>
                t.Title.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                t.Tags.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                t.Format.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                (t.Category?.Name.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();
    }

    public async Task<AudioTrack> CreateAsync(
        AudioTrack track,
        bool validateFileExists = true,
        CancellationToken cancellationToken = default)
    {
        EnsureNotNull(track, nameof(AudioTrack), nameof(AudioTrack), "Audio track cannot be null.");

        // Trigger property validation in case constructed without setting required fields
        track.Title = track.Title;
        track.FilePath = track.FilePath;

        if (validateFileExists && !File.Exists(track.FilePath))
        {
            throw new AudioFileNotFoundException(track.FilePath);
        }

        EnsurePositiveId(track.CategoryId, nameof(Category), nameof(AudioTrack.CategoryId));
        var category = await UnitOfWork.Categories.GetByIdAsync(track.CategoryId, cancellationToken).ConfigureAwait(false);
        if (category is null)
        {
            throw new EntityValidationException(
                nameof(AudioTrack),
                nameof(AudioTrack.CategoryId),
                $"Seçilen kategori (ID={track.CategoryId}) bulunamadı.");
        }

        if (File.Exists(track.FilePath))
        {
            var fileInfo = new FileInfo(track.FilePath);
            if (track.FileSizeKb <= 0)
            {
                track.FileSizeKb = Math.Round(fileInfo.Length / 1024.0, 2);
            }

            if (!string.IsNullOrWhiteSpace(fileInfo.Extension))
            {
                track.Format = fileInfo.Extension;
            }
        }

        track.Category = category;
        track.CreatedAt = DateTime.UtcNow;

        await UnitOfWork.AudioTracks.AddAsync(track, cancellationToken).ConfigureAwait(false);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.TrackAdded,
            $"Yeni ses eklendi: {track.Title}",
            $"Category={category.Name}, Format={track.Format}",
            track.Id,
            cancellationToken).ConfigureAwait(false);

        return track;
    }

    public async Task<AudioTrack> UpdateAsync(AudioTrack track, CancellationToken cancellationToken = default)
    {
        EnsureNotNull(track, nameof(AudioTrack), nameof(AudioTrack), "Audio track cannot be null.");
        EnsurePositiveId(track.Id, nameof(AudioTrack));

        var existing = await UnitOfWork.AudioTracks.GetByIdAsync(track.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(AudioTrack),
                nameof(AudioTrack.Id),
                $"ID={track.Id} olan ses kaydı bulunamadı.");
        }

        EnsurePositiveId(track.CategoryId, nameof(Category), nameof(AudioTrack.CategoryId));
        var category = await UnitOfWork.Categories.GetByIdAsync(track.CategoryId, cancellationToken).ConfigureAwait(false);
        if (category is null)
        {
            throw new EntityValidationException(
                nameof(AudioTrack),
                nameof(AudioTrack.CategoryId),
                $"Seçilen kategori (ID={track.CategoryId}) bulunamadı.");
        }

        existing.Title = track.Title;
        existing.FilePath = track.FilePath;
        existing.DurationSeconds = track.DurationSeconds;
        existing.FileSizeKb = track.FileSizeKb;
        existing.Format = track.Format;
        existing.CategoryId = track.CategoryId;
        existing.Category = category;
        existing.Tags = track.Tags;
        existing.DefaultVolume = track.DefaultVolume;
        existing.PlayCount = track.PlayCount;
        existing.IsActive = track.IsActive;
        existing.Touch();

        UnitOfWork.AudioTracks.Update(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.TrackUpdated,
            $"Ses güncellendi: {existing.Title}",
            $"Category={category.Name}, Tags={existing.Tags}",
            existing.Id,
            cancellationToken).ConfigureAwait(false);

        return existing;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsurePositiveId(id, nameof(AudioTrack));

        var existing = await UnitOfWork.AudioTracks.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(AudioTrack),
                nameof(AudioTrack.Id),
                $"ID={id} olan ses kaydı bulunamadı.");
        }

        // Unassign any soundboard slots referencing this track so referential integrity is preserved.
        var assignedSlots = await UnitOfWork.SoundboardSlots
            .FindAsync(s => s.AudioTrackId == id, cancellationToken)
            .ConfigureAwait(false);

        foreach (var slot in assignedSlots)
        {
            slot.AudioTrackId = null;
            slot.AudioTrack = null;
            slot.Touch();
            UnitOfWork.SoundboardSlots.Update(slot);
        }

        var deletedTitle = existing.Title;
        UnitOfWork.AudioTracks.Remove(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.TrackDeleted,
            $"Ses silindi: {deletedTitle}",
            assignedSlots.Count > 0 ? $"ClearedSlots={assignedSlots.Count}" : null,
            id,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task IncrementPlayCountAsync(int trackId, CancellationToken cancellationToken = default)
    {
        EnsurePositiveId(trackId, nameof(AudioTrack));

        var existing = await UnitOfWork.AudioTracks.GetByIdAsync(trackId, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(AudioTrack),
                nameof(AudioTrack.Id),
                $"ID={trackId} olan ses kaydı bulunamadı.");
        }

        existing.PlayCount += 1;
        existing.Touch();
        UnitOfWork.AudioTracks.Update(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<StudioStatisticsDto> GetStatisticsAsync(int topCount = 8, CancellationToken cancellationToken = default)
    {
        var effectiveTopCount = Math.Max(1, topCount);

        var tracks = await UnitOfWork.AudioTracks.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var categories = await UnitOfWork.Categories.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var slots = await UnitOfWork.SoundboardSlots.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var presets = await UnitOfWork.VoicePresets.GetAllAsync(cancellationToken).ConfigureAwait(false);

        var categoryById = categories.ToDictionary(c => c.Id);

        var topTracks = tracks
            .OrderByDescending(t => t.PlayCount)
            .ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase)
            .Take(effectiveTopCount)
            .Select(t =>
            {
                categoryById.TryGetValue(t.CategoryId, out var cat);
                return new TopTrackStatDto
                {
                    AudioTrackId = t.Id,
                    Title = t.Title,
                    CategoryName = cat?.Name ?? t.Category?.Name ?? "Diğer",
                    CategoryColorHex = cat?.ColorHex ?? t.Category?.ColorHex ?? "#10B981",
                    PlayCount = t.PlayCount,
                    DurationSeconds = t.DurationSeconds
                };
            })
            .ToList();

        var categoryBreakdown = categories
            .Select(cat =>
            {
                var catTracks = tracks.Where(t => t.CategoryId == cat.Id).ToList();
                return new CategoryStatDto
                {
                    CategoryId = cat.Id,
                    CategoryName = cat.Name,
                    ColorHex = cat.ColorHex,
                    TrackCount = catTracks.Count,
                    TotalPlays = catTracks.Sum(t => t.PlayCount),
                    TotalDurationSeconds = catTracks.Sum(t => t.DurationSeconds)
                };
            })
            .OrderByDescending(c => c.TotalPlays)
            .ThenByDescending(c => c.TrackCount)
            .ThenBy(c => c.CategoryName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new StudioStatisticsDto
        {
            TotalTracks = tracks.Count,
            TotalCategories = categories.Count,
            AssignedSlots = slots.Count(s => s.IsAssigned),
            TotalSlots = slots.Count > 0 ? slots.Count : SoundboardSlot.MaxSlotNumber,
            TotalVoicePresets = presets.Count,
            AiGeneratedPresets = presets.Count(p => p.IsAiGenerated),
            TotalPlayCount = tracks.Sum(t => t.PlayCount),
            TotalLibraryDurationSeconds = tracks.Sum(t => t.DurationSeconds),
            TotalLibrarySizeKb = tracks.Sum(t => t.FileSizeKb),
            GeneratedAtUtc = DateTime.UtcNow,
            TopTracks = topTracks,
            CategoryBreakdown = categoryBreakdown
        };
    }

    private async Task HydrateCategoriesAsync(IReadOnlyList<AudioTrack> tracks, CancellationToken cancellationToken)
    {
        if (tracks.Count == 0 || tracks.All(t => t.Category is not null))
        {
            return;
        }

        var categories = await UnitOfWork.Categories.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var categoryMap = categories.ToDictionary(c => c.Id);

        foreach (var track in tracks)
        {
            if (track.Category is null && categoryMap.TryGetValue(track.CategoryId, out var category))
            {
                track.Category = category;
            }
        }
    }
}
