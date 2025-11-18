namespace LicoreriaETL.Shared.DTOs;

public class HechoCompraDTO
{
    public int FechaId { get; set; }
    public int ProductoId { get; set; }
    public int ProveedorId { get; set; }
    public int? CategoriaId { get; set; }
    public decimal TotalCompras { get; set; }
    public decimal CantidadComprada { get; set; }
    public int CantidadTransacciones { get; set; }
    public decimal? PromedioCompra { get; set; }
    public decimal ImpuestosTotal { get; set; }
}

