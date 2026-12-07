namespace Borrowly.Domain.Enums;

public enum UserRole { Student, Admin }
public enum AuthProvider { Local, Google }
public enum AvailabilityStatus { Available, OnLoan }
public enum BorrowingStatus { Pending, Approved, Rejected, Cancelled, HandedOver, Returned }
public enum DisputeStatus { None, Open, Resolved }
public enum VerificationPurpose { EmailVerification, PasswordReset }
public enum NotificationType
{
    System,
    DirectMessage,
    BorrowingRequested,
    BorrowingApproved,
    BorrowingRejected,
    BorrowingCancelled,
    HandoverConfirmed,
    ReturnConfirmed,
    DisputeOpened,
    DisputeResolved,
    AccountNotice
}