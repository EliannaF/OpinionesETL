using OpinionesETL.Worker.CsvModels;
using OpinionesETL.Worker.Extractors;
using OpinionesETL.Worker.Models;
using System.Globalization;

namespace OpinionesETL.Worker.Seeding;

public class DbSeeder
{
    private readonly OpinionesDbContext _db;
    private readonly CsvExtractor _csv;

    public DbSeeder(OpinionesDbContext db, CsvExtractor csv)
    {
        _db = db;
        _csv = csv;
    }
    //Recibe la base de datos (_db) y el lector de CSV (_csv) por el constructor.
    //if (_db.Clientes.Any()) return 0; revisa si la tabla ya tiene datos.//

    //Convierte cada fila del CSV en un objeto Clientes (tu clase de EF), con int.Parse para pasar el ID de texto a número.//
    public int CargarClientes()
    {
        if (_db.Clientes.Any())
            return 0;

        var filas = _csv.Leer<ClienteCsv>("clients.csv");

        foreach (var f in filas)
        {
            _db.Clientes.Add(new Clientes
            {
                IdCliente = int.Parse(f.IdCliente),
                Nombre = f.Nombre,
                Email = f.Email
            });
        }

        _db.SaveChanges();
        return filas.Count;
    }
    public int CargarProductos()
    {
        if (_db.Productos.Any())
            return 0;

        var filas = _csv.Leer<ProductoCsv>("products.csv");

        foreach (var f in filas)
        {
            _db.Productos.Add(new Productos
            {
                Idproducto = int.Parse(f.IdProducto),
                Nombre = f.Nombre,
                Categoria = f.Categoría
            });
        }

        _db.SaveChanges();
        return filas.Count;
    }
    public int CargarResenasWeb()
    {
        if (_db.Opiniones.Any())
            return 0;

        var filas = _csv.Leer<WebReviewCsv>("web_reviews.csv");

        foreach (var f in filas)
        {
            var puntaje = byte.Parse(f.Rating);

            _db.Opiniones.Add(new Opiniones
            {
                CodigoOrigen = f.IdReview,
                IdCliente = int.Parse(f.IdCliente[1..]),
                IdProducto = int.Parse(f.IdProducto[1..]),
                Fuente = "Web",
                Fecha = DateOnly.Parse(f.Fecha, CultureInfo.InvariantCulture),
                Comentario = f.Comentario,
                Clasificacion = puntaje <= 2 ? "Negativa" : puntaje == 3 ? "Neutra" : "Positiva",
                PuntajeSatisfaccion = puntaje
            });
        }

        _db.SaveChanges();
        return filas.Count;
    }
}