var builder = DistributedApplication.CreateBuilder(args);

// Register the existing OnePlatform API.
builder.AddDotnetProject(
    "api",
    "../onePlatform.csproj"
);

builder.Build().Run();