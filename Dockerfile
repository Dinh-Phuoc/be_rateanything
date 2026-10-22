
# Stage 1: Build and publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["be_rateanything.csproj", "./"]
RUN dotnet restore "./be_rateanything.csproj"

COPY . .

# Cài dotnet-ef nếu project chưa khai báo local tool
RUN dotnet tool install --global dotnet-ef

ENV PATH="$PATH:/root/.dotnet/tools"

RUN dotnet publish "./be_rateanything.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore

# Tạo migration bundle Linux x64
RUN dotnet ef migrations bundle \
    --project be_rateanything.csproj \
    --startup-project be_rateanything.csproj \
    --configuration Release \
    --target-runtime linux-x64 \
    --self-contained \
    --output /app/efbundle

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

COPY --from=build /app/publish .
COPY --from=build /app/efbundle ./efbundle

ENTRYPOINT ["dotnet", "be_rateanything.dll"]
