using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Mvc.Extensions;
using PharmacyManagementSystem.Mvc.Models.Medicines;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize]
public sealed class MedicinesController : Controller
{
    private readonly IMedicineApiService _medicineApi;
    private readonly ICategoryApiService _categoryApi;
    private readonly ICompanyApiService _companyApi;

    public MedicinesController(
        IMedicineApiService medicineApi,
        ICategoryApiService categoryApi,
        ICompanyApiService companyApi)
    {
        _medicineApi = medicineApi;
        _categoryApi = categoryApi;
        _companyApi = companyApi;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? barcode,
        bool? isActive,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(barcode))
        {
            try
            {
                var byBarcode = await _medicineApi.GetByBarcodeAsync(barcode.Trim(), cancellationToken);
                return RedirectToAction(nameof(Details), new { id = byBarcode.Id });
            }
            catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
            {
                TempData["Error"] = $"No medicine found with barcode '{barcode.Trim()}'.";
            }
        }

        var result = await _medicineApi.GetPagedAsync(
            new PaginationQuery
            {
                Page = page,
                PageSize = pageSize,
                Search = search,
                IsActive = isActive
            },
            cancellationToken);

        return View(new MedicineListViewModel
        {
            Result = result,
            Search = search,
            Barcode = barcode,
            IsActive = isActive,
            Page = page,
            PageSize = pageSize,
            CanManage = User.CanManageMasterData()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var medicine = await _medicineApi.GetByIdAsync(id, cancellationToken);
        return View(new MedicineDetailsViewModel
        {
            Medicine = medicine,
            CanManage = User.CanManageMasterData()
        });
    }

    [HttpGet]
    [Authorize(Policy = "MasterData")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = await BuildFormViewModelAsync(new MedicineFormViewModel(), cancellationToken);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LookupBarcode([FromForm] string barcode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            return Json(new MedicineBarcodeLookupResponse
            {
                Success = false,
                Error = "Barcode is required."
            });
        }

        var trimmed = barcode.Trim();
        if (trimmed.Length > 100)
        {
            return Json(new MedicineBarcodeLookupResponse
            {
                Success = false,
                Error = "Invalid barcode."
            });
        }

        try
        {
            var medicine = await _medicineApi.GetByBarcodeAsync(trimmed, cancellationToken);
            return Json(new MedicineBarcodeLookupResponse
            {
                Success = true,
                Found = true,
                Barcode = medicine.Barcode,
                ExistingMedicineId = medicine.Id,
                IsActive = medicine.IsActive,
                Name = medicine.Name,
                GenericName = medicine.GenericName,
                BrandName = medicine.BrandName,
                Strength = medicine.Strength,
                DosageForm = medicine.DosageForm,
                Unit = medicine.Unit,
                Description = medicine.Description,
                CategoryId = medicine.CategoryId,
                CategoryName = medicine.CategoryName,
                CompanyId = medicine.CompanyId,
                CompanyName = medicine.CompanyName,
                ReorderLevel = medicine.ReorderLevel
            });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            return Json(new MedicineBarcodeLookupResponse
            {
                Success = true,
                Found = false,
                Barcode = trimmed
            });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status400BadRequest)
        {
            return Json(new MedicineBarcodeLookupResponse
            {
                Success = false,
                Error = ex.Message
            });
        }
        catch (ApiException ex)
        {
            return Json(new MedicineBarcodeLookupResponse
            {
                Success = false,
                Error = ex.Message
            });
        }
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MedicineFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var created = await _medicineApi.CreateAsync(model.ToCreateRequest(), cancellationToken);
            TempData["Success"] = $"Medicine '{created.Name}' was created successfully.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = "MasterData")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var medicine = await _medicineApi.GetByIdAsync(id, cancellationToken);
        var model = await BuildFormViewModelAsync(MedicineFormViewModel.FromDetail(medicine), cancellationToken);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, MedicineFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            await _medicineApi.UpdateAsync(id, model.ToUpdateRequest(), cancellationToken);
            TempData["Success"] = $"Medicine '{model.Name}' was updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateLookupsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _medicineApi.DeleteAsync(id, cancellationToken);
        TempData["Success"] = "Medicine was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = "MasterData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
    {
        var medicine = await _medicineApi.GetByIdAsync(id, cancellationToken);
        var request = MedicineFormViewModel.FromDetail(medicine).ToUpdateRequest();
        request.IsActive = !medicine.IsActive;

        await _medicineApi.UpdateAsync(id, request, cancellationToken);

        TempData["Success"] = medicine.IsActive
            ? "Medicine was deactivated successfully."
            : "Medicine was activated successfully.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<MedicineFormViewModel> BuildFormViewModelAsync(
        MedicineFormViewModel model,
        CancellationToken cancellationToken)
    {
        await PopulateLookupsAsync(model, cancellationToken);
        return model;
    }

    private async Task PopulateLookupsAsync(MedicineFormViewModel model, CancellationToken cancellationToken)
    {
        var categories = await _categoryApi.GetActiveLookupAsync(cancellationToken);
        var companies = await _companyApi.GetActiveLookupAsync(cancellationToken);

        model.Categories = categories
            .OrderBy(category => category.Name)
            .Select(category => new SelectListItem(category.Name, category.Id.ToString()))
            .ToList();

        model.Companies = companies
            .OrderBy(company => company.Name)
            .Select(company => new SelectListItem(company.Name, company.Id.ToString()))
            .ToList();
    }
}
