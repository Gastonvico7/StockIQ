using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
    public class VentaDetalle : BaseEntity
    {
        public int VentaId { get; set; }
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }

        // Navegación
        public Venta Venta { get; set; } = null!;
        public Producto Producto { get; set; } = null!;
    }
}
