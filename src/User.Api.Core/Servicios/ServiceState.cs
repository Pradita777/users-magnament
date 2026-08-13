namespace User.Api.Core.Servicios
{
    public enum ServiceState
    {
        Acepted = 0,

        // El servidor no pudo aceptar la operación por el estado actual
        // (username ya en uso) -> 409 Conflict.
        Rejected = 1,

        // Los datos que envió el cliente no son utilizables -> 400 Bad Request.
        Invalid = 2
    }
}