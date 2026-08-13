using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using User.Api.Core.Dominio;

namespace User.Api.Core.Contratos
{
    /// <summary>
    /// Contrato de persistencia. Las subclases (MemoryDatabase, FileDatabase)
    /// deciden DÓNDE se guarda; el resto de la app solo habla con DataBase.Instance
    /// y no sabe cuál está activa.
    /// </summary>
    public class DataBase
    {
        // Nota: el namespace raíz se llama `User`, por eso el tipo del dominio
        // se referencia como `Dominio.User` y no como `User` a secas.

        // Opciones compartidas: un solo formato de JSON para toda la app.
        // Sin esto cada clase serializaba distinto (PascalCase vs camelCase,
        // fechas ISO vs formato local).
        public static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            // Evita que los acentos y el alfabeto no latino salgan como ی.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // Propiedad para inyectar/almacenar el dominio `User`
        public Dominio.User CurrentUser { get; set; }

        // ---- Operaciones que cada motor implementa ----

        public virtual void ExecuteNonQuery(Dominio.User user)
        {
            // Implementación por defecto: no hace nada
        }

        /// <summary>Busca un usuario por username (case-insensitive). Null si no existe.</summary>
        public virtual Dominio.User? Find(string username) => null;

        /// <summary>
        /// JSON de un usuario concreto. Serializa un UserDto, no la entidad:
        /// la contraseña (aunque esté hasheada) no debe salir en una consulta.
        /// </summary>
        public virtual String GetJson(Dominio.User user)
        {
            if (user == null) return "{}";
            return JsonSerializer.Serialize(UserDto.From(user), JsonOptions);
        }

        /// <summary>
        /// JSON de un usuario por username; sin username, el de todos.
        /// Es virtual (no estático) para que el motor activo decida cómo resolverlo.
        /// </summary>
        public virtual String GetJson(string? username) => "{}";

        // ---- Singleton ----

        private static readonly object _lock = new();
        private static DataBase? _instance;

        /// <summary>
        /// Motor activo. Si nadie llamó a UseProvider, cae en MemoryDatabase.
        /// </summary>
        public static DataBase Instance
        {
            get
            {
                if (_instance is not null) return _instance;
                lock (_lock)
                {
                    return _instance ??= new Db.MemoryDatabase();
                }
            }
        }

        /// <summary>
        /// Elige el motor de persistencia. Se llama una vez desde Program.cs,
        /// antes de que la app atienda peticiones.
        /// </summary>
        public static void UseProvider(DataBase database)
        {
            ArgumentNullException.ThrowIfNull(database);
            lock (_lock)
            {
                _instance = database;
            }
        }

        protected DataBase()
        {
        }

        public static DataBase GetInstance() => Instance;
    }
}
