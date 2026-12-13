# Borrowly — Product Requirements Document (PRD)

**TechTalks | Software Engineering Internship — November 2026**

Document type: Team deliverable · Version: 1.3 · Status: Updated draft — Final review pending

## Document Control

| Field | Team response |
| --- | --- |
| Project name | Borrowly |
| Development track | C# / .NET |
| Team leader | Ahmad Kansour |
| Team members | Waed Kassem, Mouhamad Hammoud, Mohamad Assaad |
| PRD version | 1.3 |
| Last updated | 2026-12-12 |
| Discovery & Validation document | [Borrowly — Project Discovery & Market Validation](https://app.notion.com/p/Borrowly-Project-Discovery-Market-Validation-19caa288b1df83589cbf8160b29c6057?pvs=21) |
| Review status | Updated draft — Final review pending |

**Executive Summary**

University students in Lebanon sometimes need academic equipment that they do not own, while other students have equipment they are not currently using. Borrowly is a student-to-student lending platform that allows students to list, discover, request, lend and return academic equipment through a structured borrowing process. The platform supports accountability through borrowing status tracking, dual-party confirmations, notifications and basic administrative dispute resolution.

---

# 1. Problem & Target Users

## 1.1 Problem Statement

University students may require specific academic equipment for assignments, activities and projects. They often purchase the required equipment, creating unnecessary expenses, especially when an item is only needed temporarily.

Borrowly addresses this problem by allowing students to discover and borrow available equipment from other students through an organized and accountable lending process.

## 1.2 Primary User

- **Primary user / role:** University students who need to borrow academic equipment.
- **Relevant context:** Students completing projects, assignments or academic activities that require specialized equipment.
- **Primary need:** Find and borrow the required equipment without purchasing it.
- **Secondary users:** Students who own academic equipment and are willing to lend it to others.
- **Supporting users:** Administrators responsible for account moderation, platform oversight and handling reported disputes.

A single student account can act as both an equipment owner and a borrower.

## 1.3 Evidence From Discovery

| Finding | Evidence or source | Implication for the MVP |
| --- | --- | --- |
| 10 of 14 surveyed students reported needing academic equipment they do not own at least sometimes. | Student survey | Prioritize equipment discovery and borrowing requests. |
| 12 of 14 students reported that they usually purchase the required equipment. | Student survey | Provide borrowing as an alternative to purchasing equipment. |
| Only 4 of 14 students confirmed that they would borrow equipment from another student, while 8 answered maybe. | Student survey | Prioritize trust through request tracking, handover confirmation and return confirmation. |

**Unvalidated assumptions:**

- Whether students will regularly use Borrowly beyond initial testing.
- Whether students will consider the implemented safeguards sufficient.
- Whether enough students will list equipment to satisfy borrowing demand.

The survey provides preliminary evidence of the problem but does not establish long-term market adoption.

---

# 2. MVP Goal & Product Outcome

## 2.1 One Sentence Goal

Our MVP enables a university student to borrow required academic equipment from another student through a structured request, approval, handover and return process without purchasing the item or relying entirely on unstructured informal coordination.

## 2.2 Expected User Outcome

At the end of a successful borrowing workflow:

- The borrower has received, used and returned the equipment.
- Both the borrower and the owner have confirmed the handover and return.
- The borrowing record reflects the completed exchange.
- The equipment becomes available again, provided no unresolved dispute or other restriction prevents it.
- Both parties can view a consistent record of the borrowing process.

## 2.3 Success Indicator

| Metric / indicator | How it will be measured | Target or pass condition |
| --- | --- | --- |
| Complete borrowing lifecycle | Execute the end to end acceptance test in Section 6. | One borrowing successfully completes from listing creation to confirmed return. |
| Availability consistency | Check equipment availability before approval, during borrowing and after return. | No conflicting active borrowings exist for the same item. |
| Request and permission correctness | Test valid and unauthorized borrowing actions. | Valid actions succeed and unauthorized actions are rejected. |
| Borrowing status visibility | Compare the status displayed to the owner and borrower. | Both authorized parties see consistent borrowing information. |
| Confirmation correctness | Test handover and return confirmations from both parties. | Neither stage is completed prematurely when only one party has confirmed. |
| Equipment image compliance | Test listing creation and image management. | Each listing contains between one and four images, in accordance with the accepted image policy. |

These are product acceptance conditions, not measured adoption targets.

Numerical adoption, user satisfaction and performance targets have not yet been validated.

Equipment image compliance remains an outstanding acceptance requirement.

---

# 3. Core User Journey

**Scenario:** A student needs an Arduino kit for a university project but does not own one. Another student has an unused Arduino kit and is willing to lend it.

1. **Starting point:** The borrower needs an Arduino kit and opens Borrowly.
2. **First action:** The borrower registers or logs in and browses available equipment.
3. **System response:** Borrowly displays equipment listings and relevant listing details, including availability.
4. **Core action:** The borrower selects the Arduino kit and submits a borrowing request.
5. **System outcome:** The request is created with a Pending status. The owner receives the request and can approve or reject it.
6. **Approval:** If the owner approves the request, the equipment is reserved against conflicting borrowings.
7. **Handover:** The parties arrange the physical exchange and both confirm that the equipment has been handed over.
8. **Borrowing:** The borrower uses the equipment while the borrowing remains active.
9. **Return:** The borrower returns the equipment, and both parties confirm the return.
10. **Completion:** The borrowing is completed and equipment availability is restored, provided no unresolved restriction prevents it.

In app notifications inform users of relevant borrowing events. The implemented borrowing chat provides an additional communication channel between authorized participants.

## Alternative & Failure Paths

| Situation | Expected product behavior |
| --- | --- |
| Missing or invalid registration or listing information | The system rejects the submission and provides an appropriate validation message. |
| Invalid login credentials | The system rejects the login attempt. |
| Required email verification is incomplete | Access requiring a verified account remains restricted. |
| Borrower requests unavailable equipment | The system rejects the request and communicates that the equipment is unavailable. |
| Owner rejects a borrowing request | The request becomes Rejected and does not create an active borrowing. |
| Borrower cancels an eligible request | The request is cancelled according to the applicable lifecycle rules. |
| Conflicting borrowing requests are approved | The system prevents more than one conflicting active borrowing for the same equipment. |
| Another student attempts to approve or reject a request they do not own | The system denies the action. |
| A user attempts to edit or delete another student's listing | The system denies the action. |
| A user attempts to access another student's private borrowing information | The system denies unauthorized access. |
| Only one party confirms handover | Handover remains incomplete until the required second confirmation. |
| Only one party confirms return | Return remains incomplete and availability is not restored prematurely. |
| A return-related dispute is reported | The dispute is recorded for authorized administrative review. |
| An unrelated student attempts to access a private borrowing conversation | The system denies access. |
| A borrowing conversation is reported | An administrator can review the reported conversation and apply supported moderation actions. |

---

# 4. Functional Requirements

## R1 — Student Registration and Authentication

**Priority:** Must have

**User story:** As a university student, I want to create an account and log in so that I can use Borrowly and manage my borrowing activities.

**Expected behavior:**

The system allows students to register using the required information, complete the applicable email verification process and log in. Protected actions are available only to authenticated and authorized users.

Supporting authentication capabilities include password recovery, Google sign-in and logout.

**Acceptance criteria:**

- Given a visitor provides valid registration information, when they submit the registration form, then the system creates a student account.
- Given a student receives a valid email verification code, when they complete verification, then the account is marked as verified.
- Given email verification is required but incomplete, when a student attempts an action requiring verification, then the system prevents unauthorized access.
- Given a registered and eligible user provides valid credentials, when they log in, then the system establishes an authenticated session.
- Given a user provides invalid credentials, when they attempt to log in, then the system rejects the attempt.
- Given an unauthenticated user attempts a protected action, when the action is submitted, then the system denies access.
- Given an account is suspended, when the user attempts to access protected functionality, then access is denied according to the account restriction.
- Given an authenticated user logs out, when they attempt to continue using the ended session, then the session is no longer accepted according to the logout policy.

## R2 — Equipment Listing and Discovery

**Priority:** Must have

**User story:** As an equipment owner, I want to publish my available equipment, and as a borrower, I want to discover available equipment so that students can find the items they need.

**Expected behavior:**

An authenticated student can create a listing with the required equipment information. Owners can manage their own listings, subject to borrowing lifecycle restrictions.

Students can browse equipment, search for items, filter listings and view equipment details.

According to the accepted equipment image policy, each listing must contain between one and four images. Owners must be able to manage their listing images without violating these limits.

**Acceptance criteria:**

- Given an authenticated student provides valid listing information, when they submit it, then the system creates the listing.
- Given a student owns a listing and the requested modification is permitted, when they edit or remove it, then the system applies the requested change.
- Given a student attempts to edit or remove another student's listing, when they submit the action, then the system denies it.
- Given available listings exist, when a borrower opens the browse page, then the system displays discoverable equipment.
- Given a borrower enters a search term or applies a supported filter, when the results are displayed, then they match the selected criteria.
- Given a listing is unavailable, when a borrower views it, then it must not be presented as available for a conflicting borrowing.
- Given a listing is submitted without an image or with more than four images, when the submission is processed, then the system rejects it.
- Given an owner manages listing images, when an image is added, removed or reordered, then the listing retains between one and four images and displays them in the intended order.

**Outstanding acceptance gap:** Equipment image upload, deletion, reordering and image count enforcement have not been demonstrated in the reviewed implementation. These requirements must be completed or formally accepted as a scope exception before final delivery.

## R3 — Borrowing Request and Owner Decision

**Priority:** Must have

**User story:** As a borrower, I want to request available equipment, and as an owner, I want to approve or reject requests so that I can control who borrows my equipment.

**Expected behavior:**

An authenticated borrower can submit a borrowing request for eligible equipment. The request starts with Pending status.

The owner can approve or reject the request. Borrowers can cancel eligible requests according to the applicable borrowing rules.

The system prevents conflicting active borrowings and communicates relevant request updates to the authorized participants.

**Acceptance criteria:**

- Given an available and eligible listing, when an authenticated borrower submits a valid request, then the system creates a Pending request.
- Given an unavailable listing, when a borrower submits a conflicting request, then the system rejects it.
- Given a Pending request belongs to an owner's listing, when that owner approves it, then its status changes to Approved.
- Given a Pending request belongs to an owner's listing, when that owner rejects it, then its status changes to Rejected.
- Given a user is not the owner of the listing, when they attempt to approve or reject its request, then the system denies the action.
- Given a borrower has an eligible request, when they cancel it, then the system records the cancellation and applies the relevant availability rules.
- Given competing requests exist for the same equipment, when conflicting approvals are attempted, then the system permits no more than one conflicting active borrowing.
- Given a relevant request event occurs, when it is completed, then the intended participant receives an in-app notification.

## R4 — Handover and Return Confirmation

**Priority:** Must have

**User story:** As a borrower or owner, I want to confirm equipment handover and return so that the borrowing process is recorded and its completion can be tracked.

**Expected behavior:**

After a request is approved, both the borrower and the owner can independently confirm equipment handover.

The handover is completed only after both parties provide the required confirmations.

When the equipment is returned, both parties must confirm the return before the normal borrowing lifecycle is completed.

Return-related disputes can be reported and reviewed by an authorized administrator.

**Acceptance criteria:**

- Given a borrowing request has been approved, when one authorized participant confirms handover, then the system records that confirmation without prematurely completing the handover.
- Given both authorized participants confirm handover, when the second confirmation is recorded, then the system completes the handover stage.
- Given equipment is in the borrower's custody, when one participant confirms its return, then the system records that confirmation without prematurely completing the borrowing.
- Given both participants confirm return and no unresolved restriction prevents completion, when the second confirmation is recorded, then the system completes the borrowing.
- Given a user is not authorized to confirm a borrowing event, when they attempt to do so, then the system rejects the action.
- Given an eligible return dispute is reported, when it is submitted, then the system records the dispute for administrative review.
- Given an authorized administrator resolves a dispute, when the resolution is completed, then the borrowing record and equipment availability follow the applicable resolution rules.

## R5 — Borrowing Status and Equipment Availability

**Priority:** Must have

**User story:** As a borrower or owner, I want to see the current borrowing status and equipment availability so that I know whether an item is available, reserved, being borrowed or has been returned.

**Expected behavior:**

The system maintains consistent borrowing status and equipment availability throughout the borrowing lifecycle.

An approved borrowing must prevent conflicting active borrowings. Availability must not be restored before the required return confirmations or applicable dispute resolution conditions have been satisfied.

**Acceptance criteria:**

- Given a borrowing record exists, when the borrower or owner views it, then both authorized parties see consistent borrowing information.
- Given a borrowing request is approved, when the approval is completed, then the system prevents conflicting active borrowings for that equipment.
- Given equipment has been handed over, when the handover is completed, then the equipment remains unavailable for conflicting borrowing activity.
- Given only one party has confirmed return, when the borrowing record is viewed, then the system does not incorrectly present the borrowing as completed.
- Given both parties confirm return and no unresolved restriction prevents completion, when the borrowing is completed, then the equipment becomes available again.
- Given an unresolved dispute affects availability, when another student attempts a conflicting borrowing, then the system prevents an invalid borrowing.
- Given an unrelated user attempts to access private borrowing information, when access is requested, then the system denies the request.

Final concurrency and integrated acceptance verification remain pending.

---

# 5. MVP Scope, Boundaries & Product Rules

## 5.1 In Scope

### Core MVP capabilities

- Student registration and authentication.
- Equipment listing creation, editing and removal by authorized users.
- Equipment browsing and detail viewing.
- Equipment image management in accordance with the accepted image policy.
- Borrowing request submission.
- Owner approval and rejection.
- Borrowing status tracking.
- Dual party handover confirmation.
- Dual party return confirmation.
- Equipment availability management.
- Prevention of conflicting active borrowings.

### Supporting MVP capabilities

- Email verification.
- Password recovery.
- Google sign in.
- Basic student profile management.
- Keyword search and filtering by category or availability.
- Borrower request cancellation, subject to applicable rules.
- Administrator account and equipment moderation.
- Basic return dispute reporting and administrative resolution.

### Additional implemented capabilities

The following capabilities have been implemented beyond the originally documented core MVP:

- In app notification inbox.
- Real time notification updates.
- Unread notification indicators.
- Direct and administrative notifications.
- Real time borrowing chat.
- Persistent borrowing conversation history.
- Conversation reporting.
- Administrative review of reported conversations.
- Administrative blocking and deletion of reported conversations.
- Messaging abuse prevention and account restriction enforcement.

These capabilities extend the borrowing experience without replacing the original five essential functional requirements.

Formal acceptance of the expanded scope remains pending.

### Outstanding equipment image requirements

The accepted equipment image policy requires:

- At least one image per equipment listing.
- No more than four images per equipment listing.
- Images during equipment creation.
- No image free draft listings.
- Image addition, deletion and reordering.
- Consistent enforcement of image limits.

The current implementation supports equipment image references and displaying image URLs. Full image management has not yet been demonstrated and remains an outstanding requirement.

## 5.2 Explicitly Out of Scope

- Payments, rental fees and financial transactions.
- Ratings, reviews and reputation systems.
- Equipment delivery and transportation services.
- External mobile push notifications.
- Before-and-after equipment condition photography workflows.
- Financial or legal insurance for damaged or lost equipment.
- Compensation and reimbursement processing.
- Advanced analytics dashboards.
- Native Android or iOS applications.
- National ID verification.
- Comprehensive legal, financial or insurance-based dispute resolution.

Basic return dispute reporting and administrative resolution are supported. Comprehensive damage compensation and legal dispute handling remain outside the scope.

Basic listing image management is an accepted requirement and is distinct from before-and-after condition photography.

## 5.3 Product Rules & Constraints

| Rule ID | Product rule | Reason |
| --- | --- | --- |
| BR-01 | A single student account can act as both borrower and equipment owner. | Avoids requiring separate accounts. |
| BR-02 | Equipment listings must include the required title, description, category and availability information. | Provides the information needed to discover equipment. |
| BR-03 | Only the owner can perform ordinary listing modifications. Authorized administrators may perform supported moderation actions. | Protects ownership while enabling moderation. |
| BR-04 | Borrowing requests can only be submitted for eligible equipment. Successfully submitted requests start as Pending. | Prevents invalid borrowing activity. |
| BR-05 | Only the owner of a listing can approve or reject its borrowing requests. | Preserves the owner's control. |
| BR-06 | Borrowers and owners can view their private borrowing information. Unrelated students cannot access it. | Protects user privacy. |
| BR-07 | Equipment availability must remain consistent with the borrowing lifecycle and prevent conflicting active borrowings. | Prevents double-lending. |
| BR-08 | Borrowly is free to use; rental fees and payments are outside the MVP. | Keeps the product focused on equipment sharing. |
| BR-09 | Both borrower and owner must confirm equipment handover. | Establishes mutual accountability. |
| BR-10 | Both borrower and owner must confirm return for normal borrowing completion. | Prevents premature completion. |
| BR-11 | Borrowers can cancel requests only when permitted by the borrowing lifecycle. | Prevents invalid state changes. |
| BR-12 | Each equipment listing must contain between one and four images. | Ensures sufficient and consistent listing information. |
| BR-13 | Images are required during listing creation; image-free draft listings are not supported under the accepted policy. | Prevents incomplete listings. |
| BR-14 | Suspended accounts cannot access restricted platform functionality. | Protects the platform and its users. |
| BR-15 | Borrowing conversations are restricted to authorized participants. | Protects private communication. |
| BR-16 | Administrators can inspect reported conversations and perform supported moderation actions. Unreported conversations are not available for ordinary moderation inspection. | Balances privacy with accountability. |
| BR-17 | Return disputes must follow the supported administrative resolution process. | Prevents unresolved disputes from incorrectly completing the borrowing lifecycle. |
| BR-18 | Messaging and notification functionality must enforce applicable abuse prevention limits. | Reduces spam and misuse. |

BR-12 and BR-13 remain outstanding implementation acceptance requirements.

---

# 6. End-to-End MVP Acceptance Test

| Item | Required description |
| --- | --- |
| Test name | Complete Equipment Borrowing Lifecycle |
| Related requirements | R1, R2, R3, R4, R5 |
| Test users / roles | Student A — Owner; Student B — Borrower; Student C — Unrelated student and subsequent borrower. |
| Test data / initial state | Three eligible student accounts and one Arduino kit ready to be listed. Use a fresh listing to avoid interference from existing borrowing records. |
| Test actions | Create a listing, submit a request, approve the request, confirm handover, attempt a conflicting borrowing, confirm return and submit a subsequent borrowing request. |
| Expected results | Valid requests succeed, unauthorized actions fail, both confirmations are required and availability remains consistent throughout the lifecycle. |
| Measurable pass condition | One successful complete borrowing, zero conflicting active borrowings, consistent status for both parties and zero successful unauthorized actions. |
| Failure / abuse test | Unauthorized listing modification, unauthorized request approval, private borrowing access and conflicting borrowing attempts. |
| Verification status | Final integrated acceptance pending under BOR-174; Docker verification pending under BOR-165. |

## Test Procedure

1. Student A registers or logs in using an eligible account.
2. Student A creates an Arduino kit listing with the required equipment information and compliant images.
3. Student B logs in, browses equipment, opens the Arduino kit details and submits a valid borrowing request.
4. The system creates the request with Pending status.
5. Student C attempts to approve Student B's request. The system denies the unauthorized action.
6. Student A opens the incoming request and approves it.
7. The system records the approval and prevents conflicting active borrowings.
8. Student A confirms handover. Verify that the handover is not yet completed.
9. Student B confirms handover. Verify that the handover stage is completed.
10. Student C attempts to request the equipment while it is unavailable. The system rejects the conflicting request.
11. Student B returns the equipment and confirms the return.
12. Verify that the borrowing remains incomplete and availability is not restored prematurely.
13. Student A confirms the return.
14. Verify that the borrowing is completed and the equipment becomes available again.
15. Verify that Students A and B see consistent borrowing information.
16. Student C submits a new request for the available equipment. The system creates a Pending request.
17. Student C attempts to approve their own request or modify Student A's listing. The system denies the unauthorized actions.
18. Student A rejects Student C's request. Verify that its status becomes Rejected and that no active borrowing is created.

## Pass Condition

The test passes when:

- The complete borrowing lifecycle succeeds.
- No conflicting active borrowing is created.
- Both handover confirmations are required.
- Both return confirmations are required.
- Equipment availability follows the borrowing lifecycle.
- Both authorized parties see consistent borrowing information.
- Unauthorized actions are rejected.
- The rejected request does not create an active borrowing.
- The listing satisfies the accepted image requirements.

The image requirement must not be silently omitted to declare full acceptance. If it remains incomplete, record the failure or obtain formal approval for a scope exception.

## Supporting Acceptance Checks

The following checks supplement the main acceptance test:

| Capability | Expected result |
| --- | --- |
| Email verification | Required verification succeeds using valid information. |
| Google sign-in | Eligible users can authenticate through the supported sign-in option. |
| Password recovery | Eligible users can recover account access. |
| Concurrent borrowing approvals | Conflicting active borrowings are prevented. |
| Request cancellation | Eligible cancellations follow the borrowing rules. |
| Return dispute | A reported dispute can be reviewed and resolved through supported administrative actions. |
| In app notifications | Intended recipients receive relevant borrowing updates. |
| Real time notifications | Notification indicators update without requiring a manual refresh during a working connection. |
| Borrowing chat | Authorized participants can exchange messages and retrieve conversation history. |
| Chat privacy | Unrelated users cannot access private conversations. |
| Chat moderation | Reported conversations can be reviewed, blocked or deleted through supported administrative actions. |
| Account suspension | Restricted users cannot continue accessing protected functionality. |
| Equipment image management | Listing image creation, addition, removal and ordering comply with the one-to-four image policy. |
| Responsive interface | Essential workflows remain usable across the supported screen sizes. |
| Persistence | Borrowing records remain available after an application restart. |

**Acceptance status:** Previous feature level testing has been performed, including notification and chat verification. Final integrated acceptance against the complete delivery baseline has not yet been completed.

---

# 7. Open Questions & Assumptions

| Open question / assumption | Why it matters | How the team will resolve it |
| --- | --- | --- |
| Will the outstanding equipment image functionality be completed before delivery, or will a formal scope exception be approved? | Image management is an accepted requirement and currently represents an implementation gap. | Review the gap under BOR-172 and the relevant equipment acceptance work. Complete the functionality or obtain formal approval for an exception. |
| Are the additional implemented features and remaining lifecycle rules formally accepted for final delivery, including unresolved confirmations and dispute handling? | The final product includes capabilities beyond the original scope, and exceptional borrowing situations require clear handling. | Review the updated PRD, confirm the final product boundaries and complete integrated acceptance testing. |
| Are the current account verification, privacy and moderation safeguards sufficient for the intended university community? | Student trust and privacy directly affect willingness to lend and borrow equipment. | Complete the final security assessment and seek additional user or stakeholder validation where necessary. |

## Additional Assumptions Not Yet Validated

- Students will be willing to lend equipment through the platform.
- Students will trust the borrowing process enough to use it regularly.
- The selected equipment categories will cover the main needs of the initial university community.
- The current safeguards will be sufficient for long-term real-world usage.
- The platform will achieve sustainable participation from both equipment owners and borrowers.

---

# 8. Team Readiness Checklist

## Product Documentation

- [x]  The problem statement and primary user are supported by discovery evidence.
- [x]  The MVP has one clearly defined end-to-end user journey.
- [x]  The PRD contains five essential functional requirements with clear priorities.
- [x]  Every must-have requirement has testable acceptance criteria.
- [x]  In-scope and out-of-scope capabilities are explicitly documented.
- [x]  Important product rules, privacy expectations and failure cases are documented.
- [x]  The main MVP acceptance test is repeatable and measurable.
- [x]  Unvalidated assumptions and open questions are identified.
- [x]  The PRD does not contain architecture diagrams, database schemas or API specifications.
- [x]  Outstanding equipment image requirements are documented.

## Final Review and Delivery Readiness

- [ ]  All team members have reviewed this updated PRD.
- [ ]  The final expanded product scope has been formally accepted.
- [ ]  The outstanding equipment image requirements have been completed or formally accepted as an exception.
- [ ]  Remaining Sprint 4 corrections have been reviewed and integrated.
- [ ]  Final security and concurrency verification has been completed.
- [ ]  Full Docker runtime verification has been completed.
- [ ]  Final integrated acceptance and regression testing has passed.
- [ ]  The PRD and TDD have been reviewed for consistency.
- [ ]  Final project delivery has been approved.

**Historical review note:** This revision reflects the project after implementation has taken place. The timing and completion of the original pre-implementation review and authorization must be confirmed from the relevant project records.

## Submission & Next Steps

This PRD is the updated product requirements baseline for Borrowly. TDD v1.2 maps R1–R5 to technical implementation and verification evidence; the mapping does not constitute final acceptance. It must be reviewed against the Technical Design Document and the final implementation before project submission.

Remaining implementation gaps, scope decisions and acceptance results must be documented before the final review status is changed to Approved.

**Related Jira tasks:**

- BOR-172 — Confirm Final MVP Scope and Equipment Image Management Requirements.
- BOR-174 — Perform Final Integrated Acceptance and Regression Testing.
- BOR-175 — Finalize PRD and TDD Against Actual Implementation.

**Software Engineering Internship — TechTalks 2026**
