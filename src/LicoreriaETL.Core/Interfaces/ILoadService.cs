using LicoreriaETL.Shared.DTOs;

namespace LicoreriaETL.Core.Interfaces;

public interface ILoadService
{
    Task LoadVentasAsync(IEnumerable<HechoVentaDTO> hechoVentas);
    Task LoadComprasAsync(IEnumerable<HechoCompraDTO> hechoCompras);
    Task LoadInventarioAsync(IEnumerable<HechoInventarioDTO> hechoInventario);
    Task LoadDimensionesAsync();
}

