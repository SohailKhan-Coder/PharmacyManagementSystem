using PharmacyManagementSystem.Application.Common.Models;

namespace PharmacyManagementSystem.Mvc.Models.MasterData;

public sealed class MasterDataListViewModel<T>
{
    public PagedResult<T> Result { get; set; } = new();

    public string? Search { get; set; }

    public bool? IsActive { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public bool CanManage { get; set; }

    public bool CanDelete { get; set; }
}

public sealed class MasterDataDetailsViewModel<T>
{
    public T Item { get; set; } = default!;

    public bool CanManage { get; set; }

    public bool CanDelete { get; set; }
}
