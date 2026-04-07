#!/bin/bash
# Wait for SQL Server to be ready
for i in {1..30}; do
    /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'Dagger26@' -Q 'SELECT 1' && break
    echo "Waiting for SQL Server... Attempt $i"
    sleep 2
done

# Run initialization script
echo "Executing database initialization script..."
/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'Dagger26@' -i /var/opt/mssql/scripts/initialize-database.sql

echo "Database initialization complete!"
