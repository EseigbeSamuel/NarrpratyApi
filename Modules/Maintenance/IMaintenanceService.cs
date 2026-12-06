using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Maintenance;

public interface IMaintenanceService
{
    Task<PagedResult<MaintenanceTicketResponseDto>> GetMaintenanceTicketsAsync(MaintenanceQueryDto query, CancellationToken ct = default);
    Task<MaintenanceTicketDetailResponseDto?> GetMaintenanceTicketByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default);
    Task<ServiceResult<MaintenanceTicketDetailResponseDto>> CreateMaintenanceTicketAsync(CreateMaintenanceTicketDto dto, CancellationToken ct = default);
    Task<ServiceResult<MaintenanceTicketDetailResponseDto>> UpdateMaintenanceTicketAsync(Guid id, UpdateMaintenanceTicketDto dto, CancellationToken ct = default);
    Task<ServiceResult<MaintenanceTicketDetailResponseDto>> PatchMaintenanceTicketAsync(Guid id, PatchMaintenanceTicketDto dto, CancellationToken ct = default);
    Task<ServiceResult<MaintenanceTicketDetailResponseDto>> UpdateMaintenanceTicketStatusAsync(Guid id, UpdateMaintenanceStatusDto dto, CancellationToken ct = default);
    Task<ServiceResult<MaintenanceTicketDetailResponseDto>> AssignMaintenanceTicketAsync(Guid id, Guid? assignedToUserId, CancellationToken ct = default);
    Task<ServiceResult> DeleteMaintenanceTicketAsync(Guid id, bool permanent = false, CancellationToken ct = default);
    Task<ServiceResult<MaintenanceTicketDetailResponseDto>> RestoreMaintenanceTicketAsync(Guid id, CancellationToken ct = default);

    Task<ServiceResult<IReadOnlyList<MaintenanceCommentResponseDto>>> GetMaintenanceTicketCommentsAsync(Guid ticketId, CancellationToken ct = default);
    Task<ServiceResult<MaintenanceCommentResponseDto>> AddMaintenanceTicketCommentAsync(Guid ticketId, CreateMaintenanceCommentDto dto, CancellationToken ct = default);

    Task<MaintenanceSummaryDto> GetMaintenanceSummaryAsync(Guid? propertyId = null, CancellationToken ct = default);
}
