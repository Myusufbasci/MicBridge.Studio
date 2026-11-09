using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

public class CategoryService : BaseService<Category>, ICategoryService
{
    private readonly IAudioTrackRepository _tracks;

    public CategoryService(IRepository<Category> repository, IAudioTrackRepository tracks, IActivityLogService activityLog)
        : base(repository, activityLog)
    {
        _tracks = tracks;
    }

    protected override string EntityLabel => "Kategori";

    protected override async Task ValidateAsync(Category entity)
    {
        var all = await Repository.GetAllAsync();
        if (all.Any(c => c.Id != entity.Id && string.Equals(c.Name, entity.Name, StringComparison.OrdinalIgnoreCase)))
            throw new EntityValidationException("Bu isimde bir kategori zaten var.", nameof(Category.Name));
    }

    // Checked here because the database reports this as DbUpdateException or InvalidOperationException depending on tracking.
    protected override async Task BeforeDeleteAsync(Category entity)
    {
        if ((await _tracks.GetByCategoryAsync(entity.Id)).Count > 0)
            throw new EntityValidationException(
                $"'{entity.Name}' kategorisinde hâlâ ses var. Önce sesleri silin veya başka kategoriye taşıyın.", nameof(Category));
    }
}
