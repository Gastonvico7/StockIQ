using System.Net.Http.Json;

namespace StockIQ.Web.Services
{
    public class AuthService
    {
        private readonly HttpClient _http;
        private string? _token;

        public AuthService(HttpClient http)
        {
            _http = http;
        }

        public bool EstaAutenticado => !string.IsNullOrEmpty(_token);
        public string? Token => _token;

        public string Email { get; private set; } = string.Empty;
        public string Rol { get; private set; } = string.Empty;
        public bool EsAdmin => string.Equals(Rol, "Admin", StringComparison.OrdinalIgnoreCase);

        public async Task<bool> Login(string email, string password)
        {
            var response = await _http.PostAsJsonAsync("api/Auth/login", new
            {
                email,
                password
            });

            if (!response.IsSuccessStatusCode) return false;

            var resultado = await response.Content.ReadFromJsonAsync<LoginResponse>();
            if (resultado == null) return false;

            _token = resultado.Token;
            Rol = resultado.Rol;
            Email = string.IsNullOrWhiteSpace(resultado.Email) ? email : resultado.Email;

            // Agregar el token a todos los requests futuros
            _http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);

            return true;
        }

        public void Logout()
        {
            _token = null;
            Rol = string.Empty;
            Email = string.Empty;
            _http.DefaultRequestHeaders.Authorization = null;
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Rol { get; set; } = string.Empty;
        }
    }
}