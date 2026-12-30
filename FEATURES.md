# GitMind CLI — Feature Roadmap

## ✅ Implemented (v1.2.0)

### Core
- Git repository detection
- Repository status (branch, clean/dirty, file counts)
- Diff extraction (modified, added, deleted, renamed, untracked)
- Controlled staging (specific files or all)
- Commit creation with message
- Branch management (list, create, switch, delete)
- Remote management (list, add, check connection)
- Sync status (ahead/behind/diverged)
- Push and pull
- Undo (unstage, soft reset, revert)
- Commit history
- Pull Request creation (GitHub API)
- Auto workflow (detect → analyze → security → commit → push)

### AI Features
- Multi-provider AI (Gemini, OpenAI, Anthropic)
- Commit message generation (Conventional Commits)
- Change analysis
- PR description generation
- Configurable language (French/English)
- Configurable model per provider

### Security
- Sensitive file detection (.env, .pem, .key, secrets)
- Force push protection
- Destructive operation confirmation
- Secret masking in logs
- Dry-run mode

### UX
- Interactive mode (menu-based)
- Direct command mode
- Non-interactive mode (-y flag)
- Spectre.Console rich output (tables, colors)
- Auto-update check
- Shell-friendly (works in scripts/pipelines)

### Packaging
- .NET global tool (NuGet)
- npm wrapper package
- GitHub Actions CI/CD
- GitHub Pages documentation

---

## 🔴 High Priority (Next)

### 1. Enhanced Security Scanning
- Regex-based secret detection (API keys, tokens, passwords)
- Integration with gitleaks/truffleHog
- Large file detection (>10MB)
- Auto-block commit if secret detected
- Pre-commit hook installation

### 2. Merge Conflict Detection
- Detect conflicts before pull
- Interactive conflict resolution
- Display conflicting files
- Abort on conflict with clear message

### 3. Commit Message Improvements
- `--regenerate` flag for non-interactive regeneration
- `--message-file` to read from file
- Save rejected messages for prompt improvement
- Commit message templates

### 4. Shell Completion
- Bash/Zsh/PowerShell auto-completion
- `gitmind completion <shell>` command

---

## 🟡 Medium Priority

### 5. Changelog Generation
```bash
gitmind changelog --from v1.0.0 --to v1.1.0
```
- Generate CHANGELOG.md from Conventional Commits
- Group by type (feat, fix, etc.)
- Include PR links

### 6. PR Review with AI
```bash
gitmind pr review 42
```
- Analyze PR changes
- Generate review comments
- Suggest improvements

### 7. `gitmind doctor`
- Check Git installation
- Check .NET runtime
- Verify .gitmind config
- Test AI connection
- Check remote connectivity
- Validate repository state

### 8. Git Hooks Integration
- `gitmind hooks install` — install pre-commit, commit-msg, pre-push
- Pre-commit: secret scan
- Commit-msg: Conventional Commits validation
- Pre-push: run tests

### 9. Team Conventions
- Shared `.gitmind` config in repo (not gitignored)
- Commit templates per project
- Branch naming rules enforcement
- Required reviewers configuration

---

## 🟢 Low Priority (Nice-to-have)

### 10. Daemon/Watcher Mode
```bash
gitmind watch
```
- Watch for file changes
- Auto-propose commits
- Background monitoring

### 11. Repository Statistics
```bash
gitmind stats
```
- Commit count, contributors
- Most modified files
- Code churn analysis
- Activity timeline

### 12. VS Code Extension
- GitMind panel in VS Code
- Inline commit suggestions
- Status bar integration

### 13. Monorepo Support
- Detect sub-projects
- Per-package commits
- Workspace-aware staging

### 14. Local AI (Ollama)
- Support local models for privacy
- Offline commit generation
- No API key required

### 15. PR Templates
```bash
gitmind pr create --template bug-fix
```
- Predefined PR templates
- Custom template support

### 16. Commit Message Learning
- Learn from user edits
- Improve suggestions over time
- Personalized style

### 17. Multi-repo Management
```bash
gitmind repos list
gitmind repos sync-all
```
- Manage multiple repositories
- Bulk operations

---

## 📋 Implementation Order (Recommended)

1. Enhanced Security Scanning
2. `gitmind doctor`
3. Changelog Generation
4. Shell Completion
5. Merge Conflict Detection
6. Commit Message Improvements
7. Git Hooks Integration
8. PR Review with AI
9. Team Conventions
10. Remaining features as needed