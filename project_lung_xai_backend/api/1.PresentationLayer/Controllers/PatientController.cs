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

        /// <summary>Historial de casos del paciente (un medico tratante solo ve los que solicito).</summary>
        [HttpGet("{cod_patient:int}/cases")]
        public async Task<IActionResult> Cases(int cod_patient)
        {
            var cases = await _patientBL.GetCasesAsync(cod_patient);
            return Ok(new ApiResponse<object>(1, "Casos obtenidos", cases));
        }

        /// <summary>Que puede hacer el usuario en esta pantalla. La API lo vuelve a comprobar en cada accion.</summary>
        [HttpGet("permissions")]
        public async Task<IActionResult> Permissions()
        {
            var permissions = await _patientBL.GetPermissionsAsync();
            return Ok(new ApiResponse<object>(1, "Permisos obtenidos", permissions));
        }

        /// <summary>Posibles duplicados. Es POST para que los datos del paciente no queden en la URL ni en los logs.</summary>
        [HttpPost("duplicates")]
        public async Task<IActionResult> Duplicates([FromBody] FindDuplicatesDto request)
        {
            var patients = await _patientBL.FindDuplicatesAsync(request.paternal_last_name, request.maternal_last_name, request.birth_date!.Value);
            return Ok(new ApiResponse<object>(1, "Búsqueda realizada", patients));
        }

        [HttpGet("{cod_patient:int}/risk-factors")]
        public async Task<IActionResult> RiskFactors(int cod_patient)
        {
            var factors = await _patientBL.GetRiskFactorsAsync(cod_patient);
            return Ok(new ApiResponse<object>(1, "Factores de riesgo obtenidos", factors));
        }

        [HttpPut("{cod_patient:int}/risk-factors")]
        public async Task<IActionResult> SaveRiskFactors(int cod_patient, [FromBody] SaveRiskFactorsDto request)
        {
            await _patientBL.SaveRiskFactorsAsync(cod_patient, request.factors.Select(f => new RiskAnswerEntities
            {
                cod_factor = f.cod_factor,
                answer = f.answer,
                smoking_status = f.smoking_status,
                detail = f.detail,
                occupation = f.occupation,
                years = f.years,
                event_year = f.event_year,
                cigarettes_per_day = f.cigarettes_per_day,
            }).ToList());

            return Ok(new ApiResponse<object>(1, "Factores de riesgo guardados."));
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
            treating_physician = r.treating_physician,
            notes = r.notes,
            confirm_duplicate = r.confirm_duplicate,
            identity_reason = r.identity_reason,
        };
    }
}
