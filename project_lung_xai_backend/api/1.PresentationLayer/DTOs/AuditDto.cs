namespace _1.PresentationLayer.DTOs
{
    /// <summary>Filtros de GET /system/audit (query string). Todos opcionales.</summary>
    public class AuditQueryDto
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
}
