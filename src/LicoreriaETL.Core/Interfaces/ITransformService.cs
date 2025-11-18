using LicoreriaETL.Shared.DTOs;

namespace LicoreriaETL.Core.Interfaces;

public interface ITransformService
{
    Task<IEnumerable<HechoVentaDTO>> TransformVentasAsync(IEnumerable<VentaDTO> ventas);
    Task<IEnumerable<HechoCompraDTO>> TransformComprasAsync(IEnumerable<CompraDTO> compras);
    Task<IEnumerable<HechoInventarioDTO>> TransformInventarioAsync(IEnumerable<InventarioDTO> inventario);
}

