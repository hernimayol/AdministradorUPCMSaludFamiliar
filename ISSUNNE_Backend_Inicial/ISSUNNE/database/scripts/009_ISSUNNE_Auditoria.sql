/* ISSUNNE - consulta de la auditoría
   Version: 0.9 - requiere haber ejecutado 008_ISSUNNE_Derivaciones.sql.
   - Agrega a dbo.Auditoria la sede y el paciente de cada registro, para que cada sede vea solo lo suyo.
   - Completa esos datos en los registros que ya existían. No cambia ni borra nada más.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.Derivaciones','U') IS NULL
BEGIN
    RAISERROR(N'Primero hay que ejecutar 008_ISSUNNE_Derivaciones.sql. No se hizo ningún cambio.',16,1);
    SET NOEXEC ON; -- saltea el resto; se desactiva al final
END
GO
IF COL_LENGTH('dbo.Auditoria','SedeId') IS NULL
    ALTER TABLE dbo.Auditoria ADD SedeId SMALLINT NULL CONSTRAINT FK_Auditoria_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId);
IF COL_LENGTH('dbo.Auditoria','PacienteId') IS NULL
    ALTER TABLE dbo.Auditoria ADD PacienteId BIGINT NULL; -- sin clave foránea: el registro tiene que sobrevivir al paciente
GO

/* El índice se crea al terminar de completar: si ya está, no hay nada que hacer. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Auditoria_Sede' AND object_id=OBJECT_ID('dbo.Auditoria'))
BEGIN
    BEGIN TRANSACTION;

    CREATE TABLE #Vinculos (
        Entidad NVARCHAR(100) COLLATE DATABASE_DEFAULT NOT NULL,
        EntidadId NVARCHAR(80) COLLATE DATABASE_DEFAULT NOT NULL,
        PacienteProgramaId BIGINT NOT NULL
    );
    INSERT #Vinculos
    SELECT N'PacientePrograma',CONVERT(NVARCHAR(80),PacienteProgramaId),PacienteProgramaId FROM dbo.PacientePrograma
    UNION ALL SELECT N'RegistroUPCM',CONVERT(NVARCHAR(80),RegistroUPCMId),PacienteProgramaId FROM dbo.RegistroUPCM
    UNION ALL SELECT N'RegistroSaludFamiliar',CONVERT(NVARCHAR(80),RegistroSFId),PacienteProgramaId FROM dbo.RegistroSaludFamiliar
    UNION ALL SELECT N'Derivaciones',CONVERT(NVARCHAR(80),DerivacionId),PacienteProgramaId FROM dbo.Derivaciones
    UNION ALL SELECT N'AtencionesUPCM',CONVERT(NVARCHAR(80),h.AtencionUPCMId),r.PacienteProgramaId FROM dbo.AtencionesUPCM h JOIN dbo.RegistroUPCM r ON r.RegistroUPCMId=h.RegistroUPCMId
    UNION ALL SELECT N'SeguimientosUPCM',CONVERT(NVARCHAR(80),h.SeguimientoUPCMId),r.PacienteProgramaId FROM dbo.SeguimientosUPCM h JOIN dbo.RegistroUPCM r ON r.RegistroUPCMId=h.RegistroUPCMId
    UNION ALL SELECT N'FactoresRiesgoUPCM',CONVERT(NVARCHAR(80),h.FactorRiesgoId),r.PacienteProgramaId FROM dbo.FactoresRiesgoUPCM h JOIN dbo.RegistroUPCM r ON r.RegistroUPCMId=h.RegistroUPCMId
    UNION ALL SELECT N'GastosSaludFamiliar',CONVERT(NVARCHAR(80),h.GastoId),r.PacienteProgramaId FROM dbo.GastosSaludFamiliar h JOIN dbo.RegistroSaludFamiliar r ON r.RegistroSFId=h.RegistroSFId;

    /* Lo que ya se borró: de quién era quedó en el detalle de la baja. */
    INSERT #Vinculos
    SELECT b.Entidad,b.EntidadId,b.VinculoId
    FROM (
        SELECT a.Entidad,a.EntidadId,
            COALESCE(TRY_CONVERT(BIGINT,JSON_VALUE(a.Detalle,'$.PacienteProgramaId')),u.PacienteProgramaId,s.PacienteProgramaId) AS VinculoId
        FROM dbo.Auditoria a
        LEFT JOIN dbo.RegistroUPCM u ON u.RegistroUPCMId=TRY_CONVERT(BIGINT,JSON_VALUE(a.Detalle,'$.RegistroUPCMId'))
        LEFT JOIN dbo.RegistroSaludFamiliar s ON s.RegistroSFId=TRY_CONVERT(BIGINT,JSON_VALUE(a.Detalle,'$.RegistroSFId'))
        WHERE a.Accion='BAJA'
          AND a.Entidad IN (N'Derivaciones',N'AtencionesUPCM',N'SeguimientosUPCM',N'FactoresRiesgoUPCM',N'GastosSaludFamiliar')
    ) b
    WHERE b.VinculoId IS NOT NULL;

    UPDATE a SET PacienteId=p.PacienteId, SedeId=p.SedeId
    FROM dbo.Auditoria a
    JOIN #Vinculos v ON v.Entidad=a.Entidad AND v.EntidadId=a.EntidadId
    JOIN dbo.PacientePrograma p ON p.PacienteProgramaId=v.PacienteProgramaId;

    UPDATE a SET SedeId=i.SedeId
    FROM dbo.Auditoria a JOIN dbo.Importaciones i ON a.EntidadId=CONVERT(NVARCHAR(80),i.ImportacionId)
    WHERE a.Entidad=N'Importaciones';

    UPDATE a SET SedeId=s.SedeId
    FROM dbo.Auditoria a JOIN dbo.Sedes s ON a.EntidadId LIKE CONVERT(NVARCHAR(10),s.SedeId)+N'-%'
    WHERE a.Entidad=N'MetasUPCM';

    UPDATE a SET SedeId=s.SedeId
    FROM dbo.Auditoria a JOIN dbo.Sedes s ON s.Codigo=JSON_VALUE(a.Detalle,'$.sede')
    WHERE a.Entidad=N'Pacientes' AND a.Accion='EXPORTACION';

    /* Los datos personales son de las dos sedes: queda la de quien los vio o los cambió, si tiene una sola. */
    UPDATE a SET PacienteId=TRY_CONVERT(BIGINT,NULLIF(a.EntidadId,N'-')), SedeId=u.SedeId
    FROM dbo.Auditoria a
    LEFT JOIN (
        SELECT ur.UsuarioId,MAX(s.SedeId) AS SedeId
        FROM dbo.UsuarioRoles ur JOIN dbo.Roles r ON r.RolId=ur.RolId LEFT JOIN dbo.Sedes s ON s.Codigo=r.NormalizedName
        GROUP BY ur.UsuarioId
        HAVING COUNT(s.SedeId)=1 AND SUM(CASE WHEN r.NormalizedName=N'ADMINISTRADOR' THEN 1 ELSE 0 END)=0
    ) u ON u.UsuarioId=a.UsuarioId
    WHERE a.Entidad=N'Pacientes' AND a.Accion<>'EXPORTACION';

    CREATE INDEX IX_Auditoria_Sede ON dbo.Auditoria(SedeId,AuditoriaId);
    DROP TABLE #Vinculos;
    COMMIT;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Auditoria_Paciente' AND object_id=OBJECT_ID('dbo.Auditoria'))
    CREATE INDEX IX_Auditoria_Paciente ON dbo.Auditoria(PacienteId,AuditoriaId);
GO
PRINT 'Auditoría de ISSUNNE preparada correctamente.';
GO
SET NOEXEC OFF;
GO
