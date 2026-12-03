/* ============================================================================
   TAD (Traffic Management Technologies Archive Database)
   SQL Server schema script

   Source: tables and fields below are taken directly from the "TMTFOCUS"
   wireframe (Camera_tbl, User_tbl, Location_tbl, Software_tbl,
   Software_hist_tbl, Location_hist_tbl, Connectivity_tbl, Service_hist_tbl,
   iCam_serial_tbl). Where the wireframe did not specify a surrogate key for
   a "history" or "log" table, an auto-incrementing Id column has been added
   (commented at each table) so every row can be uniquely addressed by the
   API and by foreign keys.

   A new Audit_Log_tbl has also been added. It is not part of the original
   wireframe but is required by TAD_Updated_Proposal.docx section 7
   ("Comprehensive audit logs of user activity") and section 2 ("Maintain a
   comprehensive audit trail for compliance with POPIA and legal standards").
   ============================================================================ */

IF DB_ID('TAD') IS NULL
BEGIN
    CREATE DATABASE TAD;
END
GO

USE TAD;
GO

/* ----------------------------------------------------------------------
   User_tbl - base information table (per wireframe)
   Added: PasswordHash / PasswordSalt / Username / IsActive - required for
   authentication, which the wireframe did not model but the proposal
   requires ("Admin Panel: User and role management" - section 3.1).
   permission_lvl stores one of: Enforcement, Operations, Engineer, Admin
   ---------------------------------------------------------------------- */
CREATE TABLE User_tbl (
    Usr_ID          INT IDENTITY(1,1) PRIMARY KEY,
    Username        NVARCHAR(50)  NOT NULL UNIQUE,      -- added: login identifier
    PasswordHash    VARBINARY(64) NOT NULL,              -- added: PBKDF2 hash
    PasswordSalt    VARBINARY(32) NOT NULL,              -- added: PBKDF2 salt
    Name            NVARCHAR(50)  NOT NULL,
    Surname         NVARCHAR(50)  NOT NULL,
    TMT_email       NVARCHAR(100) NOT NULL,
    Department      NVARCHAR(50)  NULL,
    Location        NVARCHAR(100) NULL,
    Permission_lvl  NVARCHAR(20)  NOT NULL,              -- Enforcement | Operations | Engineer | Admin
    IsActive        BIT NOT NULL DEFAULT(1),              -- added: soft-disable instead of delete
    CreatedDate     DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME())
);
GO

/* ----------------------------------------------------------------------
   Location_tbl - base information table (per wireframe)
   Added: Region, Direction - not in the original wireframe. Region
   distinguishes which operational area a site falls under (Central vs
   COCT); Direction records the road direction a site monitors (e.g.
   "E>W", "N>S"). Both are plain NVARCHAR rather than a constrained
   lookup table/CHECK constraint, matching how Site_type and Meas_type
   were already modelled - the UI enforces the fixed option lists
   (js/app.js), not the database. See the Word doc for the tradeoff.
   ---------------------------------------------------------------------- */
CREATE TABLE Location_tbl (
    Loc_ID      INT IDENTITY(1,1) PRIMARY KEY,
    Loc_code    INT NOT NULL,
    Loc_name    NVARCHAR(100) NOT NULL,
    Loc_descr   NVARCHAR(255) NULL,
    Suburb      NVARCHAR(100) NULL,
    Region      NVARCHAR(20)  NULL,   -- added: Central, COCT
    Direction   NVARCHAR(10)  NULL,   -- added: e.g. "E>W", "N>S", "W>E", "S>N"
    Site_type   NVARCHAR(50)  NULL,   -- Fixed Site, Mobile, Red Light, Average Speed
    Meas_type   NVARCHAR(50)  NULL    -- Laser, Radar
);
GO

/* ----------------------------------------------------------------------
   Camera_tbl - base information table (per wireframe)
   Added: ModelNumber, Status, DeploymentDate - required by proposal
   section 4.1 (iCam Metadata) but absent from the wireframe extract.
   ---------------------------------------------------------------------- */
CREATE TABLE Camera_tbl (
    iCam_srl_num    INT PRIMARY KEY,           -- PK is the physical serial number, not auto-generated
    iCam_type       NVARCHAR(20) NOT NULL,      -- Laser, Radar, etc.
    Hardware_ID     NVARCHAR(50) NULL,
    Model_Number    NVARCHAR(50) NULL,          -- added
    Status          NVARCHAR(20) NULL,          -- added: Active, Stored, Service Center, Retired
    Deployment_Date DATE NULL,                  -- added
    Cal_date_last   DATE NULL,
    Cal_date_next   DATE NULL,
    Sys_ver         INT NULL,
    Owner           NVARCHAR(100) NULL,         -- future addition per wireframe
    Cal_cert_link   NVARCHAR(255) NULL,         -- link to calibration certificate document
    Loc_ID          INT NULL FOREIGN KEY REFERENCES Location_tbl(Loc_ID)
);
GO

/* ----------------------------------------------------------------------
   iCam_serial_tbl - base information table (per wireframe)
   Component-level serial numbers for a given iCam unit.
   ---------------------------------------------------------------------- */
CREATE TABLE iCam_serial_tbl (
    iCam_srl_num INT PRIMARY KEY FOREIGN KEY REFERENCES Camera_tbl(iCam_srl_num),
    iCam_type    NVARCHAR(20) NULL,
    Carrier_srl  NVARCHAR(50) NULL,
    Som_srl      NVARCHAR(50) NULL,
    PSU_srl      NVARCHAR(50) NULL,
    RFID_srl     NVARCHAR(50) NULL,
    Camera_srl   NVARCHAR(50) NULL,
    SMD_srl      NVARCHAR(50) NULL
);
GO

/* ----------------------------------------------------------------------
   Software_tbl - base information table (per wireframe)
   ---------------------------------------------------------------------- */
CREATE TABLE Software_tbl (
    Version_num     NVARCHAR(20) PRIMARY KEY,
    CPK_Type        NVARCHAR(50) NULL,
    Appl_iCam       NVARCHAR(50) NULL,
    Purpose         NVARCHAR(255) NULL,
    Status          NVARCHAR(20) NULL,
    Release_date    DATE NULL,
    Appl_sys_vers   INT NULL,               -- future addition per wireframe
    File_link       NVARCHAR(255) NULL
);
GO

/* ----------------------------------------------------------------------
   Activity logging tables (per wireframe "Activity logging tables" group)
   Each gets an added surrogate Id + Date NOT NULL default, since the
   wireframe groups these as logs but does not give them their own key.
   ---------------------------------------------------------------------- */
CREATE TABLE Software_hist_tbl (
    Hist_ID       INT IDENTITY(1,1) PRIMARY KEY,   -- added
    iCam_srl_num  INT NOT NULL FOREIGN KEY REFERENCES Camera_tbl(iCam_srl_num),
    Sys_ver       INT NULL,
    Version_num   NVARCHAR(20) NULL FOREIGN KEY REFERENCES Software_tbl(Version_num),
    Type          NVARCHAR(50) NULL,
    [Date]        DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    Usr_ID        INT NOT NULL FOREIGN KEY REFERENCES User_tbl(Usr_ID),
    TMT_email     NVARCHAR(100) NULL
);
GO

CREATE TABLE Location_hist_tbl (
    Hist_ID       INT IDENTITY(1,1) PRIMARY KEY,   -- added
    iCam_srl_num  INT NOT NULL FOREIGN KEY REFERENCES Camera_tbl(iCam_srl_num),
    Loc_code      INT NULL,
    Loc_descr     NVARCHAR(255) NULL,
    Site_type     NVARCHAR(50) NULL,
    Site_status   NVARCHAR(20) NULL,
    [Date]        DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    Usr_ID        INT NOT NULL FOREIGN KEY REFERENCES User_tbl(Usr_ID),
    TMT_email     NVARCHAR(100) NULL
);
GO

CREATE TABLE Connectivity_tbl (
    Conn_ID       INT IDENTITY(1,1) PRIMARY KEY,   -- added
    iCam_srl_num  INT NOT NULL FOREIGN KEY REFERENCES Camera_tbl(iCam_srl_num),
    WiFi_IP       NVARCHAR(45) NULL,
    Ethernet_IP   NVARCHAR(45) NULL,
    LAN_IP        NVARCHAR(45) NULL,
    ThreeG_IP     NVARCHAR(45) NULL,               -- renamed from "3G_IP": SQL identifiers can't start with a digit
    [Date]        DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    [Trigger]     NVARCHAR(100) NULL   -- bracketed: TRIGGER is a reserved T-SQL keyword, same as DATE above
);
GO

CREATE TABLE Service_hist_tbl (
    Hist_ID           INT IDENTITY(1,1) PRIMARY KEY, -- added
    iCam_srl_num      INT NOT NULL FOREIGN KEY REFERENCES Camera_tbl(iCam_srl_num),
    iCam_type         NVARCHAR(20) NULL,
    Component_change  BIT NOT NULL DEFAULT(0),
    Usr_ID            INT NOT NULL FOREIGN KEY REFERENCES User_tbl(Usr_ID),
    Work_done         NVARCHAR(MAX) NULL,
    [Date]            DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME())  -- added: needed to order history
);
GO

/* ----------------------------------------------------------------------
   Audit_Log_tbl - ADDED TABLE, not present in the wireframe.
   Required by TAD_Updated_Proposal.docx section 7 (audit logs) and
   section 3.1 ("change log / updates: who, what, when, why").
   Every create/update/delete made through the API is written here by
   Services/AuditService.cs.
   ---------------------------------------------------------------------- */
CREATE TABLE Audit_Log_tbl (
    Audit_ID    INT IDENTITY(1,1) PRIMARY KEY,
    TableName   NVARCHAR(50)  NOT NULL,
    RecordId    NVARCHAR(50)  NOT NULL,
    Action      NVARCHAR(10)  NOT NULL,   -- CREATE | UPDATE | DELETE
    Usr_ID      INT NOT NULL FOREIGN KEY REFERENCES User_tbl(Usr_ID),
    ChangedDate DATETIME2 NOT NULL DEFAULT(SYSUTCDATETIME()),
    OldValues   NVARCHAR(MAX) NULL,       -- JSON snapshot before the change
    NewValues   NVARCHAR(MAX) NULL        -- JSON snapshot after the change
);
GO

/* ----------------------------------------------------------------------
   Seed data: one Admin account so the API can be used immediately after
   deployment. Password is "ChangeMe123!" - hashed with PBKDF2 below.
   NOTE: replace this hash/salt pair on first run in a real deployment;
   it is included only so the project is runnable out of the box.
   ---------------------------------------------------------------------- */
-- Password hash/salt generation is left to Security/PasswordHasher.cs;
-- see the accompanying Word document for how to generate and insert a
-- real admin user via the seeding console command described there.
