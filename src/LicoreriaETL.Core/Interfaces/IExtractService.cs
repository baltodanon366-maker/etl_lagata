using LicoreriaETL.Shared.DTOs;

namespace LicoreriaETL.Core.Interfaces;

public interface IExtractService
{
    Task<IEnumerable<VentaDTO>> ExtractVentasAsync(DateTime fechaInicio, DateTime fechaFin);
    Task<IEnumerable<CompraDTO>> ExtractComprasAsync(DateTime fechaInicio, DateTime fechaFin);
    Task<IEnumerable<DevolucionDTO>> ExtractDevolucionesAsync(DateTime fechaInicio, DateTime fechaFin);
    Task<IEnumerable<InventarioDTO>> ExtractInventarioAsync();
}

