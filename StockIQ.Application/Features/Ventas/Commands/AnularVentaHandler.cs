using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Ventas.Commands
{
    public class AnularVentaHandler : IRequestHandler<AnularVentaCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public AnularVentaHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(AnularVentaCommand request, CancellationToken cancellationToken)
        {
            var venta = await _context.Ventas
                .Include(v => v.Detalles)
                .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken);

            if (venta == null) return false;

            if (venta.Estado == EstadoVenta.Anulada)
                throw new Exception("La venta ya se encuentra anulada.");

            // RN14: reponer stock automáticamente
            foreach (var detalle in venta.Detalles)
            {
                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.Id == detalle.ProductoId, cancellationToken);

                if (producto != null)
                {
                    producto.StockActual += detalle.Cantidad;
                    producto.FechaModificacion = DateTime.UtcNow;

                    // Registrar movimiento de ingreso por devolución
                    _context.Movimientos.Add(new Movimiento
                    {
                        ProductoId = producto.Id,
                        Tipo = TipoMovimiento.Ingreso,
                        Cantidad = detalle.Cantidad,
                        Motivo = $"Anulación de venta #{venta.Id}",
                        UsuarioResponsable = request.UsuarioResponsable
                    });
                }
            }

            // RN15: cambiar estado a anulada, no eliminar
            venta.Estado = EstadoVenta.Anulada;
            venta.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
