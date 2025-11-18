using LicoreriaETL.Shared.DTOs;

namespace LicoreriaETL.Core.Interfaces;

public interface IDimensionService
{
    Task<int> GetOrCreateTiempoIdAsync(DateTime fecha);
    Task<int> GetOrCreateProductoIdAsync(string codigo, int detalleProductoId);
    Task<int?> GetOrCreateClienteIdAsync(int? clienteId);
    Task<int> GetOrCreateProveedorIdAsync(int proveedorId);
    Task<int?> GetOrCreateEmpleadoIdAsync(int? empleadoId);
    Task<int?> GetCategoriaIdAsync(int categoriaId);
}

