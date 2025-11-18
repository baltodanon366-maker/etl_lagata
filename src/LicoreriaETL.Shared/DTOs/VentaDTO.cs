namespace LicoreriaETL.Shared.DTOs;

public class VentaDTO
{
    public int Id { get; set; }
    public string Folio { get; set; } = string.Empty;
    public DateTime FechaVenta { get; set; }
    public int? ClienteId { get; set; }
    public int UsuarioId { get; set; }
    public int? EmpleadoId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Impuestos { get; set; }
    public decimal Descuento { get; set; }
    public decimal Total { get; set; }
    public string? MetodoPago { get; set; }
    public int DetalleProductoId { get; set; }
    public string? ProductoCodigo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal DetalleSubtotal { get; set; }
}

