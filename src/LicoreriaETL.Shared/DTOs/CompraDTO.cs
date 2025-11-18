namespace LicoreriaETL.Shared.DTOs;

public class CompraDTO
{
    public int Id { get; set; }
    public string Folio { get; set; } = string.Empty;
    public DateTime FechaCompra { get; set; }
    public int ProveedorId { get; set; }
    public int UsuarioId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Impuestos { get; set; }
    public decimal Total { get; set; }
    public int DetalleProductoId { get; set; }
    public string? ProductoCodigo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal DetalleSubtotal { get; set; }
}

