namespace LicoreriaETL.Shared.DTOs;

public class DevolucionDTO
{
    public int Id { get; set; }
    public string Folio { get; set; } = string.Empty;
    public int VentaId { get; set; }
    public DateTime FechaDevolucion { get; set; }
    public int UsuarioId { get; set; }
    public decimal TotalDevolucion { get; set; }
    public string? Motivo { get; set; }
    public int DetalleProductoId { get; set; }
    public decimal CantidadDevolver { get; set; }
}

