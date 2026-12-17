using _3.DataLayer.Entities;

namespace _3.DataLayer.Interface
{
    public interface IPatientDL
    {
        /// <summary>Solo los pacientes que <paramref name="cod_user"/> puede ver (ROLE_USER.data_scope).</summary>
        Task<PatientPageEntities> ListAsync(PatientFilterEntities filter, int cod_user);
        /// <returns>null si no existe o si <paramref name="cod_user"/> no puede verlo.</returns>
        Task<PatientEntities?> GetByIdAsync(int cod_patient, int cod_user);

        /// <returns>cod_patient creado (&gt; 0) o un codigo de <see cref="PatientDbResult"/>.</returns>
        Task<int> InsertAsync(PatientSaveEntities patient);

        /// <returns>cod_patient (&gt; 0) o un codigo de <see cref="PatientDbResult"/>.</returns>
        Task<int> UpdateAsync(PatientSaveEntities patient);

        /// <returns>
        /// cod_patient (&gt; 0), <see cref="PatientDbResult.PacienteNoExiste"/> o
        /// <see cref="PatientDbResult.TieneCasosAbiertos"/> al desactivar.
        /// </returns>
        Task<int> UpdateStateAsync(int cod_patient, string state, string user);

        /// <summary>Casos del paciente que <paramref name="cod_user"/> puede ver (abiertos primero).</summary>
        Task<List<PatientCaseEntities>> ListCasesAsync(int cod_patient, int cod_user);

        /// <summary>Permisos del usuario (ver PatientPermissions).</summary>
        Task<HashSet<string>> GetPermissionsAsync(int cod_user);

        /// <summary>Pacientes visibles con los mismos apellidos y fecha de nacimiento.</summary>
        Task<List<PatientEntities>> FindDuplicatesAsync(string paternal_last_name, string? maternal_last_name, DateTime birth_date, int cod_user);

        /// <summary>Todos los factores activos con la respuesta del paciente. No comprueba la visibilidad.</summary>
        Task<List<RiskFactorEntities>> ListRiskFactorsAsync(int cod_patient);

        /// <returns>cod_patient (&gt; 0) o <see cref="PatientDbResult.PacienteNoExiste"/>.</returns>
        Task<int> SaveRiskFactorsAsync(int cod_patient, List<RiskAnswerEntities> answers, string user);

        // Catalogos
        Task<PatientCatalogsEntities> GetCatalogsAsync();
        Task<List<CatalogItemEntities>> GetProvincesAsync(string cod_department);
        Task<List<CatalogItemEntities>> GetDistrictsAsync(string cod_province);
    }
}
