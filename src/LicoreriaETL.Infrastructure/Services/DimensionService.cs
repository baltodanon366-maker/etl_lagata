using Dapper;
using LicoreriaETL.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;

namespace LicoreriaETL.Infrastructure.Services;

public class DimensionService : IDimensionService
{
    private readonly string _dwConnectionString;
    private readonly string _operationalConnectionString;
    private readonly ILogger<DimensionService> _logger;

    public DimensionService(IConfiguration configuration, ILogger<DimensionService> logger)
    {
        _dwConnectionString = configuration.GetConnectionString("DataWarehouseDB") 
            ?? throw new ArgumentNullException(nameof(configuration), "DataWarehouseDB connection string is required");
        _operationalConnectionString = configuration.GetConnectionString("OperationalDB") 
            ?? throw new ArgumentNullException(nameof(configuration), "OperationalDB connection string is required");
        _logger = logger;
    }

    public async Task<int> GetOrCreateTiempoIdAsync(DateTime fecha)
    {
        using var connection = new SqlConnection(_dwConnectionString);
        
        // Buscar si existe
        var query = "SELECT Id FROM DimTiempo WHERE Fecha = @Fecha";
        var tiempoId = await connection.QueryFirstOrDefaultAsync<int?>(query, new { Fecha = fecha.Date });
        
        if (tiempoId.HasValue)
        {
            return tiempoId.Value;
        }
        
        // Crear nuevo registro de tiempo
        var insertQuery = @"
            INSERT INTO DimTiempo (
                Fecha, Anio, Trimestre, Mes, Semana, Dia, DiaSemana,
                NombreMes, NombreDiaSemana, EsFinDeSemana, EsFestivo
            )
            VALUES (
                @Fecha, @Anio, @Trimestre, @Mes, @Semana, @Dia, @DiaSemana,
                @NombreMes, @NombreDiaSemana, @EsFinDeSemana, @EsFestivo
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newTiempoId = await connection.QuerySingleAsync<int>(insertQuery, new
        {
            Fecha = fecha.Date,
            Anio = fecha.Year,
            Trimestre = (fecha.Month - 1) / 3 + 1,
            Mes = fecha.Month,
            Semana = GetWeekOfYear(fecha),
            Dia = fecha.Day,
            DiaSemana = (int)fecha.DayOfWeek == 0 ? 7 : (int)fecha.DayOfWeek, // Domingo = 7
            NombreMes = fecha.ToString("MMMM"),
            NombreDiaSemana = fecha.ToString("dddd"),
            EsFinDeSemana = fecha.DayOfWeek == DayOfWeek.Saturday || fecha.DayOfWeek == DayOfWeek.Sunday,
            EsFestivo = false // SQL Server acepta booleanos en C#, pero en la BD se guarda como bit (0/1)
        });
        
        _logger.LogInformation("Created new DimTiempo record for {Fecha} with Id {Id}", fecha, newTiempoId);
        return newTiempoId;
    }

    public async Task<int> GetOrCreateProductoIdAsync(string codigo, int detalleProductoId)
    {
        using var dwConnection = new SqlConnection(_dwConnectionString);
        
        // Buscar por código en DimProducto (activo)
        var query = "SELECT Id FROM DimProducto WHERE ProductoCodigo = @Codigo AND (FechaFin IS NULL OR FechaFin > GETUTCDATE())";
        var productoId = await dwConnection.QueryFirstOrDefaultAsync<int?>(query, new { Codigo = codigo });
        
        if (productoId.HasValue)
        {
            return productoId.Value;
        }
        
        // Si no existe, obtener información del producto desde la BD operacional
        using var opConnection = new SqlConnection(_operationalConnectionString);
        
        var productoQuery = @"
            SELECT 
                dp.Codigo,
                p.Nombre AS ProductoNombre,
                dp.CategoriaId,
                dp.MarcaId,
                dp.ModeloId,
                dp.PrecioCompra,
                dp.PrecioVenta,
                dp.UnidadMedida
            FROM DetalleProducto dp
            INNER JOIN Productos p ON dp.ProductoId = p.Id
            WHERE dp.Id = @DetalleProductoId";
        
        var productoData = await opConnection.QueryFirstOrDefaultAsync<(string Codigo, string ProductoNombre, int CategoriaId, int MarcaId, int ModeloId, decimal PrecioCompra, decimal PrecioVenta, string? UnidadMedida)>(productoQuery, new { DetalleProductoId = detalleProductoId });
        
        if (productoData.Codigo == null || string.IsNullOrEmpty(productoData.Codigo))
        {
            _logger.LogWarning("Producto with DetalleProductoId {DetalleProductoId} not found in operational DB", detalleProductoId);
            return 0;
        }
        
        // Obtener o crear dimensiones relacionadas
        var categoriaId = await GetOrCreateCategoriaIdAsync(productoData.CategoriaId);
        var marcaId = await GetOrCreateMarcaIdAsync(productoData.MarcaId);
        var modeloId = await GetOrCreateModeloIdAsync(productoData.ModeloId);
        
        // Crear DimProducto
        var insertQuery = @"
            INSERT INTO DimProducto (
                ProductoCodigo, ProductoNombre, CategoriaId, MarcaId, ModeloId,
                PrecioCompraPromedio, PrecioVentaPromedio, UnidadMedida, Activo, FechaInicio
            )
            VALUES (
                @Codigo, @ProductoNombre, @CategoriaId, @MarcaId, @ModeloId,
                @PrecioCompra, @PrecioVenta, @UnidadMedida, 1, GETUTCDATE()
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newProductoId = await dwConnection.QuerySingleAsync<int>(insertQuery, new
        {
            Codigo = productoData.Codigo,
            ProductoNombre = productoData.ProductoNombre,
            CategoriaId = categoriaId,
            MarcaId = marcaId,
            ModeloId = modeloId,
            PrecioCompra = productoData.PrecioCompra,
            PrecioVenta = productoData.PrecioVenta,
            UnidadMedida = productoData.UnidadMedida
        });
        
        _logger.LogInformation("Created new DimProducto record with Codigo {Codigo} and Id {Id}", productoData.Codigo, newProductoId);
        return newProductoId;
    }

    public async Task<int?> GetOrCreateClienteIdAsync(int? clienteId)
    {
        if (!clienteId.HasValue)
            return null;

        using var dwConnection = new SqlConnection(_dwConnectionString);
        
        // Buscar en DimCliente usando el código del cliente (necesitamos obtenerlo de la BD operacional)
        var query = "SELECT Id FROM DimCliente WHERE ClienteCodigo = @ClienteCodigo";
        
        // Primero obtener el código del cliente desde la BD operacional
        using var opConnection = new SqlConnection(_operationalConnectionString);
        var clienteQuery = "SELECT CodigoCliente, NombreCompleto, RFC FROM Clientes WHERE Id = @ClienteId";
        var clienteData = await opConnection.QueryFirstOrDefaultAsync<(string CodigoCliente, string NombreCompleto, string? RFC)>(clienteQuery, new { ClienteId = clienteId });
        
        if (clienteData.CodigoCliente == null)
        {
            _logger.LogWarning("Cliente with Id {ClienteId} not found in operational DB", clienteId);
            return null;
        }
        
        var dimClienteId = await dwConnection.QueryFirstOrDefaultAsync<int?>(query, new { ClienteCodigo = clienteData.CodigoCliente });
        
        if (dimClienteId.HasValue)
        {
            return dimClienteId.Value;
        }
        
        // Crear nuevo cliente en DimCliente
        var insertQuery = @"
            INSERT INTO DimCliente (ClienteCodigo, ClienteNombre, RFC, TipoCliente, Activo)
            VALUES (@ClienteCodigo, @ClienteNombre, @RFC, @TipoCliente, 1);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newClienteId = await dwConnection.QuerySingleAsync<int>(insertQuery, new
        {
            ClienteCodigo = clienteData.CodigoCliente,
            ClienteNombre = clienteData.NombreCompleto,
            RFC = clienteData.RFC,
            TipoCliente = (string?)null // Se puede determinar basado en lógica de negocio
        });
        
        _logger.LogInformation("Created new DimCliente record with Codigo {Codigo} and Id {Id}", clienteData.CodigoCliente, newClienteId);
        return newClienteId;
    }

    public async Task<int> GetOrCreateProveedorIdAsync(int proveedorId)
    {
        using var dwConnection = new SqlConnection(_dwConnectionString);
        
        // Primero obtener el código del proveedor desde la BD operacional
        using var opConnection = new SqlConnection(_operationalConnectionString);
        var proveedorQuery = "SELECT CodigoProveedor, Nombre, RFC FROM Proveedores WHERE Id = @ProveedorId";
        var proveedorData = await opConnection.QueryFirstOrDefaultAsync<(string CodigoProveedor, string Nombre, string? RFC)>(proveedorQuery, new { ProveedorId = proveedorId });
        
        if (proveedorData.CodigoProveedor == null)
        {
            _logger.LogWarning("Proveedor with Id {ProveedorId} not found in operational DB", proveedorId);
            return 0;
        }
        
        var query = "SELECT Id FROM DimProveedor WHERE ProveedorCodigo = @ProveedorCodigo";
        var dimProveedorId = await dwConnection.QueryFirstOrDefaultAsync<int?>(query, new { ProveedorCodigo = proveedorData.CodigoProveedor });
        
        if (dimProveedorId.HasValue)
        {
            return dimProveedorId.Value;
        }
        
        // Crear nuevo proveedor en DimProveedor
        var insertQuery = @"
            INSERT INTO DimProveedor (ProveedorCodigo, ProveedorNombre, RFC, Activo)
            VALUES (@ProveedorCodigo, @ProveedorNombre, @RFC, 1);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newProveedorId = await dwConnection.QuerySingleAsync<int>(insertQuery, new
        {
            ProveedorCodigo = proveedorData.CodigoProveedor,
            ProveedorNombre = proveedorData.Nombre,
            RFC = proveedorData.RFC
        });
        
        _logger.LogInformation("Created new DimProveedor record with Codigo {Codigo} and Id {Id}", proveedorData.CodigoProveedor, newProveedorId);
        return newProveedorId;
    }

    public async Task<int?> GetOrCreateEmpleadoIdAsync(int? empleadoId)
    {
        if (!empleadoId.HasValue)
            return null;

        using var dwConnection = new SqlConnection(_dwConnectionString);
        
        // Primero obtener el código del empleado desde la BD operacional
        using var opConnection = new SqlConnection(_operationalConnectionString);
        var empleadoQuery = "SELECT CodigoEmpleado, NombreCompleto, Departamento, Puesto FROM Empleados WHERE Id = @EmpleadoId";
        var empleadoData = await opConnection.QueryFirstOrDefaultAsync<(string CodigoEmpleado, string NombreCompleto, string? Departamento, string? Puesto)>(empleadoQuery, new { EmpleadoId = empleadoId });
        
        if (empleadoData.CodigoEmpleado == null)
        {
            _logger.LogWarning("Empleado with Id {EmpleadoId} not found in operational DB", empleadoId);
            return null;
        }
        
        var query = "SELECT Id FROM DimEmpleado WHERE EmpleadoCodigo = @EmpleadoCodigo";
        var dimEmpleadoId = await dwConnection.QueryFirstOrDefaultAsync<int?>(query, new { EmpleadoCodigo = empleadoData.CodigoEmpleado });
        
        if (dimEmpleadoId.HasValue)
        {
            return dimEmpleadoId.Value;
        }
        
        // Crear nuevo empleado en DimEmpleado
        var insertQuery = @"
            INSERT INTO DimEmpleado (EmpleadoCodigo, EmpleadoNombre, Departamento, Puesto, Activo)
            VALUES (@EmpleadoCodigo, @EmpleadoNombre, @Departamento, @Puesto, 1);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newEmpleadoId = await dwConnection.QuerySingleAsync<int>(insertQuery, new
        {
            EmpleadoCodigo = empleadoData.CodigoEmpleado,
            EmpleadoNombre = empleadoData.NombreCompleto,
            Departamento = empleadoData.Departamento,
            Puesto = empleadoData.Puesto
        });
        
        _logger.LogInformation("Created new DimEmpleado record with Codigo {Codigo} and Id {Id}", empleadoData.CodigoEmpleado, newEmpleadoId);
        return newEmpleadoId;
    }

    public async Task<int?> GetCategoriaIdAsync(int categoriaId)
    {
        return await GetOrCreateCategoriaIdAsync(categoriaId);
    }

    private async Task<int?> GetOrCreateCategoriaIdAsync(int categoriaId)
    {
        using var dwConnection = new SqlConnection(_dwConnectionString);
        
        // Primero obtener el nombre de la categoría desde la BD operacional
        using var opConnection = new SqlConnection(_operationalConnectionString);
        var categoriaQuery = "SELECT Nombre, Descripcion FROM Categorias WHERE Id = @CategoriaId";
        var categoriaData = await opConnection.QueryFirstOrDefaultAsync<(string Nombre, string? Descripcion)>(categoriaQuery, new { CategoriaId = categoriaId });
        
        if (categoriaData.Nombre == null)
        {
            _logger.LogWarning("Categoria with Id {CategoriaId} not found in operational DB", categoriaId);
            return null;
        }
        
        var query = "SELECT Id FROM DimCategoria WHERE CategoriaNombre = @CategoriaNombre";
        var dimCategoriaId = await dwConnection.QueryFirstOrDefaultAsync<int?>(query, new { CategoriaNombre = categoriaData.Nombre });
        
        if (dimCategoriaId.HasValue)
        {
            return dimCategoriaId.Value;
        }
        
        // Crear nueva categoría en DimCategoria
        var insertQuery = @"
            INSERT INTO DimCategoria (CategoriaNombre, Descripcion, Activo)
            VALUES (@CategoriaNombre, @Descripcion, 1);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newCategoriaId = await dwConnection.QuerySingleAsync<int>(insertQuery, new
        {
            CategoriaNombre = categoriaData.Nombre,
            Descripcion = categoriaData.Descripcion
        });
        
        _logger.LogInformation("Created new DimCategoria record with Nombre {Nombre} and Id {Id}", categoriaData.Nombre, newCategoriaId);
        return newCategoriaId;
    }

    private async Task<int?> GetOrCreateMarcaIdAsync(int marcaId)
    {
        using var dwConnection = new SqlConnection(_dwConnectionString);
        
        // Primero obtener el nombre de la marca desde la BD operacional
        using var opConnection = new SqlConnection(_operationalConnectionString);
        var marcaQuery = "SELECT Nombre, Descripcion FROM Marcas WHERE Id = @MarcaId";
        var marcaData = await opConnection.QueryFirstOrDefaultAsync<(string Nombre, string? Descripcion)>(marcaQuery, new { MarcaId = marcaId });
        
        if (marcaData.Nombre == null)
        {
            _logger.LogWarning("Marca with Id {MarcaId} not found in operational DB", marcaId);
            return null;
        }
        
        var query = "SELECT Id FROM DimMarca WHERE MarcaNombre = @MarcaNombre";
        var dimMarcaId = await dwConnection.QueryFirstOrDefaultAsync<int?>(query, new { MarcaNombre = marcaData.Nombre });
        
        if (dimMarcaId.HasValue)
        {
            return dimMarcaId.Value;
        }
        
        // Crear nueva marca en DimMarca
        var insertQuery = @"
            INSERT INTO DimMarca (MarcaNombre, Descripcion, Activo)
            VALUES (@MarcaNombre, @Descripcion, 1);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newMarcaId = await dwConnection.QuerySingleAsync<int>(insertQuery, new
        {
            MarcaNombre = marcaData.Nombre,
            Descripcion = marcaData.Descripcion
        });
        
        _logger.LogInformation("Created new DimMarca record with Nombre {Nombre} and Id {Id}", marcaData.Nombre, newMarcaId);
        return newMarcaId;
    }

    private async Task<int?> GetOrCreateModeloIdAsync(int modeloId)
    {
        using var dwConnection = new SqlConnection(_dwConnectionString);
        
        // Primero obtener el nombre del modelo desde la BD operacional
        using var opConnection = new SqlConnection(_operationalConnectionString);
        var modeloQuery = "SELECT Nombre, Descripcion FROM Modelos WHERE Id = @ModeloId";
        var modeloData = await opConnection.QueryFirstOrDefaultAsync<(string Nombre, string? Descripcion)>(modeloQuery, new { ModeloId = modeloId });
        
        if (modeloData.Nombre == null)
        {
            _logger.LogWarning("Modelo with Id {ModeloId} not found in operational DB", modeloId);
            return null;
        }
        
        var query = "SELECT Id FROM DimModelo WHERE ModeloNombre = @ModeloNombre";
        var dimModeloId = await dwConnection.QueryFirstOrDefaultAsync<int?>(query, new { ModeloNombre = modeloData.Nombre });
        
        if (dimModeloId.HasValue)
        {
            return dimModeloId.Value;
        }
        
        // Crear nuevo modelo en DimModelo
        var insertQuery = @"
            INSERT INTO DimModelo (ModeloNombre, Descripcion, Activo)
            VALUES (@ModeloNombre, @Descripcion, 1);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";
        
        var newModeloId = await dwConnection.QuerySingleAsync<int>(insertQuery, new
        {
            ModeloNombre = modeloData.Nombre,
            Descripcion = modeloData.Descripcion
        });
        
        _logger.LogInformation("Created new DimModelo record with Nombre {Nombre} and Id {Id}", modeloData.Nombre, newModeloId);
        return newModeloId;
    }

    private static int GetWeekOfYear(DateTime date)
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var calendar = culture.Calendar;
        return calendar.GetWeekOfYear(date, System.Globalization.CalendarWeekRule.FirstDay, DayOfWeek.Monday);
    }
}
