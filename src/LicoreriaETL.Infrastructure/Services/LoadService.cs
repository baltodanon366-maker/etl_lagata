using Dapper;
using LicoreriaETL.Core.Interfaces;
using LicoreriaETL.Infrastructure.Configuration;
using LicoreriaETL.Shared.DTOs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;

namespace LicoreriaETL.Infrastructure.Services;

public class LoadService : ILoadService
{
    private readonly string _connectionString;
    private readonly ILogger<LoadService> _logger;
    private readonly int _batchSize;

    public LoadService(IConfiguration configuration, ILogger<LoadService> logger, ETLSettings settings)
    {
        _connectionString = configuration.GetConnectionString("DataWarehouseDB") 
            ?? throw new ArgumentNullException(nameof(configuration), "DataWarehouseDB connection string is required");
        _logger = logger;
        _batchSize = settings.BatchSize;
    }

    public async Task LoadVentasAsync(IEnumerable<HechoVentaDTO> hechoVentas)
    {
        if (!hechoVentas.Any())
        {
            _logger.LogInformation("No ventas to load");
            return;
        }

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var batches = hechoVentas.Chunk(_batchSize);
        int batchNumber = 0;

        foreach (var batch in batches)
        {
            batchNumber++;
            
            using var transaction = connection.BeginTransaction();
            try
            {
                foreach (var hechoVenta in batch)
                {
                    // SQL Server: UPSERT manual para manejar NULLs en ClienteId y EmpleadoId
                    var checkQuery = @"
                        SELECT Id FROM HechoVenta 
                        WHERE FechaId = @FechaId 
                          AND ProductoId = @ProductoId 
                          AND (ClienteId = @ClienteId OR (ClienteId IS NULL AND @ClienteId IS NULL))
                          AND (EmpleadoId = @EmpleadoId OR (EmpleadoId IS NULL AND @EmpleadoId IS NULL))";
                    
                    var existingId = await connection.QueryFirstOrDefaultAsync<int?>(checkQuery, hechoVenta, transaction);
                    
                    if (existingId.HasValue)
                    {
                        var updateQuery = @"
                            UPDATE HechoVenta
                            SET TotalVentas = TotalVentas + @TotalVentas,
                                CantidadVendida = CantidadVendida + @CantidadVendida,
                                CantidadTransacciones = CantidadTransacciones + @CantidadTransacciones,
                                PromedioTicket = @PromedioTicket,
                                DescuentoTotal = DescuentoTotal + @DescuentoTotal,
                                ImpuestosTotal = ImpuestosTotal + @ImpuestosTotal,
                                FechaProcesamiento = GETUTCDATE()
                            WHERE Id = @Id";
                        await connection.ExecuteAsync(updateQuery, new { Id = existingId.Value, hechoVenta.TotalVentas, hechoVenta.CantidadVendida, hechoVenta.CantidadTransacciones, hechoVenta.PromedioTicket, hechoVenta.DescuentoTotal, hechoVenta.ImpuestosTotal }, transaction);
                    }
                    else
                    {
                        var insertQuery = @"
                            INSERT INTO HechoVenta (FechaId, ProductoId, ClienteId, EmpleadoId, CategoriaId, TotalVentas, CantidadVendida, CantidadTransacciones, PromedioTicket, DescuentoTotal, ImpuestosTotal, FechaProcesamiento)
                            VALUES (@FechaId, @ProductoId, @ClienteId, @EmpleadoId, @CategoriaId, @TotalVentas, @CantidadVendida, @CantidadTransacciones, @PromedioTicket, @DescuentoTotal, @ImpuestosTotal, GETUTCDATE())";
                        await connection.ExecuteAsync(insertQuery, hechoVenta, transaction);
                    }
                }
                
                transaction.Commit();
                _logger.LogInformation("Loaded batch {BatchNumber} with {Count} HechoVenta records", batchNumber, batch.Length);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error loading batch {BatchNumber} of HechoVenta", batchNumber);
                throw;
            }
        }

        _logger.LogInformation("Successfully loaded {TotalCount} HechoVenta records", hechoVentas.Count());
    }

    public async Task LoadComprasAsync(IEnumerable<HechoCompraDTO> hechoCompras)
    {
        if (!hechoCompras.Any())
        {
            _logger.LogInformation("No compras to load");
            return;
        }

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var batches = hechoCompras.Chunk(_batchSize);
        int batchNumber = 0;

        foreach (var batch in batches)
        {
            batchNumber++;
            
            using var transaction = connection.BeginTransaction();
            try
            {
                foreach (var hechoCompra in batch)
                {
                    // SQL Server: UPSERT manual para HechoCompra
                    var checkQuery = @"
                        SELECT Id FROM HechoCompra 
                        WHERE FechaId = @FechaId 
                          AND ProductoId = @ProductoId
                          AND ProveedorId = @ProveedorId";
                    
                    var existingId = await connection.QueryFirstOrDefaultAsync<int?>(checkQuery, hechoCompra, transaction);
                    
                    if (existingId.HasValue)
                    {
                        var updateQuery = @"
                            UPDATE HechoCompra
                            SET TotalCompras = TotalCompras + @TotalCompras,
                                CantidadComprada = CantidadComprada + @CantidadComprada,
                                CantidadTransacciones = CantidadTransacciones + @CantidadTransacciones,
                                PromedioCompra = @PromedioCompra,
                                ImpuestosTotal = ImpuestosTotal + @ImpuestosTotal,
                                FechaProcesamiento = GETUTCDATE()
                            WHERE Id = @Id";
                        await connection.ExecuteAsync(updateQuery, new { Id = existingId.Value, hechoCompra.TotalCompras, hechoCompra.CantidadComprada, hechoCompra.CantidadTransacciones, hechoCompra.PromedioCompra, hechoCompra.ImpuestosTotal }, transaction);
                    }
                    else
                    {
                        var insertQuery = @"
                            INSERT INTO HechoCompra (FechaId, ProductoId, ProveedorId, CategoriaId, TotalCompras, CantidadComprada, CantidadTransacciones, PromedioCompra, ImpuestosTotal, FechaProcesamiento)
                            VALUES (@FechaId, @ProductoId, @ProveedorId, @CategoriaId, @TotalCompras, @CantidadComprada, @CantidadTransacciones, @PromedioCompra, @ImpuestosTotal, GETUTCDATE())";
                        await connection.ExecuteAsync(insertQuery, hechoCompra, transaction);
                    }
                }
                
                transaction.Commit();
                _logger.LogInformation("Loaded batch {BatchNumber} with {Count} HechoCompra records", batchNumber, batch.Length);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error loading batch {BatchNumber} of HechoCompra", batchNumber);
                throw;
            }
        }

        _logger.LogInformation("Successfully loaded {TotalCount} HechoCompra records", hechoCompras.Count());
    }

    public async Task LoadInventarioAsync(IEnumerable<HechoInventarioDTO> hechoInventario)
    {
        if (!hechoInventario.Any())
        {
            _logger.LogInformation("No inventario to load");
            return;
        }

        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        var batches = hechoInventario.Chunk(_batchSize);
        int batchNumber = 0;

        foreach (var batch in batches)
        {
            batchNumber++;
            
            using var transaction = connection.BeginTransaction();
            try
            {
                foreach (var hecho in batch)
                {
                    // SQL Server: UPSERT manual para HechoInventario
                    var checkQuery = @"
                        SELECT Id FROM HechoInventario 
                        WHERE FechaId = @FechaId 
                          AND ProductoId = @ProductoId";
                    
                    var existingId = await connection.QueryFirstOrDefaultAsync<int?>(checkQuery, hecho, transaction);
                    
                    if (existingId.HasValue)
                    {
                        var updateQuery = @"
                            UPDATE HechoInventario
                            SET StockActual = @StockActual,
                                StockMinimo = @StockMinimo,
                                ValorInventario = @ValorInventario,
                                ProductosConStockBajo = @ProductosConStockBajo,
                                FechaProcesamiento = GETUTCDATE()
                            WHERE Id = @Id";
                        await connection.ExecuteAsync(updateQuery, new { Id = existingId.Value, hecho.StockActual, hecho.StockMinimo, hecho.ValorInventario, hecho.ProductosConStockBajo }, transaction);
                    }
                    else
                    {
                        var insertQuery = @"
                            INSERT INTO HechoInventario (FechaId, ProductoId, CategoriaId, StockActual, StockMinimo, ValorInventario, ProductosConStockBajo, FechaProcesamiento)
                            VALUES (@FechaId, @ProductoId, @CategoriaId, @StockActual, @StockMinimo, @ValorInventario, @ProductosConStockBajo, GETUTCDATE())";
                        await connection.ExecuteAsync(insertQuery, hecho, transaction);
                    }
                }
                
                transaction.Commit();
                _logger.LogInformation("Loaded batch {BatchNumber} with {Count} HechoInventario records", batchNumber, batch.Length);
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error loading batch {BatchNumber} of HechoInventario", batchNumber);
                throw;
            }
        }

        _logger.LogInformation("Successfully loaded {TotalCount} HechoInventario records", hechoInventario.Count());
    }

    public async Task LoadDimensionesAsync()
    {
        // Este método se encargará de cargar/actualizar las dimensiones
        // Por ahora está vacío, pero se puede implementar para sincronizar dimensiones
        _logger.LogInformation("LoadDimensionesAsync called - not implemented yet");
        await Task.CompletedTask;
    }
}

