namespace Rite.Api.Data;

public enum FeedbackKind
{
    Question,
    Problem,
    Idea
}

public enum FeedbackStatus
{
    New,
    InProgress,
    Done
}

// Sent from the site's feedback form, by anyone. Only coordinators can read it.
public class FeedbackItem
{
    public long Id { get; set; }
    public FeedbackKind Kind { get; set; }
    public FeedbackStatus Status { get; set; }
    public required string Message { get; set; }

    // Only what the sender chose to give; it isn't linked to their account
    public string Email { get; set; } = "";

    public string Page { get; set; } = "";
    public string Language { get; set; } = "";
    public string Browser { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
