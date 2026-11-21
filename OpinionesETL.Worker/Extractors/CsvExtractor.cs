using System.Globalization;
using CsvHelper;
using OpinionesETL.Worker.CsvModels;

namespace OpinionesETL.Worker.Extractors;

public class CsvExtractor : IExtractor<SurveyCsv>
{
    public string Fuente => "CSV";

    public Task<List<SurveyCsv>> ExtraerAsync()
    {
        return Task.FromResult(Leer<SurveyCsv>("surveys_part1.csv"));
    }

    public List<T> Leer<T>(string nombreArchivo)
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "Data", nombreArchivo);

        using var reader = new StreamReader(ruta);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        return csv.GetRecords<T>().ToList();
    }
}