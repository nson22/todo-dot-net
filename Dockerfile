# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia só os arquivos de projeto primeiro para aproveitar o cache do restore
COPY TodoApi.slnx ./
COPY src/TodoApi/TodoApi.csproj src/TodoApi/
COPY tests/TodoApi.Tests/TodoApi.Tests.csproj tests/TodoApi.Tests/
RUN dotnet restore TodoApi.slnx

COPY . .
RUN dotnet build TodoApi.slnx -c Release --no-restore

# ---------- testes (docker build --target test .) ----------
FROM build AS test
RUN dotnet test TodoApi.slnx -c Release --no-build

# ---------- publish ----------
FROM build AS publish
RUN dotnet publish src/TodoApi/TodoApi.csproj -c Release --no-restore -o /app/publish

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Pasta do banco SQLite, gravável pelo usuário não-root da imagem
RUN mkdir -p /data && chown $APP_UID /data
VOLUME /data

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__TodoDb="Data Source=/data/todo.db"
EXPOSE 8080

COPY --from=publish /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "TodoApi.dll"]
