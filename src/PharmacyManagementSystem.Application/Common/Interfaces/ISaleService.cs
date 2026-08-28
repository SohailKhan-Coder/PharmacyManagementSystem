using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Sales;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface ISaleService
{
    Task<SalePreviewDto> PreviewTotalAsync(SalePreviewRequest request, CancellationToken cancellationToken = default);

    Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken = default);

    Task<SaleDto> RefundPaymentAsync(Guid saleId, RefundPaymentRequest request, CancellationToken cancellationToken = default);

    Task<SaleDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SaleDto> GetInvoiceAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<SaleDto>> GetAllAsync(SaleListQuery query, CancellationToken cancellationToken = default);

    Task<PagedResult<SaleDto>> GetTodaySalesAsync(PaginationQuery query, CancellationToken cancellationToken = default);
}
