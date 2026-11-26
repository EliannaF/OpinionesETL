using OpinionesETL.Worker;
using Microsoft.EntityFrameworkCore;
using OpinionesETL.Worker.Models;
using OpinionesETL.Worker.Loading;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.AddDbContext<OpinionesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OpinionesDb")));

builder.Services.AddTransient<DimensionLoader>();

var host = builder.Build();

// Carga de dimensiones del Data Warehouse (antes de arrancar el Worker)
using (var scope = host.Services.CreateScope())
{
    var loader = scope.ServiceProvider.GetRequiredService<DimensionLoader>();
    await loader.CargarTodoAsync();
}

host.Run();