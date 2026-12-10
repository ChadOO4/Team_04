
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AndtrWeb.Models;


namespace AndtrWeb.Controllers;

[Authorize(AuthenticationSchemes = "Customer", Roles = "Customer")]
public class CustomerController : Controller
{
    private string CurrentUser => User.Identity!.Name!;
    private string DisplayName => User.FindFirstValue(ClaimTypes.GivenName) ?? CurrentUser;

    private SharedReview? FindMine(int id) =>
        SampleData.Reviews.FirstOrDefault(r => r.Id == id && r.CustomerUsername == CurrentUser);

    private List<SharedReview> MyReviews() =>
        SampleData.Reviews.Where(r => r.CustomerUsername == CurrentUser).ToList();

    public IActionResult Dashboard(string? search)
    {
        var all = MyReviews();
        var mine = all.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
            mine = mine.Where(r =>
                r.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                r.DeviceName.Contains(search, StringComparison.OrdinalIgnoreCase));

        // "Active" = available and not past its expiry date
        var active = all.Where(r => r.CanComment).ToList();
        var nextEnd = active.Where(r => r.AccessExpires != null)
            .Select(r => r.AccessExpires!.Value)
            .OrderBy(d => d)
            .FirstOrDefault();

        var vm = new CustomerDashboardViewModel
        {
            CustomerName = DisplayName,
            Search = search,
            Reviews = mine.OrderByDescending(r => r.SharedDate).ToList(),
            ActiveReviews = active.Count,
            HighRiskActive = active.Count(r => r.RiskLevel == "High"),
            ExpiringSoon = active.Count(r => r.AccessExpires != null && r.AccessExpires <= DateTime.Now.AddDays(45)),
            EmployeeComments = all.Sum(r => r.Comments.Count(c => c.Role == "Employee")),
            DaysToNextExpiry = nextEnd == default ? null : (int)Math.Ceiling((nextEnd - DateTime.Now).TotalDays),
            HighestActiveRisk = active.Any(r => r.RiskLevel == "High") ? "High"
                : active.Any(r => r.RiskLevel == "Medium") ? "Medium"
                : active.Any() ? "Low" : "None"
        };
        return View(vm);
    }

    public IActionResult Details(int id)
    {
        var review = FindMine(id);
        if (review is null) return NotFound();
        if (review.Status != "Available") return RedirectToAction("Dashboard");
        return View(review);
    }

    public IActionResult Comments(int id)
    {
        var review = FindMine(id);
        if (review is null) return NotFound();          // not shared with this customer
        return View(review);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddComment(int id, string text)
    {
        var review = FindMine(id);
        if (review is null) return NotFound();

        if (!review.CanComment)
        {
            TempData["Error"] = "Commenting is unavailable because this review has expired or access has been withdrawn.";
            return RedirectToAction("Comments", new { id });
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            TempData["Error"] = "Please type a comment before sending.";
            return RedirectToAction("Comments", new { id });
        }

        review.Comments.Add(new ReviewComment
        {
            Author = DisplayName,
            Role = "Customer",
            Text = text.Trim().Length > 1000 ? text.Trim()[..1000] : text.Trim(),
            Date = DateTime.Now
        });

        TempData["Message"] = "Your comment has been sent.";
        return RedirectToAction("Comments", new { id });
    }

    public IActionResult MyComments() => View(MyReviews());

    public IActionResult Notifications()
    {
        var items = new List<CustomerNotification>();
        foreach (var r in MyReviews())
        {
            items.Add(new CustomerNotification
            {
                Kind = "Shared", ReviewId = r.Id, Date = r.SharedDate,
                Text = $"\"{r.Name}\" was shared with you by {r.SharedBy}."
            });

            foreach (var c in r.Comments.Where(c => c.Role == "Employee"))
                items.Add(new CustomerNotification
                {
                    Kind = "Reply", ReviewId = r.Id, Date = c.Date,
                    Text = $"{c.Author} commented on \"{r.Name}\"."
                });

            if (r.AccessExpires is DateTime end)
            {
                if (end <= DateTime.Now)
                    items.Add(new CustomerNotification
                    {
                        Kind = "Expired", ReviewId = r.Id, Date = end,
                        Text = $"Your access to \"{r.Name}\" has expired."
                    });
                else if (end <= DateTime.Now.AddDays(45))
                    items.Add(new CustomerNotification
                    {
                        Kind = "Expiring", ReviewId = r.Id, Date = DateTime.Now,
                        Text = $"Your access to \"{r.Name}\" ends on {end:dd MMM yyyy}."
                    });
            }
        }
        return View(items.OrderByDescending(i => i.Date).ToList());
    }

    public IActionResult Profile()
    {
        var mine = MyReviews();
        return View(new CustomerProfileViewModel
        {
            Username = CurrentUser,
            DisplayName = DisplayName,
            Role = "Customer",
            TotalReviews = mine.Count,
            AvailableReviews = mine.Count(r => r.Status == "Available"),
            CommentsSent = mine.Sum(r => r.Comments.Count(c => c.Role == "Customer"))
        });
    }

    public IActionResult Help() => View();

    public IActionResult Privacy() => View();

    [HttpGet]
    public IActionResult ContactSupport() => View(new SupportRequestViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ContactSupport(SupportRequestViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        SupportStore.Requests.Add(new SupportRequest
        {
            Username = CurrentUser,
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim(),
            Date = DateTime.Now
        });

        TempData["Message"] = "Your message has been sent to support.";
        return RedirectToAction("ContactSupport");
    }
}