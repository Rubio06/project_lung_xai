namespace _3.DataLayer.Entities
{
    /// <summary>Un evento para guardar en AUDIT_LOG.</summary>
    public class AuditInsertEntities
    {
        public int? cod_user { get; set; }
        public string? username { get; set; }
        public string category { get; set; } = string.Empty;
        public string action { get; set; } = string.Empty;
        public string? entity { get; set; }
        public string? entity_id { get; set; }
        public bool success { get; set; }
        public string? ip_address { get; set; }
        public string? user_agent { get; set; }
        public string? detail { get; set; }
    }

    /// <summary>Un evento leido de AUDIT_LOG.</summary>
    public class AuditEntities
    {
        public long cod_audit { get; set; }
        public DateTime event_date { get; set; }
        public int? cod_user { get; set; }
        public string? username { get; set; }
        public string category { get; set; } = string.Empty;
        public string action { get; set; } = string.Empty;
        public string? entity { get; set; }
        public string? entity_id { get; set; }
        public bool success { get; set; }
        public string? ip_address { get; set; }
        public string? user_agent { get; set; }
        public string? detail { get; set; }
    }

    /// <summary>Filtros de la consulta (todos opcionales).</summary>
    public class AuditFilterEntities
    {
        public DateTime? date_from { get; set; }
        public DateTime? date_to { get; set; }
        public string? search { get; set; }
        public string? category { get; set; }
        public string? action { get; set; }
        public bool? success { get; set; }
        public int page { get; set; } = 1;
        public int page_size { get; set; } = 20;
    }

    public class AuditPageEntities
    {
        public List<AuditEntities> items { get; set; } = new();
        public int total { get; set; }
        public int page { get; set; }
        public int page_size { get; set; }
    }
}
