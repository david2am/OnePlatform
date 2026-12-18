# ============================================================
# Configuration
# ============================================================

api           := "onePlatform.csproj"
clearing      := "src/Modules/Clearing/OnePlatform.Clearing.csproj"

db_name       := "Clearing"
sql_image     := "mcr.microsoft.com/mssql/server:2022-latest"

migration_dir := "Infrastructure/Persistence/SqlServer/Migrations"
db_context    := "ClearingDbContext"

stamp_file := ".dotnet-restore.stamp"

# ============================================================
# General
# ============================================================

default:
    @just --list

build:
    dotnet build

test:
    #!/usr/bin/env bash
    set -euo pipefail

    needs_restore=0
    if [ ! -f "{{stamp_file}}" ]; then
        needs_restore=1
    else
        while IFS= read -r -d '' file; do
            if [ "$file" -nt "{{stamp_file}}" ]; then
                needs_restore=1
                break
            fi
        done < <(find . -maxdepth 4 \( -name "*.csproj" -o -name "packages.lock.json" \) -not -path "*/bin/*" -not -path "*/obj/*" -print0)
    fi

    if [ "$needs_restore" -eq 1 ]; then
        echo "Dependency changes detected; running dotnet test..."
        dotnet test
        touch "{{stamp_file}}"
    else
        echo "No dependency changes; running dotnet test --no-restore..."
        dotnet test --no-restore
    fi

test-ci:
    dotnet test --no-build --nologo

clean:
    dotnet clean

# ============================================================
# Aspire
# ============================================================

run:
    aspire run

# ============================================================
# API
# ============================================================

try-api:
    curl -X POST http://localhost:5221/api/payments 
    -H "Content-Type: application/json" 
    -d '{"message":"Hello, OnePlatform"}'

# ============================================================
# Entity Framework Core
# ============================================================

migration-list:
    #!/usr/bin/env bash
    set -euo pipefail

    : "${ConnectionStrings__Clearing:?Set ConnectionStrings__Clearing before running EF tooling.}"

    dotnet ef migrations list \
      --context {{db_context}} \
      --project {{clearing}} \
      --startup-project {{api}}

migration name:
    #!/usr/bin/env bash
    set -euo pipefail

    : "${ConnectionStrings__Clearing:?Set ConnectionStrings__Clearing before running EF tooling.}"

    dotnet ef migrations add {{name}} \
      --context {{db_context}} \
      --project {{clearing}} \
      --startup-project {{api}} \
      --output-dir {{migration_dir}}

migration-remove:
    #!/usr/bin/env bash
    set -euo pipefail

    : "${ConnectionStrings__Clearing:?Set ConnectionStrings__Clearing before running EF tooling.}"

    dotnet ef migrations remove \
      --context {{db_context}} \
      --project {{clearing}} \
      --startup-project {{api}}

# ============================================================
# Database
# ============================================================

# Delete application data while preserving schema and migration history.
# Usage: just db-clean <aspire-container-name>

db-clean container:
    #!/usr/bin/env bash
    set -euo pipefail

    container_name="{{container}}"

    echo "Validating SQL Server container..."

    if ! docker inspect "$container_name" >/dev/null 2>&1; then
        echo "ERROR: Container '$container_name' does not exist."
        exit 1
    fi

    is_running="$(docker inspect --format '{{"{{"}}.State.Running{{"}}"}}' "$container_name")"

    if [ "$is_running" != "true" ]; then
        echo "ERROR: Container '$container_name' is not running."
        exit 1
    fi

    image="$(docker inspect --format '{{"{{"}}.Config.Image{{"}}"}}' "$container_name")"

    if [ "$image" != "{{sql_image}}" ]; then
        echo "ERROR: Unexpected container image: $image"
        echo "Expected: {{sql_image}}"
        exit 1
    fi

    host_port="$(docker port "$container_name" 1433/tcp | head -n 1 | sed -E 's/.*:([0-9]+)$/\1/')"

    if ! [[ "$host_port" =~ ^[0-9]+$ ]]; then
        echo "ERROR: Could not determine SQL Server host port."
        exit 1
    fi

    echo ""
    echo "Container: $container_name"
    echo "Host port: $host_port"
    echo "Database: {{db_name}}"

    read -rsp "SQL Server sa password: " DB_PASSWORD
    echo

    sql_file="$(mktemp)"

    trap 'unset DB_PASSWORD; rm -f "$sql_file"' EXIT

    echo ""
    echo "WARNING: This will DELETE ALL APPLICATION DATA in {{db_name}}."
    echo "Database structure and EF Core migration history will be preserved."
    read -rp "Continue? (y/N): " confirmation

    if [[ "$confirmation" != "y" && "$confirmation" != "Y" ]]; then
        echo "Cancelled."
        exit 0
    fi

    cat > "$sql_file" <<'SQL'
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Never clean an uninitialized or incorrect database.
    IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    BEGIN
        THROW 50001, 'EF Core migration history was not found. Cleanup aborted.', 1;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @schema sysname;
        DECLARE @table sysname;
        DECLARE @statement nvarchar(max);

        -- Temporarily disable constraints on all user tables.
        DECLARE disable_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT s.name, t.name
            FROM sys.tables t
            INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE t.is_ms_shipped = 0;

        OPEN disable_cursor;
        FETCH NEXT FROM disable_cursor INTO @schema, @table;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @statement =
                N'ALTER TABLE ' + QUOTENAME(@schema) + N'.' +
                QUOTENAME(@table) + N' NOCHECK CONSTRAINT ALL;';

            EXEC sp_executesql @statement;

            FETCH NEXT FROM disable_cursor INTO @schema, @table;
        END;

        CLOSE disable_cursor;
        DEALLOCATE disable_cursor;

        -- Delete all rows except EF Core migration history.
        DECLARE delete_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT s.name, t.name
            FROM sys.tables t
            INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE t.is_ms_shipped = 0
              AND NOT (
                  s.name = N'dbo'
                  AND t.name = N'__EFMigrationsHistory'
              );

        OPEN delete_cursor;
        FETCH NEXT FROM delete_cursor INTO @schema, @table;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @statement =
                N'DELETE FROM ' + QUOTENAME(@schema) + N'.' +
                QUOTENAME(@table) + N';';

            EXEC sp_executesql @statement;

            FETCH NEXT FROM delete_cursor INTO @schema, @table;
        END;

        CLOSE delete_cursor;
        DEALLOCATE delete_cursor;

        -- Re-enable and validate constraints.
        DECLARE enable_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT s.name, t.name
            FROM sys.tables t
            INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE t.is_ms_shipped = 0;

        OPEN enable_cursor;
        FETCH NEXT FROM enable_cursor INTO @schema, @table;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            SET @statement =
                N'ALTER TABLE ' + QUOTENAME(@schema) + N'.' +
                QUOTENAME(@table) +
                N' WITH CHECK CHECK CONSTRAINT ALL;';

            EXEC sp_executesql @statement;

            FETCH NEXT FROM enable_cursor INTO @schema, @table;
        END;

        CLOSE enable_cursor;
        DEALLOCATE enable_cursor;

        COMMIT TRANSACTION;

        PRINT 'Database data cleaned successfully.';
        PRINT 'EF Core migration history preserved.';
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
    SQL

    echo ""
    echo "Cleaning database..."

    SQLCMDPASSWORD="$DB_PASSWORD" sqlcmd \
      -S "localhost,$host_port" \
      -U sa \
      -d "{{db_name}}" \
      -C \
      -b \
      -i "$sql_file"

    echo "Database cleanup completed."

# Alias for the old command name.
db-reset container:
    @just db-clean "{{container}}"