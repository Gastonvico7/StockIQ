using MediatR;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class CrearProductoCommand : IRequest<int>
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal Precio { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; } = 5;
        public int StockMaximo { get; set; } = 100;
        public int CategoriaId { get; set; }
        public int ProveedorId { get; set; }
    }
}