using LicoreriaETL.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace LicoreriaETL.Infrastructure.Services;

public class ETLService : IETLService
{
    private readonly IExtractService _extractService;
    private readonly ITransformService _transformService;
    private readonly ILoadService _loadService;
    private readonly ILogger<ETLService> _logger;

    public ETLService(
        IExtractService extractService,
        ITransformService transformService,
        ILoadService loadService,
        ILogger<ETLService> logger)
    {
        _extractService = extractService;
        _transformService = transformService;
        _loadService = loadService;
        _logger = logger;
    }

    public async Task ExecuteAsync(DateTime fechaInicio, DateTime fechaFin)
    {
        _logger.LogInformation("Starting ETL process from {FechaInicio} to {FechaFin}", fechaInicio, fechaFin);
        
        try
        {
            // Extract
            _logger.LogInformation("Step 1: Extract - Starting data extraction");
            var ventas = await _extractService.ExtractVentasAsync(fechaInicio, fechaFin);
            var compras = await _extractService.ExtractComprasAsync(fechaInicio, fechaFin);
            var devoluciones = await _extractService.ExtractDevolucionesAsync(fechaInicio, fechaFin);
            var inventario = await _extractService.ExtractInventarioAsync();
            _logger.LogInformation("Step 1: Extract - Completed. Ventas: {VentasCount}, Compras: {ComprasCount}, Devoluciones: {DevolucionesCount}, Inventario: {InventarioCount}",
                ventas.Count(), compras.Count(), devoluciones.Count(), inventario.Count());

            // Transform
            _logger.LogInformation("Step 2: Transform - Starting data transformation");
            var hechoVentas = await _transformService.TransformVentasAsync(ventas);
            var hechoCompras = await _transformService.TransformComprasAsync(compras);
            var hechoInventario = await _transformService.TransformInventarioAsync(inventario);
            _logger.LogInformation("Step 2: Transform - Completed. HechoVentas: {HechoVentasCount}, HechoCompras: {HechoComprasCount}, HechoInventario: {HechoInventarioCount}",
                hechoVentas.Count(), hechoCompras.Count(), hechoInventario.Count());

            // Load
            _logger.LogInformation("Step 3: Load - Starting data loading");
            await _loadService.LoadVentasAsync(hechoVentas);
            await _loadService.LoadComprasAsync(hechoCompras);
            await _loadService.LoadInventarioAsync(hechoInventario);
            _logger.LogInformation("Step 3: Load - Completed");

            _logger.LogInformation("ETL process completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during ETL process");
            throw;
        }
    }

    public async Task ExecuteFullAsync()
    {
        // Cargar todos los datos desde el inicio
        var fechaInicio = new DateTime(2020, 1, 1);
        var fechaFin = DateTime.UtcNow;
        
        _logger.LogInformation("Starting FULL ETL process from {FechaInicio} to {FechaFin}", fechaInicio, fechaFin);
        await ExecuteAsync(fechaInicio, fechaFin);
    }

    public async Task ExecuteIncrementalAsync()
    {
        // Cargar solo datos nuevos desde la última ejecución
        var fechaInicio = DateTime.UtcNow.AddDays(-1);
        var fechaFin = DateTime.UtcNow;
        
        _logger.LogInformation("Starting INCREMENTAL ETL process from {FechaInicio} to {FechaFin}", fechaInicio, fechaFin);
        await ExecuteAsync(fechaInicio, fechaFin);
    }
}

