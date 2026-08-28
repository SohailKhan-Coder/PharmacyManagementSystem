namespace PharmacyManagementSystem.Mvc.Models.MasterData;

public sealed class SearchFilterViewModel
{
    public string? Search { get; set; }

    public bool? IsActive { get; set; }

    public int PageSize { get; set; } = 10;

    public string? SearchPlaceholder { get; set; } = "Search...";
}
