using FluentValidation;
using System.Net;
using System.Text.Json;

namespace StockIQ.API.Middlewares
{
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;

        public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (ValidationException ex)
            {
                // Errores de FluentValidation → 400 Bad Request
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                context.Response.ContentType = "application/json";

                var errores = ex.Errors.Select(e => new
                {
                    campo = e.PropertyName,
                    mensaje = e.ErrorMessage
                });

                var response = new
                {
                    status = 400,
                    mensaje = "Error de validación",
                    errores
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(response));
            }
            catch (Exception ex) when (ex.Message.Contains("Stock insuficiente") ||
                                       ex.Message.Contains("no encontrado") ||
                                       ex.Message.Contains("no se puede") ||
                                       ex.Message.Contains("ya se encuentra") ||
                                       ex.Message.Contains("ya fue recibido"))
            {
                // Errores de reglas de negocio → 422 Unprocessable Entity
                context.Response.StatusCode = 422;
                context.Response.ContentType = "application/json";

                var response = new
                {
                    status = 422,
                    mensaje = "Error de regla de negocio",
                    detalle = ex.Message
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(response));
            }
            catch (Exception ex)
            {
                // Errores inesperados → 500 Internal Server Error
                _logger.LogError(ex, "Error inesperado en {Path}", context.Request.Path);

                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.ContentType = "application/json";

                var response = new
                {
                    status = 500,
                    mensaje = "Error interno del servidor",
                    detalle = "Ocurrió un error inesperado. Por favor intentá de nuevo."
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(response));
            }
        }
    }
}
