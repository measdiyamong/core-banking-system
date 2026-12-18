# ADR 0001: Modular Monolith

## Status

Accepted

## Context

The first release needs clear business-module boundaries without distributed-system complexity.

## Decision

Use an ASP.NET Core modular monolith organized into API, Application, Domain, and Infrastructure projects.

## Consequences

- Local debugging, testing, transactions, and deployment remain simple.
- Modules must maintain clear boundaries to permit future extraction.
- Financial posting remains centralized and database-transactional.
