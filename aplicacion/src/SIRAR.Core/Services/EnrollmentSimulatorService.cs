using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

// B5: one undo stack per student
public sealed class SimulationStore
{
    private readonly Lock sync = new();
    private readonly BinarySearchTree<string, LinkedStack<SimulationStep>> sessions = new();

    public T Use<T>(string carnet, Func<LinkedStack<SimulationStep>, T> action)
    {
        lock (sync)
        {
            if (!sessions.TryGet(carnet, out var stack))
            {
                stack = new LinkedStack<SimulationStep>();
                sessions.Insert(carnet, stack);
            }

            return action(stack);
        }
    }
}

public sealed class EnrollmentSimulatorService(AcademicPathService academicPathService, SimulationStore store)
{
    public const int MaxModulesPerCycle = 6;

    public Task<SimulationResult> GetStateAsync(string carnet) =>
        Task.FromResult(store.Use(carnet, stack => BuildResult(stack, true, "Simulación actual.")));

    public async Task<SimulationResult> PushAsync(string carnet, string moduleCode, CancellationToken cancellationToken = default)
    {
        var map = await academicPathService.GetCurriculumMapAsync(carnet, cancellationToken);
        var module = FindModule(map.Modules, moduleCode)
            ?? throw new NotFoundException($"Módulo '{moduleCode}' no existe.");

        return store.Use(carnet, stack =>
        {
            var error = ValidateStep(module, stack);
            if (error is not null)
            {
                return BuildResult(stack, false, error, error);
            }

            stack.Push(new SimulationStep(module.Code, module.Name, module.Credits));
            return BuildResult(stack, true, $"{module.Code} agregado a la simulación.");
        });
    }

    public Task<SimulationResult> UndoAsync(string carnet) =>
        Task.FromResult(store.Use(carnet, stack =>
        {
            if (stack.IsEmpty)
            {
                return BuildResult(stack, false, "No hay pasos para deshacer.");
            }

            var removed = stack.Pop();
            return BuildResult(stack, true, $"Se deshizo {removed.Code}.");
        }));

    public Task<SimulationResult> ClearAsync(string carnet) =>
        Task.FromResult(store.Use(carnet, stack =>
        {
            stack.Clear();
            return BuildResult(stack, true, "Simulación reiniciada.");
        }));

    // stateless validation of a full selection
    public async Task<SimulationResult> ValidateAsync(string carnet, string[] moduleCodes, CancellationToken cancellationToken = default)
    {
        var map = await academicPathService.GetCurriculumMapAsync(carnet, cancellationToken);
        var stack = new LinkedStack<SimulationStep>();
        var errors = new SimpleList<string>();
        foreach (var code in moduleCodes)
        {
            var module = FindModule(map.Modules, code);
            if (module is null)
            {
                errors.Add($"Módulo '{code}' no existe.");
                continue;
            }

            var error = ValidateStep(module, stack);
            if (error is null)
            {
                stack.Push(new SimulationStep(module.Code, module.Name, module.Credits));
            }
            else
            {
                errors.Add(error);
            }
        }

        var isValid = errors.Count == 0;
        return BuildResult(stack, isValid, isValid ? "Selección válida." : "La selección incumple la regla R1.", errors.ToArray());
    }

    // R1: all prerequisites approved
    private static string? ValidateStep(ModuleStatus module, LinkedStack<SimulationStep> stack)
    {
        foreach (var step in stack)
        {
            if (step.Code == module.Code)
            {
                return $"{module.Code} ya está en la simulación.";
            }
        }

        if (stack.Count >= MaxModulesPerCycle)
        {
            return $"Máximo {MaxModulesPerCycle} módulos por ciclo.";
        }

        return module.State switch
        {
            ModuleState.Approved => $"{module.Code} ya fue aprobado.",
            ModuleState.InProgress => $"{module.Code} está en curso.",
            ModuleState.Blocked => $"R1: {module.Code} requiere aprobar {string.Join(", ", module.MissingPrerequisites)}.",
            _ => null
        };
    }

    private static ModuleStatus? FindModule(ModuleStatus[] modules, string code)
    {
        foreach (var module in modules)
        {
            if (string.Equals(module.Code, code, StringComparison.OrdinalIgnoreCase))
            {
                return module;
            }
        }

        return null;
    }

    private static SimulationResult BuildResult(LinkedStack<SimulationStep> stack, bool isValid, string message, params string[] errors)
    {
        var steps = stack.ToArray();
        var credits = 0;
        foreach (var step in steps)
        {
            credits += step.Credits;
        }

        return new SimulationResult(isValid, message, steps, credits, errors);
    }
}
