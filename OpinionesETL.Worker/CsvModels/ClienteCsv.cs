using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpinionesETL.Worker.CsvModels;

public class ClienteCsv
{
    public string IdCliente { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
}