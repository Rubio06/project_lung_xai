using _3.DataLayer.Entities;

namespace _3.DataLayer.Interface
{
    public interface IAuditDL
    {
        Task InsertAsync(AuditInsertEntities audit);
        Task<AuditPageEntities> ListAsync(AuditFilterEntities filter);
    }
}
