namespace Rite.Api.Data;

// One proposed, published or rejected change to one content item. Published rows
// are the content's history: each keeps the whole item as it was and as it became.
public class ContentChange
{
    public Guid Id { get; set; }
    public required string Surface { get; set; }
    public required string ItemId { get; set; }

    // No "before" means the item was added; no "after" means it was deleted
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }

    // Set when the author says the Spanish is checked; becomes a TranslationCheck on publishing
    public string? CheckedText { get; set; }

    public ReviewStatus Status { get; set; }
    public Guid AuthorId { get; set; }
    public required string AuthorName { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? ReviewerName { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
}

// Records that someone checked an item's Spanish against its English. Text is the
// wording that was checked, so a later edit to either language makes it out of date.
public class TranslationCheck
{
    public required string Surface { get; set; }
    public required string ItemId { get; set; }
    public required string Text { get; set; }
    public required string CheckedBy { get; set; }
    public DateTimeOffset CheckedAt { get; set; }
}
