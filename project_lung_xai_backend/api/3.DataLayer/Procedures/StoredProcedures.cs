namespace _3.DataLayer.Procedures
{
    public static class StoredProcedures
    {
        // Autenticacion y menu
        public const string SP_VALIDATE_USER = "SP_VALIDATE_USER";
        public const string SP_GET_ROUTES = "SP_GET_ROUTES";
        public const string SP_GET_USER_BY_ID = "SP_GET_USER_BY_ID";

        // Administracion de usuarios (database/procedures/SP_USERS_ADMIN.sql)
        public const string SP_LIST_USERS = "SP_LIST_USERS";
        public const string SP_GET_ROLES = "SP_GET_ROLES";
        public const string SP_INSERT_USER = "SP_INSERT_USER";
        public const string SP_UPDATE_USER = "SP_UPDATE_USER";
        public const string SP_UPDATE_USER_STATE = "SP_UPDATE_USER_STATE";

        // Auditoria (database/procedures/SP_AUDIT.sql)
        public const string SP_INSERT_AUDIT = "SP_INSERT_AUDIT";
        public const string SP_LIST_AUDIT = "SP_LIST_AUDIT";

        // Sesiones (database/procedures/SP_SESSIONS.sql)
        public const string SP_REVOKE_USER_SESSIONS = "SP_REVOKE_USER_SESSIONS";

        // Bloqueo y ultimo acceso (database/procedures/SP_LOCKOUT.sql)
        public const string SP_REGISTER_LOGIN_FAILURE = "SP_REGISTER_LOGIN_FAILURE";
        public const string SP_REGISTER_LOGIN_SUCCESS = "SP_REGISTER_LOGIN_SUCCESS";
        public const string SP_UNLOCK_USER = "SP_UNLOCK_USER";
    }
}
