namespace LicoreriaETL.Shared.DTOs;

public class DimensionDTO
{
    public class TiempoDTO
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public int Anio { get; set; }
        public int Trimestre { get; set; }
        public int Mes { get; set; }
        public int Semana { get; set; }
        public int Dia { get; set; }
        public int DiaSemana { get; set; }
        public string NombreMes { get; set; } = string.Empty;
        public string NombreDiaSemana { get; set; } = string.Empty;
        public bool EsFinDeSemana { get; set; }
        public bool EsFestivo { get; set; }
    }

    public class ProductoDTO
    {
        public int Id { get; set; }
        public string ProductoCodigo { get; set; } = string.Empty;
        public string ProductoNombre { get; set; } = string.Empty;
        public int? CategoriaId { get; set; }
        public int? MarcaId { get; set; }
        public int? ModeloId { get; set; }
        public decimal? PrecioCompraPromedio { get; set; }
        public decimal? PrecioVentaPromedio { get; set; }
        public string? UnidadMedida { get; set; }
        public bool Activo { get; set; }
    }

    public class ClienteDTO
    {
        public int Id { get; set; }
        public string ClienteCodigo { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public string? RFC { get; set; }
        public string? TipoCliente { get; set; }
        public bool Activo { get; set; }
    }

    public class ProveedorDTO
    {
        public int Id { get; set; }
        public string ProveedorCodigo { get; set; } = string.Empty;
        public string ProveedorNombre { get; set; } = string.Empty;
        public string? RFC { get; set; }
        public bool Activo { get; set; }
    }

    public class EmpleadoDTO
    {
        public int Id { get; set; }
        public string EmpleadoCodigo { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string? Departamento { get; set; }
        public string? Puesto { get; set; }
        public bool Activo { get; set; }
    }

    public class CategoriaDTO
    {
        public int Id { get; set; }
        public string CategoriaNombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
    }

    public class MarcaDTO
    {
        public int Id { get; set; }
        public string MarcaNombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
    }

    public class ModeloDTO
    {
        public int Id { get; set; }
        public string ModeloNombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool Activo { get; set; }
    }
}

