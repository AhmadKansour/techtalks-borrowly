namespace Borrowly.Application.Common.Exceptions;

public sealed class DuplicateActiveBorrowingException : ApplicationExceptionBase
{
    public int EquipmentId { get; }

    public DuplicateActiveBorrowingException(int equipmentId)
        : base(
            $"Equipment {equipmentId} already has an active borrowing request. " +
            "Only one request may be approved or handed over per equipment at a time.",
            "DUPLICATE_ACTIVE_BORROWING")
    {
        EquipmentId = equipmentId;
    }
}