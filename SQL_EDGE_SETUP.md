# SQL Edge Docker Setup for ReadInTracker API

## Quick Start

### 1. Start the SQL Edge Container
```bash
docker-compose up -d
```

### 2. Verify the Container is Running
```bash
docker-compose ps
```

### 3. Apply Database Migrations
Once the container is ready (wait ~10-15 seconds), run your EF Core migrations:
```bash
dotnet ef database update
```

### 4. Stop the Container
```bash
docker-compose down
```

## Connection Details
- **Server**: localhost,1433
- **Database**: ReadInTracker
- **User**: sa
- **Password**: YourStrong!Password123

## Persist Data
The `docker-compose.yml` includes a named volume `sqldata` that persists your database files even when the container is stopped.

## Modify Credentials
To change the SA password:
1. Edit the `docker-compose.yml` file
2. Update both `SA_PASSWORD` and `MSSQL_SA_PASSWORD` values
3. Update the connection string in `appsettings.json`

## Troubleshooting

### Check Container Logs
```bash
docker-compose logs sqlserver
```

### Connect via SQL CLI
```bash
docker exec -it readintracker-sqldb /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P 'YourStrong!Password123'
```

### Reset Everything
```bash
docker-compose down -v  # Removes container and volume
docker-compose up -d    # Fresh start
```
