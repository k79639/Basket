using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Basket.Services;
using Microsoft.AspNetCore.Mvc;

namespace Basket.Controllers;

public class DraftsController(
    IBillDraftService draftService,
    IHouseMemberService houseMemberService,
    ICurrentGroup currentGroup,
    TimeProvider timeProvider) : Controller
{
    [HttpGet("/Drafts/New")]
    public async Task<IActionResult> New()
    {
        if (currentGroup.GroupId is null)
        {
            return NotFound();
        }

        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var members = await houseMemberService.GetMembersAsync();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var model = new NewDraftVm
        {
            StoreName = string.Empty,
            PurchasedOn = today,
            MaxDate = today.AddDays(1),
            Members = members.Select(m => new NewDraftMemberVm
            {
                UserId = m.UserId,
                Name = m.Name,
                Initials = m.Initials,
                IsCurrentUser = m.UserId == userId,
                IsSelected = true
            }).ToList()
        };
        return View(model);
    }

    [HttpPost("/Drafts/New")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(NewDraftInput input)
    {
        if (currentGroup.GroupId is null)
        {
            return NotFound();
        }

        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var members = await houseMemberService.GetMembersAsync();
        var selected = (input.SelectedMemberIds ?? new List<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var result = await draftService.CreateDraftAsync(userId, input.StoreName ?? string.Empty, input.PurchasedOn, selected);
        if (result.Status == DraftStatus.Ok)
        {
            return RedirectToAction(nameof(Details), new { id = result.Value });
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var model = new NewDraftVm
        {
            StoreName = input.StoreName ?? string.Empty,
            PurchasedOn = input.PurchasedOn == default ? today : input.PurchasedOn,
            MaxDate = today.AddDays(1),
            ErrorMessage = result.Status == DraftStatus.Invalid ? result.Error : "Could not start the bill.",
            Members = members.Select(m => new NewDraftMemberVm
            {
                UserId = m.UserId,
                Name = m.Name,
                Initials = m.Initials,
                IsCurrentUser = m.UserId == userId,
                IsSelected = m.UserId == userId || selected.Contains(m.UserId)
            }).ToList()
        };
        return View(model);
    }

    [HttpGet("/Drafts/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.GetDraftAsync(userId, id);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        if (result.Status != DraftStatus.Ok || result.Value is null)
        {
            return NotFound();
        }

        return View(DraftPresenter.Build(result.Value));
    }

    [HttpPost("/Drafts/{id:int}/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        var result = await draftService.DeleteDraftAsync(userId, id);
        if (result.Status == DraftStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == DraftStatus.Locked)
        {
            return RedirectToAction("Details", "Bills", new { id });
        }

        return RedirectToAction("Index", "Home");
    }

    private string? CurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}

public sealed class NewDraftVm
{
    public string StoreName { get; set; } = string.Empty;
    public DateOnly PurchasedOn { get; set; }
    public DateOnly MaxDate { get; set; }
    public string? ErrorMessage { get; set; }
    public IReadOnlyList<NewDraftMemberVm> Members { get; set; } = Array.Empty<NewDraftMemberVm>();
}

public sealed class NewDraftMemberVm
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public bool IsCurrentUser { get; set; }
    public bool IsSelected { get; set; }
}

public sealed class NewDraftInput
{
    [Required]
    [MaxLength(100)]
    public string? StoreName { get; set; }

    public DateOnly PurchasedOn { get; set; }

    public List<string>? SelectedMemberIds { get; set; }
}
