
FROM mcr.microsoft.com/dotnet/sdk:10.0

WORKDIR /src

# Copy the solution and all project files.
COPY . .

# Restore the local EF Core tool and all solution dependencies.
RUN dotnet tool restore
RUN dotnet restore Borrowly.slnx

# Apply database migrations when the container starts.
ENTRYPOINT ["dotnet", "ef", "database", "update", "--project", "backend/Borrowly.Infrastructure/Borrowly.Infrastructure.csproj", "--startup-project", "backend/Borrowly.Api/Borrowly.Api.csproj"]
