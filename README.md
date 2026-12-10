# BOXCHATTER

Ứng dụng web mạng xã hội tích hợp **News Feed** và **Nhắn tin thời gian thực (Real-time Chat)**, xây dựng theo kiến trúc Monorepo gồm Backend `.NET 8` (Clean Architecture) và Frontend `React + TypeScript + Mantine v7`.

---

## Tech Stack

| Thành phần | Công nghệ |
| :--- | :--- |
| **Backend** | .NET 8 Web API, Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`), EF Core 8, FluentValidation, Mapster, Serilog, Swagger (OpenAPI) |
| **Frontend** | React, TypeScript (`strict`), Vite, Mantine v7, TanStack Query v5, Zustand, React Router DOM, Axios, Mantine Form + Zod, Lucide React |
| **Database** | MySQL 8.0+ (Docker Compose hoặc local MySQL) |
| **Testing & Quality** | xUnit, Moq, FluentAssertions, Coverlet, `.editorconfig` (`EnforceCodeStyleInBuild`), ESLint, Prettier |

---

## Cấu trúc thư mục

```text
BoxChatter/
├── docker-compose.yml              # MySQL 8.0 container & healthcheck
├── .env.example                    # Biến môi trường mẫu cho Docker MySQL
├── .gitignore
├── CODING_STANDARDS.md             # Quy chuẩn viết code C# Backend
├── FRONTEND_CODING_STANDARDS.md    # Quy chuẩn viết code React & Mantine v7 Frontend
├── server/
│   └── BoxChatter.Server/
│       ├── .editorconfig
│       ├── Directory.Build.props
│       ├── BoxChatter.Server.sln
│       ├── src/
│       │   ├── BoxChatter.Domain/
│       │   ├── BoxChatter.Application/
│       │   ├── BoxChatter.Infrastructure/
│       │   └── BoxChatter.API/
│       └── tests/
│           └── BoxChatter.Tests/
└── client/
    └── boxchatter-client/          # React Vite TypeScript + Mantine v7
```

---

## Yêu cầu môi trường

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0+`)
* [Node.js](https://nodejs.org/) (`20.19+` hoặc `22+`) & `npm`
* [Docker & Docker Compose](https://www.docker.com/) (hoặc MySQL 8.0+ cài local)

---

## Hướng dẫn chạy Local

### 1. Khởi chạy MySQL 8.0 (Docker)

Tạo file `.env` từ file mẫu ở thư mục gốc và chỉnh mật khẩu nếu cần:

```bash
cp .env.example .env
docker compose up -d
```

Kiểm tra container đạt trạng thái `healthy`:

```bash
docker compose ps
```

### 2. Chạy Backend (`BoxChatter.Server`)

Di chuyển vào thư mục `server/BoxChatter.Server`:

```bash
cd server/BoxChatter.Server
```

Cấu hình `ConnectionStrings:DefaultConnection` và `CorsSettings` bằng cách copy file mẫu `src/BoxChatter.API/appsettings.Development.Example.json` thành `src/BoxChatter.API/appsettings.Development.json` (hoặc dùng **User Secrets** — các file `appsettings.json` và `appsettings.*.json` thật được `.gitignore` bỏ qua, chỉ file `*.Example.json` được commit lên Git):

```bash
cp src/BoxChatter.API/appsettings.Development.Example.json src/BoxChatter.API/appsettings.Development.json
```

Hoặc thiết lập qua `dotnet user-secrets`:

```bash
dotnet user-secrets --project src/BoxChatter.API set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=BoxChatterDb;User=boxchatter;Password=YourStrong@Password123;"
dotnet user-secrets --project src/BoxChatter.API set "CorsSettings:AllowedOrigins:0" "http://localhost:5173"
```

Khôi phục package, build, áp dụng EF Core Migrations và chạy API:

```bash
dotnet restore
dotnet build --no-restore
dotnet ef database update --project src/BoxChatter.Infrastructure --startup-project src/BoxChatter.API
dotnet run --project src/BoxChatter.API --launch-profile http
```

* API chạy tại: `http://localhost:5000`
* Swagger UI: `http://localhost:5000/swagger`
* Health Check: `GET http://localhost:5000/health`

### 3. Chạy Frontend (`boxchatter-client`)

Di chuyển vào thư mục `client/boxchatter-client`:

```bash
cd client/boxchatter-client
cp .env.example .env
npm install
npm run dev
```

* Frontend chạy tại: `http://localhost:5173` (trang kiểm tra kết nối hệ thống `SystemCheckPage` tại `/`).

---

## Lệnh kiểm tra (Build, Test & Lint)

### Backend
```bash
cd server/BoxChatter.Server
dotnet build
dotnet test
```

### Frontend
```bash
cd client/boxchatter-client
npm run lint
npm run build
npm run format
```

---

## Tài liệu & Quy chuẩn

* [Quy chuẩn C# Backend](CODING_STANDARDS.md)
* [Quy chuẩn Frontend React & Mantine v7](FRONTEND_CODING_STANDARDS.md)
