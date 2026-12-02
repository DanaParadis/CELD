# COMP 3402 — Software Engineering II

**Project:** Campus Equipment Lending Desk (CELD)  
**Version:** 2.2.2

# Day 6 — Production Hardening, CI/CD and Deployment

## Learning objectives

Demonstrate production readiness and automated delivery, explain engineering decisions, and identify improvements through group discussion.

## Prepare

Complete Day 5 tasks. Verify documentation, automated tests, production hardening, CI/CD and the deployed application. Record the exact release SHA and prepare your presentation and demonstrations.

## Presentation and demonstration

You have **10 minutes per group**, including demonstrations.

Answer all seven questions in your presentation. Explain each concept in your own words, connect it to your assigned starting architecture profile and actual implementation, justify your decisions and trade-offs, and support your claims with evidence.

Use approximately seven content slides (one per question). Prepare code files, browser tabs and executed results in advance. The evidence below identifies what to include in your slides or repository and what to show during your presentation. Combine related demonstrations; you do not need a separate live demonstration for every question. Every member must participate. Explain non-applicable items and disclose incomplete or unverified work.

## Mandatory presentation guideline questions

### 1. Production readiness

What distinguishes a working application from a production-ready application? What changes did you implement, and why?

**Expected evidence**

- **Slides:** Before-and-after comparison of risks, hardening measures and results.
- **Repository:** Representative code or configuration changes.
- **Show or demonstrate:** Show one hardening measure and its observable effect.

### 2. Full-stack security

How does your architecture protect users, data and the application across the frontend, backend, database and deployment environment? Justify your decisions.

**Expected evidence**

- **Slides:** Security diagram showing trust boundaries (where access must be checked) and controls.
- **Repository:** Authentication, authorization, validation and security configuration.
- **Show or demonstrate:** Show rejection of an unauthorized operation or invalid request.

### 3. Reliability and data integrity

How does your architecture handle concurrent operations, failures and inconsistent data? Justify your implementation.

**Expected evidence**

- **Slides:** Concurrency and transaction boundaries.
- **Repository:** Business rules, database constraints, transactions and tests.
- **Show or demonstrate:** Show executed concurrency or atomicity test results (AC-04, AC-10).

### 4. Configuration and environment management

How do you separate development and production while keeping configuration secure, consistent and reproducible?

**Expected evidence**

- **Slides:** Development versus production settings and services.
- **Repository:** Configuration templates, secret references, database initialization and migrations.
- **Show or demonstrate:** Show production configuration without revealing secret values.

### 5. Continuous integration

How does CI automatically verify quality and prevent defective changes from progressing toward deployment?

**Expected evidence**

- **Slides:** Workflow diagram: triggers, jobs, steps and quality gates.
- **Repository:** GitHub Actions workflows and automated tests.
- **Show or demonstrate:** Show successful, deliberately failed and corrected successful CI runs (AC-14).

### 6. Continuous delivery and deployment

How do you deliver, deploy, identify, verify and recover a release? Justify your strategy.

**Expected evidence**

- **Slides:** Delivery pipeline and deployment architecture.
- **Repository:** Deployment configuration, recovery instructions and release SHA.
- **Show or demonstrate:** Show deployed sign-in and Reserve → Pickup → Return, persistence evidence and matching SHA (AC-15).

### 7. Architectural trade-offs

How did your assigned architecture facilitate or complicate hardening, testing, CI/CD, deployment and maintenance?

**Expected evidence**

- **Slides:** Architecture diagram and advantages, disadvantages and trade-offs.
- **Repository:** Representative components, dependencies, ADRs and clean-checkout evidence (AC-13).
- **Show or demonstrate:** Show code illustrating an architectural advantage or limitation.

Show the required CI and deployed workflow evidence (AC-14 and AC-15). Use existing executed results rather than waiting for a pipeline to run during class.

## Group discussion

Compare approaches and identify overlooked security risks, inadequate hardening, unnecessary complexity, CI/CD weaknesses, deployment risks, missing tests and maintainability concerns. Record relevant findings in your Review Findings Log.

## After discussion — Revise and verify

Before Day 7:

- Evaluate findings and implement justified additional production hardening measures.
- Correct defects and improve CI/CD and deployment configuration.
- Execute regression and production verification tests.
- Update documentation, ADRs, RTM and Review Findings Log.
- Redeploy the revised application and record closure evidence and the new release SHA.

You do not need to implement every recommendation. Justify rejected recommendations or accepted risks; mandatory SRS requirements remain unchanged.

## AI agent instructions — copy and paste

> We are CELD Group [number], assigned starting profile [profile]. Examine our approved SRS, actual repository, Day 6 release SHA, hardening measures, CI/CD workflows, deployment configuration, test evidence and discussion findings. Help us evaluate findings, identify additional hardening opportunities, explain trade-offs, implement justified improvements, correct delivery weaknesses, execute regression and production verification tests, update documentation, ADRs, RTM and Review Findings Log, and redeploy. Identify remaining risks and technical debt. Explain each change and provide observed evidence. Do not silently change architecture, weaken the SRS, expose secrets or invent results.

## Deliverables

1. GitHub repository link.
2. Deployment link.
3. PowerPoint or equivalent presentation document link.

## Grading rubric

Your Day 6 evaluation is formative: use your score and feedback to improve your product before Day 7. This score is not averaged with your final grade.

### GitHub repository URL

| # | Evaluation criterion | Points |
|---:|---|---:|
| 1 | Requirements engineering and traceability | 5 |
| 2 | Architecture and design | 10 |
| 3 | Implementation and code quality | 10 |
| 4 | Verification and validation | 10 |
| 5 | Production hardening | 5 |
| 6 | CI/CD | 5 |
| 7 | Documentation | 5 |
| | **Subtotal** | **50** |

### Deployment URL

| # | Evaluation criterion | Points |
|---:|---|---:|
| 8 | Functional correctness | 5 |
| 9 | Security and access control | 3 |
| 10 | Reliability and data integrity | 3 |
| 11 | Usability and performance | 2 |
| 12 | Deployment integrity | 2 |
| | **Subtotal** | **15** |

### Presentation document(s)

| # | Evaluation criterion | Points |
|---:|---|---:|
| 13 | Conceptual understanding | 10 |
| 14 | Engineering decisions and justifications | 10 |
| 15 | Supporting evidence and demonstrations | 10 |
| 16 | Critical evaluation | 5 |
| | **Subtotal** | **35** |

**Total: 100 points.**

### Performance levels

Each criterion earns a percentage of its available points according to the quality of your work.

| # | Evaluation criterion | Points |
|---:|---|---:|
| 1 | Exemplary — Correct, complete, justified and verified | 100% |
| 2 | Proficient — Mostly correct and complete, with minor deficiencies | 85% |
| 3 | Developing — Adequate but contains noticeable deficiencies | 70% |
| 4 | Insufficient — Significant deficiencies or incomplete evidence | 50% |
| 5 | Not demonstrated — Missing, incorrect or unsupported by evidence | 0% |

## General Grading Rules

In professional software engineering, delivering source code that cannot be accessed, built or deployed constitutes a delivery failure, regardless of how much effort went into its development.

Remember:

- Writing code is not the same as delivering software.
- A successful build on your own computer does not establish reproducibility.
- Providing a URL that works for you does not establish accessibility.
- Completing an assignment includes verifying the submitted deliverables.

Before submitting, make sure you understand these rules.

**All automatic-zero (0/F) penalties apply to the entire assignment, not just the affected deliverable. Any one of these violations results in 0/100, regardless of the quality of the other deliverables.** Point deductions also apply to the overall assignment grade.

- **[−10 pts.]** Deduction for each day or fraction of a day late, up to 50 points — deadlines are part of professional accountability.
- **[−15 pts.]** Deduction for reading from a script — you must demonstrate your own understanding.
- **[0/F]** Broken or private GitHub link — your engineering work cannot be inspected or verified.
- **[0/F]** Broken or private deployment link — your delivered software cannot be accessed or evaluated.
- **[0/F]** Broken or private presentation link — your required presentation evidence cannot be evaluated.
- **[0/F]** Repository that fails to clone or build successfully — your software is not reproducible.
- **[0/F]** Copying another person's repository and presenting it as your own — this violates academic integrity and is subject to institutional procedures.

Before the deadline, verify all submitted links in a private browser window, clone and build your repository in a clean environment using your documentation, and confirm that your deployed application works. Report independently verifiable infrastructure outages promptly; these are distinct from failures under your control.

## Rules

- Every group member must understand and defend the entire product in their own words.
- Treat AI-generated artifacts as proposals until reviewed and verified.
- Preserve the approved SRS and record justified architecture changes in ADRs.
- Never expose secrets or report unexecuted tests as passed. Explicitly report failures, blocked checks and remaining limitations.
