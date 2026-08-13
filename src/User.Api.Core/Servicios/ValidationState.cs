namespace User.Api.Core.Servicios
{
    // ServiceState solo distingue Acepted/Rejected; validar credenciales tiene
    // tres desenlaces distintos porque cada uno mapea a un status code distinto.
    public enum ValidationState
    {
        NotFound = 0,
        InvalidPassword = 1,
        Valid = 2
    }
}
