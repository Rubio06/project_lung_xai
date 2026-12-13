using _1.PresentationLayer.DTOs;
using _1.PresentationLayer.Security;
using _2.BusinessLayer.Interface;
using _3.DataLayer.Entities;
using _4.Common.Wrappers;
using Microsoft.AspNetCore.Mvc;

namespace _1.PresentationLayer.Controllers
{
    /// <summary>
    /// Pacientes. Solo para los roles que tienen la pantalla "patients" en "Roles y permisos"
    /// (el token ya es obligatorio por la politica por defecto).
    /// Los pacientes no se eliminan: se desactivan.
    /// </summary>
    [Route("system/patients")]
    [ApiController]
    [RequireRoute("patients")]
    public class PatientController : ControllerBase
    {
        private readonly IPatientBL _patientBL;

        public PatientController(IPatientBL patientBL)
        {
            _patientBL = patientBL;
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] PatientQueryDto query)
        {
            var result = await _patientBL.ListAsync(new PatientFilterEntities
            {
                search = query.search,
                state = query.state,
                page = query.page,
                page_size = query.page_size,
            });

            return Ok(new ApiResponse<object>(1, "Pacientes obtenidos", result));
        }

        [HttpGet("{cod_patient:int}")]
        public async Task<IActionResult> Get(int cod_patient)
        {
            var patient = await _patientBL.GetByIdAsync(cod_patient);
            return Ok(new ApiResponse<object>(1, "Paciente obtenido", patient));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SavePatientDto request)
        {
            var codPatient = await _patientBL.CreateAsync(ToEntity(request));

            return StatusCode(StatusCodes.Status201Created,
                new ApiResponse<object>(1, "Paciente registrado correctamente.", new { cod_patient = codPatient }));
        }

        [HttpPut("{cod_patient:int}")]
        public async Task<IActionResult> Update(int cod_patient, [FromBody] SavePatientDto request)
        {
            var patient = ToEntity(request);
            patient.cod_patient = cod_patient;
            await _patientBL.UpdateAsync(patient);

            return Ok(new ApiResponse<object>(1, "Paciente actualizado correctamente."));
        }

        [HttpPatch("{cod_patient:int}/state")]
        public async Task<IActionResult> ChangeState(int cod_patient, [FromBody] UpdatePatientStateDto request)
        {
            var active = request.active!.Value;
            await _patientBL.ChangeStateAsync(cod_patient, active);

            return Ok(new ApiResponse<object>(1,
                active ? "Paciente activado correctamente." : "Paciente desactivado correctamente."));
        }

        // ------------------------------------------------------------------ catalogos del formulario

        /// <summary>Tipos de documento (con su regla de validacion), tabaquismo y departamentos.</summary>
        [HttpGet("catalogs")]
        public async Task<IActionResult> Catalogs()
        {
            var catalogs = await _patientBL.GetCatalogsAsync();
            return Ok(new ApiResponse<object>(1, "Catálogos obtenidos", catalogs));
        }

        [HttpGet("ubigeo/departments/{cod_department}/provinces")]
        public async Task<IActionResult> Provinces(string cod_department)
        {
            var provinces = await _patientBL.GetProvincesAsync(cod_department);
            return Ok(new ApiResponse<object>(1, "Provincias obtenidas", provinces));
        }

        [HttpGet("ubigeo/provinces/{cod_province}/districts")]
        public async Task<IActionResult> Districts(string cod_province)
        {
            var districts = await _patientBL.GetDistrictsAsync(cod_province);
            return Ok(new ApiResponse<object>(1, "Distritos obtenidos", districts));
        }

        private static PatientSaveEntities ToEntity(SavePatientDto r) => new()
        {
            cod_document_type = r.cod_document_type,
            document_number = r.document_number,
            clinical_record = r.clinical_record,
            names = r.names,
            paternal_last_name = r.paternal_last_name,
            maternal_last_name = r.maternal_last_name,
            birth_date = r.birth_date!.Value,
            sex = r.sex,
            phone = r.phone,
            email = r.email,
            cod_district = r.cod_district,
            address = r.address,
            cod_smoking_status = r.cod_smoking_status,
            treating_physician = r.treating_physician,
            notes = r.notes,
        };
    }
}
