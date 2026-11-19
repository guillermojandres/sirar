using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;

namespace SIRAR.Core.Services;

public sealed class ParameterService(IParameterRepository parameterRepository)
{
    public async Task<AlertSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var parameters = await parameterRepository.GetAllAsync(cancellationToken);
        var defaults = AlertSettings.Default;
        return new AlertSettings(
            Find(parameters, ParameterKeys.MinimumGrade, defaults.MinimumGrade),
            (int)Find(parameters, ParameterKeys.BlockingThreshold, defaults.BlockingThreshold),
            Find(parameters, ParameterKeys.ProgressPercentage, defaults.ProgressPercentage),
            (int)Find(parameters, ParameterKeys.ActivityThreshold, defaults.ActivityThreshold),
            (int)Find(parameters, ParameterKeys.ActivityWeeks, defaults.ActivityWeeks),
            (int)Find(parameters, ParameterKeys.MediumRiskRules, defaults.MediumRiskRules),
            (int)Find(parameters, ParameterKeys.HighRiskRules, defaults.HighRiskRules));
    }

    public Task<SystemParameter[]> GetAllAsync(CancellationToken cancellationToken = default) =>
        parameterRepository.GetAllAsync(cancellationToken);

    public async Task UpdateAsync(string key, decimal value, CancellationToken cancellationToken = default)
    {
        Validate(key, value);
        await parameterRepository.UpdateAsync(key, value, cancellationToken);
    }

    private static void Validate(string key, decimal value)
    {
        var isValid = key switch
        {
            ParameterKeys.MinimumGrade => value is >= 0 and <= 10,
            ParameterKeys.ProgressPercentage => value is > 0 and <= 100,
            ParameterKeys.BlockingThreshold => value is >= 1 and <= 50,
            ParameterKeys.ActivityThreshold => value is >= 0 and <= 10000,
            ParameterKeys.ActivityWeeks => value is >= 1 and <= 26,
            ParameterKeys.MediumRiskRules => value is >= 1 and <= 3,
            ParameterKeys.HighRiskRules => value is >= 1 and <= 3,
            _ => throw new NotFoundException($"Parámetro '{key}' no existe.")
        };

        if (!isValid)
        {
            throw new BusinessRuleException($"Valor fuera de rango para {key}.");
        }
    }

    private static decimal Find(SystemParameter[] parameters, string key, decimal fallback)
    {
        foreach (var parameter in parameters)
        {
            if (parameter.Key == key)
            {
                return parameter.Value;
            }
        }

        return fallback;
    }
}
