using MediatR;

namespace StockIQ.Application.Features.Categorias.Commands
{
    public class ActualizarCategoriaCommand : IRequest<bool>
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int MesesGarantia { get; set; }
    }
}