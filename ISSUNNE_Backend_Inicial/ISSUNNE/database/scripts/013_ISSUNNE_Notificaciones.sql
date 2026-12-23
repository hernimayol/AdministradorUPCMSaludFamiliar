/* ISSUNNE - notificaciones, y cuánto se guarda la auditoría
   Version: 0.13 - requiere haber ejecutado 012_ISSUNNE_MetaHbA1c.sql.
   - Notificaciones: avisos del sistema para los administradores. Con sede, los ve esa sede y el administrador
     general; sin sede, solo el administrador general.
   - NotificacionesLeidas: qué usuario ya leyó cada una.
   - RetencionAuditoria: cuántos años se guarda cada acción de la auditoría. Los cambios (cargas, modificaciones y
     borrados) acompañan a la historia clínica, que se conserva al menos 10 años (Ley 26.529, art. 18). Los
     accesos (fichas vistas, búsquedas y exportaciones), 2 años. Una acción que no está en la tabla no vence nunca,
     como el registro de cada vez que se borró lo vencido.
     La API borra una vez por día lo que pasó el plazo, lo deja asentado en la auditoría y avisa con una notificación.
   Se puede ejecutar más de una vez: no pisa un plazo que ya se cambió.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.Notificaciones','U') IS NULL
CREATE TABLE dbo.Notificaciones (
    NotificacionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notificaciones PRIMARY KEY,
    Fecha DATETIME2(0) NOT NULL CONSTRAINT DF_Notificaciones_Fecha DEFAULT (SYSUTCDATETIME()),
    Tipo VARCHAR(40) NOT NULL,
    Titulo NVARCHAR(200) NOT NULL,
    Mensaje NVARCHAR(2000) NOT NULL,
    Enlace NVARCHAR(200) NULL, -- la pantalla donde se ve el detalle
    SedeId SMALLINT NULL CONSTRAINT FK_Notificaciones_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId)
);
GO
IF OBJECT_ID('dbo.NotificacionesLeidas','U') IS NULL
CREATE TABLE dbo.NotificacionesLeidas (
    NotificacionId BIGINT NOT NULL CONSTRAINT FK_NotificacionesLeidas_Notificacion FOREIGN KEY REFERENCES dbo.Notificaciones(NotificacionId) ON DELETE CASCADE,
    UsuarioId BIGINT NOT NULL CONSTRAINT FK_NotificacionesLeidas_Usuario FOREIGN KEY REFERENCES dbo.Usuarios(UsuarioId),
    Fecha DATETIME2(0) NOT NULL CONSTRAINT DF_NotificacionesLeidas_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_NotificacionesLeidas PRIMARY KEY(NotificacionId, UsuarioId)
);
GO
IF OBJECT_ID('dbo.RetencionAuditoria','U') IS NULL
CREATE TABLE dbo.RetencionAuditoria (
    Accion VARCHAR(20) NOT NULL CONSTRAINT PK_RetencionAuditoria PRIMARY KEY,
    Anios SMALLINT NOT NULL CONSTRAINT CK_RetencionAuditoria_Anios CHECK (Anios >= 1)
);
GO
INSERT dbo.RetencionAuditoria(Accion,Anios)
SELECT v.Accion, v.Anios
FROM (VALUES ('ALTA',10),('MODIFICACION',10),('BAJA',10),('CONSULTA',2),('BUSQUEDA',2),('EXPORTACION',2)) v(Accion,Anios)
WHERE NOT EXISTS (SELECT 1 FROM dbo.RetencionAuditoria r WHERE r.Accion=v.Accion);
GO
/* Para encontrar lo vencido sin recorrer toda la tabla. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Auditoria_Accion_Fecha' AND object_id=OBJECT_ID('dbo.Auditoria'))
    CREATE INDEX IX_Auditoria_Accion_Fecha ON dbo.Auditoria(Accion, Fecha);
GO

PRINT 'Notificaciones y retención de la auditoría de ISSUNNE preparadas correctamente.';
GO
