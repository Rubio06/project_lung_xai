/*
    Modulo de auditoria.

    - Tabla AUDIT_LOG: un registro por evento (accesos y administracion de usuarios).
    - Es de SOLO INSERCION: el trigger TR_AUDIT_LOG_READONLY impide UPDATE y DELETE,
      asi nadie puede alterar o borrar el historial desde la aplicacion.
    - Nunca se guardan contraseñas, hashes ni tokens.

    Procedimientos:
      - SP_INSERT_AUDIT   registra un evento.
      - SP_LIST_AUDIT     consulta con filtros y paginacion en el servidor
                          (devuelve total_rows en cada fila).

    Lo usan: 3.DataLayer/Repositories/AuditDL.cs
    Endpoint: GET /system/audit (solo rol Administrador)
*/
USE LUNG_XAI;
GO

IF OBJECT_ID('dbo.AUDIT_LOG', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AUDIT_LOG (
        cod_audit   BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AUDIT_LOG PRIMARY KEY,
        event_date  DATETIME2(3)   NOT NULL CONSTRAINT DF_AUDIT_LOG_event_date DEFAULT SYSDATETIME(),
        cod_user    INT            NULL,  -- quien hizo la accion (NULL: login fallido de un usuario inexistente)
        username    VARCHAR(100)   NULL,  -- usuario que actuo o que se intento usar
        category    VARCHAR(20)    NOT NULL,  -- ACCESO | USUARIOS
        action      VARCHAR(40)    NOT NULL,  -- LOGIN_OK, LOGIN_FALLIDO, USUARIO_CREADO...
        entity      VARCHAR(40)    NULL,  -- tabla o recurso afectado (UNIQUE_USER)
        entity_id   VARCHAR(50)    NULL,  -- id del registro afectado
        success     BIT            NOT NULL,
        ip_address  VARCHAR(45)    NULL,
        user_agent  VARCHAR(256)   NULL,
        detail      NVARCHAR(1000) NULL
    );

    CREATE INDEX IX_AUDIT_LOG_event_date ON dbo.AUDIT_LOG (event_date DESC);
    CREATE INDEX IX_AUDIT_LOG_cod_user ON dbo.AUDIT_LOG (cod_user, event_date DESC);
    CREATE INDEX IX_AUDIT_LOG_action ON dbo.AUDIT_LOG (action, event_date DESC);
END
GO

/* Historial inalterable: bloquea UPDATE y DELETE */
CREATE OR ALTER TRIGGER dbo.TR_AUDIT_LOG_READONLY
ON dbo.AUDIT_LOG
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 50001, 'AUDIT_LOG es de solo insercion: no se puede modificar ni eliminar.', 1;
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_INSERT_AUDIT
    @cod_user   INT,
    @username   VARCHAR(100),
    @category   VARCHAR(20),
    @action     VARCHAR(40),
    @entity     VARCHAR(40),
    @entity_id  VARCHAR(50),
    @success    BIT,
    @ip_address VARCHAR(45),
    @user_agent VARCHAR(256),
    @detail     NVARCHAR(1000)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.AUDIT_LOG (cod_user, username, category, action, entity, entity_id, success, ip_address, user_agent, detail)
    VALUES (@cod_user, @username, @category, @action, @entity, @entity_id, @success, @ip_address, @user_agent, @detail);
END
GO

/* --------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE dbo.SP_LIST_AUDIT
    @date_from DATETIME2(3) = NULL,  -- desde (incluido)
    @date_to   DATETIME2(3) = NULL,  -- hasta (excluido)
    @search    VARCHAR(100) = NULL,  -- usuario o detalle
    @category  VARCHAR(20)  = NULL,
    @action    VARCHAR(40)  = NULL,
    @success   BIT          = NULL,
    @page      INT          = 1,
    @page_size INT          = 20
AS
BEGIN
    SET NOCOUNT ON;

    IF @page < 1 SET @page = 1;
    IF @page_size < 1 SET @page_size = 20;
    IF @page_size > 100 SET @page_size = 100;

    SELECT
        a.cod_audit,
        a.event_date,
        a.cod_user,
        a.username,
        a.category,
        a.action,
        a.entity,
        a.entity_id,
        a.success,
        a.ip_address,
        a.user_agent,
        a.detail,
        COUNT(*) OVER () AS total_rows
    FROM dbo.AUDIT_LOG a
    WHERE (@date_from IS NULL OR a.event_date >= @date_from)
      AND (@date_to   IS NULL OR a.event_date <  @date_to)
      AND (@category  IS NULL OR a.category = @category)
      AND (@action    IS NULL OR a.action = @action)
      AND (@success   IS NULL OR a.success = @success)
      AND (@search    IS NULL
           OR a.username LIKE '%' + @search + '%'
           OR a.detail   LIKE '%' + @search + '%')
    ORDER BY a.event_date DESC, a.cod_audit DESC
    OFFSET (@page - 1) * @page_size ROWS
    FETCH NEXT @page_size ROWS ONLY;
END
GO

/* ---------------------------------------------------------------------------
   Menu: opcion "Auditoria" solo para el rol Administrador (cod_role = 1)
--------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.ROUTE_SYSTEM WHERE route_path = 'audit')
BEGIN
    INSERT INTO dbo.ROUTE_SYSTEM (route_name, route_path, description, cod_route_parent, icon_name)
    VALUES ('Auditoría', 'audit', 'Registro de accesos y acciones de administración', NULL, 'audit');
END
GO

INSERT INTO dbo.ROLE_ROUTE (cod_role, cod_route)
SELECT 1, rs.cod_route
FROM dbo.ROUTE_SYSTEM rs
WHERE rs.route_path = 'audit'
  AND NOT EXISTS (SELECT 1 FROM dbo.ROLE_ROUTE rr WHERE rr.cod_role = 1 AND rr.cod_route = rs.cod_route);
GO
