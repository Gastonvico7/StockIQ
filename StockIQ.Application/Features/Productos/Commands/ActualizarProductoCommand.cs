using MediatR;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class ActualizarProductoCommand : IRequest<bool>
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal Precio { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
        public int StockMaximo { get; set; }
        public int CategoriaId { get; set; }
        public int ProveedorId { get; set; }
    }
}