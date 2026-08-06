using MediatR;

namespace StockIQ.Application.Features.Categorias.Commands
{
    public class EliminarCategoriaCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }
}