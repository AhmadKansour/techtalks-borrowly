
FROM mcr.microsoft.com/dotnet/sdk:10.0

WORKDIR /src

# Copy the repository, including the solution and project files.
COPY . .

# Restore the repository-local EF Core CLI tool.
RUN dotnet tool restore

# Restore all solution dependencies.
RUN dotnet restore Borrowly.slnx

# Build the solution in Release mode.
# This also prepares the test projects used by Docker Compose.
RUN dotnet build Borrowly.slnx --configuration Release --no-restore

# Apply EF Core migrations when the migration container starts.
ENTRYPOINT [
  "dotnet",
  "ef",
  "database",
  "update",
  "--project",
  "backend/Borrowly.Infrastructure/Borrowly.Infrastructure.csproj",
  "--startup-project",
  "backend/Borrowly.Api/Borrowly.Api.csproj",
  "--configuration", "Release", "--no-build"
]
