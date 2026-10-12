---
name: backend-service-layer
description: Implement or refactor ASP.NET Core backend features in Rate-Anything using existing service-layer conventions. Use when creating or modifying GET endpoints, query DTOs, pagination, response handling, logging, error handling, EF Core queries, or controller-service workflows.
---

# Backend Service Layer Skill

## Goal

Implement backend features by reusing existing Rate-Anything infrastructure rather than introducing duplicate implementations.

Read `docs/service-layer-conventions.md` before implementation. Inspect the actual code before applying any example from the document.

## Workflow

### Step 1: Discover existing implementations

Inspect:

- `ApiResponse`, `BaseResponse`, and related response types.
- `ClientQuery`, feature-specific query DTOs, and query parsing utilities.
- `CursorHelper` and existing cursor types.
- Comparable controller and service implementations.
- Existing logging, exception handling, authorization, and validation patterns.
- Relevant EF Core entity configurations and indexes.

Identify the exact methods and types that can be reused.

Do not proceed based solely on assumed method signatures.

### Step 2: Select the GET strategy

For a single-item endpoint:

- Query only the required record.
- Apply required ownership and authorization filters.
- Project to the response DTO.
- Use the established not-found and success response helpers.

For a collection endpoint:

- Determine whether pagination is needed.
- Use `ClientQuery` for simple query requirements when appropriate.
- Use a feature-specific query DTO when the feature needs distinct filters or a clearer contract.

For cursor pagination:

- Inspect the actual `CursorHelper` API.
- Reuse or define an appropriate cursor record.
- Apply cursor filtering consistent with the sort order.
- Validate decoded cursors.
- Fetch only the required page plus the extra record needed to determine whether another page exists, when supported by the existing helper.
- Return the project's standard cursor-paginated response.

For legacy page pagination:

- Follow the existing page-pagination convention.
- Calculate total count and page information only when required by the response contract.
- Avoid loading all records before pagination.

Do not change pagination strategy or shared infrastructure unnecessarily.

### Step 3: Implement the EF Core query

- Use `AsNoTracking()` for read-only queries where appropriate.
- Filter in SQL before materializing results.
- Project only the fields required by the DTO.
- Use `CountAsync`, `FirstOrDefaultAsync`, and `ToListAsync` as appropriate.
- Avoid N+1 queries and unnecessary entity loading.
- Preserve the existing soft-delete and authorization semantics.
- Use deterministic sorting for paginated results.

### Step 4: Standardize the response

Use the existing `ApiResponse` factory and response types.

Follow the actual project's method signatures for:

- Success responses.
- Not-found responses.
- Validation and business errors.
- Unauthorized and forbidden responses.
- Paginated and cursor-paginated responses.

Do not return a new custom response structure for one feature if the existing response contract already supports it.

### Step 5: Apply logging and error handling

- Inject and use `ILogger<T>` according to existing service conventions.
- Follow the project's log-level policy.
- Do not log successful GET requests if the established convention prohibits it.
- Include relevant structured identifiers in error logs where appropriate.
- Preserve the original exception in error logs.
- Return safe client-facing error messages.
- Avoid redundant try-catch blocks when centralized exception handling already covers the same case.

Use the documented exception categories only when they match the actual exceptions and project architecture.

### Step 6: Implement the controller

- Follow the existing controller routing and authorization conventions.
- Obtain the current user ID from the established trusted server-side provider when needed.
- Pass query DTOs and identifiers to the service.
- Return the existing response using the established HTTP status-code convention.
- Do not duplicate database logic in the controller.

### Step 7: Verify

- Compare the implementation with a similar existing feature.
- Check authorization and ownership filtering.
- Check null, not-found, invalid-cursor, empty-list, and pagination edge cases.
- Check that response fields and status codes match the established contract.
- Build the backend and run relevant tests when possible.
- Report any unverified behavior or existing inconsistencies.

## Important Constraints

- Follow the Ponytail principle: prefer the simplest maintainable solution.
- Do not introduce new abstractions or dependencies without a concrete need.
- Do not refactor unrelated features.
- Do not copy sample code blindly; inspect current implementation and adapt to actual signatures.
- If a shared helper is missing or insufficient, explain the gap before introducing a replacement.
