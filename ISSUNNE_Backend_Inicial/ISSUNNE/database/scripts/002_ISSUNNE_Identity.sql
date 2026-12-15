/* ISSUNNE - autenticación con ASP.NET Core Identity
   Version: 0.2 - requiere haber ejecutado 001_ISSUNNE_Initial.sql.
   - Extiende dbo.Usuarios con las columnas que usa Identity (contraseña, bloqueo, etc.).
     Se conserva la tabla para que Auditoria e Importaciones sigan apuntando a ella.
   - Crea Roles, UsuarioRoles y las tablas auxiliares de Identity.
   - Carga los roles ADMINISTRADOR, SALUD_FAMILIAR y UPCM.
   Se puede ejecutar más de una vez.
   El primer administrador NO se crea aquí (la contraseña debe guardarse con el hash de Identity):
   lo crea la API al iniciar, con AdminInicial:Email y AdminInicial:Password (ver README del backend).
*/
/* Necesarios para los índices filtrados. SSMS los activa por defecto; sqlcmd y otras herramientas no. */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO

/* Columnas de Identity en dbo.Usuarios */
IF COL_LENGTH('dbo.Usuarios','UserName') IS NULL
    ALTER TABLE dbo.Usuarios ADD UserName NVARCHAR(256) NULL;
IF COL_LENGTH('dbo.Usuarios','NormalizedUserName') IS NULL
    ALTER TABLE dbo.Usuarios ADD NormalizedUserName NVARCHAR(256) NULL;
IF COL_LENGTH('dbo.Usuarios','NormalizedEmail') IS NULL
    ALTER TABLE dbo.Usuarios ADD NormalizedEmail NVARCHAR(256) NULL;
IF COL_LENGTH('dbo.Usuarios','EmailConfirmed') IS NULL
    ALTER TABLE dbo.Usuarios ADD EmailConfirmed BIT NOT NULL CONSTRAINT DF_Usuarios_EmailConfirmed DEFAULT (0);
IF COL_LENGTH('dbo.Usuarios','PasswordHash') IS NULL
    ALTER TABLE dbo.Usuarios ADD PasswordHash NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.Usuarios','SecurityStamp') IS NULL
    ALTER TABLE dbo.Usuarios ADD SecurityStamp NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.Usuarios','ConcurrencyStamp') IS NULL
    ALTER TABLE dbo.Usuarios ADD ConcurrencyStamp NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.Usuarios','PhoneNumber') IS NULL
    ALTER TABLE dbo.Usuarios ADD PhoneNumber NVARCHAR(MAX) NULL;
IF COL_LENGTH('dbo.Usuarios','PhoneNumberConfirmed') IS NULL
    ALTER TABLE dbo.Usuarios ADD PhoneNumberConfirmed BIT NOT NULL CONSTRAINT DF_Usuarios_PhoneNumberConfirmed DEFAULT (0);
IF COL_LENGTH('dbo.Usuarios','TwoFactorEnabled') IS NULL
    ALTER TABLE dbo.Usuarios ADD TwoFactorEnabled BIT NOT NULL CONSTRAINT DF_Usuarios_TwoFactorEnabled DEFAULT (0);
IF COL_LENGTH('dbo.Usuarios','LockoutEnd') IS NULL
    ALTER TABLE dbo.Usuarios ADD LockoutEnd DATETIMEOFFSET NULL;
IF COL_LENGTH('dbo.Usuarios','LockoutEnabled') IS NULL
    ALTER TABLE dbo.Usuarios ADD LockoutEnabled BIT NOT NULL CONSTRAINT DF_Usuarios_LockoutEnabled DEFAULT (1);
IF COL_LENGTH('dbo.Usuarios','AccessFailedCount') IS NULL
    ALTER TABLE dbo.Usuarios ADD AccessFailedCount INT NOT NULL CONSTRAINT DF_Usuarios_AccessFailedCount DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UserNameIndex' AND object_id=OBJECT_ID('dbo.Usuarios'))
    CREATE UNIQUE INDEX UserNameIndex ON dbo.Usuarios(NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='EmailIndex' AND object_id=OBJECT_ID('dbo.Usuarios'))
    CREATE INDEX EmailIndex ON dbo.Usuarios(NormalizedEmail);
GO

/* Roles */
IF OBJECT_ID('dbo.Roles','U') IS NULL
CREATE TABLE dbo.Roles (
    RolId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name NVARCHAR(256) NULL,
    NormalizedName NVARCHAR(256) NULL,
    ConcurrencyStamp NVARCHAR(MAX) NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='RoleNameIndex' AND object_id=OBJECT_ID('dbo.Roles'))
    CREATE UNIQUE INDEX RoleNameIndex ON dbo.Roles(NormalizedName) WHERE NormalizedName IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NormalizedName='ADMINISTRADOR')
    INSERT dbo.Roles(Name,NormalizedName,ConcurrencyStamp) VALUES ('ADMINISTRADOR','ADMINISTRADOR',CONVERT(NVARCHAR(36),NEWID()));
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NormalizedName='SALUD_FAMILIAR')
    INSERT dbo.Roles(Name,NormalizedName,ConcurrencyStamp) VALUES ('SALUD_FAMILIAR','SALUD_FAMILIAR',CONVERT(NVARCHAR(36),NEWID()));
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NormalizedName='UPCM')
    INSERT dbo.Roles(Name,NormalizedName,ConcurrencyStamp) VALUES ('UPCM','UPCM',CONVERT(NVARCHAR(36),NEWID()));
GO

IF OBJECT_ID('dbo.UsuarioRoles','U') IS NULL
CREATE TABLE dbo.UsuarioRoles (
    UsuarioId BIGINT NOT NULL,
    RolId BIGINT NOT NULL,
    CONSTRAINT PK_UsuarioRoles PRIMARY KEY (UsuarioId, RolId),
    CONSTRAINT FK_UsuarioRoles_Usuarios_UsuarioId FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios(UsuarioId) ON DELETE CASCADE,
    CONSTRAINT FK_UsuarioRoles_Roles_RolId FOREIGN KEY (RolId) REFERENCES dbo.Roles(RolId) ON DELETE CASCADE
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_UsuarioRoles_RolId' AND object_id=OBJECT_ID('dbo.UsuarioRoles'))
    CREATE INDEX IX_UsuarioRoles_RolId ON dbo.UsuarioRoles(RolId);
GO

/* Tablas auxiliares de Identity (claims, logins externos, tokens). Hoy no se usan, pero Identity las requiere. */
IF OBJECT_ID('dbo.UsuarioClaims','U') IS NULL
CREATE TABLE dbo.UsuarioClaims (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UsuarioClaims PRIMARY KEY,
    UsuarioId BIGINT NOT NULL,
    ClaimType NVARCHAR(MAX) NULL,
    ClaimValue NVARCHAR(MAX) NULL,
    CONSTRAINT FK_UsuarioClaims_Usuarios_UsuarioId FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios(UsuarioId) ON DELETE CASCADE
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_UsuarioClaims_UsuarioId' AND object_id=OBJECT_ID('dbo.UsuarioClaims'))
    CREATE INDEX IX_UsuarioClaims_UsuarioId ON dbo.UsuarioClaims(UsuarioId);
GO

IF OBJECT_ID('dbo.UsuarioLogins','U') IS NULL
CREATE TABLE dbo.UsuarioLogins (
    LoginProvider NVARCHAR(450) NOT NULL,
    ProviderKey NVARCHAR(450) NOT NULL,
    ProviderDisplayName NVARCHAR(MAX) NULL,
    UsuarioId BIGINT NOT NULL,
    CONSTRAINT PK_UsuarioLogins PRIMARY KEY (LoginProvider, ProviderKey),
    CONSTRAINT FK_UsuarioLogins_Usuarios_UsuarioId FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios(UsuarioId) ON DELETE CASCADE
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_UsuarioLogins_UsuarioId' AND object_id=OBJECT_ID('dbo.UsuarioLogins'))
    CREATE INDEX IX_UsuarioLogins_UsuarioId ON dbo.UsuarioLogins(UsuarioId);
GO

IF OBJECT_ID('dbo.UsuarioTokens','U') IS NULL
CREATE TABLE dbo.UsuarioTokens (
    UsuarioId BIGINT NOT NULL,
    LoginProvider NVARCHAR(450) NOT NULL,
    Name NVARCHAR(450) NOT NULL,
    Value NVARCHAR(MAX) NULL,
    CONSTRAINT PK_UsuarioTokens PRIMARY KEY (UsuarioId, LoginProvider, Name),
    CONSTRAINT FK_UsuarioTokens_Usuarios_UsuarioId FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios(UsuarioId) ON DELETE CASCADE
);
GO

IF OBJECT_ID('dbo.RolClaims','U') IS NULL
CREATE TABLE dbo.RolClaims (
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RolClaims PRIMARY KEY,
    RolId BIGINT NOT NULL,
    ClaimType NVARCHAR(MAX) NULL,
    ClaimValue NVARCHAR(MAX) NULL,
    CONSTRAINT FK_RolClaims_Roles_RolId FOREIGN KEY (RolId) REFERENCES dbo.Roles(RolId) ON DELETE CASCADE
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_RolClaims_RolId' AND object_id=OBJECT_ID('dbo.RolClaims'))
    CREATE INDEX IX_RolClaims_RolId ON dbo.RolClaims(RolId);
GO

PRINT 'Tablas de autenticación ISSUNNE creadas correctamente.';
GO
