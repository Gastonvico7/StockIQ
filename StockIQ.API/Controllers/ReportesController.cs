using StockIQ.Application;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;
using StockIQ.Infrastructure.Persistence.Data;
namespace StockIQ.API.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class ReportesController : ControllerBase
    {
        private const string TipoExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private static readonly XLColor ColorTitulo = XLColor.FromHtml("#0B1F3A");
        private static readonly XLColor ColorEncabezado = XLColor.FromHtml("#1F4E5F");
        private static readonly XLColor ColorTotales = XLColor.FromHtml("#E8EEF2");

        private readonly StockIQDbContext _context;

        public ReportesController(StockIQDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        //  Filtros (los comparten el conteo y la descarga)
        // ---------------------------------------------------------------

        private static IQueryable<Producto> FiltrarInventario(IQueryable<Producto> q,
            int? categoriaId, string? nivel, string? estado)
        {
            if (estado == "Activo") q = q.Where(p => p.Activo);
            else if (estado == "Inactivo") q = q.Where(p => !p.Activo);

            if (categoriaId.HasValue && categoriaId.Value > 0)
                q = q.Where(p => p.CategoriaId == categoriaId.Value);

            if (nivel == "Critico")
                q = q.Where(p => p.StockActual <= p.StockMinimo);
            else if (nivel == "Alto")
                q = q.Where(p => p.StockActual > p.StockMinimo && p.StockActual >= p.StockMaximo);
            else if (nivel == "Normal")
                q = q.Where(p => p.StockActual > p.StockMinimo && p.StockActual < p.StockMaximo);

            return q;
        }

        private static IQueryable<Venta> FiltrarVentas(IQueryable<Venta> q,
            DateTime? desde, DateTime? hasta, string? estado, string? canal)
        {
            if (desde.HasValue)
            {
                var d = HoraLocal.AUtc(desde.Value.Date);
                q = q.Where(v => v.FechaCreacion >= d);
            }
            if (hasta.HasValue)
            {
                var fin = HoraLocal.AUtc(hasta.Value.Date.AddDays(1));
                q = q.Where(v => v.FechaCreacion < fin);
            }
            if (!string.IsNullOrEmpty(estado) && Enum.TryParse<EstadoVenta>(estado, out var e))
                q = q.Where(v => v.Estado == e);

            if (!string.IsNullOrEmpty(canal))
            {
                if (canal == "Mostrador")
                    q = q.Where(v => v.Canal == "Mostrador"
                                     || (v.Canal != "TiendaNube" && v.Canal != "Empretienda" && v.Canal != "MercadoLibre"));
                else
                    q = q.Where(v => v.Canal == canal);
            }
            return q;
        }

        // ---------------------------------------------------------------
        //  Cantidad de registros (para mostrar antes de descargar)
        // ---------------------------------------------------------------

        [HttpGet("inventario/cantidad")]
        public async Task<IActionResult> CantidadInventario([FromQuery] int? categoriaId,
            [FromQuery] string? nivel, [FromQuery] string? estado)
        {
            var n = await FiltrarInventario(_context.Productos, categoriaId, nivel, estado).CountAsync();
            return Ok(n);
        }

        [HttpGet("ventas/cantidad")]
        public async Task<IActionResult> CantidadVentas([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta,
            [FromQuery] string? estado, [FromQuery] string? canal)
        {
            var n = await FiltrarVentas(_context.Ventas, desde, hasta, estado, canal).CountAsync();
            return Ok(n);
        }

        // ---------------------------------------------------------------
        //  Excel de inventario
        // ---------------------------------------------------------------

        [HttpGet("inventario/excel")]
        public async Task<IActionResult> ExportarInventario([FromQuery] int? categoriaId,
            [FromQuery] string? nivel, [FromQuery] string? estado)
        {
            var productos = await FiltrarInventario(_context.Productos.Include(p => p.Categoria),
                    categoriaId, nivel, estado)
                .OrderBy(p => p.Categoria.Nombre)
                .ThenBy(p => p.Nombre)
                .ToListAsync();

            if (productos.Count == 0)
                return BadRequest("No hay productos para exportar con esos filtros.");

            string categoriaTxt = "Todas";
            if (categoriaId.HasValue && categoriaId.Value > 0)
                categoriaTxt = productos[0].Categoria?.Nombre ?? "Todas";
            var nivelTxt = nivel == "Critico" ? "Crítico" : string.IsNullOrEmpty(nivel) ? "Todos" : nivel;
            var estadoTxt = estado == "Activo" ? "Activos" : estado == "Inactivo" ? "Inactivos" : "Todos";
            var filtros = $"Categoría: {categoriaTxt} · Nivel de stock: {nivelTxt} · Productos: {estadoTxt}";

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Inventario");

            var columnas = new[] { "Código", "Nombre", "Categoría", "Precio", "Stock actual", "Stock mínimo", "Nivel de stock", "Valor en stock" };
            Cabecera(sheet, "StockIQ · Inventario", filtros, columnas);

            int fila = 5;
            decimal valorTotal = 0;
            int criticos = 0;
            foreach (var p in productos)
            {
                string nivelProducto;
                if (p.StockActual <= p.StockMinimo) { nivelProducto = "Crítico"; criticos++; }
                else if (p.StockActual >= p.StockMaximo) nivelProducto = "Alto";
                else nivelProducto = "Normal";

                var valor = p.Precio * p.StockActual;
                valorTotal += valor;

                sheet.Cell(fila, 1).Value = p.Codigo;
                sheet.Cell(fila, 2).Value = p.Nombre;
                sheet.Cell(fila, 3).Value = p.Categoria?.Nombre ?? "";
                sheet.Cell(fila, 4).Value = p.Precio;
                sheet.Cell(fila, 5).Value = p.StockActual;
                sheet.Cell(fila, 6).Value = p.StockMinimo;
                sheet.Cell(fila, 7).Value = nivelProducto;
                sheet.Cell(fila, 8).Value = valor;

                sheet.Cell(fila, 7).Style.Fill.BackgroundColor =
                    nivelProducto == "Crítico" ? XLColor.LightCoral
                    : nivelProducto == "Alto" ? XLColor.LightYellow
                    : XLColor.LightGreen;
                sheet.Cell(fila, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                fila++;
            }

            int ultima = fila - 1;
            sheet.Range(5, 4, ultima, 4).Style.NumberFormat.Format = "$#,##0";
            sheet.Range(5, 8, ultima, 8).Style.NumberFormat.Format = "$#,##0";
            sheet.Range(5, 5, ultima, 6).Style.NumberFormat.Format = "#,##0";

            // Totales
            sheet.Cell(fila, 1).Value = "TOTALES";
            sheet.Cell(fila, 2).Value = $"{productos.Count} productos ({criticos} en estado crítico)";
            sheet.Cell(fila, 8).Value = valorTotal;
            sheet.Cell(fila, 8).Style.NumberFormat.Format = "$#,##0";
            EstiloTotales(sheet, fila, columnas.Length);

            Terminar(sheet, 4, ultima, columnas.Length);

            return Archivo(workbook, "Inventario");
        }

        // ---------------------------------------------------------------
        //  Excel de ventas
        // ---------------------------------------------------------------

        [HttpGet("ventas/excel")]
        public async Task<IActionResult> ExportarVentas([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta,
            [FromQuery] string? estado, [FromQuery] string? canal)
        {
            var ventas = await FiltrarVentas(
                    _context.Ventas.Include(v => v.Detalles).ThenInclude(d => d.Producto),
                    desde, hasta, estado, canal)
                .OrderByDescending(v => v.FechaCreacion)
                .ToListAsync();

            if (ventas.Count == 0)
                return BadRequest("No hay ventas para exportar con esos filtros.");

            var periodo = desde.HasValue || hasta.HasValue
                ? $"{(desde.HasValue ? desde.Value.ToString("dd/MM/yyyy") : "inicio")} al {(hasta.HasValue ? hasta.Value.ToString("dd/MM/yyyy") : "hoy")}"
                : "Todas las fechas";
            var estadoTxt = string.IsNullOrEmpty(estado) ? "Todos" : estado == "Activa" ? "Activas" : "Anuladas";
            var canalTxt = string.IsNullOrEmpty(canal) ? "Todos" : canal == "TiendaNube" ? "Tienda Nube" : canal;
            var filtros = $"Período: {periodo} · Estado: {estadoTxt} · Canal: {canalTxt}";

            using var workbook = new XLWorkbook();

            // ----- Hoja 1: ventas -----
            var sheet = workbook.Worksheets.Add("Ventas");
            var columnas = new[] { "ID", "Fecha", "Cliente", "Vendedor", "Canal", "Estado", "Total" };
            Cabecera(sheet, "StockIQ · Ventas", filtros, columnas);

            int fila = 5;
            decimal totalVendido = 0;
            int activas = 0;
            foreach (var v in ventas)
            {
                var activa = v.Estado == EstadoVenta.Activa;
                if (activa) { totalVendido += v.Total; activas++; }

                sheet.Cell(fila, 1).Value = v.Id;
                sheet.Cell(fila, 2).Value = HoraLocal.ALocal(v.FechaCreacion);
                sheet.Cell(fila, 3).Value = string.IsNullOrWhiteSpace(v.ClienteNombre) ? "Sin nombre" : v.ClienteNombre;
                sheet.Cell(fila, 4).Value = v.UsuarioVendedor;
                sheet.Cell(fila, 5).Value = NombreCanal(v.Canal);
                sheet.Cell(fila, 6).Value = activa ? "Activa" : "Anulada";
                sheet.Cell(fila, 7).Value = v.Total;

                sheet.Cell(fila, 6).Style.Fill.BackgroundColor = activa ? XLColor.LightGreen : XLColor.LightCoral;
                sheet.Cell(fila, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                fila++;
            }

            int ultima = fila - 1;
            sheet.Range(5, 2, ultima, 2).Style.NumberFormat.Format = "dd/MM/yyyy HH:mm";
            sheet.Range(5, 7, ultima, 7).Style.NumberFormat.Format = "$#,##0";

            sheet.Cell(fila, 1).Value = "TOTALES";
            sheet.Cell(fila, 3).Value = $"{activas} ventas activas (las anuladas no suman)";
            sheet.Cell(fila, 7).Value = totalVendido;
            sheet.Cell(fila, 7).Style.NumberFormat.Format = "$#,##0";
            EstiloTotales(sheet, fila, columnas.Length);

            Terminar(sheet, 4, ultima, columnas.Length);

            // ----- Hoja 2: detalle por producto -----
            var detalle = workbook.Worksheets.Add("Detalle por producto");
            var colsDetalle = new[] { "Venta", "Fecha", "Producto", "Cantidad", "Precio unitario", "Subtotal" };
            Cabecera(detalle, "StockIQ · Detalle de ventas por producto", filtros, colsDetalle);

            int f2 = 5;
            decimal subtotalTotal = 0;
            foreach (var v in ventas.Where(x => x.Estado == EstadoVenta.Activa))
            {
                foreach (var d in v.Detalles)
                {
                    var subtotal = d.Cantidad * d.PrecioUnitario;
                    subtotalTotal += subtotal;

                    detalle.Cell(f2, 1).Value = v.Id;
                    detalle.Cell(f2, 2).Value = HoraLocal.ALocal(v.FechaCreacion);
                    detalle.Cell(f2, 3).Value = d.Producto?.Nombre ?? "";
                    detalle.Cell(f2, 4).Value = d.Cantidad;
                    detalle.Cell(f2, 5).Value = d.PrecioUnitario;
                    detalle.Cell(f2, 6).Value = subtotal;
                    f2++;
                }
            }

            if (f2 > 5)
            {
                int ult2 = f2 - 1;
                detalle.Range(5, 2, ult2, 2).Style.NumberFormat.Format = "dd/MM/yyyy HH:mm";
                detalle.Range(5, 5, ult2, 6).Style.NumberFormat.Format = "$#,##0";

                detalle.Cell(f2, 1).Value = "TOTAL";
                detalle.Cell(f2, 3).Value = "Solo ventas activas";
                detalle.Cell(f2, 6).Value = subtotalTotal;
                detalle.Cell(f2, 6).Style.NumberFormat.Format = "$#,##0";
                EstiloTotales(detalle, f2, colsDetalle.Length);

                Terminar(detalle, 4, ult2, colsDetalle.Length);
            }

            return Archivo(workbook, "Ventas");
        }

        // ---------------------------------------------------------------
        //  Ayudas de formato
        // ---------------------------------------------------------------

        private static string NombreCanal(string? canal) => canal switch
        {
            "TiendaNube" => "Tienda Nube",
            "Empretienda" => "Empretienda",
            "MercadoLibre" => "MercadoLibre",
            _ => "Mostrador"
        };

        // Fila 1: título · Fila 2: filtros y fecha · Fila 4: encabezados
        private static void Cabecera(IXLWorksheet sheet, string titulo, string filtros, string[] columnas)
        {
            int n = columnas.Length;

            sheet.Range(1, 1, 1, n).Merge();
            var t = sheet.Cell(1, 1);
            t.Value = titulo;
            t.Style.Font.Bold = true;
            t.Style.Font.FontSize = 16;
            t.Style.Font.FontColor = XLColor.White;
            t.Style.Fill.BackgroundColor = ColorTitulo;
            t.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            sheet.Row(1).Height = 30;

            sheet.Range(2, 1, 2, n).Merge();
            var s = sheet.Cell(2, 1);
            s.Value = $"{filtros} · Generado el {HoraLocal.Ahora:dd/MM/yyyy HH:mm}";
            s.Style.Font.Italic = true;
            s.Style.Font.FontColor = XLColor.DimGray;

            for (int i = 0; i < n; i++)
            {
                var c = sheet.Cell(4, i + 1);
                c.Value = columnas[i];
                c.Style.Font.Bold = true;
                c.Style.Font.FontColor = XLColor.White;
                c.Style.Fill.BackgroundColor = ColorEncabezado;
                c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }
        }

        private static void EstiloTotales(IXLWorksheet sheet, int fila, int columnas)
        {
            var r = sheet.Range(fila, 1, fila, columnas);
            r.Style.Font.Bold = true;
            r.Style.Fill.BackgroundColor = ColorTotales;
            r.Style.Border.TopBorder = XLBorderStyleValues.Medium;
        }

        private static void Terminar(IXLWorksheet sheet, int filaEncabezado, int ultimaFila, int columnas)
        {
            var tabla = sheet.Range(filaEncabezado, 1, ultimaFila, columnas);
            tabla.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            tabla.Style.Border.InsideBorder = XLBorderStyleValues.Hair;
            tabla.SetAutoFilter();

            sheet.SheetView.FreezeRows(filaEncabezado);
            sheet.Columns().AdjustToContents(filaEncabezado);
            foreach (var col in sheet.ColumnsUsed())
                col.Width = Math.Min(Math.Max(col.Width + 2, 12), 45);
        }

        private IActionResult Archivo(XLWorkbook workbook, string nombre)
        {
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var fileName = $"StockIQ_{nombre}_{HoraLocal.Ahora:yyyyMMdd_HHmm}.xlsx";
            return File(stream.ToArray(), TipoExcel, fileName);
        }
    }
}