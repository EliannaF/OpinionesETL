using System;
using System.Collections.Generic;

namespace OpinionesETL.Worker.Models;

public partial class Productos
{
    public int Idproducto { get; set; }

    public string Nombre { get; set; } = null!;

    public string Categoria { get; set; } = null!;

    public virtual ICollection<Opiniones> Opiniones { get; set; } = new List<Opiniones>();
}
