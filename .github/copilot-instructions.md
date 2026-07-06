# PropelIQ Prompt Categories & Quick Reference

Organize your workflow using PropelIQ's categorized prompt library. Type `/` in any chat to access these prompts directly.

---

## 📋 Planning Workflows

Break down requirements and establish implementation strategy.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/plan-development-tasks` | Generates comprehensive implementation tasks from feature requirements | You have user stories or specs and need detailed implementation breakdown |
| `/plan-unit-test` | Generates comprehensive unit test plans | Planning test coverage and test case design |
| `/plan-cicd-pipeline` | Designs comprehensive CI/CD pipeline architecture | Setting up build stages, security gates, and deployment procedures |
| `/plan-cloud-infrastructure` | Generates comprehensive infrastructure specifications | Planning cloud resources, networking, security, and monitoring |

---

## 📚 Requirements & Discovery

Capture and organize business needs into actionable specifications.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/create-user-stories` | Generates detailed user stories with INVEST compliance | Breaking down epics into user stories with effort estimation |
| `/create-epics` | Decomposes requirements into prioritized epics | Organizing large features into epic-level requirements |
| `/create-spec` | Generates functional requirements and use case specs | Converting feature descriptions into detailed specifications |
| `/create-test-plan` | Creates comprehensive E2E test plans | Planning comprehensive test coverage with FR/NFR/TR/DR validation |
| `/create-project-plan` | Generates comprehensive project plans | Establishing scope, governance, estimates, risks, and team composition |

---

## 🎨 Design & Architecture

Transform requirements into architectural and UX designs.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/design-architecture` | Generates comprehensive design documents with NFR/TR/DR | Designing system architecture and technology stack |
| `/design-model` | Generates UML architectural and sequence diagrams | Creating visual architecture and flow diagrams |
| `/create-figma-spec` | Generates UX requirements and design system tokens | Identifying UI impact and creating screen specifications |
| `/generate-wireframe` | Transforms requirements into low/medium/high-fidelity wireframes | Visualizing user flows and component layouts |

---

## 💻 Code Generation

Transform specifications into production-ready code and scripts.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/implement-tasks` | Implements features, fixes bugs, and completes development tasks | You have detailed task files ready for implementation |
| `/generate-playwright-scripts` | Generates Playwright TypeScript automation scripts | Creating E2E test automation from test specifications |
| `/generate-figma` | Transforms screen specs into production-ready Figma designs | Converting specifications into clickable Figma prototypes |
| `/create-iac` | Generates production-ready Terraform Infrastructure as Code | Creating modular infrastructure with environment configs |
| `/create-pipeline-scripts` | Generates CI/CD pipeline scripts including GitHub Actions | Implementing automation workflows with security gates |
| `/create-automation-test` | Decomposes requirements into feature and E2E test specs | Planning Playwright automation test coverage |

---

## ✅ Code Quality & Review

Validate, improve, and document code quality.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/review-code` | Comprehensive code review across frontend/backend/database | Analyzing local changes against technology-specific best practices |
| `/pull-request` | Creates pull requests with validation and confirmation | Preparing code for submission with platform-agnostic support |
| `/evaluate-output` | Quality evaluation workflow with conditional validation | Validating any workflow output against templates and requirements |
| `/review-devops-security` | Comprehensive security review of DevOps artifacts | Conducting compliance validation on infrastructure and CI/CD code |

---

## 🐛 Bug Management

Triage, analyze, and resolve bugs systematically.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/plan-bug-resolution` | Performs bug triage, root cause analysis, and fix task generation | Investigating and planning bug resolution |
| `/bug-fixing-agent` | Orchestrates full bug resolution phase | Full bug fix orchestration including impact analysis and validation |

---

## 📊 Analysis & Assessment

Evaluate and improve existing code and systems.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/analyze-codebase` | Analyzes architecture, security, performance, and integrations | Conducting comprehensive codebase assessment |
| `/analyze-implementation` | Reviews implementation against task requirements | Verifying scope alignment and identifying gaps |
| `/analyze-ux` | Evaluates UI consistency, WCAG 2.1 AA accessibility, responsiveness | Assessing UX quality and accessibility compliance |
| `/assess-codebase-maturity` | Generates quantified 1-100 maturity scorecard | Measuring code quality across 11 quality criteria |

---

## 🤖 Full Workflow Agents

End-to-end orchestration for complete workflows.

| Agent | Purpose | Orchestrates |
|-------|---------|--------------|
| `/discovery-agent` | Orchestrates technical discovery sequentially | Requirements → architecture → modeling → UX spec → test strategy |
| `/build-feature-agent` | Orchestrates feature implementation phase | Task planning → implementation → analysis → UX review → code review |
| `/bug-fixing-agent` | Orchestrates bug resolution phase | Triage → impact analysis → implementation → analysis → UX review → code review → test updates |
| `/backlog-agent` | Transforms architect specs into backlog | Epics (with UXR mapping) → wireframes → user stories |
| `/devops-agent` | Orchestrates DevOps phase | Infrastructure planning → IaC → CI/CD design → pipeline generation → security review |
| `/validation-agent` | Orchestrates test automation sequentially | Test specs → Playwright scripts → execution → validation report |

---

## 🎯 Sprint Management

Plan and organize sprint execution.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/create-sprint-plan` | Generates dependency-aware sprint plan | Planning sprints with capacity-based allocation and sprint goals |

---

## 🚀 Prototyping

Rapidly build and validate concepts.

| Prompt | Purpose | Use When |
|--------|---------|----------|
| `/build-prototype` | Transforms business hypotheses into working prototypes | Building MVP with P0/P1 features or P2/P3 ideation blueprints |

---

## Quick Start Workflows

### New Feature Development
1. `/create-user-stories` — Break down epic into stories
2. `/plan-development-tasks` — Generate implementation tasks
3. `/implement-tasks` — Write the code
4. `/review-code` — Quality check
5. `/create-automation-test` → `/generate-playwright-scripts` — Add tests

### Bug Fix
1. `/plan-bug-resolution` — Triage and root cause analysis
2. `/implement-tasks` — Implement fix
3. `/review-code` — Code review
4. `/generate-playwright-scripts` — Add regression test

### Full Architecture Design
1. `/create-spec` — Define requirements
2. `/design-architecture` — Design system
3. `/design-model` — Create UML diagrams
4. `/create-figma-spec` — Design UX (if UI components)
5. `/plan-cloud-infrastructure` — Plan deployment infrastructure

### CI/CD Pipeline Setup
1. `/plan-cicd-pipeline` — Design pipeline stages
2. `/create-iac` — Generate Terraform code
3. `/create-pipeline-scripts` — Generate workflow scripts
4. `/review-devops-security` — Security validation

---

## Tips for Maximum Productivity

- **Start with agents** (`/discovery-agent`, `/build-feature-agent`) for end-to-end workflows
- **Use planning prompts first** to organize work before implementation
- **Combine prompts** — Analysis → Design → Planning → Implementation → Review
- **Filter by typing** — Type `/planning`, `/design`, `/testing` to see category matches
- **Reference specific prompt** — Type the full prompt name for direct access

---

## Need Help?

- **Don't know which prompt to use?** Look at "Quick Start Workflows" above
- **Want to see all prompts?** Type `/` in chat and browse the list
- **Need category-specific prompts?** Type `/category-name` (e.g., `/analysis`, `/agents`)
