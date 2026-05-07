# PropelIQ-Copilot

## Executive Summary

PropelIQ-Copilot is an AI-powered development framework that automates software development workflows from requirements gathering to implementation. It provides structured workflows for generating specifications, user stories, tasks, and code while enforcing comprehensive development standards across multiple languages and frameworks. The system combines business analysis, architecture design, and quality assurance into a unified platform for rapid, high-quality software delivery.

## Setup

PropelIQ-Copilot requires initial configuration to integrate with your project and enable AI-powered workflow automation. This setup process configures the framework files, API credentials, and MCP server integrations necessary for full functionality.

### Prerequisites

Before beginning setup, ensure you have:
- VS Code installed on your system
- Node.js and npm (required for MCP server integrations)
- Context7 API key (obtain from [Context7](https://context7.com))

### Installation Steps

#### Step 1: Copy Framework Files

Copy the following directories and files to your project root:
- `.github/` - Contains prompt definitions and development instructions
- `.propel/` - Contains templates and project artifacts
- `.vscode/` - Contains MCP configuration
- `.env-example` - Environment variable template

#### Step 2: Configure Environment Variables

1. Rename `.env-example` to `.env` in your project root
2. Open the `.env` file and replace the placeholder with your actual Context7 API key:

```bash
CONTEXT7_API_KEY=your-actual-api-key-here
```

#### Step 3: Configure Source Control

Add the following entries to your project's `.gitignore` file to prevent committing sensitive configuration:

```gitignore
# PropelIQ-Copilot Framework
.env
.github/*
.propel/templates/*
.vscode/mcp.json
```

This ensures API keys and framework-specific files remain local to your development environment.

#### Step 4: Verify Installation

1. Open "Chat" by pressing `Ctrl + Alt + I`
2. Type `\` (backslash) to view available prompts
3. Confirm that all workflows from `.github/prompts/` appear in the list

If commands are visible, your setup is complete and PropelIQ-Copilot is ready to use.

## Prompts

| Prompt | Description | Input | Output | Usage Example |
|----------|-------------|-------|--------|---------------|
| `analyze-codebase` | Entry point for comprehensive codebase analysis with architectural insights and strategic recommendations | Repository URL, folder path, technology stack, business domain (optional) | `.propel/context/docs/codeanalysis.md` | `/analyze-codebase` |
| `analyze-implementation` | Reviews completed code changes against task requirements for scope alignment and quality assessment | Task file path | `.propel/context/tasks/us_XXX/reviews/task-review-<task-id>.md`, console output | `/analyze-implementation .propel/context/tasks/task_001/task_001.md` |
| `analyze-ux` | UI/UX analysis via Playwright for visual consistency, accessibility, and responsiveness. | Task file path (recommended), or server URL with app path | `.propel/context/tasks/us_XXX/reviews/ui-review-<task-id>.md` | `/analyze-ux .propel/context/tasks/us_001/task_001.md` |
| `build-prototype` | Transforms business hypotheses into working validation prototypes within 80 hours with priority-based scoping | Business hypothesis, feature idea, problem statement | Working prototype code | `/build-prototype "E-commerce checkout flow"` |
| `create-automation-test` | Decomposes functional requirements into feature-level and E2E test workflow specifications for Playwright automation | spec.md, feature name, or UC-XXX (optional), --type flag | `.propel/context/test/tw_<feature>.md`, `.propel/context/test/e2e_<journey>.md` | `/create-automation-test --type feature` |
| `create-epics` | Generates EP-XXX epics with requirement mappings, priorities, business value. | File path to requirements document, free text epic scope (optional) | `.propel/context/docs/epics.md` | `/create-epics spec.md` |
| `create-project-plan` | Generates project plan with scope, milestones, AI-adjusted cost baseline, auto-derived team composition, and risk register from discovery phase outputs | spec.md (required), design.md (required), `--start-date`, `--buffer` flags (optional) | `.propel/context/docs/project_plan.md` | `/create-project-plan` |
| `create-figma-spec` | Derives screens from requirements, creates screen specifications with state requirements, flows, and design tokens | Path to spec.md file (optional) | `.propel/context/docs/figma_spec.md`, `.propel/context/docs/designsystem.md` | `/create-figma-spec` |
| `create-iac` | Generates Terraform modules for multi-cloud providers from infrastructure specification | infra-spec.md, --provider flag | `.propel/context/iac/<provider>/terraform/` | `/create-iac --provider <cloud>` |
| `create-pipeline-scripts` | Generates GitHub Actions workflow files from CI/CD specification | cicd-spec.md, --platform flag | `.propel/context/pipelines/github-actions/` | `/create-pipeline-scripts` |
| `create-spec` | Generates functional requirements (FR-XXX) and Use Case specifications with PlantUML diagrams | Feature specifications, business requirements, project scope documents (.pdf, .txt, .md, .docx) | `.propel/context/docs/spec.md` | `/create-spec project-scope.md` |
| `create-sprint-plan` | Generates sprint plans with dependency-ordered story allocation, sprint goals, capacity planning, and critical path analysis | epics.md (required), us_*.md (required), project_plan.md (recommended), EP-XXX filter, `--sprint-duration`, `--velocity`, `--buffer` flags (optional) | `.propel/context/docs/sprint_plan.md` | `/create-sprint-plan` |
| `create-test-plan` | Generates comprehensive E2E test plans from spec.md and design.md with full requirement traceability | spec.md, design.md, feature name (optional), --scope flag | `.propel/context/docs/test_plan_[feature].md` | `/create-test-plan --scope full` |
| `create-user-stories` | Generates INVEST-compliant user stories with acceptance criteria, effort estimation, and Visual Design Context section | Scope file path, Epic ID, feature text, or epic URL | `.propel/context/tasks/us_XXX/us_XXX.md` | `/create-user-stories scope.md EP-001` |
| `design-architecture` | Generates comprehensive design documents including NFR, TR, DR requirements and architecture patterns | Feature file path (optional) | `.propel/context/docs/design.md` | `/design-architecture .propel/context/docs/spec.md` |
| `design-model` | Generates UML architectural diagrams including conceptual, component, deployment, data flow, ERD, and sequence diagrams | Path to spec.md or codeanalysis.md (optional) | `.propel/context/docs/models.md` | `/design-model spec.md` |
| `generate-figma` | Transforms screen specifications into production-ready Figma structures with component libraries and clickable prototypes | figma_spec.md, designsystem.md | Figma artifacts and JPG exports | `/generate-figma` |
| `generate-playwright-scripts` | Generates production-ready Playwright TypeScript scripts from test workflow specifications | tw_*.md or e2e_*.md file(s), --type flag | `test-automation/tests/*.spec.ts`, `test-automation/e2e/*.spec.ts`, `test-automation/pages/*.page.ts` | `/generate-playwright-scripts` |
| `generate-wireframe` | Generates wireframe with SCR-XXX traceability, navigation map, and UXR coverage validation. | figma_spec.md (primary), fidelity level (low/high), `--generate-wireframes` flag | `.propel/context/wireframes/[Lo-Fi\|Hi-Fi]/wireframe-SCR-XXX-{name}.html`, `navigation-map.md` | `/generate-wireframe --fidelity=high` |
| `implement-tasks` | Implements features, fixes bugs, and completes development tasks with systematic validation | Task file path(s), `--skip-history` (optional) | Implementation code | `/implement-tasks .propel/context/tasks/us_001/task_001.md` |
| `plan-bug-resolution` | Performs comprehensive bug triage, root cause analysis, and generates fix implementation tasks | Bug report file, URL, issue description, or error log, `--skip-history` (optional) | `.propel/context/tasks/bug_XXX/` | `/plan-bug-resolution bug-report.md` |
| `plan-cicd-pipeline` | Designs CI/CD pipeline architecture with CICD-XXX requirements and security gates | design.md, spec.md, --platform flag | `.propel/context/devops/cicd-spec.md` | `/plan-cicd-pipeline` |
| `plan-cloud-infrastructure` | Generates infrastructure specification with INFRA-XXX, SEC-XXX requirements from design.md | design.md, spec.md (optional), --cloud-provider flag | `.propel/context/devops/infra-spec.md` | `/plan-cloud-infrastructure` |
| `plan-development-tasks` | Generates implementation tasks from feature requirements with context integration | User story file path, URL, text, or feature requirements, `--skip-history` (optional) | `.propel/context/tasks/us_XXX/task_*.md` | `/plan-development-tasks .propel/context/tasks/us_001/us_001.md` |
| `plan-unit-tests` | Generates comprehensive unit test plans from user story specifications with test coverage analysis | User story file path, ID, URL, or text | `.propel/context/tasks/us_XXX/unittest/` | `/plan-unittest us_001` |
| `pull-request` | Pull request creation with comprehensive validation, conflict detection, and platform support (GitHub/Azure DevOps) | Platform, title, description (optional) | Pull request on configured platform | `/pull-request feature/auth main "Add OAuth2 authentication"` |
| `review-code` | Comprehensive code review with technology-specific analysis, static analysis, and architectural assessment | File path(s) or local changes (git diff), `--skip-history` (optional) | `.propel/code-reviews/review_<timestamp>.md`, `.propel/learnings/findings-registry.md` | `/review-code --file src/UserService.cs` or `/review-code` |
| `review-devops-security` | Mandatory security gate reviewing IaC and pipelines for compliance | infra-spec.md, cicd-spec.md, generated artifacts | `.propel/context/devops/security-reviews/review_*.md` | `/review-devops-security` |

## Agentic Orchestrators

Agentic orchestrators automate multi-step workflows by sequentially invoking individual workflows, managing conditional branching, and providing unified progress tracking. Each orchestrator targets a specific phase of the development lifecycle.

| Orchestrator | Description | Handoff | Usage Example |
|--------------|-------------|---------|---------------|
| `discovery-agent` | Orchestrates technical discovery: `create-spec` ΓåÆ `design-architecture` ΓåÆ `design-model` ΓåÆ `create-figma-spec` [if UI] ΓåÆ `create-test-plan` | `/backlog-agent` | `/discovery-agent Project_Scope.md` |
| `backlog-agent` | Transforms specs into backlog: `create-epics` ΓåÆ `generate-wireframe` [optional] ΓåÆ `create-user-stories` | `/build-feature-agent` | `/backlog-agent --generate-wireframes` |
| `build-feature-agent` | Orchestrates user story implementation: `plan-development-tasks` ΓåÆ implement ΓåÆ analyze ΓåÆ UX review [if UI] ΓåÆ code review ΓåÆ unit tests | /devops-agent | `/build-feature-agent us_001` |
| `bug-fixing-agent` | Orchestrates bug resolution: `plan-bug-resolution` ΓåÆ identify test impact ΓåÆ implement ΓåÆ analyze ΓåÆ UX review [if UI] ΓåÆ code review ΓåÆ update tests [if needed] ΓåÆ run test suite | PR/Deploy | `/bug-fixing-agent bug_042` |
| `devops-agent` | Orchestrates DevOps phase: `plan-cloud-infrastructure` ΓåÆ `create-iac` ΓåÆ `plan-cicd-pipeline` ΓåÆ `create-pipeline-scripts` ΓåÆ `review-devops-security` | Artifacts ready for deployment | `/devops-agent --scope full` |
| `validation-agent` | Orchestrates test automation: `create-automation-test` ΓåÆ `generate-playwright-scripts` ΓåÆ test execution ΓåÆ validation report | `/pull-request` or `/devops-agent` | `/validation-agent --type both` |

## Instructions

| Instruction | Description |
|------|-------------|
| `ai-assistant-usage-policy` | Prevents cascade from wreaking havoc across your codebase. Prioritizes explicit user commands, factual verification over internal knowledge, and adherence to interaction philosophy. |
| `agile-methodology-guidelines` | Story breakdown best practices with max 5 story points per story (1 point = 8 hours), ensuring independent and deliverable standalone units. |
| `angular-development-standards` | Modern Angular patterns following official style guide with TypeScript strict mode, standalone components, signals, and reactive forms. |
| `aspnet-webapi-standards` | ASP.NET Core 9 REST API development with Controllers and Minimal API styles, proper routing, validation, and error handling. |
| `backend-development-standards` | Higher-level system design ensuring correctness under failure, evolvability, data integrity, observability, and production readiness. |
| `cicd-pipeline-standards` | CI/CD pipeline security and quality gates including SAST, SCA, container scanning, secrets detection, and deployment approvals. |
| `cloud-architecture-standards` | Well-Architected Framework patterns for multi-cloud providers covering networking, compute, security, and monitoring. |
| `code-anti-patterns` | Fast detection and prevention of common mistakes including god objects, circular dependencies, magic constants, and silent error swallowing. |
| `code-documentation-standards` | Self-explanatory code with minimal comments. Comment WHY, not WHAT. Write code that speaks for itself. |
| `csharp-coding-standards` | C# development standards with high-confidence suggestions, design decision documentation, and modern language feature usage. |
| `database-standards` | Higher-order data architecture covering modeling, normalization, indexing, query optimization, migration strategies, and operational quality. |
| `development-foundations` | Reference guidelines for analyzing existing tasks, understanding patterns, and maintaining consistency in task structure and naming conventions. |
| `dotnet-architecture-standards` | SOLID principles and .NET best practices for robust, maintainable systems with dependency injection, middleware patterns, and clean architecture. |
| `dry-principle-guidelines` | Enforces single-source-of-truth, prevents duplication, ensures minimal-impact changes. Anti-redundancy and surgical change rules for all artifacts. |
| `figma-design-standards` | Figma design standards for 6-page file structure, naming conventions, auto layout, component organization, and prototype flows. |
| `frontend-development-standards` | Advanced structural and operational frontend guidance covering styling, state management, component architecture, and build optimization. |
| `gitops-standards` | GitOps principles for declarative infrastructure, environment promotion, and automated reconciliation. |
| `iterative-development-guide` | Mandatory workflow process instructions requiring full review before execution and exact adherence without deviation. |
| `language-agnostic-standards` | Cross-language baseline applying KISS, YAGNI, fail-fast validation, size limits, naming clarity, error handling, and deterministic tests. |
| `markdown-styleguide` | Markdown content rules for headings, lists, code blocks, links, front matter, and proper formatting conventions. |
| `mcp-integration-standards` | MCP usage guidelines covering pagination policy for tools returning large lists, logs, files, or code with proper iteration patterns. |
| `performance-best-practices` | Performance optimization covering frontend (rendering, assets), backend (caching, async), and database (indexing, query) layers with measurement-first approach. |
| `playwright-standards` | Quick-reference checklist for Playwright locator priority, required patterns, forbidden patterns, and assertion usage. |
| `playwright-testing-guide` | Playwright testing focusing on stability, flakiness avoidance, suite sustainability, proper selectors, and explicit waits. |
| `playwright-typescript-guide` | Playwright code quality standards for test writing with TypeScript, including naming conventions and structure patterns. |
| `react-development-standards` | Modern React patterns following official documentation with hooks, functional components, context, and performance optimization. |
| `security-standards-owasp` | Enforces OWASP security best practices covering access control, encryption, injection prevention, secure configurations, and vulnerability management. |
| `software-architecture-patterns` | Architecture pattern selection matrix with guidance on layered, hexagonal, CQRS, event-driven, and microservices patterns. |
| `stored-procedure-standards` | SQL development standards for table/column naming (singular form), indexing, query optimization, and stored procedure best practices. |
| `terraform-iac-standards` | Terraform IaC standards for multi-cloud providers including module design, state management, and security patterns. |
| `template-implementation-guide` | Template structure compliance ensuring workflows produce outcomes following referenced template structure in `.propel/templates` folder. |
| `typescript-styleguide` | TypeScript development targeting 5.x/ES2022 with strict mode, type safety, modern syntax, and proper module organization. |
| `ui-ux-design-standards` | UI design and system guidance covering tokens, layout hierarchy, accessibility alignment, and interaction quality with users-first philosophy. |
| `uml-text-code-standards` | PlantUML and Mermaid diagram standards ensuring clarity, consistency, single-page focus, and proper notation usage. |
| `unit-testing-standards` | Test strategies by technology focusing on minimal tests during development, core user flows only, and strategic test placement. |
| `web-accessibility-standards` | WCAG 2.2 Level AA accessibility guidance ensuring semantic HTML, keyboard navigation, ARIA attributes, and color contrast compliance. |

## Templates

| Template | Description |
|----------|-------------|
| `automated-e2e-template` | E2E journey test workflow with session requirements, phase-based steps, checkpoints, and cross-UC traceability. |
| `automated-testing-template` | Feature-level test workflow with Happy Path, Edge Case, and Error test cases per Use Case, including YAML steps and page objects. |
| `code-review-template` | Comprehensive code review report with security assessment, licensing compliance, technology-specific analysis, and actionable feedback. |
| `codebase-analysis-template` | Comprehensive reverse engineering documentation with executive summaries, technical deep-dives, and actionable insights. |
| `cicd-specification-template` | CI/CD specification with CICD-XXX requirements, pipeline stages, security gates, and environment configurations. |
| `component-inventory-template` | UI component catalog extracted from wireframes with type classification, screen usage, and implementation status. |
| `design-analysis-template` | Design review report documenting blockers, high-priority issues, and UX findings with screenshots. |
| `design-model-template` | UML models template including conceptual, component, deployment, data flow diagrams, ERD, and sequence diagrams. |
| `design-reference-template` | UI impact assessment linking user stories to Figma projects, design images, or design system documentation. |
| `design-specification-template` | Context-rich implementation guide with validation loops, architecture goals, and progressive success strategy. |
| `devops-security-review-template` | Security review report with infrastructure posture, IaC analysis, pipeline security, and compliance assessment. |
| `epics-template` | Epic template with summary table, EP-XXX IDs, mapped requirement IDs, priorities, business value, and deliverables. |
| `figma-specification-template` | Figma design specification with UX requirements (UXR-XXX), screen inventory, component library, and design system tokens. |
| `findings-registry-template` | Registry of critical/high code review findings with root cause analysis for historical context and pattern detection. |
| `iac-module-template` | Terraform module documentation with inputs, outputs, resources, dependencies, and usage examples. |
| `infra-specification-template` | Infrastructure specification with INFRA-XXX, SEC-XXX, OPS-XXX, ENV-XXX requirements for cloud deployments. |
| `issue-triage-template` | Bug triage results with root cause analysis, fix implementation tasks, and systematic validation. |
| `project-plan-template` | Project plan with executive summary, scope definition, AI-adjusted effort estimation, team composition, milestones, cost baseline, risk register, and sprint planning bridge. |
| `requirements-template` | Standardized feature requirements with ID formats, use cases, user stories, and acceptance criteria. |
| `sprint-plan-template` | Sprint plan with configuration, epic dependency map, dependency-ordered sprint backlog, sprint goals, critical path analysis, load balance assessment, and coverage report. |
| `task-analysis-template` | Implementation analysis report with traceability matrix, logical findings, and pass/fail verdict. |
| `task-template` | AI-optimized task structure with context-rich details, validation loops, and iterative refinement approach. |
| `test-plan-template` | E2E test plan with test cases for FR, UC, NFR, TR, DR requirements, risk assessment, traceability matrix, and entry/exit criteria. |
| `unit-test-template` | Unit test plan template with user story reference, test coverage strategy, and validation criteria. |
| `user-story-template` | Canonical user story format with acceptance criteria, edge cases, traceability IDs, and INVEST principles. |
| `wireframe-reference-template` | Information architecture documentation with Figma/HTML wireframe references and screen inventory. |

---

## Prompt Execution Hierarchy

### Greenfield Projects (New Development)

```
/create-spec <project-scope.md>
Γöé   Output: spec.md (functional requirements, use cases)
Γöé
Γö£ΓöÇΓöÇ /design-architecture
Γöé   Γöé   Output: design.md (non-functional, technical, data requirements)
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /design-model
Γöé   Γöé   Γöé   Output: models.md (UML diagrams, sequences)
Γöé   Γöé   Γöé
Γöé   Γöé   ΓööΓöÇΓöÇ /create-epics
Γöé   Γöé       Γöé   Output: epics.md (epic decomposition, mappings) [includes EP-TECH]
Γöé   Γöé       Γöé
Γöé   Γöé       ΓööΓöÇΓöÇ /create-user-stories <EP-XXX>
Γöé   Γöé           Γöé   Output: us_XXX.md (stories, acceptance criteria)
Γöé   Γöé           Γöé
Γöé   Γöé           Γö£ΓöÇΓöÇ /plan-development-tasks <us_XXX.md>
Γöé   Γöé           Γöé   Γöé   Output: task_XXX.md (implementation tasks)
Γöé   Γöé           Γöé   Γöé
Γöé   Γöé           Γöé   ΓööΓöÇΓöÇ /implement-tasks <task_XXX.md>
Γöé   Γöé           Γöé       Γöé   Output: Source code (added/updated files)
Γöé   Γöé           Γöé       Γöé
Γöé   Γöé           Γöé       Γö£ΓöÇΓöÇ /analyze-implementation <task_XXX.md>
Γöé   Γöé           Γöé       Γöé       Output: Console (gap analysis, verdict)
Γöé   Γöé           Γöé       Γöé
Γöé   Γöé           Γöé       Γö£ΓöÇΓöÇ /analyze-ux [IF UI impact]
Γöé   Γöé           Γöé       Γöé       Output: ux-analysis.md (accessibility, compliance)
Γöé   Γöé           Γöé       Γöé
Γöé   Γöé           Γöé       Γö£ΓöÇΓöÇ /review-code
Γöé   Γöé           Γöé       Γöé       Output: review_<timestamp>.md (findings, recommendations)
Γöé   Γöé           Γöé       Γöé
Γöé   Γöé           Γöé       ΓööΓöÇΓöÇ /pull-request
Γöé   Γöé           Γöé               Output: PR (GitHub/Azure DevOps)
Γöé   Γöé           Γöé
Γöé   Γöé           ΓööΓöÇΓöÇ /plan-unit-tests <us_XXX>
Γöé   Γöé               Γöé   Output: test_plan_XXX.md (test cases, coverage)
Γöé   Γöé               Γöé
Γöé   Γöé               ΓööΓöÇΓöÇ /implement-tasks <test_plan_XXX.md>
Γöé   Γöé                       Output: Source code (added/updated files)
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /create-project-plan
Γöé   Γöé   Γöé   Output: project_plan.md (scope, milestones, cost baseline, risk register, team composition)
Γöé   Γöé   Γöé
Γöé   Γöé   ΓööΓöÇΓöÇ /create-sprint-plan [requires epics.md, us_*.md]
Γöé   Γöé           Output: sprint_plan.md (dependency-ordered sprints, sprint goals, critical path)
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /plan-cloud-infrastructure
Γöé   Γöé   Γöé   Output: .propel/context/devops/infra-spec.md
Γöé   Γöé   Γöé
Γöé   Γöé   ΓööΓöÇΓöÇ /create-iac
Γöé   Γöé           Output: .propel/context/iac/<provider>/terraform/
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /plan-cicd-pipeline
Γöé   Γöé   Γöé   Output: .propel/context/devops/cicd-spec.md
Γöé   Γöé   Γöé
Γöé   Γöé   ΓööΓöÇΓöÇ /create-pipeline-scripts
Γöé   Γöé           Output: .propel/context/pipelines/github-actions/
Γöé   Γöé
Γöé   ΓööΓöÇΓöÇ /review-devops-security
Γöé           Output: .propel/context/devops/security-reviews/review_*.md
Γöé
Γö£ΓöÇΓöÇ /create-figma-spec [IF UI impact]
Γöé   Γöé   Output: figma_spec.md (UX requirements, screens)
Γöé   Γöé   Output: designsystem.md (tokens, typography, colors)
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /generate-wireframe
Γöé   Γöé       Output: wireframes/ (HTML wireframes, inventory)
Γöé   Γöé
Γöé   ΓööΓöÇΓöÇ /generate-figma
Γöé           Output: Figma artifacts (structures, exports)
Γöé
ΓööΓöÇΓöÇ /create-test-plan [--scope full|critical|regression|feature:<name>]
    Γöé   Output: test_plan_[feature].md (test cases, traceability)
    Γöé
    ΓööΓöÇΓöÇ /create-automation-test [--type feature|e2e|both]
        Γöé   Output: tw_<feature>.md, e2e_<journey>.md (test workflow specifications)
        Γöé
        ΓööΓöÇΓöÇ /generate-playwright-scripts [--type feature|e2e|both]
                Output: test-automation/ (Playwright TypeScript scripts, page objects)
```

### Brownfield Projects (Existing Codebase)

#### Quick Enhancement (Direct to User Stories)

For small enhancements where requirements are clear and no epic decomposition is needed.

```
/analyze-codebase
Γöé   Output: codeanalysis.md (architecture, patterns, debt)
Γöé
Γö£ΓöÇΓöÇ /design-model [references codeanalysis.md]
Γöé   Γöé   Output: models.md (UML diagrams, sequences)
Γöé   Γöé
Γöé   ΓööΓöÇΓöÇ /create-user-stories <enhancement-requirement>
Γöé       Γöé   Output: us_XXX.md (stories, acceptance criteria)
Γöé       Γöé
Γöé       Γö£ΓöÇΓöÇ /plan-development-tasks <us_XXX.md>
Γöé       Γöé   Γöé   Output: task_XXX.md (implementation tasks)
Γöé       Γöé   Γöé
Γöé       Γöé   ΓööΓöÇΓöÇ /implement-tasks <task_XXX.md>
Γöé       Γöé       Γöé   Output: Source code (added/updated files)
Γöé       Γöé       Γöé
Γöé       Γöé       Γö£ΓöÇΓöÇ /analyze-implementation <task_XXX.md>
Γöé       Γöé       Γöé       Output: Console (gap analysis, verdict)
Γöé       Γöé       Γöé
Γöé       Γöé       Γö£ΓöÇΓöÇ /analyze-ux [IF UI impact]
Γöé       Γöé       Γöé       Output: ux-analysis.md (accessibility, compliance)
Γöé       Γöé       Γöé
Γöé       Γöé       Γö£ΓöÇΓöÇ /review-code
Γöé       Γöé       Γöé       Output: review_<timestamp>.md (findings, recommendations)
Γöé       Γöé       Γöé
Γöé       Γöé       ΓööΓöÇΓöÇ /pull-request
Γöé       Γöé               Output: PR (GitHub/Azure DevOps)
Γöé       Γöé
Γöé       ΓööΓöÇΓöÇ /plan-unit-tests <us_XXX>
Γöé           Γöé   Output: test_plan_XXX.md (test cases, coverage)
Γöé           Γöé
Γöé           ΓööΓöÇΓöÇ /implement-tasks <test_plan_XXX.md>
Γöé                   Output: Source code (added/updated files)
Γöé
ΓööΓöÇΓöÇ /create-figma-spec [IF UI impact]
    Γöé   Output: figma_spec.md (UX requirements, screens)
    Γöé   Output: designsystem.md (tokens, typography, colors)
    Γöé
    Γö£ΓöÇΓöÇ /generate-wireframe
    Γöé       Output: wireframes/ (HTML wireframes, inventory)
    Γöé
    ΓööΓöÇΓöÇ /generate-figma
            Output: Figma artifacts (structures, exports)
```

#### Medium Enhancement (With Epic Decomposition)

For larger enhancements requiring epic breakdown but not full requirements specification.

```
/analyze-codebase
Γöé   Output: codeanalysis.md (architecture, patterns, debt)
Γöé
Γö£ΓöÇΓöÇ /design-model [references codeanalysis.md]
Γöé   Γöé   Output: models.md (UML diagrams, sequences)
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /create-epics <enhancement-feature.md>
Γöé   Γöé   Γöé   Output: epics.md (epic decomposition, mappings) [NO EP-TECH]
Γöé   Γöé   Γöé
Γöé   Γöé   ΓööΓöÇΓöÇ /create-user-stories <EP-XXX>
Γöé   Γöé       Γöé   Output: us_XXX.md (stories, acceptance criteria)
Γöé   Γöé       Γöé
Γöé   Γöé       Γö£ΓöÇΓöÇ /plan-development-tasks <us_XXX.md>
Γöé   Γöé       Γöé   Γöé   Output: task_XXX.md (implementation tasks)
Γöé   Γöé       Γöé   Γöé
Γöé   Γöé       Γöé   ΓööΓöÇΓöÇ /implement-tasks <task_XXX.md>
Γöé   Γöé       Γöé       Γöé   Output: Source code (added/updated files)
Γöé   Γöé       Γöé       Γöé
Γöé   Γöé       Γöé       Γö£ΓöÇΓöÇ /analyze-implementation <task_XXX.md>
Γöé   Γöé       Γöé       Γöé       Output: Console (gap analysis, verdict)
Γöé   Γöé       Γöé       Γöé
Γöé   Γöé       Γöé       Γö£ΓöÇΓöÇ /analyze-ux [IF UI impact]
Γöé   Γöé       Γöé       Γöé       Output: ux-analysis.md (accessibility, compliance)
Γöé   Γöé       Γöé       Γöé
Γöé   Γöé       Γöé       Γö£ΓöÇΓöÇ /review-code
Γöé   Γöé       Γöé       Γöé       Output: review_<timestamp>.md (findings, recommendations)
Γöé   Γöé       Γöé       Γöé
Γöé   Γöé       Γöé       ΓööΓöÇΓöÇ /pull-request
Γöé   Γöé       Γöé               Output: PR (GitHub/Azure DevOps)
Γöé   Γöé       Γöé
Γöé   Γöé       ΓööΓöÇΓöÇ /plan-unit-tests <us_XXX>
Γöé   Γöé           Γöé   Output: test_plan_XXX.md (test cases, coverage)
Γöé   Γöé           Γöé
Γöé   Γöé           ΓööΓöÇΓöÇ /implement-tasks <test_plan_XXX.md>
Γöé   Γöé                   Output: Source code (added/updated files)
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /create-sprint-plan [requires epics.md, us_*.md]
Γöé   Γöé       Output: sprint_plan.md (dependency-ordered sprints, sprint goals, critical path)
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /plan-cloud-infrastructure
Γöé   Γöé   Γöé   Output: .propel/context/devops/infra-spec.md
Γöé   Γöé   Γöé
Γöé   Γöé   ΓööΓöÇΓöÇ /create-iac
Γöé   Γöé           Output: .propel/context/iac/<provider>/terraform/
Γöé   Γöé
Γöé   Γö£ΓöÇΓöÇ /plan-cicd-pipeline
Γöé   Γöé   Γöé   Output: .propel/context/devops/cicd-spec.md
Γöé   Γöé   Γöé
Γöé   Γöé   ΓööΓöÇΓöÇ /create-pipeline-scripts
Γöé   Γöé           Output: .propel/context/pipelines/github-actions/
Γöé   Γöé
Γöé   ΓööΓöÇΓöÇ /review-devops-security
Γöé           Output: .propel/context/devops/security-reviews/review_*.md
Γöé
ΓööΓöÇΓöÇ /create-figma-spec [IF UI impact]
    Γöé   Output: figma_spec.md (UX requirements, screens)
    Γöé   Output: designsystem.md (tokens, typography, colors)
    Γöé
    Γö£ΓöÇΓöÇ /generate-wireframe
    Γöé       Output: wireframes/ (HTML wireframes, inventory)
    Γöé
    ΓööΓöÇΓöÇ /generate-figma
            Output: Figma artifacts (structures, exports)
```

#### Comprehensive Enhancement (Full Requirements Analysis)

For major enhancements requiring complete requirements specification and architecture design.

```
/analyze-codebase
Γöé   Output: codeanalysis.md (architecture, patterns, debt)
Γöé
ΓööΓöÇΓöÇ /create-spec <enhancement-scope.md>
    Γöé   Output: spec.md (functional requirements, use cases)
    Γöé
    Γö£ΓöÇΓöÇ /design-architecture
    Γöé   Γöé   Output: design.md (non-functional, technical, data requirements)
    Γöé   Γöé
    Γöé   Γö£ΓöÇΓöÇ /design-model
    Γöé   Γöé   Γöé   Output: models.md (UML diagrams, sequences)
    Γöé   Γöé   Γöé
    Γöé   Γöé   ΓööΓöÇΓöÇ /create-epics
    Γöé   Γöé       Γöé   Output: epics.md (epic decomposition, mappings) [NO EP-TECH]
    Γöé   Γöé       Γöé
    Γöé   Γöé       ΓööΓöÇΓöÇ /create-user-stories <EP-XXX>
    Γöé   Γöé           Γöé   Output: us_XXX.md (stories, acceptance criteria)
    Γöé   Γöé           Γöé
    Γöé   Γöé           Γö£ΓöÇΓöÇ /plan-development-tasks <us_XXX.md>
    Γöé   Γöé           Γöé   Γöé   Output: task_XXX.md (implementation tasks)
    Γöé   Γöé           Γöé   Γöé
    Γöé   Γöé           Γöé   ΓööΓöÇΓöÇ /implement-tasks <task_XXX.md>
    Γöé   Γöé           Γöé       Γöé   Output: Source code (added/updated files)
    Γöé   Γöé           Γöé       Γöé
    Γöé   Γöé           Γöé       Γö£ΓöÇΓöÇ /analyze-implementation <task_XXX.md>
    Γöé   Γöé           Γöé       Γöé       Output: Console (gap analysis, verdict)
    Γöé   Γöé           Γöé       Γöé
    Γöé   Γöé           Γöé       Γö£ΓöÇΓöÇ /analyze-ux [IF UI impact]
    Γöé   Γöé           Γöé       Γöé       Output: ux-analysis.md (accessibility, compliance)
    Γöé   Γöé           Γöé       Γöé
    Γöé   Γöé           Γöé       Γö£ΓöÇΓöÇ /review-code
    Γöé   Γöé           Γöé       Γöé       Output: review_<timestamp>.md (findings, recommendations)
    Γöé   Γöé           Γöé       Γöé
    Γöé   Γöé           Γöé       ΓööΓöÇΓöÇ /pull-request
    Γöé   Γöé           Γöé               Output: PR (GitHub/Azure DevOps)
    Γöé   Γöé           Γöé
    Γöé   Γöé           ΓööΓöÇΓöÇ /plan-unit-tests <us_XXX>
    Γöé   Γöé               Γöé   Output: test_plan_XXX.md (test cases, coverage)
    Γöé   Γöé               Γöé
    Γöé   Γöé               ΓööΓöÇΓöÇ /implement-tasks <test_plan_XXX.md>
    Γöé   Γöé                       Output: Source code (added/updated files)
    Γöé   Γöé
    Γöé   Γö£ΓöÇΓöÇ /create-project-plan
    Γöé   Γöé   Γöé   Output: project_plan.md (scope, milestones, cost baseline, risk register, team composition)
    Γöé   Γöé   Γöé
    Γöé   Γöé   ΓööΓöÇΓöÇ /create-sprint-plan [requires epics.md, us_*.md]
    Γöé   Γöé           Output: sprint_plan.md (dependency-ordered sprints, sprint goals, critical path)
    Γöé   Γöé
    Γöé   Γö£ΓöÇΓöÇ /plan-cloud-infrastructure
    Γöé   Γöé   Γöé   Output: .propel/context/devops/infra-spec.md
    Γöé   Γöé   Γöé
    Γöé   Γöé   ΓööΓöÇΓöÇ /create-iac
    Γöé   Γöé           Output: .propel/context/iac/<provider>/terraform/
    Γöé   Γöé
    Γöé   Γö£ΓöÇΓöÇ /plan-cicd-pipeline
    Γöé   Γöé   Γöé   Output: .propel/context/devops/cicd-spec.md
    Γöé   Γöé   Γöé
    Γöé   Γöé   ΓööΓöÇΓöÇ /create-pipeline-scripts
    Γöé   Γöé           Output: .propel/context/pipelines/github-actions/
    Γöé   Γöé
    Γöé   ΓööΓöÇΓöÇ /review-devops-security
    Γöé           Output: .propel/context/devops/security-reviews/review_*.md
    Γöé
    Γö£ΓöÇΓöÇ /create-figma-spec [IF UI impact]
    Γöé   Γöé   Output: figma_spec.md (UX requirements, screens)
    Γöé   Γöé   Output: designsystem.md (tokens, typography, colors)
    Γöé   Γöé
    Γöé   Γö£ΓöÇΓöÇ /generate-wireframe
    Γöé   Γöé       Output: wireframes/ (HTML wireframes, inventory)
    Γöé   Γöé
    Γöé   ΓööΓöÇΓöÇ /generate-figma
    Γöé           Output: Figma artifacts (structures, exports)
    Γöé
    ΓööΓöÇΓöÇ /create-test-plan [--scope full|critical|regression|feature:<name>]
        Γöé   Output: test_plan_[feature].md (test cases, traceability)
        Γöé
        ΓööΓöÇΓöÇ /create-automation-test [--type feature|e2e|both]
            Γöé   Output: tw_<feature>.md, e2e_<journey>.md (test workflow specifications)
            Γöé
            ΓööΓöÇΓöÇ /generate-playwright-scripts [--type feature|e2e|both]
                    Output: test-automation/ (Playwright TypeScript scripts, page objects)
```

### Bug Resolution Track

```
/plan-bug-resolution <bug-report.md>
Γöé   Output: task_XXX.md (root cause, fix tasks)
Γöé
ΓööΓöÇΓöÇ /implement-tasks <task_XXX.md>
    Γöé   Output: Source code (bug fixes)
    Γöé
    Γö£ΓöÇΓöÇ /analyze-implementation <task_XXX.md>
    Γöé       Output: Console (gap analysis, verdict)
    Γöé
    Γö£ΓöÇΓöÇ /analyze-ux [IF UI impact]
    Γöé       Output: ux-analysis.md (accessibility, compliance)
    Γöé
    Γö£ΓöÇΓöÇ /review-code
    Γöé       Output: review_<timestamp>.md (findings, recommendations)
    Γöé
    ΓööΓöÇΓöÇ /pull-request
            Output: PR (GitHub/Azure DevOps)
```

### Rapid Prototyping Track

```
/build-prototype "<business hypothesis>"
    Output: mvp/ (working prototype)
    Constraint: 80-hour timebox (priority-based scoping if exceeds budget)
```

## Database Setup

The backend API uses PostgreSQL 16 with the pgvector extension for 768-dimension embedding storage and cosine similarity search.

### Prerequisites

1. Install PostgreSQL 16:
     ```powershell
     winget install PostgreSQL.PostgreSQL
     ```
2. Install pgvector extension (version 0.7 or later):
     - Option A: Build from source: https://github.com/pgvector/pgvector#installation
     - Option B: Use Windows binaries: https://github.com/pgvector/pgvector/releases

### Create Local Database and User

Run in `psql` as a PostgreSQL superuser:

```sql
CREATE USER propeliq_user WITH PASSWORD 'your_password';
CREATE DATABASE propeliq_dev OWNER propeliq_user;
GRANT ALL PRIVILEGES ON DATABASE propeliq_dev TO propeliq_user;
```

Update local connection string in `src/PropelIQ.Api/appsettings.Development.json`:

```json
{
    "ConnectionStrings": {
        "DefaultConnection": "Host=localhost;Port=5432;Database=propeliq_dev;Username=propeliq_user;Password=YOUR_PASSWORD_HERE"
    }
}
```

### Apply EF Core Migrations

```powershell
dotnet ef database update --project src/PropelIQ.Api --startup-project src/PropelIQ.Api
```

### Verify pgvector Extension and 768-Dimension Operations

Run in `psql` against `propeliq_dev`:

```sql
SELECT extversion FROM pg_extension WHERE extname = 'vector';

CREATE TEMP TABLE _pgvector_smoke_test (id serial, embedding vector(768));

INSERT INTO _pgvector_smoke_test (embedding)
VALUES ('[' || array_to_string(array_fill(0.1::float4, ARRAY[768]), ',') || ']');

SELECT id, embedding <=> '[' || array_to_string(array_fill(0.1::float4, ARRAY[768]), ',') || ']' AS cosine_distance
FROM _pgvector_smoke_test
ORDER BY cosine_distance
LIMIT 1;

DROP TABLE _pgvector_smoke_test;
```

Expected result:
- `extversion` is `0.7.x` or later
- cosine query returns one row with distance near `0.0`

## Database Migrations

EF Core 8 manages the PropelIQ schema via versioned migrations. Migrations are applied **automatically at startup** by `MigrationService` (before the HTTP server accepts requests) — no manual `dotnet ef` step is required in the IIS deployment process.

### Creating a New Migration

Follow the naming convention `<YYYYMMDD>_<PascalCaseDescription>`:

```powershell
dotnet ef migrations add 20260510_AddAppointmentTable --project src/PropelIQ.Api
```

After generation, review `Up()` and `Down()` against the backward-compatibility rules in [src/PropelIQ.Api/Migrations/MIGRATIONS.md](src/PropelIQ.Api/Migrations/MIGRATIONS.md) before committing.

### Applying Migrations (Manual / Local Development)

```powershell
dotnet ef database update --project src/PropelIQ.Api
```

Migrations are also applied **automatically at application startup** by `MigrationService`. On success, Serilog logs at INFO:

```
EF Core migrations: schema is up to date. No pending migrations.
```

or if migrations were applied:

```
EF Core migrations: applying N pending migration(s): <names>
EF Core migrations: all pending migrations applied successfully.
```

### Listing Applied Migrations

```powershell
dotnet ef migrations list --project src/PropelIQ.Api
```

Expected output (after initial setup):

```
20xxxxxx_InitialCreate                   (Applied)
20xxxxxx_AddIdentityAndRefreshTokens     (Applied)
20xxxxxx_AddSecurityAuditLog             (Applied)
```

### Rolling Back a Migration

```powershell
# Roll back to a specific migration
dotnet ef database update <PreviousMigrationName> --project src/PropelIQ.Api

# Remove the latest unapplied migration file
dotnet ef migrations remove --project src/PropelIQ.Api
```

> Never remove a migration already applied to a shared environment. Use a revert migration instead.

### Backward-Compatibility Rules

See [src/PropelIQ.Api/Migrations/MIGRATIONS.md](src/PropelIQ.Api/Migrations/MIGRATIONS.md) for the full checklist (AC-3, NFR-021, DR-014).

**Key rules:**
- `DROP COLUMN` — forbidden until the prior version no longer references the column
- `RENAME COLUMN` without alias — forbidden; use add-copy-drop pattern across releases
- `ALTER COLUMN NOT NULL` on existing data — two-phase: add nullable, then backfill + constrain
- `ADD COLUMN` (nullable or with `DEFAULT`) — always safe



The backend uses [Upstash Redis](https://upstash.com) as the slot availability cache layer (NFR-002, NFR-020).

**Create a free Upstash Redis instance:**

1. Sign up at <https://upstash.com> and create a new Redis database
2. Choose the region closest to your deployment target
3. Copy the **Redis Connection String** (TLS — `rediss://` scheme) from the Upstash console

**Configure the connection string locally:**

Update `src/PropelIQ.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "RedisConnection": "rediss://default:<TOKEN>@<HOST>:<PORT>"
  }
}
```

> Replace `<TOKEN>`, `<HOST>`, and `<PORT>` with values from your Upstash dashboard.
> Never commit real tokens — use placeholder values in source control.

**Production — environment variable override:**

Set the connection string as a Windows or IIS environment variable (never in committed `appsettings.json`):

```powershell
# Windows environment variable (system-level)
[System.Environment]::SetEnvironmentVariable(
  "ConnectionStrings__RedisConnection",
  "rediss://default:<TOKEN>@<HOST>:<PORT>",
  "Machine"
)
```

**Verify on startup:**

When `RedisConnection` is correctly configured, the application logs at INFO level:

```
Redis connectivity probe: SUCCESS. Cache is operational.
```

If Redis is unavailable, the application still starts — cache operations fall back to the database with WARNING-level logs (AC-4).

### Background Job Processor (Hangfire)

The backend uses [Hangfire](https://www.hangfire.io/) 1.8+ for durable background job processing, backed by the same PostgreSQL 16 database (no additional infrastructure required).

**How it works:**

- Hangfire automatically creates its own `hangfire.*` schema tables on first startup — no EF Core migrations needed.
- A `PingJob` is enqueued every time the application starts to validate queue connectivity. Expect it to execute within 30 seconds of startup.
- The Hangfire dashboard is available at `/hangfire` — accessible only to users with the **Admin** role.

**Configuration (`appsettings.json`):**

```json
{
  "Hangfire": {
    "WorkerCount": 5,
    "DashboardTitle": "PropelIQ Background Jobs"
  }
}
```

| Key | Default | Purpose |
|-----|---------|---------|
| `WorkerCount` | `5` | Number of concurrent background workers |
| `DashboardTitle` | `PropelIQ Background Jobs` | Title shown in the Hangfire dashboard UI |

**Accessing the dashboard (local dev):**

1. Start the API: `dotnet run --project src/PropelIQ.Api`
2. Log in as an Admin-role user and obtain a JWT access token
3. Navigate to `https://localhost:7214/hangfire` — use a browser session authenticated as Admin

> The dashboard is restricted to Admin role (OWASP A01). Unauthenticated or non-Admin requests receive `401 Unauthorized`.

**Verify on startup:**

When Hangfire is correctly configured, the application logs:

```
Hangfire background job processor registered with PostgreSQL storage.
Hangfire startup ping job enqueued. Expect execution within 30 seconds.
Hangfire ping job executed. Background job processor is operational.
```

---

*For detailed prompt documentation, refer to individual prompt files in `.github/prompts/`. For comprehensive instructions details, see files in `.github/instructions/`. For template structures, see files in `.propel/templates/`.*
