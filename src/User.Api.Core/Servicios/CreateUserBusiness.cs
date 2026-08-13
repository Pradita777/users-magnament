using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using User.Api.Core.Dominio;

namespace User.Api.Core.Servicios
{
    public class CreateUserBusiness
    {
        public const string RandomUserUrl = "https://randomuser.me/api/";

        private static readonly HttpClient _defaultClient = new HttpClient();
        private readonly HttpClient _httpClient;

        // Constructor que usa la DI (AddHttpClient) y también los tests, que le
        // pasan un HttpClient con un handler falso para no llamar a randomuser.me.
        public CreateUserBusiness(HttpClient httpClient)
        {
            _httpClient = httpClient ?? _defaultClient;
        }

        public CreateUserBusiness() : this(_defaultClient)
        {
        }

        // Consume https://randomuser.me/api/ y mapea el resultado a un User.
        // No persiste ni hashea la contraseña: de eso se encarga SaveUserBusiness.
        public async Task<Dominio.User?> Process()
        {
            var resp = await _httpClient.GetAsync(RandomUserUrl);
            resp.EnsureSuccessStatusCode();

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);

            var root = doc.RootElement;
            if (!root.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
                return null;

            var item = results[0];

            string firstName = item.GetProperty("name").GetProperty("first").GetString() ?? string.Empty;
            string lastName = item.GetProperty("name").GetProperty("last").GetString() ?? string.Empty;
            string email = item.GetProperty("email").GetString() ?? string.Empty;
            string username = item.GetProperty("login").GetProperty("username").GetString() ?? string.Empty;
            string password = item.GetProperty("login").GetProperty("password").GetString() ?? string.Empty;
            string dobString = item.GetProperty("dob").GetProperty("date").GetString() ?? string.Empty;

            DateTime birthday = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(dobString) && DateTime.TryParse(dobString, out var parsed))
                birthday = parsed;

            return new Dominio.User
            {
                Id = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Username = username,
                Password = password, // en claro: SaveUserBusiness lo hashea al guardar
                Birthday = birthday
            };
        }
    }
}
