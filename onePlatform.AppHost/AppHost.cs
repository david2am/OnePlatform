var builder = DistributedApplication.CreateBuilder(args);

// 1. Define a secret password.
var sqlPassword = builder.AddParameter(
    "sql-password",
    secret: true
);

// 2. Define SQL Server.
var sql = builder.AddSqlServer(
    "sql",
    password: sqlPassword
)
.WithDataVolume();

// 3. Define the application database.
var clearingDb = sql.AddDatabase("Clearing");

// 4. Register the API and its database dependency.
builder.AddDotnetProject("api", "../onePlatform.csproj")
    .WithReference(clearingDb)
    .WaitFor(clearingDb);

builder.Build().Run();