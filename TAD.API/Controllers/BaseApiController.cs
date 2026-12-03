using Microsoft.AspNetCore.Mvc; // CHANGED FOR .NET CORE: was System.Web.Http
using TAD.API.Data;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Shared base class so every controller below gets the same DbContext,
    // audit service, and "who is calling?" helper without duplicating them.
    //
    // CHANGED FOR .NET CORE: the .NET Framework version created its own
    // `new TadDbContext()` and disposed it manually in an overridden
    // Dispose(bool). ASP.NET Core's built-in dependency injection container
    // creates one TadDbContext per HTTP request and disposes it
    // automatically at the end of that request, so both the context and
    // the audit service are now passed in via the constructor instead
    // (registered in Program.cs as AddDbContext/AddScoped). This removes
    // an entire manual-lifetime-management concern from every controller.
    public abstract class BaseApiController : ControllerBase
    {
        protected readonly TadDbContext Db;
        protected readonly AuditService Audit;

        protected BaseApiController(TadDbContext db, AuditService audit)
        {
            Db = db;
            Audit = audit;
        }

        // Reads the "UsrId" claim added to every token in
        // Services/TokenService.cs, so controllers can record who made a
        // change without trusting a client-supplied user id.
        //
        // CHANGED FOR .NET CORE: `User` is already a ClaimsPrincipal on
        // ControllerBase, so this no longer needs the Framework version's
        // cast to ClaimsIdentity before it can call FindFirst.
        protected int CurrentUserId
        {
            get
            {
                var claim = User.FindFirst("UsrId");
                return claim != null ? int.Parse(claim.Value) : 0;
            }
        }
    }
}
