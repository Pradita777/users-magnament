using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using User.Api.Core.Dominio;
using User.Api.Core.Password;
using User.Api.Core.Db;
using User.Api.Core.Contratos;

namespace User.Api.Core.Servicios
{
    public class SaveUserBusiness
    {
        // User associated with this business operation
        public Dominio.User User { get; private set; }

        // Injected enum representing the service state
        public ServiceState State { get; private set; }

        /// <summary>
        /// Motivo del fallo, para que el controller no tenga que inventarse el mensaje.
        /// Null cuando la operación salió bien.
        /// </summary>
        public string? ErrorMessage { get; private set; }

        // Constructor that accepts a User at the start of the class
        public SaveUserBusiness(Dominio.User user, ServiceState initialState = ServiceState.Acepted)
        {
            User = user;
            State = initialState;
        }

        public void SetState(ServiceState state) => State = state;

        // Procesa la lógica del servicio y retorna el estado actual
        public ServiceState Process()
        {
            if (User == null)
            {
                ErrorMessage = "No se recibió ningún usuario.";
                State = ServiceState.Invalid;
                return State;
            }

            // Hash the user's password using the username as salt
            User.Password = PasswordHash.Generate(User.Username, User.Password);

            var db = DataBase.Instance;
            try
            {
                // Polimorfismo: db puede ser MemoryDatabase o FileDatabase,
                // esta clase no necesita saber cuál.
                db.ExecuteNonQuery(User);

                State = ServiceState.Acepted;
            }
            catch (InvalidUsernameException ex)
            {
                // Datos que el cliente puede corregir -> 400, no 409.
                ErrorMessage = ex.Message;
                State = ServiceState.Invalid;
            }
            catch (DuplicateUsernameException ex)
            {
                ErrorMessage = ex.Message;
                State = ServiceState.Rejected;
            }
            catch (Exception ex)
            {
                // Cualquier otro fallo de persistencia (disco lleno, permisos...).
                ErrorMessage = ex.Message;
                State = ServiceState.Rejected;
            }

            return State;
        }
    }
}