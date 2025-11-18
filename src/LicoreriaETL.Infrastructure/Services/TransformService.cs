using LicoreriaETL.Core.Interfaces;
using LicoreriaETL.Shared.DTOs;
using Microsoft.Extensions.Logging;

namespace LicoreriaETL.Infrastructure.Services;

public class TransformService : ITransformService
{
    private readonly IDimensionService _dimensionService;
    private readonly ILogger<TransformService> _logger;

    public TransformService(IDimensionService dimensionService, ILogger<TransformService> logger)
    {
        _dimensionService = dimensionService;
        _logger = logger;
    }

    public async Task<IEnumerable<HechoVentaDTO>> TransformVentasAsync(IEnumerable<VentaDTO> ventas)
    {
        var hechoVentas = new List<HechoVentaDTO>();

        // Agrupar ventas por fecha, producto, cliente, empleado
        var grouped = ventas.GroupBy(v => new
        {
            Fecha = v.FechaVenta.Date,
            ProductoId = v.DetalleProductoId,
            ClienteId = v.ClienteId,
            EmpleadoId = v.EmpleadoId
        });

        foreach (var group in grouped)
        {
            var tiempoId = await _dimensionService.GetOrCreateTiempoIdAsync(group.Key.Fecha);
            var primeraVenta = group.First();
            var productoId = await _dimensionService.GetOrCreateProductoIdAsync(
                primeraVenta.ProductoCodigo ?? string.Empty, 
                group.Key.ProductoId);
            var clienteId = await _dimensionService.GetOrCreateClienteIdAsync(group.Key.ClienteId);
            var empleadoId = await _dimensionService.GetOrCreateEmpleadoIdAsync(group.Key.EmpleadoId);
            
            // Obtener categoría del primer producto (asumiendo que todos los productos del grupo tienen la misma categoría)
            var categoriaId = await _dimensionService.GetCategoriaIdAsync(primeraVenta.DetalleProductoId);

            var hechoVenta = new HechoVentaDTO
            {
                FechaId = tiempoId,
                ProductoId = productoId,
                ClienteId = clienteId,
                EmpleadoId = empleadoId,
                CategoriaId = categoriaId,
                TotalVentas = group.Sum(v => v.Total),
                CantidadVendida = group.Sum(v => v.Cantidad),
                CantidadTransacciones = group.Select(v => v.Id).Distinct().Count(),
                PromedioTicket = group.GroupBy(v => v.Id).Average(g => g.Sum(v => v.Total)),
                DescuentoTotal = group.Sum(v => v.Descuento),
                ImpuestosTotal = group.Sum(v => v.Impuestos)
            };

            hechoVentas.Add(hechoVenta);
        }

        _logger.LogInformation("Transformed {Count} ventas to {HechoCount} HechoVenta records", 
            ventas.Count(), hechoVentas.Count());

        return hechoVentas;
    }

    public async Task<IEnumerable<HechoCompraDTO>> TransformComprasAsync(IEnumerable<CompraDTO> compras)
    {
        var hechoCompras = new List<HechoCompraDTO>();

        var grouped = compras.GroupBy(c => new
        {
            Fecha = c.FechaCompra.Date,
            ProductoId = c.DetalleProductoId,
            ProveedorId = c.ProveedorId
        });

        foreach (var group in grouped)
        {
            var tiempoId = await _dimensionService.GetOrCreateTiempoIdAsync(group.Key.Fecha);
            var primeraCompra = group.First();
            var productoId = await _dimensionService.GetOrCreateProductoIdAsync(
                primeraCompra.ProductoCodigo ?? string.Empty, 
                group.Key.ProductoId);
            var proveedorId = await _dimensionService.GetOrCreateProveedorIdAsync(group.Key.ProveedorId);
            
            var categoriaId = await _dimensionService.GetCategoriaIdAsync(primeraCompra.DetalleProductoId);

            var hechoCompra = new HechoCompraDTO
            {
                FechaId = tiempoId,
                ProductoId = productoId,
                ProveedorId = proveedorId,
                CategoriaId = categoriaId,
                TotalCompras = group.Sum(c => c.Total),
                CantidadComprada = group.Sum(c => c.Cantidad),
                CantidadTransacciones = group.Select(c => c.Id).Distinct().Count(),
                PromedioCompra = group.GroupBy(c => c.Id).Average(g => g.Sum(c => c.Total)),
                ImpuestosTotal = group.Sum(c => c.Impuestos)
            };

            hechoCompras.Add(hechoCompra);
        }

        _logger.LogInformation("Transformed {Count} compras to {HechoCount} HechoCompra records", 
            compras.Count(), hechoCompras.Count());

        return hechoCompras;
    }

    public async Task<IEnumerable<HechoInventarioDTO>> TransformInventarioAsync(IEnumerable<InventarioDTO> inventario)
    {
        var hechoInventario = new List<HechoInventarioDTO>();
        var fechaActual = DateTime.UtcNow.Date;
        var tiempoId = await _dimensionService.GetOrCreateTiempoIdAsync(fechaActual);

        foreach (var item in inventario)
        {
            var productoId = await _dimensionService.GetOrCreateProductoIdAsync(item.Codigo, item.DetalleProductoId);
            var categoriaId = await _dimensionService.GetCategoriaIdAsync(item.CategoriaId);

            var hecho = new HechoInventarioDTO
            {
                FechaId = tiempoId,
                ProductoId = productoId,
                CategoriaId = categoriaId,
                StockActual = item.Stock,
                StockMinimo = item.StockMinimo,
                ValorInventario = item.Stock * item.PrecioCompra,
                ProductosConStockBajo = item.Stock < item.StockMinimo ? 1 : 0
            };

            hechoInventario.Add(hecho);
        }

        _logger.LogInformation("Transformed {Count} productos to HechoInventario records", hechoInventario.Count());

        return hechoInventario;
    }
}

