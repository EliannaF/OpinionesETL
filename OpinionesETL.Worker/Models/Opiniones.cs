using System;
using System.Collections.Generic;

namespace OpinionesETL.Worker.Models;

public partial class Opiniones
{
    public int IdOpinion { get; set; }

    public string CodigoOrigen { get; set; } = null!;

    public int? IdCliente { get; set; }

    public int IdProducto { get; set; }

    public string Fuente { get; set; } = null!;

    public DateOnly Fecha { get; set; }

    public string Comentario { get; set; } = null!;

    public string Clasificacion { get; set; } = null!;

    public byte PuntajeSatisfaccion { get; set; }

    public virtual Clientes? IdClienteNavigation { get; set; }

    public virtual Productos IdProductoNavigation { get; set; } = null!;
}
