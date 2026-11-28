using Borrowly.Application.DTOs.Equipment;

namespace Borrowly.Application.Common.Interfaces;

public interface IEquipmentService
{
    Task<IReadOnlyList<EquipmentResponse>>
        GetMyEquipmentAsync(
            int ownerId,
            CancellationToken ct = default);

    Task<EquipmentResponse> GetByIdAsync(int userId, int id, CancellationToken ct = default);

    Task<EquipmentResponse> UpdateAsync(int userId, int id, UpdateEquipmentRequest request, CancellationToken ct = default);

    Task RemoveAsync(int userId, int id, CancellationToken ct = default);

    Task<EquipmentResponse> CreateAsync(
        int ownerId,
        CreateEquipmentRequest request,
        CancellationToken ct = default);


    Task<EquipmentPagedResponse> GetEquipmentAsync(
    int currentUserId,
    EquipmentQueryRequest request,
    CancellationToken ct = default);

}

