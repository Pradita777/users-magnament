using System.ComponentModel.DataAnnotations;

namespace User.Api.Core.Contratos
{
    /// <summary>
    /// Body de POST /api/v1/users/ValidateUser.
    /// Es un DTO y no la entidad Dominio.User: el cliente solo debe mandar
    /// credenciales, no un usuario completo con Id, email y fecha de nacimiento.
    /// [Required] lo valida [ApiController] solo -> 400 sin escribir un if.
    /// </summary>
    public sealed class ValidateUserRequest
    {
        [Required(ErrorMessage = "El username es obligatorio.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        public string Password { get; set; } = string.Empty;
    }
}
