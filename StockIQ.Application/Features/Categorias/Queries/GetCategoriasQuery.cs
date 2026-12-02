using MediatR;

namespace StockIQ.Application.Features.Categorias.Queries
{
    public class GetCategoriasQuery : IRequest<List<CategoriaDto>>
    {
        public bool IncluirInactivos { get; set; } = false;
    }

    public class CategoriaDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int MesesGarantia { get; set; }
        public bool Activo { get; set; }
        public int CantidadProductos { get; set; }   // productos activos de la categoría
    }
}