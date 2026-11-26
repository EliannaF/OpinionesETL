//  abre dos conexiones, una a OpinionesDB para leer y otra a DW_AnalisisOpiniones para escribir. Por cada cliente
//  o producto lo inserta en la dimensión solo si todavía no existe (WHERE NOT EXISTS//
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace OpinionesETL.Worker.Loading;

public class DimensionLoader
{
    private readonly string _origen;   // OpinionesDB (de donde leo)
    private readonly string _destino;  // DW_AnalisisOpiniones (donde cargo)
    private readonly ILogger<DimensionLoader> _logger;

    public DimensionLoader(IConfiguration config, ILogger<DimensionLoader> logger)
    {
        _origen = config.GetConnectionString("OpinionesDb")!;
        _destino = config.GetConnectionString("DataWarehouse")!;
        _logger = logger;
    }

    public async Task CargarTodoAsync()
    {
        await CargarClientesAsync();
        await CargarProductosAsync();
        await CargarEventosAsync();
    }

    // dim_cliente: lee Clientes de OpinionesDB y lo inserta si el email no existe
    private async Task CargarClientesAsync()
    {
        await using var origen = new SqlConnection(_origen);
        await using var destino = new SqlConnection(_destino);
        await origen.OpenAsync();
        await destino.OpenAsync();

        var lectura = new SqlCommand("SELECT Nombre, Email FROM Clientes", origen);
        await using var reader = await lectura.ExecuteReaderAsync();

        int insertados = 0;
        while (await reader.ReadAsync())
        {
            var cmd = new SqlCommand(
                @"INSERT INTO dbo.dim_cliente (nombre, email)
                  SELECT @nombre, @email
                  WHERE NOT EXISTS (SELECT 1 FROM dbo.dim_cliente WHERE email = @email)", destino);
            cmd.Parameters.AddWithValue("@nombre", reader.GetString(0));
            cmd.Parameters.AddWithValue("@email", reader.GetString(1));
            insertados += await cmd.ExecuteNonQueryAsync();
        }
        _logger.LogInformation("dim_cliente: {n} filas nuevas cargadas", insertados);
    }

    // dim_producto: lee Productos de OpinionesDB y lo inserta si el nombre no existe
    private async Task CargarProductosAsync()
    {
        await using var origen = new SqlConnection(_origen);
        await using var destino = new SqlConnection(_destino);
        await origen.OpenAsync();
        await destino.OpenAsync();

        var lectura = new SqlCommand("SELECT Nombre, Categoria FROM Productos", origen);
        await using var reader = await lectura.ExecuteReaderAsync();

        int insertados = 0;
        while (await reader.ReadAsync())
        {
            var cmd = new SqlCommand(
                @"INSERT INTO dbo.dim_producto (nombre_producto, categoria)
                  SELECT @nombre, @categoria
                  WHERE NOT EXISTS (SELECT 1 FROM dbo.dim_producto WHERE nombre_producto = @nombre)", destino);
            cmd.Parameters.AddWithValue("@nombre", reader.GetString(0));
            cmd.Parameters.AddWithValue("@categoria", reader.GetString(1));
            insertados += await cmd.ExecuteNonQueryAsync();
        }
        _logger.LogInformation("dim_producto: {n} filas nuevas cargadas", insertados);
    }

    // dim_evento: no tiene fuente real, se cargan eventos de ejemplo
    private async Task CargarEventosAsync()
    {
        var eventos = new[]
        {
            ("Lanzamiento Linea Tecnologia", "Lanzamiento", new DateTime(2026, 1, 15), new DateTime(2026, 2, 15)),
            ("Campana Dia de las Madres",    "Campana",     new DateTime(2026, 5, 1),  new DateTime(2026, 5, 31)),
            ("Promocion Verano",             "Promocion",   new DateTime(2026, 7, 1),  new DateTime(2026, 8, 15)),
            ("Black Friday",                 "Promocion",   new DateTime(2026, 11, 20), new DateTime(2026, 11, 30)),
        };

        await using var destino = new SqlConnection(_destino);
        await destino.OpenAsync();

        int insertados = 0;
        foreach (var (nombre, tipo, inicio, fin) in eventos)
        {
            var cmd = new SqlCommand(
                @"INSERT INTO dbo.dim_evento (nombre_evento, tipo_evento, fecha_inicio, fecha_fin)
                  SELECT @nombre, @tipo, @inicio, @fin
                  WHERE NOT EXISTS (SELECT 1 FROM dbo.dim_evento WHERE nombre_evento = @nombre)", destino);
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.Parameters.AddWithValue("@inicio", inicio);
            cmd.Parameters.AddWithValue("@fin", fin);
            insertados += await cmd.ExecuteNonQueryAsync();
        }
        _logger.LogInformation("dim_evento: {n} filas nuevas cargadas", insertados);
    }
}