# ===== STAGE 1: Build & Publish =====
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# 1. Copy các file giải pháp, quy chuẩn code và .csproj để tận dụng Docker cache cho bước restore
COPY Directory.Build.props .editorconfig BoxChatter.Server.sln ./
COPY src/BoxChatter.Domain/BoxChatter.Domain.csproj src/BoxChatter.Domain/
COPY src/BoxChatter.Application/BoxChatter.Application.csproj src/BoxChatter.Application/
COPY src/BoxChatter.Infrastructure/BoxChatter.Infrastructure.csproj src/BoxChatter.Infrastructure/
COPY src/BoxChatter.API/BoxChatter.API.csproj src/BoxChatter.API/

RUN dotnet restore src/BoxChatter.API/BoxChatter.API.csproj

# 2. Copy toàn bộ mã nguồn trong src/ và biên dịch bản Release
COPY src/ src/
RUN dotnet publish src/BoxChatter.API/BoxChatter.API.csproj -c Release -o /app/publish --no-restore

# 3. Tạo appsettings.json mặc định từ file mẫu (vì appsettings.json thật bị .gitignore bỏ qua)
RUN cp src/BoxChatter.API/appsettings.Example.json /app/publish/appsettings.json

# ===== STAGE 2: Runtime =====
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# 4. Tạo sẵn thư mục logs (cho Serilog) và wwwroot/uploads (Program.cs tạo lúc khởi động)
#    và cấp quyền ghi cho user non-root mặc định của .NET 8 là "app"
RUN mkdir -p /app/logs /app/wwwroot/uploads && chown -R app:app /app
USER app

COPY --from=build --chown=app:app /app/publish ./

EXPOSE 8080

# 5. Tự động lắng nghe theo biến PORT do Render/Koyeb/Railway cấp, mặc định là 8080
ENTRYPOINT ["sh", "-c", "dotnet BoxChatter.API.dll --urls http://0.0.0.0:${PORT:-8080}"]