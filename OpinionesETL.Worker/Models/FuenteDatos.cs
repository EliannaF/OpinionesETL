using System;
using System.Collections.Generic;

namespace OpinionesETL.Worker.Models;

public partial class FuenteDatos
{
    public string Idfuente { get; set; } = null!;

    public string Tipofuente { get; set; } = null!;

    public DateOnly Fechacarga { get; set; }
}
