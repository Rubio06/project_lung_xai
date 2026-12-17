namespace _4.Common.Constants
{
    /// <summary>Valores de ROLE_PERMISSION.permission (database/procedures/SP_PATIENT_RISK.sql).</summary>
    public static class PatientPermissions
    {
        /// <summary>Registrar pacientes y editar sus datos</summary>
        public const string Edit = "PATIENT_EDIT";
        /// <summary>Editar los factores de riesgo</summary>
        public const string Risk = "PATIENT_RISK";
        /// <summary>Activar / desactivar y corregir la identidad de un paciente con informes entregados</summary>
        public const string Manage = "PATIENT_MANAGE";
    }
}
