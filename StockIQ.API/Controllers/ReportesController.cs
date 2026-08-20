using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockIQ.Infrastructure.Persistence.Data;

namespace StockIQ.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ReportesController : ControllerBase
    {
        private readonly StockIQDbContext _context;

        public ReportesController(StockIQDbContext context)
        {
            _context = context;
        }

        [HttpGet("inventario/excel")]
        public async Task<IActionResult> ExportarInventario()
        {
            var productos = await _context.Productos
                .Include(p => p.Categoria)
                .Include(p => p.Proveedor)
                .Where(p => p.Activo)
                .ToListAsync();

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Inventario");

            // Encabezados
            sheet.Cell(1, 1).Value = "Código";
            sheet.Cell(1, 2).Value = "Nombre";
            sheet.Cell(1, 3).Value = "Categoría";
            sheet.Cell(1, 4).Value = "Proveedor";
            sheet.Cell(1, 5).Value = "Precio";
            sheet.Cell(1, 6).Value = "Stock Actual";
            sheet.Cell(1, 7).Value = "Stock Mínimo";
            sheet.Cell(1, 8).Value = "Stock Máximo";
            sheet.Cell(1, 9).Value = "Estado";

            // Estilo encabezados
            var headerRow = sheet.Row(1);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E5F");
            headerRow.Style.Font.FontColor = XLColor.White;

            // Datos
            int row = 2;
            foreach (var p in productos)
            {
                string estado;
                if (p.StockActual <= p.StockMinimo) estado = "Crítico";
                else if (p.StockActual >= p.StockMaximo) estado = "Sobre Stock";
                else estado = "Normal";

                sheet.Cell(row, 1).Value = p.Codigo;
                sheet.Cell(row, 2).Value = p.Nombre;
                sheet.Cell(row, 3).Value = p.Categoria?.Nombre ?? "";
                sheet.Cell(row, 4).Value = p.Proveedor?.Nombre ?? "";
                sheet.Cell(row, 5).Value = p.Precio;
                sheet.Cell(row, 5).Style.NumberFormat.Format = "$#,##0.00";
                sheet.Cell(row, 6).Value = p.StockActual;
                sheet.Cell(row, 7).Value = p.StockMinimo;
                sheet.Cell(row, 8).Value = p.StockMaximo;
                sheet.Cell(row, 9).Value = estado;

                // Color por estado
                var color = estado == "Crítico" ? XLColor.LightCoral
                          : estado == "Sobre Stock" ? XLColor.LightYellow
                          : XLColor.LightGreen;
                sheet.Cell(row, 9).Style.Fill.BackgroundColor = color;

                row++;
            }

            // Autoajustar columnas
            sheet.Columns().AdjustToContents();

            // Devolver como archivo
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            var fileName = $"StockIQ_Inventario_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        [HttpGet("ventas/excel")]
        public async Task<IActionResult> ExportarVentas([FromQuery] DateTime? desde, [FromQuery] DateTime? hasta)
        {
            var query = _context.Ventas
                .Include(v => v.Detalles)
                    .ThenInclude(d => d.Producto)
                .AsQueryable();

            if (desde.HasValue) query = query.Where(v => v.FechaCreacion >= desde.Value);
            if (hasta.HasValue) query = query.Where(v => v.FechaCreacion <= hasta.Value);

            var ventas = await query.OrderByDescending(v => v.FechaCreacion).ToListAsync();

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Ventas");

            // Encabezados
            sheet.Cell(1, 1).Value = "ID";
            sheet.Cell(1, 2).Value = "Cliente";
            sheet.Cell(1, 3).Value = "Canal";
            sheet.Cell(1, 4).Value = "Vendedor";
            sheet.Cell(1, 5).Value = "Total";
            sheet.Cell(1, 6).Value = "Estado";
            sheet.Cell(1, 7).Value = "Fecha";

            var headerRow = sheet.Row(1);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E5F");
            headerRow.Style.Font.FontColor = XLColor.White;

            int row = 2;
            foreach (var v in ventas)
            {
                sheet.Cell(row, 1).Value = v.Id;
                sheet.Cell(row, 2).Value = v.ClienteNombre ?? "Sin nombre";
                sheet.Cell(row, 3).Value = v.Canal;
                sheet.Cell(row, 4).Value = v.UsuarioVendedor;
                sheet.Cell(row, 5).Value = v.Total;
                sheet.Cell(row, 5).Style.NumberFormat.Format = "$#,##0.00";
                sheet.Cell(row, 6).Value = v.Estado.ToString();
                sheet.Cell(row, 7).Value = v.FechaCreacion.ToString("dd/MM/yyyy HH:mm");
                row++;
            }

            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            var fileName = $"StockIQ_Ventas_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}