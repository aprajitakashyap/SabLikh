# SabLikh

SabLikh is a markdown-first notes app built as a full-stack monorepo with:

- `apps/web`: React, Vite, TypeScript, `shadcn/ui`, TanStack Query, Zustand, CodeMirror
- `src/SabLikh.Api`: ASP.NET Core 8 Web API
- `src/SabLikh.Infrastructure`: EF Core + PostgreSQL persistence and JWT auth plumbing
- `src/SabLikh.Application` and `src/SabLikh.Domain`: application services and domain model

## Features

- Email/password auth with access token + refresh token rotation
- Markdown notes with live preview
- Auto-save after inactivity
- Tag creation, note tagging, and tag filtering
- Full-text note search via PostgreSQL `tsvector`
- Responsive workspace with mobile editor/preview tabs

## Run Locally

### Frontend

```bash
cd apps/web
npm install
npm run dev
```

### Backend

```bash
dotnet restore SabLikh.sln
dotnet build SabLikh.sln
dotnet dotnet-ef database update --project src/SabLikh.Api --startup-project src/SabLikh.Api
dotnet run --project src/SabLikh.Api
```

### Docker Compose

```bash
cp .env.example .env
docker compose up --build
```

Web will be available at `http://localhost:8080` and the API at `http://localhost:5000`.

## Production Notes

- GHCR publishing is configured in `.github/workflows/deploy.yml`
- The workflow can optionally deploy over SSH if `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`, and `DEPLOY_PATH` are configured as repository secrets
- Frontend requests are proxied through Nginx to the API at `/api`
- JWT key material should be supplied through environment variables in production
