# COMP 3402 — Software Engineering II

**Project:** Campus Equipment Lending Desk (CELD)  
**Version:** 2.2.2

# Day 7 — Final Engineering Review and Defense

## Learning objectives

Demonstrate a verified, deployed product, defend engineering decisions and explain how the product evolved through reviews and AI-assisted development.

## Prepare

Complete Day 6 revisions and additional hardening. Execute acceptance and regression tests, verify CI and deployment against the exact final release SHA, finish documentation and RTM, update ADRs and findings, document remaining risks and prepare your final presentation.

## Final presentation and demonstration

You have **10 minutes per group**, including demonstrations.

Answer all seven questions in your presentation. Explain each concept in your own words, connect it to your assigned starting architecture profile and actual implementation, justify your decisions and trade-offs, and support your claims with evidence.

Use approximately seven content slides (one per question). Prepare code files, browser tabs and executed results in advance. The evidence below identifies what to include in your slides or repository and what to show during your presentation. Combine related demonstrations; you do not need a separate live demonstration for every question. Every member must participate. Explain non-applicable items and disclose incomplete or unverified work.

## Mandatory presentation guideline questions

### 1. Requirements engineering and traceability

How did you translate requirements into architecture, implementation and verifiable acceptance criteria? How do you demonstrate satisfaction?

**Expected evidence**

- **Slides:** Example linking a requirement to implementation, test and result; status of all five use cases.
- **Repository:** RTM, corresponding code and tests.
- **Show or demonstrate:** Show a deployed business operation satisfying a selected requirement.

### 2. Software architecture

How does your architecture organize responsibilities, dependencies and business logic? Justify its trade-offs and evolution from your assigned profile.

**Expected evidence**

- **Slides:** Original and final architecture diagrams highlighting changes.
- **Repository:** Representative components, dependencies and ADRs.
- **Show or demonstrate:** Show code illustrating separation of concerns, cohesion and coupling.

### 3. Full-stack integration

How do the frontend, backend and database collaborate to execute a business operation while maintaining security, business rules and data integrity?

**Expected evidence**

- **Slides:** Sequence diagram of the request-response lifecycle.
- **Repository:** Frontend component, API endpoint, business logic and persistence code.
- **Show or demonstrate:** Execute the operation and inspect its HTTP request and response in browser developer tools without revealing credentials or tokens.

### 4. Software verification and validation

How does your testing strategy provide confidence in correctness, reliability, security and performance? What are its limitations?

**Expected evidence**

- **Slides:** Test categories, results and limitations.
- **Repository:** Automated tests, RTM and acceptance evidence.
- **Show or demonstrate:** Show executed tests for significant business rules or quality requirements.

### 5. Iterative improvement and additional production hardening

What improvements resulted from Day 6 review? Why were they necessary, and how did you verify effectiveness without introducing regressions?

**Expected evidence**

- **Slides:** Findings, selected improvements, rejected or deferred recommendations, reasons and results.
- **Repository:** Review Findings Log, Git changes, tests and ADRs.
- **Show or demonstrate:** Show an additional hardening measure and its verification evidence; explain if no further measure was justified.

### 6. Maintainability and software evolution

How do architecture, documentation, tests and CI/CD support future maintenance and development? What technical debt and trade-offs remain?

**Expected evidence**

- **Slides:** Maintainability assessment, remaining risks and proposed improvements.
- **Repository:** Component organization, documentation, tests, CI/CD and final release SHA.
- **Show or demonstrate:** Show where and how a representative future change would be implemented.

### 7. AI-assisted software engineering

How did you evaluate, verify, critique and improve AI-generated solutions? Which decisions required human judgment, and what lessons transfer to future projects?

**Expected evidence**

- **Slides:** Example of an AI proposal, evaluation and resulting decision.
- **Repository:** AI interaction records, findings, ADRs and corrected artifacts.
- **Show or demonstrate:** Show a representative AI-generated solution that you corrected, rejected or improved.

Audit all acceptance criteria (`AC-01`–`AC-16`) in the RTM, including provider-faithful concurrency, atomic history, reproducible setup, CI failure detection, deployed verification and performance. Technical debt means compromises or weaknesses that may increase future development costs.

## Individual technical defense

Every member must understand the entire product, not only their own contributions. Be prepared to explain diagrams, trace a browser request through the API and database, locate business rules, explain abstractions, predict invalid or concurrent operations, explain executed tests, hardening measures and CI workflows, justify decisions and describe a safe bounded modification.

## AI agent instructions — copy and paste

> We are CELD Group [number], assigned starting profile [profile]. Examine our approved SRS, final repository at [release SHA], ADRs, documentation, RTM, executed tests, Review Findings Log, hardening records, CI/CD and deployment evidence. Audit AC-01 through AC-16 and identify missing, failed, blocked or unverified requirements. Compare our original and final architecture and explain trade-offs. Compare Day 6 and final releases, including additional hardening. Review documentation, CI/CD, deployed release and remaining technical debt. Help organize our presentation using actual artifacts and generate individual defense questions about our implementation. Never fabricate results or conceal defects. Help every member understand, justify, verify, critique and defend the product.

## Final deliverables

1. **GitHub repository link:** final source code, tests, documentation, RTM, ADRs, hardening records, review findings, CI/CD workflows and release notes.
2. **Deployment link:** access to the final deployed application corresponding to the identified release SHA.
3. **PowerPoint or equivalent presentation document link:** final product, architecture evolution, engineering decisions, initial and additional hardening, CI/CD, deployment, verification evidence and remaining technical debt.

## Grading rubric

Your Day 7 evaluation is summative and determines your final grade. You receive up to 90 points for group work and 10 points for your individual technical defense.

### GitHub repository URL

| # | Evaluation criterion | Points |
|---:|---|---:|
| 1 | Requirements engineering and traceability | 5 |
| 2 | Architecture and design | 10 |
| 3 | Implementation and code quality | 10 |
| 4 | Verification and validation | 10 |
| 5 | Production hardening | 5 |
| 6 | CI/CD | 5 |
| 7 | Documentation and engineering evolution | 5 |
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

### Presentation document(s) and defense

| # | Evaluation criterion | Points |
|---:|---|---:|
| 13 | Conceptual understanding | 10 |
| 14 | Engineering decisions and justifications | 5 |
| 15 | Supporting evidence and demonstrations | 5 |
| 16 | Critical evaluation and iterative improvement | 5 |
| 17 | Individual technical defense | 10 |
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

Your individual defense score is based on your own understanding and ability to explain and justify your work.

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
