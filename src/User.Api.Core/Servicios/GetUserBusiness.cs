using System;
using User.Api.Core.Contratos;

namespace User.Api.Core.Servicios
{
    public class GetUserBusiness
    {
        // Delega en el motor activo (memoria o archivos): esta clase no sabe cuál es.
        public String Process(String? username)
        {
            var jsonResult = DataBase.Instance.GetJson(username);

            return jsonResult;
        }

    }
}
