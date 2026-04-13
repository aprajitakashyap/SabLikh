# Troubleshooting Guide & Prevention Strategies

## Issues Fixed

### 1. ✅ npm Vulnerabilities (11 found)
**Problem:** npm audit found 11 vulnerabilities (1 critical, 6 high, 4 moderate)
- **Critical:** axios SSRF vulnerability
- **High:** vite, rollup, path-to-regexp, picomatch, minimatch, jws
- **Moderate:** body-parser, brace-expansion, qs, yaml

**Solution:** `npm audit fix` (21 packages updated)

**Prevention:**
- Run `npm audit` regularly in CI/CD pipelines
- Update dependencies automatically or schedule weekly audits
- Pin dependency versions to avoid unexpected updates

---

### 2. ✅ package-lock.json Out of Sync
**Problem:** Docker build failed with error:
```
npm ci can only install packages when your package.json and package-lock.json are in sync
Missing: @emnapi/core@1.9.2 from lock file
Missing: @emnapi/runtime@1.9.2 from lock file
```

**Root Cause:** Running `npm audit fix` at the root level updated `package.json` but the lock file in `apps/web/` wasn't regenerated.

**Solution Applied:**
```bash
cd apps/web
rm -rf node_modules package-lock.json
npm install
```

**Prevention:**
- Run `npm install` (not just `npm ci`) after any npm audit/update operations
- Always regenerate lock files when updating dependencies
- Don't run `npm audit fix` in monorepo roots - run in each package directory
- Git commit lock files immediately after updates

---

### 3. ✅ Deprecated Docker Compose Version Attribute
**Problem:** Docker warning:
```
WARN[0000] the attribute `version` is obsolete, it will be ignored
```

**Solution:** Removed `version: "3.9"` from docker-compose.yml

**Prevention:**
- Use latest docker-compose.yml syntax without version
- Check Docker documentation for recommended practices

---

## Architecture Overview

```
SabLikh (Monorepo)
├── apps/web/              (React + Vite frontend)
│   ├── package.json       (npm dependencies)
│   ├── package-lock.json  (dependency lock)
│   └── Dockerfile         (Node 22 + Nginx multi-stage build)
├── src/
│   ├── SabLikh.Api/       (.NET 8 API)
│   ├── SabLikh.Application/
│   ├── SabLikh.Domain/
│   └── SabLikh.Infrastructure/
├── docker-compose.yml     (Orchestration)
└── Dockerfile             (for API)
```

---

## Common Issues & Solutions

| Issue | Cause | Solution |
|-------|-------|----------|
| Package-lock.json out of sync | Updated package.json without regenerating lock | `npm install` & commit lock file |
| Docker build fails with npm error | Stale/corrupt node_modules | `rm -rf node_modules package-lock.json && npm install` |
| EACCES permission errors | Running as wrong user | Use `sudo` or fix permissions |
| Port conflicts (5000, 8080, etc.) | Services already running | `docker compose down` then restart |
| Database migration failures | Schema mismatch | `dotnet-ef database update` |
| Build timeout | Large dependencies downloading | Increase build timeout in CI/CD |

---

## Best Practices Going Forward

### 1. **Dependency Management**
```bash
# Update dependencies safely
npm audit fix              # Auto-fix vulnerabilities
npm update --save          # Update to latest safe versions
npm outdated              # Check what's outdated
```

### 2. **Git Workflow**
```bash
# Always commit lock files
git add package-lock.json
git commit -m "chore: update dependencies"

# Pull latest before building
git pull origin main
```

### 3. **Docker Build Best Practices**
```bash
# Clean rebuild
docker compose down
docker system prune -a
docker compose up --build

# Rebuild without cache
docker compose up --build --no-cache
```

### 4. **Local Development Setup**
```bash
# Initial setup
npm ci                     # Use lock file (not npm install)
npm run dev               # Frontend dev server

# In another terminal
dotnet run -p src/SabLikh.Api  # Backend dev server
```

### 5. **CI/CD Integration**
Add to your pipeline:
```yaml
- name: Check dependencies
  run: npm audit --audit-level=moderate

- name: Verify lock files
  run: npm ci              # Will fail if lock files are out of sync

- name: Build Docker images
  run: docker compose up --build
```

---

## Maintenance Checklist

- [ ] Weekly: Run `npm audit` 
- [ ] Monthly: Update dependencies with `npm update`
- [ ] Per commit: Verify `package-lock.json` is committed
- [ ] Before releases: Full `npm audit` and security scan
- [ ] Quarterly: Review and update major versions
- [ ] Per deployment: `docker compose down && docker system prune -a`

---

## Debugging Commands

```bash
# View all npm vulnerabilities
npm audit --json > vulnerabilities.json

# Verify lock file integrity
npm ci --dry-run

# Check what npm audit fix will do
npm audit fix --dry-run

# View package tree
npm ls

# Check for duplicate dependencies
npm dedupe

# Docker build troubleshooting
docker compose logs -f api        # Watch API logs
docker compose logs -f web        # Watch web logs
docker compose exec api bash      # SSH into API container
```

---

## Resources

- [npm audit documentation](https://docs.npmjs.com/cli/v7/commands/npm-audit)
- [Docker Compose best practices](https://docs.docker.com/compose/production/)
- [Node.js security best practices](https://nodejs.org/en/docs/guides/security/)
