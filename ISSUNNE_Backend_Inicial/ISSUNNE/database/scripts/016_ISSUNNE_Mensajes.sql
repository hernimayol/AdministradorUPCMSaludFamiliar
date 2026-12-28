/* ISSUNNE - mensajes internos entre cada sede y los administradores generales
   Version: 0.16 - requiere haber ejecutado 015_ISSUNNE_Avisos.sql.
   - Mensajes: una conversación por sede. La ven y escriben los administradores de esa sede y los generales.
     No se modifican ni se borran, y no pasan por la auditoría: el mensaje mismo dice quién lo escribió y cuándo.
   - MensajesLeidos: hasta qué mensaje leyó cada usuario en cada conversación, para contar los nuevos.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.Mensajes','U') IS NULL
CREATE TABLE dbo.Mensajes (
    MensajeId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Mensajes PRIMARY KEY,
    SedeId SMALLINT NOT NULL CONSTRAINT FK_Mensajes_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId),
    UsuarioId BIGINT NOT NULL CONSTRAINT FK_Mensajes_Usuario FOREIGN KEY REFERENCES dbo.Usuarios(UsuarioId),
    Fecha DATETIME2(0) NOT NULL CONSTRAINT DF_Mensajes_Fecha DEFAULT (SYSUTCDATETIME()),
    Texto NVARCHAR(2000) NOT NULL CONSTRAINT CK_Mensajes_Texto CHECK (LEN(Texto) > 0)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Mensajes_Sede' AND object_id=OBJECT_ID('dbo.Mensajes'))
    CREATE INDEX IX_Mensajes_Sede ON dbo.Mensajes(SedeId, MensajeId);
GO
IF OBJECT_ID('dbo.MensajesLeidos','U') IS NULL
CREATE TABLE dbo.MensajesLeidos (
    UsuarioId BIGINT NOT NULL CONSTRAINT FK_MensajesLeidos_Usuario FOREIGN KEY REFERENCES dbo.Usuarios(UsuarioId),
    SedeId SMALLINT NOT NULL CONSTRAINT FK_MensajesLeidos_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId),
    UltimoMensajeId BIGINT NOT NULL,
    CONSTRAINT PK_MensajesLeidos PRIMARY KEY(UsuarioId, SedeId)
);
GO

PRINT 'Mensajes de ISSUNNE preparados correctamente.';
GO
