namespace LicoreriaETL.Shared.DTOs;

public class HechoInventarioDTO
{
    public int FechaId { get; set; }
    public int ProductoId { get; set; }
    public int? CategoriaId { get; set; }
    public int StockActual { get; set; }
    public int StockMinimo { get; set; }
    public decimal ValorInventario { get; set; }
    public int ProductosConStockBajo { get; set; }
}

