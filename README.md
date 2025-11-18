# 🚀 Proyecto ETL - Licorería La Gata

Proyecto ETL (Extract, Transform, Load) para sincronizar datos desde la base de datos operacional (`dbLicoreriaLaGata`) hacia el Data Warehouse (`dbLicoreriaDW`).

## 📋 Estructura del Proyecto

```
LicoreriaETL/
├── src/
│   ├── LicoreriaETL.Console/          # Aplicación de consola principal
│   ├── LicoreriaETL.Core/            # Interfaces y contratos
│   ├── LicoreriaETL.Infrastructure/  # Implementaciones de servicios
│   └── LicoreriaETL.Shared/          # DTOs compartidos
└── LicoreriaETL.sln                  # Solución .NET
```

## 🏗️ Arquitectura

El proyecto sigue el patrón de arquitectura limpia:

- **Shared**: DTOs (Data Transfer Objects) compartidos entre capas
- **Core**: Interfaces que definen los contratos de los servicios ETL
- **Infrastructure**: Implementaciones de los servicios ETL
- **Console**: Aplicación de consola que orquesta el proceso ETL

## 🔄 Proceso ETL

### Extract (Extracción)
- Extrae datos de las tablas operacionales:
  - `Ventas` y `VentasDetalle`
  - `Compras` y `ComprasDetalle`
  - `DevolucionesVenta` y `DevolucionesVentaDetalle`
  - `DetalleProducto` (Inventario)

### Transform (Transformación)
- Transforma los datos al formato Star Schema:
  - Agrupa y agrega datos por dimensiones (Fecha, Producto, Cliente, etc.)
  - Calcula métricas (totales, promedios, cantidades)
  - Obtiene o crea IDs de dimensiones

### Load (Carga)
- Carga los datos transformados al Data Warehouse:
  - `HechoVenta`
  - `HechoCompra`
  - `HechoInventario`
  - Usa MERGE statements para insertar o actualizar

## ⚙️ Configuración

Edita `src/LicoreriaETL.Console/appsettings.json` para configurar:

```json
{
  "ConnectionStrings": {
    "OperationalDB": "...",
    "DataWarehouseDB": "..."
  },
  "ETLSettings": {
    "BatchSize": 1000,
    "MaxRetries": 3,
    "RetryDelaySeconds": 5,
    "ExecutionIntervalHours": 6
  }
}
```

## 🚀 Uso

### Compilar el proyecto

```bash
dotnet build
```

### Ejecutar ETL Incremental (últimas 24 horas)

```bash
dotnet run --project src/LicoreriaETL.Console/LicoreriaETL.Console.csproj
```

o

```bash
dotnet run --project src/LicoreriaETL.Console/LicoreriaETL.Console.csproj incremental
```

### Ejecutar ETL Completo (desde 2020)

```bash
dotnet run --project src/LicoreriaETL.Console/LicoreriaETL.Console.csproj full
```

## 📊 Logs

Los logs se guardan en:
- Consola: Salida estándar
- Archivo: `logs/etl-YYYYMMDD.txt` (rotación diaria)

## 🔧 Tecnologías Utilizadas

- **.NET 8.0**
- **Dapper**: ORM ligero para acceso a datos
- **Microsoft.Data.SqlClient**: Cliente SQL Server
- **Serilog**: Framework de logging
- **Microsoft.Extensions**: Dependency Injection, Configuration, Logging

## 📝 Notas Importantes

1. **Dimensiones**: El servicio `DimensionService` necesita ser completado para crear automáticamente las dimensiones faltantes en el Data Warehouse.

2. **Primera Ejecución**: Ejecuta `full` la primera vez para poblar todo el Data Warehouse.

3. **Ejecuciones Periódicas**: Usa `incremental` para ejecuciones programadas (cada 6 horas por defecto).

4. **Programación**: Puedes usar Windows Task Scheduler o un servicio de Windows para ejecutar periódicamente:
   ```powershell
   # Ejemplo: Ejecutar cada 6 horas
   schtasks /create /tn "ETL Licoreria" /tr "dotnet run --project src\LicoreriaETL.Console\LicoreriaETL.Console.csproj" /sc hourly /mo 6
   ```

## 🐛 Troubleshooting

- **Error de conexión**: Verifica las cadenas de conexión en `appsettings.json`
- **Error de permisos**: Asegúrate de que el usuario tenga permisos de lectura en la BD operacional y lectura/escritura en el Data Warehouse
- **Logs**: Revisa los archivos en `logs/` para más detalles

## 📚 Próximos Pasos

- [ ] Implementar carga completa de dimensiones
- [ ] Agregar retry logic con exponential backoff
- [ ] Implementar validación de datos
- [ ] Agregar métricas y monitoreo
- [ ] Crear Worker Service para ejecución continua

