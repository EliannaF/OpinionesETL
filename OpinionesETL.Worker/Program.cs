using OpinionesETL.Worker;
using Microsoft.EntityFrameworkCore;
using OpinionesETL.Worker.Models;
using OpinionesETL.Worker.Loading;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.AddDbContext<OpinionesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OpinionesDb")));

builder.Services.AddTransient<DimensionLoader>();
builder.Services.AddTransient<FactLoader>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    // 1) Primero las dimensiones (los hechos dependen de sus llaves)
    var dimensiones = scope.ServiceProvider.GetRequiredService<DimensionLoader>();
    await dimensiones.CargarTodoAsync();

    // 2) Después los hechos, leyendo los JSON de staging
    var hechos = scope.ServiceProvider.GetRequiredService<FactLoader>();
    await hechos.CargarTodoAsync();
}

host.Run();