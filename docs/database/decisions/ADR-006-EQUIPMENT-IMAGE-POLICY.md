# ADR-006 — Equipment Image Storage and Image Count Policy

**Status:** Accepted  
**Date:** 2026-11-19  
**Author:** Mohamed Hammoud  
**Decision Area:** File Storage and Data Integrity

## 1. Context

Borrowly equipment listings require images.

Storing binary image files directly in the relational database would increase database storage and backup requirements.

The system also requires each listing to have between one and four images.

## 2. Decision

Store image files outside the relational database.

The `EQUIPMENT_IMAGE` table stores image references and metadata:

- ImageId
- EquipmentId
- ImageUrl
- DisplayOrder
- UploadedAt

Each equipment listing must have at least one image and no more than four images.

## 3. Alternatives Considered

- Store image binary data inside SQL Server.
- Store images in external file or object storage and save their references in SQL Server.
- Store image references without enforcing image count.

## 4. Reasons

- Keeps the relational database focused on structured data.
- Separates file storage from database persistence.
- Makes it easier to change the storage provider later.
- Keeps image metadata associated with the equipment listing.

## 5. Consequences

Positive:

- Database rows remain relatively small.
- Image storage can scale independently.
- Image metadata remains relationally connected to equipment.

Trade-offs:

- The backend must manage file uploads and deletion.
- File storage and database operations require careful failure handling.
- The application must enforce image limits transactionally.

## 6. Image Count Enforcement

The policy is:

- Minimum images: 1.
- Maximum images: 4.
- Images required during equipment creation.
- Draft equipment listings are not supported.

A normal SQL CHECK constraint cannot enforce a count of related rows.

The Application layer must use appropriate transaction and concurrency handling to enforce these rules.

**Decision Owner:** Mohamed Hammoud