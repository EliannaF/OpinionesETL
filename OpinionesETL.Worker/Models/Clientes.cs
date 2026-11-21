using System;
using System.Collections.Generic;

namespace OpinionesETL.Worker.Models; //Es la “dirección” de la clase: en qué proyecto y carpeta vive.

public partial class Clientes
{
    public int IdCliente { get; set; } //{ get; set; }: significa que puedes leer (get) y asignar (set) ese valor

    public string Nombre { get; set; } = null!;

    public string Email { get; set; } = null!; 

    public virtual ICollection<Opiniones> Opiniones { get; set; } = new List<Opiniones>(); //Representa la línea del diagrama que va de clientes a Opiniones: un cliente tiene muchas opiniones. Empieza como una lista vacía (new List<...>())//
}
