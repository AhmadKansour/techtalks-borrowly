# ADR-003 — Soft Deletion and Historical Data Preservation

**Status:** Accepted  
**Date:** 2026-11-19  
**Author:** Mohamed Hammoud  
**Decision Area:** Data Lifecycle

## 1. Context

Borrowly contains historical borrowing activity.

Removing an equipment listing must not destroy borrowing requests, handover records, return records, or dispute history.

Physical deletion could break historical references and make it difficult to investigate previous transactions.

## 2. Decision

Use soft deletion for equipment listings.

The EQUIPMENT table will include:

- IsRemoved
- RemovedByUserId
- RemovedAt
- RemovalReason

Historical borrowing and transaction records must be preserved.

## 3. Alternatives Considered

- Physical deletion of equipment.
- Moving deleted equipment into a separate archive table.
- Soft deletion using an IsRemoved flag and removal metadata.

## 4. Reasons

- Preserves borrowing history.
- Keeps references intact.
- Records who removed the listing and when.
- Supports administrative review.
- Allows normal listing queries to exclude removed equipment.

## 5. Consequences

Positive:

- Historical records remain connected.
- Removal actions are traceable.
- Active borrowing history is preserved.

Trade-offs:

- Queries must exclude removed equipment when appropriate.
- Data retention and eventual archival policies still need to be defined.
- Physical deletion must be restricted.

## 6. Important Rule

Administrator removal during an active borrowing must not automatically cancel the borrowing request or delete its handover and return records.

The Domain and Application implementation must support this approved behavior.

**Decision Owner:** Mohamed Hammoud