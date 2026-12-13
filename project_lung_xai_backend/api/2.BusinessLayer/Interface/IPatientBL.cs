using _3.DataLayer.Entities;

namespace _2.BusinessLayer.Interface
{
    /// <summary>
    /// Pacientes. Lanza excepciones de _4.Common.Exceptions:
    /// BusinessException (400), ConflictException (409) y NotFoundException (404).
    /// </summary>
    public interface IPatientBL
    {
        /// <summary>Listado paginado con busqueda. Lanza BusinessException si los filtros no son validos.</summary>
        Task<PatientPageEntities> ListAsync(PatientFilterEntities filter);

        Task<PatientEntities> GetByIdAsync(int cod_patient);

        /// <returns>cod_patient creado.</returns>
        Task<int> CreateAsync(PatientSaveEntities patient);

        Task UpdateAsync(PatientSaveEntities patient);

        /// <summary>Los pacientes no se eliminan: se desactivan para conservar sus casos.</summary>
        Task ChangeStateAsync(int cod_patient, bool active);

        /// <summary>Tipos de documento (con su regla de validacion), tabaquismo y departamentos.</summary>
        Task<PatientCatalogsEntities> GetCatalogsAsync();

        Task<List<CatalogItemEntities>> GetProvincesAsync(string cod_department);

        Task<List<CatalogItemEntities>> GetDistrictsAsync(string cod_province);
    }
}
