using _2.BusinessLayer.Interface;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _4.Common.Constants;
using _4.Common.Exceptions;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace _2.BusinessLayer.Services
{
    public class PatientBL : IPatientBL
    {
        // Tabla afectada, para AUDIT_LOG.entity
        private const string Entity = "PATIENT";
        private const int MaxAgeYears = 120;
        // CASE_STATUS.cod_status: informe firmado y entregado
        private const string CasoEntregado = "ENT";

        // Los patrones de DOCUMENT_TYPE vienen de la base de datos: se limita su tiempo de evaluacion
        private static readonly TimeSpan PatternTimeout = TimeSpan.FromMilliseconds(200);

        private static readonly Regex ClinicalRecordRegex = new(@"^[A-Z0-9-]{1,30}$", RegexOptions.Compiled);
        private static readonly Regex PersonNameRegex = new(@"^[\p{L}][\p{L} '.-]*$", RegexOptions.Compiled);
        private static readonly Regex PhoneRegex = new(@"^\+?[0-9 ]{6,20}$", RegexOptions.Compiled);
        private static readonly Regex DepartmentRegex = new(@"^\d{2}$", RegexOptions.Compiled);
        private static readonly Regex ProvinceRegex = new(@"^\d{4}$", RegexOptions.Compiled);
        private static readonly Regex DistrictRegex = new(@"^\d{6}$", RegexOptions.Compiled);

        private readonly IPatientDL _patientDL;
        private readonly IAuditService _audit;
        private readonly IAuditContext _context;

        public PatientBL(IPatientDL patientDL, IAuditService audit, IAuditContext context)
        {
            _patientDL = patientDL;
            _audit = audit;
            _context = context;
        }

        public Task<PatientPageEntities> ListAsync(PatientFilterEntities filter)
        {
            if (filter.page < 1) throw new BusinessException("La página debe ser mayor o igual a 1.");
            if (filter.page_size is < 1 or > 100) throw new BusinessException("El tamaño de página debe estar entre 1 y 100.");

            filter.search = string.IsNullOrWhiteSpace(filter.search) ? null : NormalizeText(filter.search);
            if (filter.search?.Length > 100) throw new BusinessException("La búsqueda es demasiado larga.");

            filter.state = string.IsNullOrWhiteSpace(filter.state) ? null : filter.state.Trim().ToUpperInvariant();
            if (filter.state is not null and not (UserStates.Activo or UserStates.Inactivo))
                throw new BusinessException("El estado no es válido.");

            return _patientDL.ListAsync(filter, CurrentUserId);
        }

        public async Task<PatientEntities> GetByIdAsync(int cod_patient) =>
            await _patientDL.GetByIdAsync(cod_patient, CurrentUserId) ?? throw new NotFoundException("El paciente no existe.");

        public Task<HashSet<string>> GetPermissionsAsync() => _patientDL.GetPermissionsAsync(CurrentUserId);

        public async Task<List<PatientEntities>> FindDuplicatesAsync(string paternal_last_name, string? maternal_last_name, DateTime birth_date)
        {
            await RequireAsync(PatientPermissions.Edit, "Tu rol no permite registrar pacientes.");
            return await _patientDL.FindDuplicatesAsync(NormalizeText(paternal_last_name), Optional(maternal_last_name), birth_date, CurrentUserId);
        }

        public async Task<int> CreateAsync(PatientSaveEntities patient)
        {
            await RequireAsync(PatientPermissions.Edit, "Tu rol no permite registrar pacientes.");
            Normalize(patient);
            await ValidateAsync(patient);

            if (!patient.confirm_duplicate)
            {
                var similar = await _patientDL.FindDuplicatesAsync(patient.paternal_last_name, patient.maternal_last_name, patient.birth_date, CurrentUserId);
                // Si ademas es el mismo documento, el SP responde con el error exacto
                var sameDocument = similar.Any(p => p.cod_document_type == patient.cod_document_type && p.document_number == patient.document_number);
                if (similar.Count > 0 && !sameDocument)
                    throw new ConflictException("Puede que ya esté registrado: hay un paciente con los mismos apellidos y fecha de nacimiento. Confirma que es otra persona.");
            }

            var result = await _patientDL.InsertAsync(patient);
            ThrowIfError(result);

            await _audit.LogAsync(AuditCategories.Pacientes, AuditActions.PacienteCreado, true, Entity, result.ToString(),
                $"Paciente {Identity(patient)}");
            return result;
        }

        public async Task UpdateAsync(PatientSaveEntities patient)
        {
            var permissions = await RequireAsync(PatientPermissions.Edit, "Tu rol no permite editar los datos del paciente.");
            Normalize(patient);
            await ValidateAsync(patient);
            patient.can_fix_identity = permissions.Contains(PatientPermissions.Manage);

            var before = await _patientDL.GetByIdAsync(patient.cod_patient, CurrentUserId)
                         ?? throw new NotFoundException("El paciente no existe.");

            ThrowIfError(await _patientDL.UpdateAsync(patient));

            // En la auditoria solo se nombran los campos clinicos y de contacto que cambiaron, no sus valores
            var changes = new List<string>();
            if (patient.identity_reason != null) changes.Add($"Motivo del cambio de identidad: {patient.identity_reason}");
            if (before.cod_document_type != patient.cod_document_type || before.document_number != patient.document_number)
                changes.Add($"Documento: {before.cod_document_type} {before.document_number} → {patient.cod_document_type} {patient.document_number}");
            if ((before.clinical_record ?? "") != (patient.clinical_record ?? ""))
                changes.Add($"Historia clínica: {before.clinical_record ?? "(vacía)"} → {patient.clinical_record ?? "(vacía)"}");
            var beforeName = FullName(before.paternal_last_name, before.maternal_last_name, before.names);
            var afterName = FullName(patient.paternal_last_name, patient.maternal_last_name, patient.names);
            if (beforeName != afterName) changes.Add($"Nombre: {beforeName} → {afterName}");
            if (before.birth_date.Date != patient.birth_date.Date) changes.Add("fecha de nacimiento");
            if (before.sex != patient.sex) changes.Add("sexo");
            if ((before.phone ?? "") != (patient.phone ?? "") || (before.email ?? "") != (patient.email ?? ""))
                changes.Add("datos de contacto");
            if ((before.cod_district ?? "") != (patient.cod_district ?? "") || (before.address ?? "") != (patient.address ?? ""))
                changes.Add("ubicación");
            if ((before.treating_physician ?? "") != (patient.treating_physician ?? "")) changes.Add("médico tratante");
            if ((before.notes ?? "") != (patient.notes ?? "")) changes.Add("observaciones");

            await _audit.LogAsync(AuditCategories.Pacientes, AuditActions.PacienteEditado, true, Entity, patient.cod_patient.ToString(),
                changes.Count == 0 ? $"Paciente {Identity(patient)} · sin cambios" : $"Paciente {Identity(patient)} · {string.Join("; ", changes)}");
        }

        public async Task ChangeStateAsync(int cod_patient, bool active)
        {
            await RequireAsync(PatientPermissions.Manage, "Tu rol no permite activar ni desactivar pacientes.");
            var patient = await _patientDL.GetByIdAsync(cod_patient, CurrentUserId)
                          ?? throw new NotFoundException("El paciente no existe.");

            ThrowIfError(await _patientDL.UpdateStateAsync(cod_patient,
                active ? UserStates.Activo : UserStates.Inactivo, CurrentUser));

            await _audit.LogAsync(AuditCategories.Pacientes,
                active ? AuditActions.PacienteActivado : AuditActions.PacienteDesactivado, true, Entity, cod_patient.ToString(),
                $"Paciente {patient.cod_document_type} {patient.document_number} · " +
                FullName(patient.paternal_last_name, patient.maternal_last_name, patient.names));
        }

        public async Task<List<PatientCaseEntities>> GetCasesAsync(int cod_patient)
        {
            _ = await _patientDL.GetByIdAsync(cod_patient, CurrentUserId)
                ?? throw new NotFoundException("El paciente no existe.");

            var cases = await _patientDL.ListCasesAsync(cod_patient, CurrentUserId);

            // Hasta que se entrega el informe, el diagnostico aun puede cambiar: no se muestra
            foreach (var item in cases.Where(c => c.cod_status != CasoEntregado))
                item.final_class_name = null;

            return cases;
        }

        // ------------------------------------------------------------------ factores de riesgo

        public async Task<List<RiskFactorEntities>> GetRiskFactorsAsync(int cod_patient)
        {
            await GetByIdAsync(cod_patient); // 404 si no existe o no puede verlo
            return await _patientDL.ListRiskFactorsAsync(cod_patient);
        }

        public async Task SaveRiskFactorsAsync(int cod_patient, List<RiskAnswerEntities> answers)
        {
            await RequireAsync(PatientPermissions.Risk, "Tu rol no permite editar los factores de riesgo.");
            var patient = await GetByIdAsync(cod_patient);
            var current = await _patientDL.ListRiskFactorsAsync(cod_patient);

            if (answers.GroupBy(a => a.cod_factor).Any(g => g.Count() > 1))
                throw new BusinessException("Hay un factor de riesgo repetido.");

            var clean = new List<RiskAnswerEntities>();
            var changed = new List<string>();
            foreach (var answer in answers)
            {
                var factor = current.FirstOrDefault(f => f.cod_factor == answer.cod_factor)
                             ?? throw new BusinessException("Uno de los factores de riesgo no es válido.");
                var item = CleanAnswer(factor, answer, patient.birth_date);
                clean.Add(item);
                if (!SameAnswer(factor, item)) changed.Add(factor.name);
            }
            if (changed.Count == 0) return;

            ThrowIfError(await _patientDL.SaveRiskFactorsAsync(cod_patient, clean, CurrentUser));

            // Solo se nombran los factores que cambiaron, no las respuestas
            await _audit.LogAsync(AuditCategories.Pacientes, AuditActions.PacienteFactores, true, Entity, cod_patient.ToString(),
                $"Paciente {patient.cod_document_type} {patient.document_number} · {string.Join("; ", changed)}");
        }

        /// <summary>Deja solo los datos que pide ese factor, ya validados.</summary>
        private static RiskAnswerEntities CleanAnswer(RiskFactorEntities factor, RiskAnswerEntities answer, DateTime birthDate)
        {
            var value = Optional(answer.answer)?.ToUpperInvariant();
            if (value is not (null or "S" or "N" or "X"))
                throw new BusinessException($"{factor.name}: la respuesta no es válida.");

            var item = new RiskAnswerEntities { cod_factor = factor.cod_factor, answer = value };
            if (value != "S") return item;

            if (factor.is_smoking)
            {
                item.smoking_status = Optional(answer.smoking_status)?.ToUpperInvariant();
                if (item.smoking_status is not ("EXF" or "ACT"))
                    throw new BusinessException($"{factor.name}: indica si es fumador actual o exfumador.");
                item.cigarettes_per_day = answer.cigarettes_per_day;
                if (item.cigarettes_per_day is < 1 or > 200)
                    throw new BusinessException($"{factor.name}: los cigarrillos por día deben estar entre 1 y 200.");
            }
            if (factor.detail_label != null) item.detail = Optional(answer.detail);
            if (item.detail?.Length > 150) throw new BusinessException($"{factor.name}: el detalle no puede superar los 150 caracteres.");
            if (factor.ask_occupation) item.occupation = Optional(answer.occupation);
            if (item.occupation?.Length > 100) throw new BusinessException($"{factor.name}: la ocupación no puede superar los 100 caracteres.");

            var today = DateTime.Today;
            if (factor.ask_years) item.years = answer.years;
            if (item.years < 0 || item.years > today.Year - birthDate.Year)
                throw new BusinessException($"{factor.name}: los años no pueden superar la edad del paciente.");
            if (factor.ask_event_year) item.event_year = answer.event_year;
            if (item.event_year < birthDate.Year || item.event_year > today.Year)
                throw new BusinessException($"{factor.name}: el año debe estar entre {birthDate.Year} y {today.Year}.");
            return item;
        }

        private static bool SameAnswer(RiskAnswerEntities a, RiskAnswerEntities b) =>
            a.answer == b.answer && a.smoking_status == b.smoking_status && a.detail == b.detail && a.occupation == b.occupation &&
            a.years == b.years && a.event_year == b.event_year && a.cigarettes_per_day == b.cigarettes_per_day;

        // ------------------------------------------------------------------ catalogos

        public Task<PatientCatalogsEntities> GetCatalogsAsync() => _patientDL.GetCatalogsAsync();

        public Task<List<CatalogItemEntities>> GetProvincesAsync(string cod_department)
        {
            if (!DepartmentRegex.IsMatch(cod_department ?? ""))
                throw new BusinessException("El código de departamento debe tener 2 dígitos.");
            return _patientDL.GetProvincesAsync(cod_department!);
        }

        public Task<List<CatalogItemEntities>> GetDistrictsAsync(string cod_province)
        {
            if (!ProvinceRegex.IsMatch(cod_province ?? ""))
                throw new BusinessException("El código de provincia debe tener 4 dígitos.");
            return _patientDL.GetDistrictsAsync(cod_province!);
        }

        // ------------------------------------------------------------------ validacion

        private string CurrentUser => _context.Username ?? "desconocido";

        /// <summary>
        /// Usuario del token. Define que pacientes ve (un medico tratante solo los suyos):
        /// si no se puede leer, se corta la peticion en vez de mostrar datos de mas.
        /// </summary>
        private int CurrentUserId => _context.UserId
            ?? throw new UnauthorizedAccessException("No se pudo identificar al usuario de la sesión.");

        /// <summary>Comprueba un permiso del usuario y devuelve todos los que tiene.</summary>
        private async Task<HashSet<string>> RequireAsync(string permission, string message)
        {
            var permissions = await _patientDL.GetPermissionsAsync(CurrentUserId);
            return permissions.Contains(permission) ? permissions : throw new ForbiddenException(message);
        }

        private void Normalize(PatientSaveEntities p)
        {
            p.cod_document_type = (p.cod_document_type ?? string.Empty).Trim().ToUpperInvariant();
            p.document_number = Regex.Replace(p.document_number ?? string.Empty, @"\s+", "").ToUpperInvariant();
            p.clinical_record = Optional(p.clinical_record)?.Replace(" ", "").ToUpperInvariant();
            p.names = NormalizeText(p.names);
            p.paternal_last_name = NormalizeText(p.paternal_last_name);
            p.maternal_last_name = Optional(p.maternal_last_name);
            p.sex = (p.sex ?? string.Empty).Trim().ToUpperInvariant();
            p.phone = Optional(p.phone);
            p.email = Optional(p.email)?.ToLowerInvariant();
            p.cod_district = Optional(p.cod_district);
            p.address = Optional(p.address);
            p.treating_physician = Optional(p.treating_physician);
            p.notes = string.IsNullOrWhiteSpace(p.notes) ? null : p.notes.Trim();
            p.identity_reason = Optional(p.identity_reason);
            p.user = CurrentUser;
        }

        private async Task ValidateAsync(PatientSaveEntities p)
        {
            // Regla del numero segun el tipo: viene del catalogo DOCUMENT_TYPE
            var catalogs = await _patientDL.GetCatalogsAsync();
            var docType = catalogs.document_types.FirstOrDefault(d => d.cod_document_type == p.cod_document_type)
                          ?? throw new BusinessException("Selecciona un tipo de documento válido.");

            bool documentOk;
            try
            {
                documentOk = Regex.IsMatch(p.document_number, docType.validation_pattern, RegexOptions.None, PatternTimeout);
            }
            catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
            {
                throw new InvalidOperationException($"El patrón de validación de {docType.cod_document_type} no es válido.", ex);
            }
            if (!documentOk)
                throw new BusinessException($"El número de {docType.name} debe tener {docType.validation_hint}.");

            if (p.clinical_record != null && !ClinicalRecordRegex.IsMatch(p.clinical_record))
                throw new BusinessException("La historia clínica solo admite letras, números y guiones (máximo 30).");

            if (p.names.Length is < 2 or > 100 || !PersonNameRegex.IsMatch(p.names))
                throw new BusinessException("Los nombres deben tener entre 2 y 100 letras.");
            if (p.paternal_last_name.Length is < 2 or > 75 || !PersonNameRegex.IsMatch(p.paternal_last_name))
                throw new BusinessException("El apellido paterno debe tener entre 2 y 75 letras.");
            if (p.maternal_last_name != null && (p.maternal_last_name.Length is < 2 or > 75 || !PersonNameRegex.IsMatch(p.maternal_last_name)))
                throw new BusinessException("El apellido materno debe tener entre 2 y 75 letras.");

            var today = DateTime.Today;
            if (p.birth_date.Date > today)
                throw new BusinessException("La fecha de nacimiento no puede ser futura.");
            if (p.birth_date.Date < today.AddYears(-MaxAgeYears))
                throw new BusinessException($"La fecha de nacimiento no puede ser de hace más de {MaxAgeYears} años.");

            if (!PatientCodes.Sexes.Contains(p.sex))
                throw new BusinessException("Selecciona el sexo del paciente.");

            if (p.phone != null && !PhoneRegex.IsMatch(p.phone))
                throw new BusinessException("El teléfono debe tener entre 6 y 20 dígitos.");

            if (p.email != null && (p.email.Length > 150 || !IsValidEmail(p.email)))
                throw new BusinessException("El correo electrónico no es válido.");

            if (p.cod_district != null && !DistrictRegex.IsMatch(p.cod_district))
                throw new BusinessException("El distrito no es válido.");

            if (p.address?.Length > 250)
                throw new BusinessException("La dirección no puede superar los 250 caracteres.");

            if (p.treating_physician?.Length > 150)
                throw new BusinessException("El nombre del médico tratante no puede superar los 150 caracteres.");

            if (p.notes?.Length > 500)
                throw new BusinessException("Las observaciones no pueden superar los 500 caracteres.");
            if (p.identity_reason != null && p.identity_reason.Length is < 5 or > 300)
                throw new BusinessException("El motivo del cambio de identidad debe tener entre 5 y 300 caracteres.");
            // Que el distrito exista lo comprueba la base de datos (SP_VALIDATE_PATIENT)
        }

        private static string NormalizeText(string? value) => Regex.Replace((value ?? string.Empty).Trim(), @"\s+", " ");

        private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : NormalizeText(value);

        private static bool IsValidEmail(string email) =>
            MailAddress.TryCreate(email, out var address) && address.Address == email && address.Host.Contains('.');

        /// <summary>"Pérez Gómez, María"</summary>
        private static string FullName(string paternal, string? maternal, string names) =>
            $"{paternal}{(maternal != null ? " " + maternal : "")}, {names}";

        private static string Identity(PatientSaveEntities p) =>
            $"{p.cod_document_type} {p.document_number} · {FullName(p.paternal_last_name, p.maternal_last_name, p.names)}";

        /// <summary>Convierte los codigos de los SP en excepciones de negocio.</summary>
        private static void ThrowIfError(int result)
        {
            switch (result)
            {
                case PatientDbResult.DocumentoExiste:
                    throw new ConflictException("Ya existe un paciente con ese documento.");
                case PatientDbResult.HistoriaClinicaExiste:
                    throw new ConflictException("Ya existe un paciente con esa historia clínica.");
                case PatientDbResult.Duplicado:
                    throw new ConflictException("El documento o la historia clínica ya están registrados.");
                case PatientDbResult.TipoDocumentoInvalido:
                    throw new BusinessException("Selecciona un tipo de documento válido.");
                case PatientDbResult.DistritoInvalido:
                    throw new BusinessException("El distrito seleccionado no existe.");
                case PatientDbResult.IdentidadProtegida:
                    throw new ForbiddenException("Identidad protegida: el paciente tiene un informe entregado. Pide la corrección al jefe de Patología.");
                case PatientDbResult.FaltaMotivoIdentidad:
                    throw new BusinessException("Indica el motivo del cambio de identidad: el paciente tiene un informe entregado.");
                case PatientDbResult.TieneCasosAbiertos:
                    throw new ConflictException("No se puede desactivar: el paciente tiene casos abiertos. Deben entregarse o anularse primero.");
                case PatientDbResult.PacienteNoExiste:
                    throw new NotFoundException("El paciente no existe.");
                case <= 0:
                    throw new InvalidOperationException($"Resultado inesperado de la base de datos: {result}");
            }
        }
    }
}
