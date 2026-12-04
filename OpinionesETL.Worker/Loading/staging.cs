using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace OpinionesETL.Worker.Loading;

public class FactLoader
{
    private readonly string _destino;
    private readonly string _staging;
    private readonly ILogger<FactLoader> _logger;

    // Llaves de las dimensiones, en memoria para buscarlas rápido
    private Dictionary<string, int> _clientes = new();
    private Dictionary<string, int> _productos = new();
    private Dictionary<string, int> _fuentes = new();
    private HashSet<int> _fechas = new();
    private List<(int Key, DateTime Inicio, DateTime Fin)> _eventos = new();

    // Una opinión ya "normalizada", venga de la fuente que venga
    private record Fila(string IdOrigen, string Cliente, string Producto, string Fecha,
                        string Comentario, int? Calificacion, string Fuente);

    public FactLoader(IConfiguration config, ILogger<FactLoader> logger)
    {
        _destino = config.GetConnectionString("DataWarehouse")!;
        _staging = Path.Combine(AppContext.BaseDirectory, "Staging");
        _logger = logger;
    }

    public async Task CargarTodoAsync()
    {
        await using var cn = new SqlConnection(_destino);
        await cn.OpenAsync();
        await CargarLlavesAsync(cn);

        await CargarFuenteAsync(cn, "Encuestas (CSV)", LeerEncuestas());
        await CargarFuenteAsync(cn, "Reseñas web (BD)", LeerResenas());
        await CargarFuenteAsync(cn, "Comentarios sociales (API)", LeerComentarios());
    }

    // ---------- 1) Cargar las llaves de las dimensiones ----------
    private async Task CargarLlavesAsync(SqlConnection cn)
    {
        _clientes = await LeerDiccionarioAsync(cn, "SELECT email, cliente_key FROM dbo.dim_cliente");
        _productos = await LeerDiccionarioAsync(cn, "SELECT nombre_producto, producto_key FROM dbo.dim_producto");
        _fuentes = await LeerDiccionarioAsync(cn, "SELECT nombre_fuente, fuente_key FROM dbo.dim_fuente");

        using (var cmd = new SqlCommand("SELECT tiempo_id FROM dbo.dim_tiempo", cn))
        {
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) _fechas.Add(r.GetInt32(0));
        }
        using (var cmd = new SqlCommand("SELECT evento_key, fecha_inicio, fecha_fin FROM dbo.dim_evento", cn))
        {
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) _eventos.Add((r.GetInt32(0), r.GetDateTime(1), r.GetDateTime(2)));
        }
    }

    private static async Task<Dictionary<string, int>> LeerDiccionarioAsync(SqlConnection cn, string sql)
    {
        var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using var cmd = new SqlCommand(sql, cn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) d[r.GetString(0)] = r.GetInt32(1);
        return d;
    }

    // ---------- 2) Leer el staging (cada fuente tiene su formato) ----------
    private List<Fila> LeerEncuestas() =>
        Leer("encuestas_csv.json", e => new Fila(
            Texto(e, "IdOpinion"), Texto(e, "IdCliente"), Texto(e, "IdProducto"), Texto(e, "Fecha"),
            Texto(e, "Comentario"), Entero(e, "PuntajeSatisfacción"), "Encuesta interna"));

    private List<Fila> LeerResenas() =>
        Leer("resenas_bd.json", e => new Fila(
            Texto(e, "CodigoOrigen"), Texto(e, "IdCliente"), Texto(e, "IdProducto"), Texto(e, "Fecha"),
            Texto(e, "Comentario"), Entero(e, "PuntajeSatisfaccion"), "Resena web"));

    // La API no trae calificación: se deduce del texto del comentario
    private List<Fila> LeerComentarios() =>
        Leer("comentarios_api.json", e => new Fila(
            Texto(e, "IdComment"), Texto(e, "IdCliente"), Texto(e, "IdProducto"), Texto(e, "Fecha"),
            Texto(e, "Comentario"), Clasificar(Texto(e, "Comentario")), "Red social"));

    private List<Fila> Leer(string archivo, Func<JsonElement, Fila> convertir)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_staging, archivo)));
        return doc.RootElement.EnumerateArray().Select(convertir).ToList();
    }

    private static string Texto(JsonElement e, string campo)
    {
        if (!e.TryGetProperty(campo, out var v) || v.ValueKind == JsonValueKind.Null) return "";
        return v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.GetRawText();
    }

    private static int? Entero(JsonElement e, string campo) =>
        int.TryParse(Texto(e, campo), out var n) ? n : null;

    // "C019" -> 19, "P003" -> 3, "8537" -> 8537, "" -> null
    private static int? NumeroDe(string texto)
    {
        var digitos = new string(texto.Where(char.IsDigit).ToArray());
        return int.TryParse(digitos, out var n) ? n : null;
    }

    // Regla de transformación: positivo = 5, negativo = 1, el resto = 3 (neutro)
    private static int Clasificar(string comentario)
    {
        var t = comentario.ToLowerInvariant();
        string[] negativas = { "mala", "pésima", "tardío", "dañado", "insatisfecho",
                               "decepcionado", "no cumple", "no funciona", "rompió" };
        string[] positivas = { "gran relación", "superior", "contento", "encanta",
                               "excelente", "perfecto", "satisfecho", "recomiendo" };
        if (negativas.Any(p => t.Contains(p))) return 1;
        if (positivas.Any(p => t.Contains(p))) return 5;
        return 3;
    }

    // ---------- 3) Validar: devuelve el motivo del rechazo, o null si todo está bien ----------
    private string? Validar(Fila f, out int cliente, out int producto, out int fuente,
                            out int tiempoId, out DateTime fecha)
    {
        cliente = producto = fuente = tiempoId = 0;
        fecha = default;

        if (NumeroDe(f.Cliente) is not int nc || !_clientes.TryGetValue($"cliente{nc}@mail.com", out cliente))
            return "cliente vacío o inexistente en dim_cliente";
        if (NumeroDe(f.Producto) is not int np || !_productos.TryGetValue($"Producto_{np}", out producto))
            return "producto inexistente en dim_producto";
        if (!_fuentes.TryGetValue(f.Fuente, out fuente))
            return "fuente inexistente en dim_fuente";
        if (!DateTime.TryParseExact(f.Fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out fecha))
            return "fecha inválida";
        tiempoId = fecha.Year * 10000 + fecha.Month * 100 + fecha.Day;
        if (!_fechas.Contains(tiempoId))
            return "fecha fuera de dim_tiempo";
        if (f.Calificacion is null or < 1 or > 5)
            return "calificación fuera del rango 1 a 5";
        return null;
    }

    // ---------- 4) Insertar solo lo válido y solo lo nuevo ----------
    private async Task CargarFuenteAsync(SqlConnection cn, string titulo, List<Fila> filas)
    {
        int cargadas = 0, yaExistian = 0;
        var rechazos = new Dictionary<string, int>();

        foreach (var f in filas)
        {
            var motivo = Validar(f, out int cliente, out int producto, out int fuente,
                                 out int tiempoId, out DateTime fecha);
            if (motivo != null)
            {
                rechazos[motivo] = rechazos.GetValueOrDefault(motivo) + 1;
                continue;
            }

            int cal = f.Calificacion!.Value;
            int sentimiento = cal <= 2 ? 1 : cal == 3 ? 2 : 3;   // 1-2 neg, 3 neutro, 4-5 pos
            int? evento = _eventos.Where(e => fecha.Date >= e.Inicio && fecha.Date <= e.Fin)
                                  .Select(e => (int?)e.Key).FirstOrDefault();

            using var cmd = new SqlCommand(
                @"INSERT INTO dbo.fact_opiniones
                    (tiempo_id, producto_key, cliente_key, fuente_key, sentimiento_key,
                     evento_key, calificacion, comentario, id_origen)
                  SELECT @tiempo, @producto, @cliente, @fuente, @sentimiento,
                         @evento, @cal, @comentario, @origen
                  WHERE NOT EXISTS (SELECT 1 FROM dbo.fact_opiniones
                                    WHERE fuente_key = @fuente AND id_origen = @origen)", cn);
            cmd.Parameters.AddWithValue("@tiempo", tiempoId);
            cmd.Parameters.AddWithValue("@producto", producto);
            cmd.Parameters.AddWithValue("@cliente", cliente);
            cmd.Parameters.AddWithValue("@fuente", fuente);
            cmd.Parameters.AddWithValue("@sentimiento", sentimiento);
            cmd.Parameters.AddWithValue("@evento", (object?)evento ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@cal", cal);
            cmd.Parameters.AddWithValue("@comentario", f.Comentario);
            cmd.Parameters.AddWithValue("@origen", f.IdOrigen);

            if (await cmd.ExecuteNonQueryAsync() == 1) cargadas++; else yaExistian++;
        }

        _logger.LogInformation("{titulo}: leídas {leidas}, cargadas {cargadas}, ya existían {ya}, rechazadas {rech}",
            titulo, filas.Count, cargadas, yaExistian, rechazos.Values.Sum());
        foreach (var r in rechazos)
            _logger.LogInformation("    rechazadas por {motivo}: {n}", r.Key, r.Value);
    }
}