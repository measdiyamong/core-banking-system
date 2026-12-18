# Database Design

PostgreSQL is the source of persistence. Money must use `NUMERIC` and C# `decimal`; posted ledger history is immutable. EF Core migrations are the versioned schema source.
