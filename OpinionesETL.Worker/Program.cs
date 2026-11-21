using OpinionesETL.Worker;
using Microsoft.EntityFrameworkCore;
using OpinionesETL.Worker.Models;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.AddDbContext<OpinionesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OpinionesDb")));

var host = builder.Build();
host.Run();
