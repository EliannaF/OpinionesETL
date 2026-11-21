using Microsoft.EntityFrameworkCore;
using OpinionesETL.Worker.Models;

namespace OpinionesETL.Worker.Extractors;

public class DatabaseExtractor : IExtractor<Opiniones>
{
    private readonly OpinionesDbContext _db;

    public DatabaseExtractor(OpinionesDbContext db)
    {
        _db = db;
    }

    public string Fuente => "Base de datos";

    public async Task<List<Opiniones>> ExtraerAsync()
    {
        return await _db.Opiniones.AsNoTracking().ToListAsync();
    }
}