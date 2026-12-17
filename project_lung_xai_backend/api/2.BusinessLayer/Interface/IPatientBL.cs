using _3.DataLayer.Entities;

namespace _2.BusinessLayer.Interface
{
    /// <summary>
    /// Pacientes. Lanza excepciones de _4.Common.Exceptions:
    /// BusinessException (400), ForbiddenException (403), NotFoundException (404) y ConflictException (409).
    /// </summary>
    public interface IPatientBL
    {
        /// <summary>Listado paginado con busqueda. Lanza BusinessException si los filtros no son validos.</summary>
        Task<PatientPageEntities> ListAsync(PatientFilterEntities filter);

        Task<PatientEntities> GetByIdAsync(int cod_patient);

        /// <summary>Que puede hacer el usuario actual (ver PatientPermissions). Vacio = solo consulta.</summary>
        Task<HashSet<string>> GetPermissionsAsync();

        /// <summary>Pacientes con los mismos apellidos y fecha de nacimiento.</summary>
        Task<List<PatientEntities>> FindDuplicatesAsync(string paternal_last_name, string? maternal_last_name, DateTime birth_date);

        Task<List<RiskFactorEntities>> GetRiskFactorsAsync(int cod_patient);

        /// <summary>Guarda las respuestas. Si no es "si", se descarta el detalle.</summary>
        Task SaveRiskFactorsAsync(int cod_patient, List<RiskAnswerEntities> answers);

        /// <returns>cod_patient creado.</returns>
        Task<int> CreateAsync(PatientSaveEntities patient);

        Task UpdateAsync(PatientSaveEntities patient);

        /// <summary>
        /// Los pacientes no se eliminan: se desactivan para conservar sus casos.
        /// Lanza ConflictException si se intenta desactivar a uno con casos abiertos.
        /// </summary>
        Task ChangeStateAsync(int cod_patient, bool active);

        /// <summary>Historial de casos del paciente: solo los que el usuario puede ver.</summary>
        Task<List<PatientCaseEntities>> GetCasesAsync(int cod_patient);

        /// <summary>Tipos de documento (con su regla de validacion), tabaquismo y departamentos.</summary>
        Task<PatientCatalogsEntities> GetCatalogsAsync();

        Task<List<CatalogItemEntities>> GetProvincesAsync(string cod_department);

        Task<List<CatalogItemEntities>> GetDistrictsAsync(string cod_province);
    }
}
