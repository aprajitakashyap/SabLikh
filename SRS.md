# SabLikh — Software Requirements Specification & System Design Document

**Version:** 1.0.0 | **Date:** April 2026 | **Stack:** React · ASP.NET Core · PostgreSQL | **Architecture:** Modular Monolith

---

## Table of Contents

1. [Executive Summary](#1-executive-summary)
2. [Functional Requirements](#2-functional-requirements)
3. [Non-Functional Requirements](#3-non-functional-requirements)
4. [System Architecture](#4-system-architecture)
5. [Component Design](#5-component-design)
6. [Data Flow & Workflows](#6-data-flow--workflows)
7. [Database Design](#7-database-design)
8. [Security Design](#8-security-design)
9. [API Design](#9-api-design)
10. [Scalability & Performance](#10-scalability--performance)
11. [Tech Stack (Justified)](#11-tech-stack-justified)
12. [Testing Strategy](#12-testing-strategy)
13. [Deployment Architecture](#13-deployment-architecture)
14. [Risks & Trade-offs](#14-risks--trade-offs)
15. [Future Enhancements](#15-future-enhancements)

---

## 1. Executive Summary

### Problem Statement

Knowledge workers, students, and developers need a distraction-free environment to capture, organise, and retrieve notes efficiently. Existing tools like Notion are feature-bloated and slow; Obsidian lacks built-in cloud sync on its free tier. There is a clear gap for a **fast, minimal, markdown-first** web app with effortless cloud synchronisation.

### Proposed Solution

**SabLikh** (Hindi: "write everything") is a client-server web application that provides a split-pane markdown editing experience with live preview, tag-based organisation, full-text search, and auto-save — all secured behind JWT authentication and stored in a reliable PostgreSQL database.

### Target Users

| User Type | Needs |
|---|---|
| Students | Fast scratch-pad for lecture notes, revision cards, and project docs |
| Developers | Cloud-backed alternative to local `.md` files; already fluent in Markdown |
| Knowledge Workers | Daily note-takers who need search and tag filtering without heavyweight apps |

### Stated Assumptions

> **A1:** SabLikh is a single-user-per-account app in v1. Real-time collaboration is deferred to v2.
>
> **A2:** File/image attachment support is out of scope for v1.
>
> **A3:** Email verification on registration is optional in v1 but flagged as a near-term necessity before public launch.

---

## 2. Functional Requirements

### User Roles & Permissions

| Role | Description | Key Permissions |
|---|---|---|
| `RegisteredUser` | Authenticated account holder | CRUD notes, CRUD tags, search, filter, export |
| `Guest` | Unauthenticated visitor | Register, Login only |

---

### FR-01 — User Authentication

- User can register with a valid email and password (min 8 chars, at least 1 digit).
- System hashes password with bcrypt (cost factor 12) before persistence.
- On login, system validates credentials and returns a signed JWT (access token) + refresh token pair.
- Access token TTL: **15 minutes**. Refresh token TTL: **7 days**, stored as HttpOnly cookie.
- All note/tag endpoints require a valid `Bearer` token in the `Authorization` header.
- Expired access tokens can be silently renewed via `POST /api/auth/refresh`.
- Account lockout: 5 failed logins triggers a 15-minute lockout stored in the database.

**User Stories:**

- *As a new user, I want to register with my email and password so that I can access my notes from any device.*
- *As a returning user, I want to stay logged in for 7 days without re-authenticating so that my workflow isn't interrupted.*
- *As a user, I want my account locked temporarily after repeated failed logins so that brute-force attacks are deterred.*

---

### FR-02 — Notes Management

- User can create a note with a title (required, max 255 chars) and markdown body (max 500 KB).
- User can edit the title and/or body of any note they own.
- User can delete a note (soft-delete: mark `is_deleted = true`, keep in DB for 30 days before hard delete).
- User can view a paginated list of their notes (default: 20 per page, ordered by `updated_at DESC`).
- User can view the full content of a single note by its ID.

**User Stories:**

- *As a user, I want to create a note with a title and markdown content so that I can capture ideas quickly.*
- *As a user, I want deleted notes to be recoverable for 30 days so that I don't permanently lose content accidentally.*

---

### FR-03 — Markdown Support

- The editor pane accepts raw markdown text.
- The preview pane renders markdown to HTML in real-time using a client-side library (`react-markdown` + `remark-gfm`).
- Supported markdown features: headings, bold/italic, lists, blockquotes, fenced code blocks with syntax highlighting, tables, task lists, horizontal rules, inline links.
- The editor and preview are displayed side-by-side on desktop (≥768 px) and toggled via tabs on mobile.

**User Story:**

- *As a developer, I want to see fenced code blocks with syntax highlighting so that code snippets in my notes are readable.*

---

### FR-04 — Tag Management

- User can create a tag with a unique name (per-user, case-insensitive, max 50 chars, hyphens allowed — no spaces).
- User can assign one or more tags to a note (many-to-many relationship).
- User can remove a tag from a note without deleting the tag itself.
- User can delete a tag entirely; it is automatically detached from all associated notes via cascade.
- User can filter notes by one or more tags (AND logic: note must have ALL selected tags to appear).

**User Story:**

- *As a student, I want to filter notes by multiple tags (e.g., "physics" AND "exam") so that I can quickly locate related revision material.*

---

### FR-05 — Full-Text Search

- User can search notes by title OR content via a search bar in the sidebar.
- Search uses PostgreSQL `tsvector` full-text search on a GIN index for performance.
- Results are ranked by relevance (`ts_rank`) and then by recency.
- Minimum query length: 2 characters. Client-side debounce: 350 ms.
- Search results can be combined with tag filters.

---

### FR-06 — Auto-Save

- The frontend debounces user keystrokes and calls `PUT /api/notes/{id}` after **2 seconds of inactivity**.
- A subtle "Saved ✓" / "Saving…" indicator is shown in the editor toolbar.
- If the auto-save request fails, the app retries up to 3 times with exponential backoff and shows a warning banner.
- On the first keystroke of a brand new note, `POST /api/notes` is called immediately to persist a draft and obtain an ID.

---

## 3. Non-Functional Requirements

### Performance

| Metric | Target |
|---|---|
| API response time (p95) | < 200 ms |
| Full-text search latency | < 300 ms |
| Time-to-Interactive (LCP) | < 2.5 s |
| Markdown preview re-render | < 16 ms (one animation frame) |
| Auto-save debounce interval | 2 000 ms |

### Scalability

v1 target: **1,000 concurrent users**, **10,000 registered users**, up to **50 GB** of note content. The modular monolith architecture allows individual modules (e.g., search) to be extracted to independent services in v2 without rewriting the domain model. Connection pooling via PgBouncer (pool size: 20 per API node) handles DB connection limits under load.

### Security

- All traffic over HTTPS (TLS 1.2+). HTTP is redirected to HTTPS at the reverse proxy.
- JWT signed with **RS256** (asymmetric key pair). Public key exposed at `/.well-known/jwks.json`.
- Passwords hashed with **bcrypt**, cost factor 12 (≈250 ms hash time — deliberate brute-force deterrent).
- Rate limiting: 10 requests/second per IP on auth endpoints; 100/s on note endpoints.
- CORS policy: whitelist only `https://sablikh.app` in production.

### Availability & Reliability

- Target SLA: **99.5% monthly uptime** (≈3.6 h downtime/month tolerated in v1).
- Automated daily PostgreSQL backups with 7-day retention using `pg_dump` → cloud object storage.
- Health-check endpoint: `GET /health` returns `200 OK` with DB ping status.
- On-call alerting via Uptime Robot (free tier) for immediate outage notification.

### Maintainability

- Clean Architecture layers with strict dependency rules (no domain layer importing infrastructure).
- All public service methods covered by XML doc comments.
- ArchUnit or NDepend checks in CI enforce no cross-module direct references (only via interfaces).

### Usability

- UI achieves **WCAG 2.1 AA** compliance (colour contrast ≥ 4.5:1, keyboard navigation, ARIA labels on icon buttons).
- Lighthouse performance score target: ≥ 85 on desktop.
- Editor supports common keyboard shortcuts: `Ctrl+B` (bold), `Ctrl+I` (italic), `Ctrl+K` (link).

---

## 4. System Architecture

### Chosen Style: Modular Monolith

SabLikh uses a **Modular Monolith** — a single deployable unit with clearly separated internal modules (Auth, Notes, Tags, Search). This avoids microservices network overhead and operational complexity that would be premature for a v1 app with ≤10K users, while preserving the clean module boundaries needed to extract services later.

> **Why not Microservices?** A team of 1–3 developers operating a notes app does not need Kubernetes, service mesh, or distributed tracing. The engineering overhead exceeds the benefit at this scale. Clean Architecture within a monolith achieves the same separation of concerns without the ops burden.

### High-Level Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        CLIENT TIER                          │
│                    React SPA (Vite + TS)                    │
└───────────────────────────┬─────────────────────────────────┘
                            │  HTTPS / REST + JSON
┌───────────────────────────▼─────────────────────────────────┐
│                         API TIER                            │
│  ┌─────────────┐ ┌─────────────┐ ┌──────────┐ ┌─────────┐  │
│  │ Auth Module │ │Notes Module │ │Tags Mod. │ │Search   │  │
│  │JWT/Register │ │CRUD/Autosave│ │Manage/   │ │FTS via  │  │
│  │   /Login   │ │             │ │  Filter  │ │tsvector │  │
│  └─────────────┘ └─────────────┘ └──────────┘ └─────────┘  │
│              ASP.NET Core 8 · EF Core 8                     │
└───────────────────────────┬─────────────────────────────────┘
                            │  EF Core / ADO.NET
┌───────────────────────────▼─────────────────────────────────┐
│                        DATA TIER                            │
│        PostgreSQL 16 (via PgBouncer)    Redis (optional)    │
│                                         Token blacklist     │
└─────────────────────────────────────────────────────────────┘
```

### Internal Layer Convention (Clean Architecture)

```
Controller → Service → Repository → Database
```

Dependency Rule: outer layers depend on inner layers. The Domain layer (entities, interfaces) has **zero** external dependencies. Services depend only on repository interfaces — never on EF Core directly.

---

## 5. Component Design

### Frontend — React SPA

| Component | Responsibility | Key Dependencies |
|---|---|---|
| `AuthProvider` | Context for JWT tokens; wraps entire app; handles silent refresh on 401. | React Context, axios interceptor |
| `NoteList` | Sidebar: paginated list of notes, tag filter chips, search input. | `useNotes` hook, React Query |
| `NoteEditor` | Split-pane: left = CodeMirror 6 textarea, right = live preview. | react-markdown, remark-gfm, highlight.js |
| `TagManager` | Tag CRUD UI; inline tag chips on editor toolbar. | `useTagsHook` |
| `SearchBar` | Debounced search input; calls `GET /api/notes?q=`. | `useDebouncedValue` hook |
| `PrivateRoute` | HOC that redirects unauthenticated users to `/login`. | React Router v6 |
| `ApiClient` | Axios instance with base URL, auth header injection, token refresh interceptor. | axios |

State management: **React Query** for server state (notes, tags). **Zustand** for local UI state (active note ID, sidebar open/closed). No Redux — overkill for this domain.

---

### Backend — ASP.NET Core 8 Web API

| Layer | Class / Interface | Responsibility |
|---|---|---|
| Controller | `AuthController` | Register, Login, Refresh endpoints. Returns DTOs, not domain objects. |
| Controller | `NotesController` | CRUD + search endpoints. Injects `INotesService`. |
| Controller | `TagsController` | Tag CRUD + note-tag assignment. |
| Service | `IAuthService / AuthService` | Bcrypt verify, JWT mint/validate, refresh token lifecycle. |
| Service | `INotesService / NotesService` | Business rules: ownership check, soft-delete, pagination. |
| Service | `ISearchService / SearchService` | Builds tsvector queries; calls `INotesRepository.SearchAsync`. |
| Repository | `INotesRepository / NotesRepository` | EF Core queries against `notes` table. |
| Repository | `ITagsRepository / TagsRepository` | EF Core queries against `tags` and `note_tags`. |
| Domain | `Note, Tag, User` entities | Plain C# classes; no EF attributes in domain layer (Fluent API in infra). |
| Middleware | `ExceptionHandlingMiddleware` | Catches unhandled exceptions; returns RFC 7807 ProblemDetails JSON. |

---

### Authentication System

Token pair strategy:

- **Access token:** JWT, RS256, 15-minute TTL. Sent in `Authorization: Bearer` header on every API request.
- **Refresh token:** Opaque UUID, 7-day TTL. Stored as `HttpOnly; Secure; SameSite=Strict` cookie. Hash stored in `refresh_tokens` table with device fingerprint and IP.

On access token expiry, the client calls `POST /api/auth/refresh`. The server validates the cookie, issues a new access token, and **rotates the refresh token** — the old one is immediately invalidated to prevent reuse. Detection of a revoked token being reused triggers full session revocation (all refresh tokens for that user are invalidated).

---

### External Integrations (v1)

None. SabLikh has zero third-party integrations in v1. This keeps the dependency surface minimal and the deployment simple. Email delivery (SMTP for password reset) and OAuth (Google login) are v2 features.

---

## 6. Data Flow & Workflows

### Flow 1 — User Registration

```
POST /register → Validate input → Check email unique → bcrypt hash → INSERT users → 201 Created
```

### Flow 2 — User Login

```
POST /login → Find user by email → bcrypt.verify → Mint JWT + Refresh token → Set HttpOnly cookie → 200 + access_token
```

### Flow 3 — Create / Auto-Save Note

```
1. User types in editor → debounce (2 000 ms) fires

2. Frontend checks: does the active note have an ID?
   ├── No  → POST /api/notes { title, content }  → server returns note.id
   └── Yes → PUT  /api/notes/{id} { title, content }

3. Controller extracts userId from JWT claim "sub"

4. NotesService.UpdateAsync(userId, noteId, dto)
   ├── Calls NotesRepository.FindByIdAndUserAsync(noteId, userId)
   ├── Returns 404 if note not found OR userId mismatch  ← IDOR prevention
   ├── Updates entity: Content = dto.Content, UpdatedAt = UtcNow
   └── Calls repository.SaveAsync()

5. Response: 200 OK { id, title, updatedAt }

6. Frontend shows "Saved ✓" indicator
```

### Flow 4 — Full-Text Search

```
1. User types in search bar → debounce 350 ms

2. GET /api/notes?q=machine+learning&tags=ai,research&page=1

3. SearchService.SearchAsync(userId, query, tags, page)
   ├── Sanitise query (strip SQL special chars, enforce min 2 chars)
   ├── Build EF Core query:
   │     WHERE user_id = @userId
   │     AND   is_deleted = false
   │     AND   to_tsvector('english', title || ' ' || content)
   │               @@ plainto_tsquery('english', @query)
   │     AND   note_tags.tag_id IN (@tagIds)   -- optional, AND logic
   │     ORDER BY ts_rank(...) DESC, updated_at DESC
   │     LIMIT 20 OFFSET (page - 1) * 20
   └── Returns PagedResult<NoteDto>

4. Response: 200 OK { items: [...], totalCount, page, totalPages }
```

### Flow 5 — Token Refresh (Silent)

```
1. Axios interceptor catches 401 response
2. Calls POST /api/auth/refresh (cookie sent automatically)
3. Server validates refresh token hash in DB
   ├── Valid   → issue new access token, rotate refresh token → 200
   └── Invalid → 401 → AuthProvider clears state → redirect to /login
4. Interceptor retries the original failed request with new token
```

---

## 7. Database Design

### Entity-Relationship Overview

```
┌──────────────┐       ┌──────────────────┐       ┌─────────────┐
│    users     │ 1───∞ │      notes       │ ∞───∞ │    tags     │
│──────────────│       │──────────────────│  via  │─────────────│
│ id  (uuid)   │       │ id  (uuid)       │ note_ │ id  (uuid)  │
│ email        │       │ user_id  (FK)    │ tags  │ user_id(FK) │
│ password_hash│       │ title            │       │ name        │
│ created_at   │       │ content          │       │ created_at  │
│ updated_at   │       │ is_deleted       │       └─────────────┘
└──────────────┘       │ deleted_at       │
                       │ created_at       │
                       │ updated_at       │
                       │ search_vector    │ ← computed TSVECTOR STORED
                       └──────────────────┘

    ┌────────────────┐         ┌──────────────────────────────┐
    │  note_tags     │         │      refresh_tokens          │
    │────────────────│         │──────────────────────────────│
    │ note_id  (FK)  │         │ id          (uuid)           │
    │ tag_id   (FK)  │         │ user_id     (FK → users.id)  │
    │ PK (note, tag) │         │ token_hash  (char 64)        │
    └────────────────┘         │ expires_at  (timestamptz)    │
                               │ revoked_at  (timestamptz)    │
                               │ created_at  (timestamptz)    │
                               └──────────────────────────────┘
```

---

### Table Schemas (PostgreSQL DDL)

```sql
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ─── Users ────────────────────────────────────────────────────────────────────
CREATE TABLE users (
  id            UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  email         VARCHAR(320) NOT NULL UNIQUE,
  password_hash VARCHAR(72)  NOT NULL,          -- bcrypt output is always 60 chars
  created_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
  updated_at    TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

-- ─── Notes ────────────────────────────────────────────────────────────────────
CREATE TABLE notes (
  id             UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id        UUID        NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  title          VARCHAR(255) NOT NULL DEFAULT 'Untitled',
  content        TEXT         NOT NULL DEFAULT '',
  is_deleted     BOOLEAN      NOT NULL DEFAULT FALSE,
  deleted_at     TIMESTAMPTZ,
  created_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
  updated_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
  search_vector  TSVECTOR     GENERATED ALWAYS AS (
                   to_tsvector('english', title || ' ' || content)
                 ) STORED                       -- auto-maintained by Postgres
);

-- ─── Tags ─────────────────────────────────────────────────────────────────────
CREATE TABLE tags (
  id         UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id    UUID        NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  name       VARCHAR(50) NOT NULL,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  UNIQUE (user_id, LOWER(name))                -- case-insensitive uniqueness per user
);

-- ─── Note ↔ Tag join table ────────────────────────────────────────────────────
CREATE TABLE note_tags (
  note_id UUID NOT NULL REFERENCES notes(id) ON DELETE CASCADE,
  tag_id  UUID NOT NULL REFERENCES tags(id)  ON DELETE CASCADE,
  PRIMARY KEY (note_id, tag_id)
);

-- ─── Refresh tokens ───────────────────────────────────────────────────────────
CREATE TABLE refresh_tokens (
  id          UUID     PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id     UUID     NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  token_hash  CHAR(64) NOT NULL UNIQUE,         -- SHA-256 hex of the raw token
  expires_at  TIMESTAMPTZ NOT NULL,
  revoked_at  TIMESTAMPTZ,
  created_at  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

---

### Indexing Strategy

```sql
-- Full-text search: GIN index on the computed tsvector column
CREATE INDEX idx_notes_search ON notes USING GIN (search_vector);

-- Notes list by user — the most frequent query (partial index excludes deleted rows)
CREATE INDEX idx_notes_user_updated ON notes (user_id, updated_at DESC)
  WHERE is_deleted = FALSE;

-- Token lookup during refresh (partial index on active tokens only)
CREATE INDEX idx_refresh_tokens_hash ON refresh_tokens (token_hash)
  WHERE revoked_at IS NULL;

-- Tag lookup by user
CREATE INDEX idx_tags_user ON tags (user_id);

-- Used by the nightly hard-delete cron job
-- DELETE FROM notes WHERE is_deleted = TRUE AND deleted_at < NOW() - INTERVAL '30 days'
CREATE INDEX idx_notes_deleted_at ON notes (deleted_at)
  WHERE is_deleted = TRUE;
```

---

## 8. Security Design

### Authentication & Authorization

- **JWT (RS256):** Private key signs tokens server-side. Public key distributed at `/.well-known/jwks.json`. Token payload: `{ sub: userId, email, iat, exp }`. No sensitive data in claims.
- **Authorization policy:** `[Authorize]` attribute on all note/tag controllers. The `userId` is always extracted from the token — never trusted from the request body (IDOR prevention).
- **Refresh token rotation:** Each refresh call invalidates the previous refresh token. Reuse of a revoked token triggers full session revocation for that user.

---

### OWASP Top 10 Mitigations

| Threat | Mitigation |
|---|---|
| A01 Broken Access Control | Always filter by `user_id = JWT.sub` at the repository layer. Never expose other users' resource IDs in responses. |
| A02 Cryptographic Failures | bcrypt (cost 12) + RS256. Passwords never logged. HTTPS enforced at load balancer. |
| A03 Injection | EF Core parameterised queries everywhere. Raw SQL only in FTS (parameterised via Npgsql). Input validation via FluentValidation. |
| A05 Security Misconfiguration | Error responses use ProblemDetails (no stack traces in production). `ASPNETCORE_ENVIRONMENT=Production` in prod. CORS whitelist enforced. |
| A07 Identification & Auth Failures | Account lockout: 5 failed logins → 15-minute lockout in DB. Rate limiting on auth endpoints. |
| A09 Logging Failures | Structured logging via Serilog. Log auth events (login success/fail, token refresh, lockout). Never log passwords or tokens. |

---

### XSS Prevention

The frontend uses `react-markdown`, which renders markdown to React elements — never sets `dangerouslySetInnerHTML` directly. If raw HTML in markdown is ever enabled, it must pass through **DOMPurify** sanitisation first. A `Content-Security-Policy: default-src 'self'` header is set at the reverse proxy level.

---

## 9. API Design

> All endpoints are prefixed `/api/v1`. All request/response bodies are `application/json`. Authenticated endpoints (marked 🔒) require `Authorization: Bearer <token>`.

### Authentication Endpoints

| Method | Path | Description |
|---|---|---|
| `POST` | `/api/v1/auth/register` | Register a new user. Body: `{ "email", "password" }` → 201 `{ "id", "email", "createdAt" }` |
| `POST` | `/api/v1/auth/login` | Authenticate. Body: `{ "email", "password" }` → 200 `{ "accessToken", "expiresIn": 900 }` + sets HttpOnly refresh cookie. |
| `POST` | `/api/v1/auth/refresh` | Uses refresh cookie. → 200 `{ "accessToken", "expiresIn" }` + rotates refresh cookie. 401 if expired/revoked. |
| `POST` | `/api/v1/auth/logout` | 🔒 Revokes refresh token. Clears cookie. → 204 No Content. |

### Notes Endpoints

| Method | Path | Description |
|---|---|---|
| `GET` | `/api/v1/notes` | 🔒 List notes. Query: `?q=text&tags=tag1,tag2&page=1&pageSize=20` → 200 `{ items, totalCount, page, totalPages }` |
| `GET` | `/api/v1/notes/{id}` | 🔒 Get a single note. → 200 `{ id, title, content, tags, createdAt, updatedAt }` or 404. |
| `POST` | `/api/v1/notes` | 🔒 Create note. Body: `{ "title", "content" }` → 201 with `Location` header. |
| `PUT` | `/api/v1/notes/{id}` | 🔒 Full update. Body: `{ "title", "content" }` → 200 `{ id, title, updatedAt }` or 404. |
| `DELETE` | `/api/v1/notes/{id}` | 🔒 Soft-delete. Sets `is_deleted=true`, `deleted_at=now()`. → 204. Hard-delete by cron after 30 days. |

### Tags Endpoints

| Method | Path | Description |
|---|---|---|
| `GET` | `/api/v1/tags` | 🔒 List all tags for authenticated user. → 200 `[{ id, name, noteCount }]` |
| `POST` | `/api/v1/tags` | 🔒 Create tag. Body: `{ "name": "react" }` → 201 `{ id, name }` or 409 if name exists. |
| `DELETE` | `/api/v1/tags/{id}` | 🔒 Delete tag + cascade-remove from `note_tags`. → 204. |
| `POST` | `/api/v1/notes/{noteId}/tags/{tagId}` | 🔒 Assign tag to note. → 204 or 404. |
| `DELETE` | `/api/v1/notes/{noteId}/tags/{tagId}` | 🔒 Remove tag from note. → 204. |

### Standard HTTP Status Codes

| Code | When Used |
|---|---|
| `200 OK` | Successful GET or PUT |
| `201 Created` | Successful POST. Includes `Location` header. |
| `204 No Content` | Successful DELETE or tag assignment |
| `400 Bad Request` | Validation failure — body includes `errors` array |
| `401 Unauthorized` | Missing/expired/invalid JWT |
| `403 Forbidden` | JWT valid but accessing another user's resource |
| `404 Not Found` | Resource doesn't exist or belongs to another user |
| `409 Conflict` | Duplicate email on register, duplicate tag name |
| `429 Too Many Requests` | Rate limit exceeded. `Retry-After` header included. |
| `500 Internal Server Error` | Unhandled exception. Returns RFC 7807 ProblemDetails. |

### Example Request/Response

**POST /api/v1/notes**

Request:
```http
POST /api/v1/notes HTTP/1.1
Authorization: Bearer eyJhbGci...
Content-Type: application/json

{
  "title": "Meeting Notes 2026-04-13",
  "content": "## Agenda\n\n- Sprint planning\n- Retro actions"
}
```

Response `201 Created`:
```http
Location: /api/v1/notes/3f2a1b9c-...
Content-Type: application/json

{
  "id": "3f2a1b9c-4d5e-6f7a-8b9c-0d1e2f3a4b5c",
  "title": "Meeting Notes 2026-04-13",
  "updatedAt": "2026-04-13T10:22:04Z"
}
```

---

## 10. Scalability & Performance

### Connection Pooling

PgBouncer in **transaction mode** sits between the API and PostgreSQL. Pool size: 20 per API node. Prevents DB connection exhaustion under bursty load. The API server configures EF Core with a `Npgsql` connection string pointing to PgBouncer, not Postgres directly.

### Caching Strategy

| Data | Cache | TTL | Reason |
|---|---|---|---|
| Tag lists | `IMemoryCache` (server) | 60 s | Small, rarely changes, queried on every note load |
| User metadata | `IMemoryCache` (server) | 60 s | Email/id used in every request |
| Note content | React Query (client) | stale-while-revalidate | Changes too frequently for server cache |
| Static assets | Cloudflare CDN | 1 year (hash-busted) | JS/CSS bundles are content-hashed by Vite |

### Horizontal Scaling

The API server is **stateless** (JWT, no server-side session). Multiple nodes can run behind a round-robin load balancer. Refresh tokens stored in PostgreSQL are shared across all nodes. A Redis deployment can replace `IMemoryCache` when running > 1 API node to avoid stale cache divergence.

### Database Scaling Path

- **v1:** Single PostgreSQL primary. All reads and writes go to one node.
- **v2:** Add a **streaming replication read replica**. Route `GET /api/notes` and search queries to the replica.
- **v3:** Partition the `notes` table by `user_id` hash when row count exceeds 50 million. Evaluate Meilisearch for search if tsvector becomes a bottleneck.

### Frontend Performance

- **Code splitting:** `React.lazy` + `Suspense` per route. The editor page (heaviest bundle) loads only when the user navigates to a note.
- **Markdown rendering:** Debounced — renders at most once per 16 ms (gated by `requestAnimationFrame`).
- **React Query stale-while-revalidate:** Notes list shows cached data instantly; background refetch on window focus.
- **Bundle target:** < 200 KB gzipped for the initial route (auth pages).

---

## 11. Tech Stack (Justified)

### Frontend

| Technology | Justification |
|---|---|
| **React 18 + TypeScript** | Component model maps perfectly to sidebar/editor/preview UI. TypeScript catches API shape mismatches at compile time. Concurrent rendering keeps the editor smooth. |
| **Vite 5** | Sub-second HMR vs Webpack's 5–30 s. Rollup bundling with tree-shaking. Native ESM in dev. |
| **CodeMirror 6** | The only production-grade, accessible, markdown-aware text editor available as a React package. Used by VSCode, Replit. Handles large documents without jank. |
| **react-markdown + remark-gfm** | Safe HTML output (no `dangerouslySetInnerHTML`), GFM support (tables, task lists), extensible with remark/rehype plugins. |
| **TanStack React Query** | Handles loading/error/stale states for server data. Eliminates manual `fetch + useState + useEffect` boilerplate. Built-in deduplication and background refetch. |
| **Zustand** | Minimal client state (active note ID, sidebar toggle). ~1 KB — no Redux boilerplate. |
| **React Router v6** | Declarative nested routing. `/notes/:id` co-locates data loading with the component. |

### Backend

| Technology | Justification |
|---|---|
| **ASP.NET Core 8** | Constrained by project requirements. Top-5 TechEmpower benchmarks. First-class JWT, OpenAPI, and EF Core support. |
| **Entity Framework Core 8** | LINQ-based queries are type-safe and prevent SQL injection by default. Migrations provide reproducible schema evolution. Fluent API keeps domain entities free of ORM attributes. |
| **FluentValidation** | Validation rules in dedicated classes, not scattered across controllers. Auto-integrates with ASP.NET model validation pipeline. |
| **Serilog** | Structured JSON logging. Seq-compatible for local development; easily wired to Datadog or Loki in production. |

### Database & Infrastructure

| Technology | Justification |
|---|---|
| **PostgreSQL 16** | ACID compliant, open-source, excellent full-text search via `tsvector`/GIN indexes (avoids adding Elasticsearch in v1), strong JSONB support for future schema flexibility. |
| **PgBouncer** | Lightweight connection pooler. Prevents EF Core's per-request connections from exhausting PostgreSQL's `max_connections` (default 100). |
| **Docker + Docker Compose** | Reproducible dev environment. `docker compose up` starts API + DB + PgBouncer. Eliminates "works on my machine" issues. |
| **Nginx** | Serves static React build. Terminates TLS. Proxies `/api/*` to ASP.NET Core. Handles CORS headers, gzip compression, and rate limiting at the network edge. |

### DevOps

| Technology | Justification |
|---|---|
| **GitHub Actions** | Free CI/CD for open-source. Build + test + push Docker image to GHCR on every merge to main. Deploy via SSH on tag push. |
| **Railway / Render** | Zero-config PaaS. Free tier sufficient for v1. Managed PostgreSQL addon available. Upgrade path to a Hetzner CX21 VPS (€4/mo) when traffic grows. |

---

## 12. Testing Strategy

### Unit Testing — Backend

- **Framework:** xUnit + Moq + FluentAssertions
- **Target:** Service layer classes (`NotesService`, `AuthService`, `SearchService`). Repositories are mocked via their interfaces.
- **Coverage target:** ≥ 80% line coverage on the Service layer. Controllers are intentionally excluded (covered by integration tests).
- Example tests:
  - `NotesService_UpdateAsync_Returns404_WhenNoteNotFound()` — confirms IDOR protection
  - `AuthService_Login_ReturnsTokenPair_OnValidCredentials()`
  - `SearchService_SearchAsync_FiltersDeletedNotes()`

### Integration Testing — Backend

- **Framework:** xUnit + `WebApplicationFactory<Program>` (in-memory test server) + Testcontainers (spins up a real PostgreSQL Docker container per test run)
- Tests hit actual HTTP endpoints with a real database. Validates: auth flows, CRUD operations, pagination, search, and error responses.
- Test database is reset between test classes using EF Core `EnsureDeleted() + Migrate()`.
- Example tests:
  - `POST_Notes_Returns201_WithValidToken()`
  - `GET_Notes_Returns401_WithoutToken()`
  - `PUT_Notes_Returns404_WhenNoteOwnedByOtherUser()` — IDOR check

### Unit Testing — Frontend

- **Framework:** Vitest + React Testing Library + MSW (Mock Service Worker)
- MSW intercepts API calls at the network level — no real HTTP.
- Example tests:
  - `NoteEditor` auto-save debounce fires after 2 000 ms of inactivity
  - `SearchBar` does not call the API until debounce elapses
  - `AuthProvider` silently refreshes the access token on 401
  - `PrivateRoute` redirects unauthenticated users to `/login`

### End-to-End Testing

- **Framework:** Playwright
- Critical user journeys covered: Register → Login → Create Note → Edit → Add Tag → Search → Filter by Tag → Delete → Logout
- Run against the staging environment in CI on every PR merge to `main`
- Parallelised across 3 workers (Chromium, Firefox, WebKit) to catch browser-specific regressions

---

## 13. Deployment Architecture

### Environments

| Environment | Purpose | Trigger | Database |
|---|---|---|---|
| `dev` | Local development via Docker Compose | Manual | Local Postgres container |
| `staging` | PR preview + E2E tests | Push to any feature branch | Isolated staging DB |
| `production` | Live user traffic | Tag push (e.g., `v1.2.0`) | Managed PostgreSQL |

---

### CI/CD Pipeline (GitHub Actions)

```
On: push to any branch
├── 1. Checkout
├── 2. Setup .NET 8 + Node 20
├── 3. dotnet build --configuration Release
├── 4. dotnet test   (unit + integration via Testcontainers)
├── 5. npm ci + npm run build + vitest
└── (fail fast — steps below only on main/tag)

On: push to main
├── 6. docker build -t ghcr.io/org/sablikh-api:sha .
├── 7. docker push → GitHub Container Registry
└── 8. Deploy to staging (SSH → docker compose pull && docker compose up -d)

On: tag push  (v*)
├── 9.  docker tag :sha → :latest
├── 10. Deploy to production (same SSH flow)
└── 11. Run Playwright E2E smoke suite against production
```

---

### Production Topology

```
Internet
    │
    ▼
[Cloudflare]
    │  DDoS protection, CDN for hashed static assets (JS/CSS), TLS termination
    ▼
[Nginx reverse proxy]
    ├── /        → serve React build from /var/www/sablikh/dist (static files)
    └── /api/*   → proxy_pass http://localhost:5000  (ASP.NET Core)
                         │
                         ▼
                   [ASP.NET Core 8 Docker container]
                         │
                         ▼
                   [PgBouncer]  port 6432
                         │
                         ▼
                   [PostgreSQL 16]
                         │
                         └── nightly pg_dump → [S3-compatible object storage]
                                                 7-day retention
```

---

## 14. Risks & Trade-offs

### Risk Register

| Risk | Severity | Probability | Mitigation |
|---|---|---|---|
| Auto-save conflicts (two browser tabs editing the same note) | High | Medium | Warn user when note opened in a second tab using `localStorage` lock. True conflict resolution (OT/CRDTs) deferred to v2. |
| Search performance degradation at scale (>5M notes) | High | Low | PostgreSQL FTS handles this comfortably. Migration path: Meilisearch or OpenSearch extraction in v2. GIN index rebuild time is the leading indicator to monitor. |
| Single DB node — full outage on Postgres failure | High | Low | Automated daily backups with 30-minute RTO via snapshot restore. v2: streaming replication to hot standby. |
| Large note content (>100 KB) causing editor lag | Medium | Medium | Content size warning at 100 KB; virtualised rendering for very long documents. |
| Monolith module boundary drift | Low | Medium | ArchUnit checks in CI enforce no cross-module direct references. Reviewed in every PR. |
| No email verification in v1 allows fake registrations | Low | High | Email verification is a v1.1 priority task before public launch. |

---

### Key Design Trade-offs

| Decision | Chosen | Alternative | Reason |
|---|---|---|---|
| Architecture | Modular Monolith | Microservices | Operational simplicity at this scale. Module boundaries make service extraction straightforward later. |
| Search | PostgreSQL FTS (`tsvector`) | Elasticsearch | Avoids an extra stateful service. Sufficient for < 5M notes. Well-defined upgrade path. |
| Auth tokens | RS256 JWT + refresh rotation | Server-side sessions | Stateless API; easier future mobile app support; RS256 enables third-party verification. |
| ORM | Entity Framework Core | Dapper | Type safety + migrations outweigh micro-performance gains of raw SQL at this scale. |
| State management | React Query + Zustand | Redux Toolkit | 90% of state is server data — React Query handles it. Zustand covers the remaining 10% with minimal boilerplate. |
| Soft-delete | `is_deleted` flag + 30-day cron | Immediate hard delete | Allows accidental deletion recovery without a full audit-log system. |

---

## 15. Future Enhancements

### v1.1 — Email Verification & Password Reset

- SMTP integration via Resend or Mailgun
- Email verification link sent on registration
- Forgot-password flow with a time-limited, single-use reset token (hashed in DB)

### v1.2 — PWA / Offline Mode

- Service Worker caches the last-viewed notes in IndexedDB
- Edit queue stores changes offline and syncs on reconnection
- Web App Manifest for "Add to Home Screen" on mobile

### v2.0 — Real-time Collaboration

- **Yjs CRDT library** on the frontend for conflict-free concurrent edits
- **SignalR WebSocket hub** on the backend for propagating document updates
- Presence cursors showing where other users are editing

### v2.0 — Backlinks & Graph View

- `[[NoteTitle]]` wiki-link syntax parsed at save time
- Links stored in a `note_links (source_id, target_id)` table
- Graph rendered with D3 force-directed layout in a dedicated `/graph` route

### v2.1 — AI-Powered Features

- **Semantic search** via `pgvector` extension + OpenAI `text-embedding-3-small`
- **Smart tag suggestions** based on note content using a classification prompt
- **AI summarisation** triggered on-demand: `POST /api/notes/{id}/summarise`

### v2.1 — OAuth & Mobile App

- Google / GitHub OAuth 2.0 via ASP.NET Core Identity
- React Native app consuming the identical v1 API (no backend changes needed)
- Biometric unlock (Face ID / Fingerprint) on mobile

### v3.0 — Export & Interoperability

- Export all notes as a ZIP of `.md` files
- Export to Obsidian vault format (preserves tags and backlinks)
- Import from Notion (HTML export) and Bear (`.bearbundle`)

---

## Implementation Roadmap

```
v1.0  ─── Core (Auth, Notes, Tags, Search, Auto-save)
v1.1  ─── Email Verification + Password Reset
v1.2  ─── PWA / Offline Mode
v2.0  ─── Real-time Collaboration + Backlinks + Graph View
v2.1  ─── AI Features + OAuth + Mobile App
v3.0  ─── Export / Import Interoperability
```

Each milestone is independently deployable and does not require breaking changes to the v1 API contract.

---

*SabLikh SRS & System Design Document — v1.0.0 — April 2026*