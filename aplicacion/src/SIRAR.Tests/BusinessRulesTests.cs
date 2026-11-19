using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Services;

namespace SIRAR.Tests;

// rules exercised through the business layer with in-memory repositories
public class BusinessRulesTests
{
    private static (CurriculumAdminService Admin, EnrollmentSimulatorService Simulator, FakeCurriculum Curriculum) Build()
    {
        var curriculum = new FakeCurriculum();
        var graphService = new CurriculumGraphService(curriculum, new CurriculumGraphCache());
        var parameters = new ParameterService(new FakeParameters());
        var path = new AcademicPathService(new FakeStudents(), graphService, parameters);
        return (new CurriculumAdminService(curriculum, graphService), new EnrollmentSimulatorService(path, new SimulationStore()), curriculum);
    }

    [Fact]
    public async Task R3_rejects_indirect_cycle_and_does_not_persist()
    {
        var (admin, _, curriculum) = Build();
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => admin.AddPrerequisiteAsync("COIDS0104", "COIDS1504"));
        Assert.Equal("R3", error.Rule);
        Assert.Contains("COIDS0104 → COIDS0604 → COIDS1104 → COIDS1504 → COIDS0104", error.Message);
        Assert.Equal(3, curriculum.Prerequisites.Count);
    }

    [Fact]
    public async Task R3_accepts_valid_prerequisite()
    {
        var (admin, _, curriculum) = Build();
        await admin.AddPrerequisiteAsync("COIDS1504", "COIDS0104");
        Assert.Equal(4, curriculum.Prerequisites.Count);
    }

    [Fact]
    public async Task R1_blocks_module_with_missing_prerequisites()
    {
        var (_, simulator, _) = Build();
        var result = await simulator.PushAsync("240001", "COIDS1104");
        Assert.False(result.IsValid);
        Assert.Contains("COIDS0604", result.Message);
        Assert.Empty(result.Steps);
    }

    [Fact]
    public async Task R1_allows_retake_and_undo()
    {
        var (_, simulator, _) = Build();
        var pushed = await simulator.PushAsync("240001", "COIDS0604");
        Assert.True(pushed.IsValid);
        Assert.Single(pushed.Steps);
        var undone = await simulator.UndoAsync("240001");
        Assert.Empty(undone.Steps);
    }
}
