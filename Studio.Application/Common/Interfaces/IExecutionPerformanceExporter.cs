using Studio.Application.Features.Execution;

namespace Studio.Application.Common.Interfaces;

/// <summary>The xlsx file of the personnel performance report.</summary>
public interface IExecutionPerformanceExporter
{
    byte[] Export(IReadOnlyList<PerformanceRow> rows);
}
