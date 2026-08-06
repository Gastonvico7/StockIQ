using StockIQ.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
    public class Pedido : BaseEntity
    {
        public int ProveedorId { get; set; }
        public EstadoPedido Estado { get; set; } = EstadoPedido.Pendiente;
        public string? Observaciones { get; set; }
        public string UsuarioSolicitante { get; set; } = string.Empty;

        // Navegación
        public Proveedor Proveedor { get; set; } = null!;
        public ICollection<PedidoDetalle> Detalles { get; set; } = new List<PedidoDetalle>();
    }
}
