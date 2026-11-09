using MicBridge.Core.Entities;
using MicBridge.Core.Exceptions;
using MicBridge.Core.Interfaces;

namespace MicBridge.Business.Services;

public class VoicePresetService : BaseService<VoicePreset>, IVoicePresetService
{
    public VoicePresetService(IRepository<VoicePreset> repository, IActivityLogService activityLog)
        : base(repository, activityLog)
    {
    }

    protected override string EntityLabel => "Ses efekti";

    protected override async Task ValidateAsync(VoicePreset entity)
    {
        var all = await Repository.GetAllAsync();
        if (all.Any(p => p.Id != entity.Id && string.Equals(p.PresetName, entity.PresetName, StringComparison.OrdinalIgnoreCase)))
            throw new EntityValidationException("Bu isimde bir ses efekti zaten var.", nameof(VoicePreset.PresetName));
    }
}
