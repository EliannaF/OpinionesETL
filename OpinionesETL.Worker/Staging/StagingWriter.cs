using System.Text.Json;

namespace OpinionesETL.Worker.Staging;

public class StagingWriter
{
    private readonly string _carpeta;

    public StagingWriter(string carpeta)
    {
        _carpeta = carpeta;
        Directory.CreateDirectory(_carpeta);
    }

    public async Task GuardarAsync<T>(string nombre, List<T> datos)
    {
        var ruta = Path.Combine(_carpeta, nombre + ".json");
        var json = JsonSerializer.Serialize(datos, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(ruta, json);
    }
}