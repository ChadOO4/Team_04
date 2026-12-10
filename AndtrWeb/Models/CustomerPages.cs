using System.ComponentModel.DataAnnotations;
namespace AndtrWeb.Models;

public class CustomerNotification
{
    public string Kind { get; set; } = "";     // Shared | Reply | Expiring | Expired
    public string Text { get; set; } = "";
    public DateTime Date { get; set; }
    public int ReviewId { get; set; }
}

public class CustomerProfileViewModel
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "";
    public int TotalReviews { get; set; }
    public int AvailableReviews { get; set; }
    public int CommentsSent { get; set; }
}

public class SupportRequestViewModel
{
    [Required(ErrorMessage = "Please enter a subject.")]
    [StringLength(100, ErrorMessage = "The subject must be 100 characters or fewer.")]
    public string Subject { get; set; } = "";

    [Required(ErrorMessage = "Please enter your message.")]
    [StringLength(1000, ErrorMessage = "The message must be 1000 characters or fewer.")]
    public string Message { get; set; } = "";
}

public class SupportRequest
{
    public string Username { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime Date { get; set; }
}

// Temporary in-memory store (replace with the database later)
public static class SupportStore
{
    public static readonly List<SupportRequest> Requests = new();
}