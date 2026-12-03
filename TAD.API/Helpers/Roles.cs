namespace TAD.API.Helpers
{
    // Central definition of the four permission levels described in
    // TAD_Updated_Proposal.docx section 3.2 ("User Roles"). Kept as one
    // static class so [Authorize(Roles = ...)] attributes never rely on
    // hard-coded, hand-typed strings scattered across controllers.
    public static class Roles
    {
        public const string Enforcement = "Enforcement"; // view status, log incidents, change site codes
        public const string Operations = "Operations";   // reports, deployments, calibration data, compliance
        public const string Engineer = "Engineer";       // calibration docs, engineering logs, registry/software updates
        public const string Admin = "Admin";             // full platform access, user/system management

        // Convenience groupings for common authorization combinations.
        public const string AnyAuthenticated = Enforcement + "," + Operations + "," + Engineer + "," + Admin;
        public const string OperationsOrAdmin = Operations + "," + Admin;
        public const string EngineerOrAdmin = Engineer + "," + Admin;
    }
}
