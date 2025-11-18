using Dapper;
using LicoreriaETL.Core.Interfaces;
using LicoreriaETL.Shared.DTOs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;
using Microsoft.Data.SqlClient;

namespace LicoreriaETL.Infrastructure.Services;

public class ExtractService : IExtractService
{
    private readonly string _connectionString;
    private readonly ILogger<ExtractService> _logger;

    public ExtractService(IConfiguration configuration, ILogger<ExtractService> logger)
    {
        _connectionString = configuration.GetConnectionString("OperationalDB") 
            ?? throw new ArgumentNullException(nameof(configuration), "OperationalDB connection string is required");
        _logger = logger;
    }

    public async Task<IEnumerable<VentaDTO>> ExtractVentasAsync(DateTime fechaInicio, DateTime fechaFin)
    {
        using var connection = new SqlConnection(_connectionString);
        
        var query = @"
            SELECT 
                v.Id,
                v.Folio,
                v.FechaVenta,
                v.ClienteId,
                v.UsuarioId,
                v.EmpleadoId,
                v.Subtotal,
                v.Impuestos,
                v.Descuento,
                v.Total,
                v.MetodoPago,
                vd.DetalleProductoId,
                dp.Codigo AS ProductoCodigo,
                vd.Cantidad,
                vd.PrecioUnitario,
                vd.Subtotal AS DetalleSubtotal
            FROM Ventas v
            INNER JOIN VentasDetalle vd ON v.Id = vd.VentaId
            INNER JOIN DetalleProducto dp ON vd.DetalleProductoId = dp.Id
            WHERE v.FechaVenta BETWEEN @FechaInicio AND @FechaFin
            ORDER BY v.FechaVenta";

        var ventas = await connection.QueryAsync<VentaDTO>(query, new { fechaInicio, fechaFin });
        
        _logger.LogInformation("Extracted {Count} ventas from {FechaInicio} to {FechaFin}", 
            ventas.Count(), fechaInicio, fechaFin);
        
        return ventas;
    }

    public async Task<IEnumerable<CompraDTO>> ExtractComprasAsync(DateTime fechaInicio, DateTime fechaFin)
    {
        using var connection = new SqlConnection(_connectionString);
        
        var query = @"
            SELECT 
                c.Id,
                c.Folio,
                c.FechaCompra,
                c.ProveedorId,
                c.UsuarioId,
                c.Subtotal,
                c.Impuestos,
                c.Total,
                cd.DetalleProductoId,
                dp.Codigo AS ProductoCodigo,
                cd.Cantidad,
                cd.PrecioUnitario,
                cd.Subtotal AS DetalleSubtotal
            FROM Compras c
            INNER JOIN ComprasDetalle cd ON c.Id = cd.CompraId
            INNER JOIN DetalleProducto dp ON cd.DetalleProductoId = dp.Id
            WHERE c.FechaCompra BETWEEN @FechaInicio AND @FechaFin
            ORDER BY c.FechaCompra";

        var compras = await connection.QueryAsync<CompraDTO>(query, new { fechaInicio, fechaFin });
        
        _logger.LogInformation("Extracted {Count} compras from {FechaInicio} to {FechaFin}", 
            compras.Count(), fechaInicio, fechaFin);
        
        return compras;
    }

    public async Task<IEnumerable<DevolucionDTO>> ExtractDevolucionesAsync(DateTime fechaInicio, DateTime fechaFin)
    {
        using var connection = new SqlConnection(_connectionString);
        
        var query = @"
            SELECT 
                dv.Id,
                dv.Folio,
                dv.VentaId,
                dv.FechaDevolucion,
                dv.UsuarioId,
                dv.TotalDevolucion,
                dv.Motivo,
                dvd.DetalleProductoId,
                dvd.CantidadDevolver
            FROM DevolucionesVenta dv
            INNER JOIN DevolucionesVentaDetalle dvd ON dv.Id = dvd.DevolucionVentaId
            WHERE dv.FechaDevolucion BETWEEN @FechaInicio AND @FechaFin
            ORDER BY dv.FechaDevolucion";

        var devoluciones = await connection.QueryAsync<DevolucionDTO>(query, new { fechaInicio, fechaFin });
        
        _logger.LogInformation("Extracted {Count} devoluciones from {FechaInicio} to {FechaFin}", 
            devoluciones.Count(), fechaInicio, fechaFin);
        
        return devoluciones;
    }

    public async Task<IEnumerable<InventarioDTO>> ExtractInventarioAsync()
    {
        using var connection = new SqlConnection(_connectionString);
        
        var query = @"
            SELECT 
                dp.Id AS DetalleProductoId,
                dp.Codigo,
                dp.ProductoId,
                p.Nombre AS ProductoNombre,
                dp.CategoriaId,
                c.Nombre AS CategoriaNombre,
                dp.MarcaId,
                m.Nombre AS MarcaNombre,
                dp.ModeloId,
                mo.Nombre AS ModeloNombre,
                dp.Stock,
                dp.StockMinimo,
                dp.PrecioCompra,
                dp.PrecioVenta,
                dp.UnidadMedida
            FROM DetalleProducto dp
            INNER JOIN Productos p ON dp.ProductoId = p.Id
            INNER JOIN Categorias c ON dp.CategoriaId = c.Id
            INNER JOIN Marcas m ON dp.MarcaId = m.Id
            INNER JOIN Modelos mo ON dp.ModeloId = mo.Id
            WHERE dp.Activo = 1";

        var inventario = await connection.QueryAsync<InventarioDTO>(query);
        
        _logger.LogInformation("Extracted {Count} productos from inventario", inventario.Count());
        
        return inventario;
    }
}

