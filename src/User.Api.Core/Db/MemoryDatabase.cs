using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using User.Api.Core.Contratos;
using User.Api.Core.Dominio;

namespace User.Api.Core.Db
{
    /// <summary>Persistencia en memoria: se pierde al reiniciar la app.</summary>
    public class MemoryDatabase : DataBase
    {
        // Lista global (estática) de usuarios en memoria
        public static List<Dominio.User> UsersList { get; } = new List<Dominio.User>();

        public override void ExecuteNonQuery(Dominio.User user)
        {
            if (user == null) return;

            // Check if a user with the same Username already exists (case-insensitive)
            for (int i = 0; i < UsersList.Count; i++)
            {
                var existing = UsersList[i];
                if (existing != null && !string.IsNullOrEmpty(existing.Username) &&
                    string.Equals(existing.Username, user.Username, StringComparison.OrdinalIgnoreCase))
                {
                    throw new DuplicateUsernameException(user.Username);
                }
            }

            UsersList.Add(user);
            CurrentUser = user;
        }

        public override Dominio.User? Find(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;

            return UsersList.FirstOrDefault(u =>
                string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
        }

        // Busca por username y devuelve su JSON. Sin username, devuelve la lista completa.
        public override string GetJson(string? username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return JsonSerializer.Serialize(UserDto.From(UsersList), JsonOptions);

            var user = Find(username);
            return user is null ? "{}" : GetJson(user);
        }
    }
}
