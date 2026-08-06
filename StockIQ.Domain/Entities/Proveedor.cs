using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
    public class Proveedor : BaseEntity
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public int LeadTimeDias { get; set; } // RN07: tiempo de entrega promedio (clave para predicción)

        // Navegación
        public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    }
}
