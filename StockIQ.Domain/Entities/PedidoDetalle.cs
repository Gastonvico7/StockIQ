using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
    public class PedidoDetalle : BaseEntity
    {
        public int PedidoId { get; set; }
        public int ProductoId { get; set; }
        public int CantidadSolicitada { get; set; }
        public int CantidadRecibida { get; set; } // RN16: puede ser recepción parcial

        // Navegación
        public Pedido Pedido { get; set; } = null!;
        public Producto Producto { get; set; } = null!;
    }
}
