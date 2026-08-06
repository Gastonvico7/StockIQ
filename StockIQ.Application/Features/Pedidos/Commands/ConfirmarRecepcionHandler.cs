using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Pedidos.Commands
{
    public class ConfirmarRecepcionHandler : IRequestHandler<ConfirmarRecepcionCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public ConfirmarRecepcionHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ConfirmarRecepcionCommand request, CancellationToken cancellationToken)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == request.PedidoId, cancellationToken);

            if (pedido == null) return false;

            if (pedido.Estado == EstadoPedido.RecibidoCompleto)
                throw new Exception("El pedido ya fue recibido completamente.");

            bool recepcionCompleta = true;

            foreach (var recepcion in request.Detalles)
            {
                var detalle = pedido.Detalles
                    .FirstOrDefault(d => d.ProductoId == recepcion.ProductoId);

                if (detalle == null) continue;

                // RN16: actualizar cantidad recibida
                detalle.CantidadRecibida += recepcion.CantidadRecibida;

                if (detalle.CantidadRecibida < detalle.CantidadSolicitada)
                    recepcionCompleta = false;

                // RN17: actualizar stock automáticamente
                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.Id == recepcion.ProductoId, cancellationToken);

                if (producto != null)
                {
                    producto.StockActual += recepcion.CantidadRecibida;
                    producto.FechaModificacion = DateTime.UtcNow;

                    _context.Movimientos.Add(new Movimiento
                    {
                        ProductoId = producto.Id,
                        Tipo = TipoMovimiento.Ingreso,
                        Cantidad = recepcion.CantidadRecibida,
                        Motivo = $"Recepción de pedido #{pedido.Id}",
                        UsuarioResponsable = request.UsuarioResponsable
                    });
                }
            }

            // Actualizar estado del pedido
            pedido.Estado = recepcionCompleta
                ? EstadoPedido.RecibidoCompleto
                : EstadoPedido.RecibidoParcial;

            pedido.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
