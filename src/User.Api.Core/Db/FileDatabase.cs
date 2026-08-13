using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using User.Api.Core.Contratos;
using User.Api.Core.Dominio;

namespace User.Api.Core.Db
{
    /// <summary>
    /// Persistencia en disco: un archivo JSON por usuario, llamado como su username.
    /// Sobrevive al reinicio de la app, a diferencia de MemoryDatabase.
    /// </summary>
    public class FileDatabase : DataBase
    {
        private readonly string _directory;

        // Serializa las escrituras: dos POST simultáneos con el mismo username
        // podrían pasar los dos el File.Exists y pisarse.
        private static readonly object _writeLock = new();

        public FileDatabase(string? directory = null)
        {
            _directory = string.IsNullOrWhiteSpace(directory)
                ? Path.Combine(AppContext.BaseDirectory, "data", "users")
                : directory;

            System.IO.Directory.CreateDirectory(_directory);
        }

        /// <summary>Carpeta donde se guardan los archivos (útil para logs y diagnóstico).</summary>
        public string StoragePath => _directory;

        public override void ExecuteNonQuery(Dominio.User user)
        {
            if (user == null) return;

            var path = PathFor(user.Username);

            lock (_writeLock)
            {
                // Mismo contrato que MemoryDatabase: si ya existe, excepción.
                // SaveUserBusiness la traduce a ServiceState.Rejected -> 409.
                if (File.Exists(path))
                    throw new DuplicateUsernameException(user.Username);

                File.WriteAllText(path, JsonSerializer.Serialize(user, JsonOptions));
            }

            CurrentUser = user;
        }

        public override Dominio.User? Find(string username)
        {
            // Una consulta con un username inválido es "no existe", no un error:
            // un GET no debe devolver 500 porque el cliente escribió cualquier cosa.
            if (!TryPathFor(username, out var path)) return null;

            if (!File.Exists(path)) return null;

            return JsonSerializer.Deserialize<Dominio.User>(File.ReadAllText(path), JsonOptions);
        }

        /// <summary>
        /// Con username: lee ESE archivo. Sin username: lee TODOS los de la carpeta.
        /// </summary>
        public override string GetJson(string? username)
        {
            if (!string.IsNullOrWhiteSpace(username))
            {
                // No se devuelve el archivo tal cual: contiene la contraseña hasheada.
                var user = Find(username);
                return user is null ? "{}" : GetJson(user);
            }

            var users = new List<Dominio.User>();
            foreach (var file in System.IO.Directory.EnumerateFiles(_directory, "*.json"))
            {
                try
                {
                    var user = JsonSerializer.Deserialize<Dominio.User>(File.ReadAllText(file), JsonOptions);
                    if (user is not null) users.Add(user);
                }
                catch (JsonException)
                {
                    // Un archivo corrupto no debe tumbar el listado completo.
                }
            }

            return JsonSerializer.Serialize(UserDto.From(users), JsonOptions);
        }

        /// <summary>
        /// Construye la ruta del archivo del usuario.
        /// El username viene del body de la petición, así que NO se puede concatenar
        /// a ciegas: un valor como "../../algo" escribiría fuera de la carpeta.
        /// Se normaliza a minúsculas porque Linux distingue mayúsculas en los nombres
        /// de archivo y Windows no: sin esto, "Pepe" y "pepe" serían dos usuarios
        /// distintos en la VM y el mismo en tu máquina.
        /// </summary>
        private string PathFor(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new InvalidUsernameException("El username no puede estar vacío.");

            if (username.Any(c => Path.GetInvalidFileNameChars().Contains(c)) ||
                username.Contains("..", StringComparison.Ordinal))
            {
                throw new InvalidUsernameException(
                    $"El username '{username}' contiene caracteres no válidos para un nombre de archivo.");
            }

            return Path.Combine(_directory, $"{username.ToLowerInvariant()}.json");
        }

        /// <summary>Versión de PathFor para lecturas: devuelve false en vez de lanzar.</summary>
        private bool TryPathFor(string? username, out string path)
        {
            try
            {
                path = PathFor(username!);
                return true;
            }
            catch (InvalidUsernameException)
            {
                path = string.Empty;
                return false;
            }
        }
    }
}
