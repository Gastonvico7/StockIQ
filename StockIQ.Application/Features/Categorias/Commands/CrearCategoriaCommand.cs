using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Application.Features.Categorias.Commands
{
    public class CrearCategoriaCommand : IRequest<int>
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int MesesGarantia { get; set; }
    }
}
