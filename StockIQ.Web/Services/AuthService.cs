using System.Net.Http.Json;
using System.Text.Json;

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

            // Agregar el token a todos los requests futuros
            _http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);

            return true;
        }

        public void Logout()
        {
            _token = null;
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