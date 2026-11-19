using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Exceptions;

namespace SIRAR.Core.Services;

public sealed class CurriculumAdminService(ICurriculumRepository curriculumRepository, CurriculumGraphService graphService)
{
    public async Task<Module> CreateModuleAsync(Module module, CancellationToken cancellationToken = default)
    {
        Normalize(module);
        ValidateModule(module);
        if (await curriculumRepository.GetModuleByCodeAsync(module.Code, cancellationToken) is not null)
        {
            throw new ConflictException($"Ya existe un módulo con código {module.Code}.");
        }

        module.PlanId = module.PlanId > 0 ? module.PlanId : await curriculumRepository.GetActivePlanIdAsync(cancellationToken);
        await curriculumRepository.AddModuleAsync(module, cancellationToken);
        graphService.Invalidate();
        return module;
    }

    public async Task UpdateModuleAsync(string code, Module changes, CancellationToken cancellationToken = default)
    {
        var module = await curriculumRepository.GetModuleByCodeAsync(code, cancellationToken)
            ?? throw new NotFoundException($"Módulo '{code}' no existe.");
        module.Name = changes.Name.Trim();
        module.Credits = changes.Credits;
        module.SuggestedCycle = changes.SuggestedCycle;
        ValidateModule(module);
        await curriculumRepository.UpdateModuleAsync(module, cancellationToken);
        graphService.Invalidate();
    }

    public async Task DeleteModuleAsync(string code, CancellationToken cancellationToken = default)
    {
        if (await curriculumRepository.IsModuleInUseAsync(code, cancellationToken))
        {
            throw new ConflictException($"{code} tiene inscripciones registradas y no puede eliminarse.");
        }

        if (!await curriculumRepository.DeleteModuleAsync(code, cancellationToken))
        {
            throw new NotFoundException($"Módulo '{code}' no existe.");
        }

        graphService.Invalidate();
    }

    // R3: reject cycles before saving
    public async Task AddPrerequisiteAsync(string moduleCode, string prerequisiteCode, CancellationToken cancellationToken = default)
    {
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        if (!snapshot.ByCode.TryGet(moduleCode, out var module))
        {
            throw new NotFoundException($"Módulo '{moduleCode}' no existe.");
        }

        if (!snapshot.ByCode.TryGet(prerequisiteCode, out var prerequisite))
        {
            throw new NotFoundException($"Módulo '{prerequisiteCode}' no existe.");
        }

        if (snapshot.Graph.HasEdge(prerequisite.Code, module.Code))
        {
            throw new ConflictException($"{prerequisite.Code} ya es prerrequisito de {module.Code}.");
        }

        var cycle = snapshot.Graph.FindCycleIfAdded(prerequisite.Code, module.Code);
        if (cycle is not null)
        {
            throw new BusinessRuleException(
                $"R3: se formaría un ciclo de prerrequisitos ({string.Join(" → ", cycle)}).", "R3");
        }

        await curriculumRepository.AddPrerequisiteAsync(module.Id, prerequisite.Id, cancellationToken);
        graphService.Invalidate();
    }

    public async Task RemovePrerequisiteAsync(string moduleCode, string prerequisiteCode, CancellationToken cancellationToken = default)
    {
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        if (!snapshot.ByCode.TryGet(moduleCode, out var module) || !snapshot.ByCode.TryGet(prerequisiteCode, out var prerequisite))
        {
            throw new NotFoundException("Módulo no encontrado.");
        }

        if (!await curriculumRepository.RemovePrerequisiteAsync(module.Id, prerequisite.Id, cancellationToken))
        {
            throw new NotFoundException($"{prerequisiteCode} no es prerrequisito de {moduleCode}.");
        }

        graphService.Invalidate();
    }

    private static void Normalize(Module module)
    {
        module.Code = module.Code.Trim().ToUpperInvariant();
        module.Name = module.Name.Trim();
    }

    private static void ValidateModule(Module module)
    {
        if (string.IsNullOrWhiteSpace(module.Code) || module.Code.Length > 15)
        {
            throw new BusinessRuleException("El código es obligatorio (máximo 15 caracteres).");
        }

        if (string.IsNullOrWhiteSpace(module.Name) || module.Name.Length > 150)
        {
            throw new BusinessRuleException("El nombre es obligatorio (máximo 150 caracteres).");
        }

        if (module.Credits is < 1 or > 10)
        {
            throw new BusinessRuleException("Las unidades valorativas deben estar entre 1 y 10.");
        }

        if (module.SuggestedCycle is < 1 or > 12)
        {
            throw new BusinessRuleException("El ciclo sugerido debe estar entre 1 y 12.");
        }
    }
}
