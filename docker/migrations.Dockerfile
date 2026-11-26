FROM mcr.microsoft.com/dotnet/sdk:10.0

WORKDIR /src

COPY . .

RUN dotnet tool restore

RUN dotnet restore Borrowly.slnx

RUN dotnet build Borrowly.slnx --configuration Release --no-restore

ENTRYPOINT ["dotnet", "ef", "database", "update", "--project", "backend/Borrowly.Infrastructure/Borrowly.Infrastructure.csproj", "--startup-project", "backend/Borrowly.Api/Borrowly.Api.csproj", "--configuration", "Release", "--no-build"]