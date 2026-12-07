using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MicBridge.Core.Entities;
using MicBridge.Core.Enums;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

/// <summary>
/// Manages audio track categories with duplicate-name protection and referential integrity checks.
/// </summary>
public sealed class CategoryService : BaseService<Category>, ICategoryService
{
    public CategoryService(IUnitOfWork unitOfWork)
        : base(unitOfWork)
    {
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await UnitOfWork.Categories.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return categories
            .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return FindByIdCoreAsync(id, cancellationToken);
    }

    public async Task<Category> CreateAsync(Category category, CancellationToken cancellationToken = default)
    {
        EnsureNotNull(category, nameof(Category), nameof(Category), "Category cannot be null.");

        // Re-validate encapsulation invariants in case default-initialized
        category.Name = category.Name;
        category.ColorHex = category.ColorHex;

        var existingCategories = await UnitOfWork.Categories.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (existingCategories.Any(c => string.Equals(c.Name, category.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new EntityValidationException(
                nameof(Category),
                nameof(Category.Name),
                $"'{category.Name}' adında bir kategori zaten mevcut.");
        }

        category.CreatedAt = DateTime.UtcNow;
        await UnitOfWork.Categories.AddAsync(category, cancellationToken).ConfigureAwait(false);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.System,
            $"Kategori oluşturuldu: {category.Name}",
            $"Color={category.ColorHex}, Icon={category.IconKey}",
            category.Id,
            cancellationToken).ConfigureAwait(false);

        return category;
    }

    public async Task<Category> UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        EnsureNotNull(category, nameof(Category), nameof(Category), "Category cannot be null.");
        EnsurePositiveId(category.Id, nameof(Category));

        var existing = await UnitOfWork.Categories.GetByIdAsync(category.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(Category),
                nameof(Category.Id),
                $"ID={category.Id} olan kategori bulunamadı.");
        }

        var allCategories = await UnitOfWork.Categories.GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (allCategories.Any(c =>
                c.Id != category.Id &&
                string.Equals(c.Name, category.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new EntityValidationException(
                nameof(Category),
                nameof(Category.Name),
                $"'{category.Name}' adında başka bir kategori zaten mevcut.");
        }

        existing.Name = category.Name;
        existing.Description = category.Description;
        existing.IconKey = category.IconKey;
        existing.ColorHex = category.ColorHex;
        existing.IsActive = category.IsActive;
        existing.Touch();

        UnitOfWork.Categories.Update(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.System,
            $"Kategori güncellendi: {existing.Name}",
            $"Color={existing.ColorHex}",
            existing.Id,
            cancellationToken).ConfigureAwait(false);

        return existing;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsurePositiveId(id, nameof(Category));

        var existing = await UnitOfWork.Categories.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            throw new EntityValidationException(
                nameof(Category),
                nameof(Category.Id),
                $"ID={id} olan kategori bulunamadı.");
        }

        var hasActiveTracks = await UnitOfWork.AudioTracks
            .AnyAsync(t => t.CategoryId == id, cancellationToken)
            .ConfigureAwait(false);

        if (hasActiveTracks)
        {
            throw new EntityValidationException(
                nameof(Category),
                nameof(Category.AudioTracks),
                $"'{existing.Name}' kategorisine bağlı ses kayıtları bulunduğu için silinemez. Önce bağlı sesleri başka kategoriye taşıyın veya silin.");
        }

        var deletedName = existing.Name;
        UnitOfWork.Categories.Remove(existing);
        await UnitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await LogActivityAsync(
            ActivityActionType.System,
            $"Kategori silindi: {deletedName}",
            null,
            id,
            cancellationToken).ConfigureAwait(false);
    }
}
