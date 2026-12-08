namespace _4.Common.Constants
{
    /// <summary>
    /// Codigos de ROLE_USER.cod_role. Son string porque se comparan con el claim de rol del JWT
    /// ([Authorize(Roles = Roles.Administrador)]).
    /// </summary>
    public static class Roles
    {
        public const string Administrador = "1";
        public const string Medico = "2";
        public const string Investigador = "3";

        public const int AdministradorId = 1;
    }
}
