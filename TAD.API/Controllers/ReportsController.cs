using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Implements "Reports & Exports: Generate reports in CSV/PDF ..."
    // (proposal section 3.1). Only a CSV export is implemented here -
    // PDF export is listed in the accompanying Word document under
    // "Not Yet Implemented" rather than stubbed out with fake output.
    // Restricted to Operations/Admin, who request/own reporting per
    // proposal section 3.2.
    [Route("api/reports")]
    [ApiController]
    [Authorize(Roles = Roles.OperationsOrAdmin)]
    public class ReportsController : BaseApiController
    {
        public ReportsController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        // CHANGED FOR .NET CORE: System.Net.Http.HttpResponseMessage (the
        // Web API 2 way of building a raw response) does not exist in
        // ASP.NET Core. ControllerBase.File(...) is the direct equivalent -
        // it sets the content type and Content-Disposition: attachment
        // header for us from its third parameter.
        [HttpGet("cameras/csv")]
        public IActionResult ExportCamerasCsv()
        {
            var cameras = Db.Cameras.ToList();

            var sb = new StringBuilder();
            sb.AppendLine("iCamSerialNumber,ICamType,ModelNumber,Status,DeploymentDate,CalDateLast,CalDateNext,SysVer");
            foreach (var c in cameras)
            {
                sb.AppendLine($"{c.ICamSerialNumber},{c.ICamType},{c.ModelNumber},{c.Status},{c.DeploymentDate:yyyy-MM-dd},{c.CalDateLast:yyyy-MM-dd},{c.CalDateNext:yyyy-MM-dd},{c.SysVer}");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", "icam_registry.csv");
        }

        // Read-only view over Audit_Log_tbl (see AuditService.cs) - lets
        // Operations/Admin fulfil the proposal's "comprehensive audit
        // trail for compliance with POPIA" requirement (section 2) without
        // needing direct SQL access.
        [HttpGet("auditlog")]
        public IActionResult GetAuditLog(string tableName = null)
        {
            var query = Db.AuditLogs.AsQueryable();
            if (!string.IsNullOrWhiteSpace(tableName))
                query = query.Where(a => a.TableName == tableName);

            return Ok(query.OrderByDescending(a => a.ChangedDate).Take(500).ToList());
        }
    }
}
