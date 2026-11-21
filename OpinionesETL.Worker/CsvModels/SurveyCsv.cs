namespace OpinionesETL.Worker.CsvModels;

public class SurveyCsv
{
    public string IdOpinion { get; set; } = "";
    public string IdCliente { get; set; } = "";
    public string IdProducto { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Comentario { get; set; } = "";
    public string Clasificación { get; set; } = "";
    public string PuntajeSatisfacción { get; set; } = "";
    public string Fuente { get; set; } = "";
}