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

        // Verificacion en dos pasos (SP_MFA.sql)
        public const string SP_MFA_SET_SECRET = "SP_MFA_SET_SECRET";
        public const string SP_MFA_ENABLE = "SP_MFA_ENABLE";
        public const string SP_MFA_ACCEPT_STEP = "SP_MFA_ACCEPT_STEP";
        public const string SP_MFA_USE_RECOVERY = "SP_MFA_USE_RECOVERY";
        public const string SP_MFA_RESET = "SP_MFA_RESET";

        // Roles y permisos (database/procedures/SP_PERMISSIONS.sql)
        public const string SP_LIST_ROUTES = "SP_LIST_ROUTES";
        public const string SP_LIST_ROLE_ROUTES = "SP_LIST_ROLE_ROUTES";
        public const string SP_SET_ROLE_ROUTES = "SP_SET_ROLE_ROUTES";
        public const string SP_ROLE_HAS_ROUTE = "SP_ROLE_HAS_ROUTE";

        // Administracion de roles (database/procedures/SP_ROLES_ADMIN.sql)
        public const string SP_LIST_ROLES_ADMIN = "SP_LIST_ROLES_ADMIN";
        public const string SP_INSERT_ROLE = "SP_INSERT_ROLE";
        public const string SP_UPDATE_ROLE = "SP_UPDATE_ROLE";
        public const string SP_UPDATE_ROLE_STATE = "SP_UPDATE_ROLE_STATE";

        // Pacientes (database/procedures/SP_PATIENTS.sql)
        public const string SP_LIST_PATIENTS = "SP_LIST_PATIENTS";
        public const string SP_GET_PATIENT = "SP_GET_PATIENT";
        public const string SP_INSERT_PATIENT = "SP_INSERT_PATIENT";
        public const string SP_UPDATE_PATIENT = "SP_UPDATE_PATIENT";
        public const string SP_UPDATE_PATIENT_STATE = "SP_UPDATE_PATIENT_STATE";
        public const string SP_LIST_PATIENT_CATALOGS = "SP_LIST_PATIENT_CATALOGS";
        public const string SP_LIST_PROVINCES = "SP_LIST_PROVINCES";
        public const string SP_LIST_DISTRICTS = "SP_LIST_DISTRICTS";

        // Permisos, duplicados y factores de riesgo (database/procedures/SP_PATIENT_RISK.sql)
        public const string SP_LIST_PATIENT_PERMISSIONS = "SP_LIST_PATIENT_PERMISSIONS";
        public const string SP_FIND_PATIENT_DUPLICATES = "SP_FIND_PATIENT_DUPLICATES";
        public const string SP_LIST_PATIENT_RISK_FACTORS = "SP_LIST_PATIENT_RISK_FACTORS";
        public const string SP_SAVE_PATIENT_RISK_FACTORS = "SP_SAVE_PATIENT_RISK_FACTORS";

        // Casos (database/procedures/SP_CASES.sql)
        public const string SP_LIST_CASES = "SP_LIST_CASES";
    }
}
