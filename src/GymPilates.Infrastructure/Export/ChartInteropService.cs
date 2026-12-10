using GymPilates.Application.Abstractions.Services;
using Microsoft.JSInterop;

namespace GymPilates.Infrastructure.Export;

public sealed class ChartInteropService(IJSRuntime jsRuntime) : IChartInteropService
{
    public async Task RenderDoughnutAsync(string canvasId, string[] labels, double[] values, string[] colors) =>
        await jsRuntime.InvokeVoidAsync("gymCharts.renderDoughnut", canvasId, labels, values, colors);

    public async Task RenderBarAsync(string canvasId, string[] labels, double[] values, string datasetLabel, string colorHex) =>
        await jsRuntime.InvokeVoidAsync("gymCharts.renderBar", canvasId, labels, values, datasetLabel, colorHex);

    public async Task RenderLineAsync(string canvasId, string[] labels, double[] values, string datasetLabel, string colorHex) =>
        await jsRuntime.InvokeVoidAsync("gymCharts.renderLine", canvasId, labels, values, datasetLabel, colorHex);

    public async Task<string?> CaptureChartImageAsync(string canvasId) =>
        await jsRuntime.InvokeAsync<string?>("gymCharts.captureImage", canvasId);

    public async Task DestroyChartAsync(string canvasId) =>
        await jsRuntime.InvokeVoidAsync("gymCharts.destroy", canvasId);
}
