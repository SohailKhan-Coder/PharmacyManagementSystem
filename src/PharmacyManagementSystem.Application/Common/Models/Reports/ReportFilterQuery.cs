using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public class ReportFilterQuery : Models.PaginationQuery
{
    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public Guid? MedicineId { get; set; }

    public Guid? CategoryId { get; set; }

    public Guid? SupplierId { get; set; }

    public PaymentMethod? PaymentMethod { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? UserId { get; set; }
}
