using StockIQ.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
    public class Movimiento : BaseEntity
    {
        public int ProductoId { get; set; }
        public TipoMovimiento Tipo { get; set; }
        public int Cantidad { get; set; }
        public string? Motivo { get; set; } // RN10: obligatorio en ajustes
        public string UsuarioResponsable { get; set; } = string.Empty; // RN09, RN30

        // Navegación
        public Producto Producto { get; set; } = null!;
    }
}
