using _3.DataLayer.Database;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Procedures;
using Microsoft.Data.SqlClient;
using System.Data;

namespace _3.DataLayer.Repositories
{
    public class PatientDL : BaseDL, IPatientDL
    {
        // Errores de SQL Server por clave unica / indice unico repetido
        private const int SqlUniqueConstraint = 2627;
        private const int SqlUniqueIndex = 2601;

        public PatientDL(ISqlConnectionFactory connectionFactory) : base(connectionFactory)
        {
        }

        public async Task<PatientPageEntities> ListAsync(PatientFilterEntities filter, int cod_user)
        {
            var result = new PatientPageEntities { page = filter.page, page_size = filter.page_size };

            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_LIST_PATIENTS);
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;
            command.Parameters.Add("@search", SqlDbType.NVarChar, 100).Value = Db(filter.search);
            command.Parameters.Add("@state", SqlDbType.VarChar, 3).Value = Db(filter.state);
            command.Parameters.Add("@page", SqlDbType.Int).Value = filter.page;
            command.Parameters.Add("@page_size", SqlDbType.Int).Value = filter.page_size;

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.total = Convert.ToInt32(reader["total_rows"]);
                result.items.Add(Read(reader));
            }

            return result;
        }

        public async Task<PatientEntities?> GetByIdAsync(int cod_patient, int cod_user)
        {
            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_GET_PATIENT);
            command.Parameters.Add("@cod_patient", SqlDbType.Int).Value = cod_patient;
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;

            using var reader = await command.ExecuteReaderAsync();
            return await reader.ReadAsync() ? Read(reader) : null;
        }

        public async Task<int> InsertAsync(PatientSaveEntities patient)
        {
            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_INSERT_PATIENT);
            AddSaveParameters(command, patient);

            return await ExecuteResultAsync(command);
        }

        public async Task<int> UpdateAsync(PatientSaveEntities patient)
        {
            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_UPDATE_PATIENT);
            command.Parameters.Add("@cod_patient", SqlDbType.Int).Value = patient.cod_patient;
            AddSaveParameters(command, patient);

            return await ExecuteResultAsync(command);
        }

        public async Task<int> UpdateStateAsync(int cod_patient, string state, string user)
        {
            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_UPDATE_PATIENT_STATE);
            command.Parameters.Add("@cod_patient", SqlDbType.Int).Value = cod_patient;
            command.Parameters.Add("@state", SqlDbType.VarChar, 3).Value = state;
            command.Parameters.Add("@user", SqlDbType.VarChar, 100).Value = user;

            return await ExecuteResultAsync(command);
        }

        // ------------------------------------------------------------------ catalogos

        public async Task<PatientCatalogsEntities> GetCatalogsAsync()
        {
            var catalogs = new PatientCatalogsEntities();

            using var cn = await OpenConnectionAsync();
            using var command = StoredProcedure(cn, StoredProcedures.SP_LIST_PATIENT_CATALOGS);
            using var reader = await command.ExecuteReaderAsync();

            // 1) tipos de documento
            while (await reader.ReadAsync())
            {
                catalogs.document_types.Add(new DocumentTypeEntities
                {
                    cod_document_type = reader["cod_document_type"].ToString()!.Trim(),
                    name = reader["name"].ToString()!,
                    validation_pattern = reader["validation_pattern"].ToString()!,
                    validation_hint = reader["validation_hint"].ToString()!,
                });
            }

            // 2) tabaquismo
            await reader.NextResultAsync();
            while (await reader.ReadAsync())
                catalogs.smoking_statuses.Add(Item(reader, "cod_smoking_status"));

            // 3) departamentos
            await reader.NextResultAsync();
            while (await reader.ReadAsync())
                catalogs.departments.Add(Item(reader, "cod_department"));

            return catalogs;
        }

        public Task<List<CatalogItemEntities>> GetProvincesAsync(string cod_department) =>
            ListItemsAsync(StoredProcedures.SP_LIST_PROVINCES, "@cod_department", 2, cod_department, "cod_province");

        public Task<List<CatalogItemEntities>> GetDistrictsAsync(string cod_province) =>
            ListItemsAsync(StoredProcedures.SP_LIST_DISTRICTS, "@cod_province", 4, cod_province, "cod_district");

        private async Task<List<CatalogItemEntities>> ListItemsAsync(string procedure, string parameter, int size,
                                                                     string value, string codeColumn)
        {
            var items = new List<CatalogItemEntities>();

            using var cn = await OpenConnectionAsync();
            using var command = StoredProcedure(cn, procedure);
            command.Parameters.Add(parameter, SqlDbType.Char, size).Value = value;

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                items.Add(Item(reader, codeColumn));

            return items;
        }

        // ------------------------------------------------------------------ ayudas

        private static void AddSaveParameters(SqlCommand command, PatientSaveEntities p)
        {
            command.Parameters.Add("@cod_document_type", SqlDbType.VarChar, 3).Value = p.cod_document_type;
            command.Parameters.Add("@document_number", SqlDbType.VarChar, 20).Value = p.document_number;
            command.Parameters.Add("@clinical_record", SqlDbType.VarChar, 30).Value = Db(p.clinical_record);
            command.Parameters.Add("@names", SqlDbType.NVarChar, 100).Value = p.names;
            command.Parameters.Add("@paternal_last_name", SqlDbType.NVarChar, 75).Value = p.paternal_last_name;
            command.Parameters.Add("@maternal_last_name", SqlDbType.NVarChar, 75).Value = Db(p.maternal_last_name);
            command.Parameters.Add("@birth_date", SqlDbType.Date).Value = p.birth_date.Date;
            command.Parameters.Add("@sex", SqlDbType.Char, 1).Value = p.sex;
            command.Parameters.Add("@phone", SqlDbType.VarChar, 20).Value = Db(p.phone);
            command.Parameters.Add("@email", SqlDbType.VarChar, 150).Value = Db(p.email);
            command.Parameters.Add("@cod_district", SqlDbType.Char, 6).Value = Db(p.cod_district);
            command.Parameters.Add("@address", SqlDbType.NVarChar, 250).Value = Db(p.address);
            command.Parameters.Add("@cod_smoking_status", SqlDbType.VarChar, 3).Value = Db(p.cod_smoking_status);
            command.Parameters.Add("@treating_physician", SqlDbType.NVarChar, 150).Value = Db(p.treating_physician);
            command.Parameters.Add("@notes", SqlDbType.NVarChar, 500).Value = Db(p.notes);
            command.Parameters.Add("@user", SqlDbType.VarChar, 100).Value = p.user;
        }

        private static PatientEntities Read(SqlDataReader r) => new()
        {
            cod_patient = Convert.ToInt32(r["cod_patient"]),
            cod_document_type = r["cod_document_type"].ToString()!.Trim(),
            document_type_name = r["document_type_name"].ToString()!,
            document_number = r["document_number"].ToString()!,
            clinical_record = Text(r["clinical_record"]),
            names = r["names"].ToString()!,
            paternal_last_name = r["paternal_last_name"].ToString()!,
            maternal_last_name = Text(r["maternal_last_name"]),
            birth_date = Convert.ToDateTime(r["birth_date"]),
            sex = r["sex"].ToString()!.Trim(),
            phone = Text(r["phone"]),
            email = Text(r["email"]),
            cod_district = Text(r["cod_district"])?.Trim(),
            district_name = Text(r["district_name"]),
            cod_province = Text(r["cod_province"])?.Trim(),
            province_name = Text(r["province_name"]),
            cod_department = Text(r["cod_department"])?.Trim(),
            department_name = Text(r["department_name"]),
            address = Text(r["address"]),
            cod_smoking_status = Text(r["cod_smoking_status"])?.Trim(),
            smoking_status_name = Text(r["smoking_status_name"]),
            treating_physician = Text(r["treating_physician"]),
            notes = Text(r["notes"]),
            state = r["state"].ToString()!.Trim(),
            user_created = r["user_created"].ToString()!,
            creation_date = Convert.ToDateTime(r["creation_date"]),
            modifying_user = Text(r["modifying_user"]),
            modification_date = r["modification_date"] == DBNull.Value ? null : Convert.ToDateTime(r["modification_date"]),
        };

        private static CatalogItemEntities Item(SqlDataReader r, string codeColumn) => new()
        {
            code = r[codeColumn].ToString()!.Trim(),
            name = r["name"].ToString()!,
        };

        private static string? Text(object value) => value == DBNull.Value ? null : value.ToString();

        /// <summary>Texto opcional: vacio se guarda como NULL.</summary>
        private static object Db(string? value) => string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();

        /// <summary>
        /// Ejecuta un SP que devuelve una columna "result". Si dos peticiones registran el mismo
        /// documento a la vez, lo detecta la restriccion UNIQUE: <see cref="PatientDbResult.Duplicado"/>.
        /// </summary>
        private static async Task<int> ExecuteResultAsync(SqlCommand command)
        {
            try
            {
                return Convert.ToInt32(await command.ExecuteScalarAsync());
            }
            catch (SqlException ex) when (ex.Number is SqlUniqueConstraint or SqlUniqueIndex)
            {
                return PatientDbResult.Duplicado;
            }
        }
    }
}
