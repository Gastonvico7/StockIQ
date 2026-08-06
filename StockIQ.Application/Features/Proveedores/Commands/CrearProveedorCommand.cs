using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Application.Features.Proveedores.Commands
{
    public class CrearProveedorCommand : IRequest<int>
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public int LeadTimeDias { get; set; }
    }
}
