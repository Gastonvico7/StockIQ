using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Application.Features.Categorias.Queries
{
    public class GetCategoriasQuery : IRequest<List<CategoriaDto>>
    {
    }

    public class CategoriaDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int MesesGarantia { get; set; }
        public bool Activo { get; set; }
    }
}
