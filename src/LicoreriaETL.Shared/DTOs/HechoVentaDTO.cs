namespace LicoreriaETL.Shared.DTOs;

public class HechoVentaDTO
{
    public int FechaId { get; set; }
    public int ProductoId { get; set; }
    public int? ClienteId { get; set; }
    public int? EmpleadoId { get; set; }
    public int? CategoriaId { get; set; }
    public decimal TotalVentas { get; set; }
    public decimal CantidadVendida { get; set; }
    public int CantidadTransacciones { get; set; }
    public decimal? PromedioTicket { get; set; }
    public decimal DescuentoTotal { get; set; }
    public decimal ImpuestosTotal { get; set; }
}

