using System.Text.Json; // CHANGED FOR .NET CORE: was Newtonsoft.Json
using TAD.API.Data;
using TAD.API.Models;

namespace TAD.API.Services
{
    // ADDED SERVICE (carried over from the .NET Framework version) -
    // required because TAD_Updated_Proposal.docx section 7
    // ("Comprehensive audit logs of user activity") and section 3.1
    // ("change log / updates: who, what, when, why") describe a
    // requirement the wireframe does not otherwise cover. Every
    // controller that writes data calls this once per Create/Update/Delete.
    //
    // CHANGED FOR .NET CORE: serialization now uses System.Text.Json,
    // which ships as part of the .NET runtime itself, instead of the
    // Newtonsoft.Json package the Framework version needed - one fewer
    // external dependency for the same result. Also registered with
    // dependency injection (Program.cs: AddScoped<AuditService>()) rather
    // than being manually constructed by BaseApiController.
    public class AuditService
    {
        private readonly TadDbContext _db;

        public AuditService(TadDbContext db)
        {
            _db = db;
        }

        public void Log(string tableName, string recordId, string action, int usrId, object oldValues, object newValues)
        {
            var entry = new AuditLog
            {
                TableName = tableName,
                RecordId = recordId,
                Action = action,
                UsrId = usrId,
                OldValues = oldValues == null ? null : JsonSerializer.Serialize(oldValues),
                NewValues = newValues == null ? null : JsonSerializer.Serialize(newValues)
            };

            _db.AuditLogs.Add(entry);
            // Deliberately not calling SaveChanges() here: the calling
            // controller saves the audit entry in the same SaveChanges()
            // call as the actual data change, so both succeed or fail
            // together as a single transaction.
        }
    }
}
