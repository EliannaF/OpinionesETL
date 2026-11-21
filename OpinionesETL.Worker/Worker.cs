using System.Diagnostics;
using OpinionesETL.Worker.Extractors;
using OpinionesETL.Worker.Models;
using OpinionesETL.Worker.Seeding;
using OpinionesETL.Worker.Staging;
using OpinionesETL.Worker.CsvModels;

namespace OpinionesETL.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;

    public Worker(ILogger<Worker> logger,
                  IHostApplicationLifetime lifetime,
                  IServiceScopeFactory scopeFactory,
                  IConfiguration config)
    {
        _logger = logger;
        _lifetime = lifetime;
        _scopeFactory = scopeFactory;
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var csvExtractor = new CsvExtractor();

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OpinionesDbContext>();

        // Carga inicial de la base de datos (solo inserta si las tablas están vacías)
        var seeder = new DbSeeder(db, csvExtractor);
        _logger.LogInformation("BD: {Total} clientes cargados", seeder.CargarClientes());
        _logger.LogInformation("BD: {Total} productos cargados", seeder.CargarProductos());
        _logger.LogInformation("BD: {Total} reseñas web cargadas", seeder.CargarResenasWeb());

        // Preparación de los tres extractores y de la zona de staging
        var carpeta = Path.Combine(AppContext.BaseDirectory, _config["Staging:Carpeta"] ?? "Staging");
        var staging = new StagingWriter(carpeta);

        using var http = new HttpClient();
        var apiExtractor = new ApiExtractor(http, _config["ApiSettings:SocialCommentsUrl"]!);
        var dbExtractor = new DatabaseExtractor(db);

        // Las tres extracciones corren al mismo tiempo
        var total = Stopwatch.StartNew();

        await Task.WhenAll(
      Task.Run(() => Ejecutar<SurveyCsv>(csvExtractor, staging, "encuestas_csv")),
      Task.Run(() => Ejecutar<Opiniones>(dbExtractor, staging, "resenas_bd")),
      Task.Run(() => Ejecutar<SocialCommentCsv>(apiExtractor, staging, "comentarios_api")));

        total.Stop();
        _logger.LogInformation("Extracción completa en {Ms} ms", total.ElapsedMilliseconds);

        _lifetime.StopApplication();
    }

    // Extrae de una fuente, guarda en staging y registra el resultado y el tiempo
    private async Task Ejecutar<T>(IExtractor<T> extractor, StagingWriter staging, string archivo)
    {
        var reloj = Stopwatch.StartNew();
        try
        {
            var datos = await extractor.ExtraerAsync();
            await staging.GuardarAsync(archivo, datos);
            _logger.LogInformation("{Fuente}: {Total} registros extraídos y guardados en staging ({Ms} ms)",
                extractor.Fuente, datos.Count, reloj.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError("{Fuente}: falló la extracción ({Mensaje})", extractor.Fuente, ex.Message);
        }
    }
}