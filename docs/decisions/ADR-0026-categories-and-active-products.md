# ADR-0026: Categories, and products that are active or not

Date: 2026-12-24

Status: Accepted

Decided by: Karam

Risks: none (a gap found while building; written down in Milestone 17)

## Context

The plan lists an index on the category, the name and the image of the active products (row 6 of
[docs/indexes.md](../indexes.md)), but its domain model had no category, no state and no image for a product.

## Options considered

- A product has a category: always, or only when somebody sets one.
- The name of a category: unique, or free.
- A new product: active, or not active until somebody activates it.
- An order for an inactive product: refused, or accepted.

## Decision

- **Category is an aggregate of Catalog**, a flat list without a parent. Its name is unique.
- **Every product has exactly one category.**
- **A product is active or not (`IsActive`). A new product is active.** An inactive one is not in the category
  listing and not in the search.
- **An inactive product cannot be ordered:** 409 (`Orders.ProductNotAvailable`).
- **A product may have an image (`ImageFileId`)**, the id of a file record. Who sets it is in ADR-0011.

## Consequences

- Reading a product by its id also returns an inactive one. Chosen while building, and accepted by
  Karam on 2026-12-28 (ADR-0032).
- The unique name is checked by `CategoryManager`, and the index of row 33 is the safety net.

## Revisit when

Categories need a tree, or a product belongs to more than one.
