using MediatR;

namespace StockIQ.Application.Features.Productos.Queries
{
    public class GetProductosQuery : IRequest<List<ProductoDto>>
    {
        public bool IncluirInactivos { get; set; } = false;
    }

    public class ProductoDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal Precio { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
        public int StockMaximo { get; set; }
        public string CategoriaNombre { get; set; } = string.Empty;
        public string ProveedorNombre { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public int CategoriaId { get; set; }
        public int ProveedorId { get; set; }
    }
}