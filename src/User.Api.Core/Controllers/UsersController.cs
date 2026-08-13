using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using User.Api.Core.Contratos;
using User.Api.Core.Servicios;

namespace User.Api.Core.Controllers
{
    /// <summary>
    /// Traduce HTTP -> servicios de negocio. No contiene lógica de negocio:
    /// cada acción delega en su clase *Business y mapea el resultado a un status code.
    /// </summary>
    [ApiController]
    [Route("api/v1/users")]          // "users" en plural: es una COLECCIÓN
    [Produces("application/json")]
    public sealed class UsersController : ControllerBase
    {
        private readonly CreateUserBusiness _createUser;
        private readonly GetUserBusiness _getUser;
        private readonly ValidateUserBusiness _validateUser;

        public UsersController(
            CreateUserBusiness createUser,
            GetUserBusiness getUser,
            ValidateUserBusiness validateUser)
        {
            _createUser = createUser;
            _getUser = getUser;
            _validateUser = validateUser;
        }

        /// <summary>
        /// POST /api/v1/users/GenerateUser
        /// Consume randomuser.me y devuelve el usuario mapeado SIN guardarlo,
        /// para que el cliente lo revise y luego lo mande a SaveUser.
        /// </summary>
        [HttpPost("GenerateUser")]
        [ProducesResponseType<Dominio.User>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<ActionResult<Dominio.User>> GenerateUser()
        {
            var user = await _createUser.Process();

            return user is null
                ? Problem("randomuser.me no devolvió resultados.",
                          statusCode: StatusCodes.Status502BadGateway)
                : Ok(user);
        }

        /// <summary>
        /// GET /api/v1/users/GetUsers?username=xxx
        /// Sin username devuelve la lista completa; con username, ese usuario.
        /// </summary>
        [HttpGet("GetUsers")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult GetUsers([FromQuery] string? username)
        {
            var json = _getUser.Process(username);

            // Content y no Ok: Process ya devuelve una cadena JSON.
            // Ok(json) la serializaría de nuevo y llegaría escapada al cliente.
            return Content(json, "application/json");
        }

        /// <summary>
        /// POST /api/v1/users/SaveUser
        /// Persiste el usuario. SaveUserBusiness hashea la contraseña y controla duplicados.
        /// </summary>
        [HttpPost("SaveUser")]
        [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public ActionResult<UserDto> SaveUser([FromBody] Dominio.User user)
        {
            // SaveUserBusiness recibe el User en el constructor: es un objeto por
            // operación, no un servicio reutilizable, por eso no va en el contenedor DI.
            var negocio = new SaveUserBusiness(user);
            var state = negocio.Process();

            return state switch
            {
                // UserDto y no user: la respuesta no debe incluir la contraseña.
                ServiceState.Acepted => CreatedAtAction(
                    nameof(GetUsers),
                    new { username = user.Username },
                    UserDto.From(user)),

                // El cliente mandó datos que no sirven y puede corregirlos.
                ServiceState.Invalid => BadRequest(new { message = negocio.ErrorMessage }),

                // Conflicto con el estado actual: el username ya está tomado.
                _ => Conflict(new { message = negocio.ErrorMessage })
            };
        }

        /// <summary>
        /// POST /api/v1/users/ValidateUser
        /// Valida credenciales: 404 si el usuario no existe, 403 si la clave no
        /// coincide, 200 si todo está bien.
        /// </summary>
        [HttpPost("ValidateUser")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult ValidateUser([FromBody] ValidateUserRequest request)
        {
            var state = _validateUser.Process(request.Username, request.Password);

            return state switch
            {
                ValidationState.Valid => Ok(new
                {
                    username = request.Username,
                    message = "Credenciales válidas."
                }),

                ValidationState.NotFound => NotFound(new
                {
                    message = $"No existe un usuario con username '{request.Username}'."
                }),

                // Problem() y no Forbid(): Forbid() delega en el sistema de
                // autenticación, que aquí no está configurado, y lanzaría excepción.
                _ => Problem("La contraseña no coincide.",
                             statusCode: StatusCodes.Status403Forbidden)
            };
        }
    }
}
