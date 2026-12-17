# Enterprise ticketing system

A focused support-ticket API that demonstrates access control, workflow rules, optimistic concurrency and audit history. This sample is independent of any commercial codebase. It uses fictional local identities and contains no customer data.

## Running the example

Copy `.env.example` to `.env`, set four distinct random keys (at least 24 characters each), and run `docker compose up --build`. The API is available locally at `http://localhost:8080`. The keys are local test credentials, not production authentication. Send them in an `Authorization: Bearer <key>` header.

## API

| Method | Route | Purpose |
|---|---|---|
| POST | `/tickets/` | Create a ticket as a customer (`subject`, `description`) |
| GET | `/tickets/?page=1` | List accessible tickets, 25 per page |
| GET | `/tickets/{id}` | Read ticket and audit history |
| POST | `/tickets/{id}/comments` | Add `message` with current `version` |
| POST | `/tickets/{id}/assign` | Claim a ticket with current `version` |
| POST | `/tickets/{id}/status` | Change `status` with current `version` |

Example request bodies:

```json
{"subject":"Unable to export report","description":"Export fails on the monthly view."}
```

```json
{"status":"InProgress","version":2}
```

## Workflow and access

```mermaid
stateDiagram-v2
    [*] --> Open
    Open --> InProgress
    InProgress --> Resolved
    Resolved --> Open
```

Customers can read only their own tickets. Agents can view the queue and claim unassigned tickets, but only the assigned agent can change status. An administrator can change workflow state and claim any unresolved ticket. Resolved tickets cannot receive new comments. Every successful change creates an event recording the actor, action and timestamp.

An API request supplies the version it last read. Entity Framework also checks the version in the database when saving. A concurrent change results in HTTP 409 rather than silently overwriting another user's work. The audit event and state update are persisted together by `SaveChangesAsync`.

## Testing

Run `dotnet test tests/Ticketing.Tests/Ticketing.Tests.csproj`. The tests cover customer visibility, assignment and allowed status transitions. Manual integration checks:

1. Create a ticket with customer A's key; customer B must receive 404 on that ticket.
2. Claim the ticket as the agent, then move it to InProgress using the returned version.
3. Submit a comment using an old version; expect 409 and no audit event.
4. Resolve the ticket and verify comments are rejected. Restart the container and verify history persists.

## Trade-offs

SQLite and a single API keep local setup small. The sample intentionally uses local demo keys instead of implementing a full identity provider; it is not suitable for public deployment. A production version should use OIDC, real identities, explicit unit-based permissions, proper EF migrations, backups, monitoring, rate limits and integration tests. `EnsureCreated` is only for this local example. The CI workflow runs the domain tests.

> AI-assisted learning project. Source and validation notes are being added; not an independently verified production deployment.
