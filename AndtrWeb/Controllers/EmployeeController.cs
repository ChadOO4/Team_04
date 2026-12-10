
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AndtrWeb.Models;

namespace AndtrWeb.Controllers;

[Authorize(AuthenticationSchemes = "Employee", Roles = "Employee")]
public class EmployeeController : Controller
{
    private const int PageSize = 15;

    private static readonly string[] RiskLevels = { "Low", "Medium", "High" };
    private static readonly string[] Statuses = { "Available", "Expired", "Unavailable" };

    private string DisplayName => User.FindFirstValue(ClaimTypes.GivenName) ?? User.Identity!.Name!;

    public IActionResult Dashboard(string? search)
    {
        var reviews = SampleData.Reviews.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
            reviews = reviews.Where(r =>
                r.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.DeviceName.Contains(search, StringComparison.OrdinalIgnoreCase));

        var vm = new CustomerDashboardViewModel
        {
            CustomerName = DisplayName,
            Search = search,
            Reviews = reviews.OrderByDescending(r => r.SharedDate).ToList()
        };
        return View(vm);
    }

    [HttpGet]
    public IActionResult EditReview(int id)
    {
        var review = SampleData.Reviews.FirstOrDefault(r => r.Id == id);
        if (review is null) return NotFound();
        return View(review);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditReview(int id, string riskLevel, string status, DateTime? accessExpires)
    {
        var review = SampleData.Reviews.FirstOrDefault(r => r.Id == id);
        if (review is null) return NotFound();

        if (!RiskLevels.Contains(riskLevel) || !Statuses.Contains(status))
        {
            TempData["Error"] = "Please choose a valid risk level and status.";
            return RedirectToAction("EditReview", new { id });
        }

        review.RiskLevel = riskLevel;
        review.Status = status;
        review.AccessExpires = accessExpires;

        TempData["Message"] = $"Updated \"{review.Name}\" for {review.CustomerUsername}.";
        return RedirectToAction("Dashboard");
    }

    public IActionResult Conversations()
    {
        var reviews = SampleData.Reviews
            .OrderByDescending(r => r.Comments.Any() ? r.Comments.Max(c => c.Date) : r.SharedDate)
            .ToList();
        return View(reviews);
    }

    public IActionResult Conversation(int id)
    {
        var review = SampleData.Reviews.FirstOrDefault(r => r.Id == id);
        if (review is null) return NotFound();
        return View(review);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reply(int id, string text)
    {
        var review = SampleData.Reviews.FirstOrDefault(r => r.Id == id);
        if (review is null) return NotFound();

        if (string.IsNullOrWhiteSpace(text))
        {
            TempData["Error"] = "Please type a reply before sending.";
            return RedirectToAction("Conversation", new { id });
        }

        var clean = text.Trim();
        review.Comments.Add(new ReviewComment
        {
            Author = DisplayName,
            Role = "Employee",
            Text = clean.Length > 1000 ? clean[..1000] : clean,
            Date = DateTime.Now
        });

        TempData["Message"] = "Your reply has been sent.";
        return RedirectToAction("Conversation", new { id });
    }

    public IActionResult Search(string? q, int? recallClass, string? status, int page = 1)
    {
        var hits = RecallRepository.Search(q, recallClass, status);
        var totalPages = Math.Max(1, (int)Math.Ceiling(hits.Count / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var vm = new EmployeeSearchViewModel
        {
            Query = q,
            RecallClass = recallClass,
            Status = status,
            Page = page,
            TotalPages = totalPages,
            TotalCount = hits.Count,
            Items = hits.Skip((page - 1) * PageSize).Take(PageSize).ToList()
        };
        return View(vm);
    }

    public IActionResult Notice(int id)
    {
        var notice = RecallRepository.Find(id);
        if (notice is null) return NotFound();
        return View(notice);
    }
}