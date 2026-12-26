namespace Rite.Api.Data;

// One row per content surface: the published content, as one JSON document. Kept
// as JSON because the surfaces vary too much in nested shape to share columns.
// Filled from docs/content/*.json once, then owned by the database: every later
// change goes through Cms/CmsEndpoints.cs.
public class ContentDocument
{
    public required string Surface { get; set; }
    public required string Json { get; set; }

    // Also the concurrency token: two changes published at once can't overwrite each other
    public required DateTimeOffset UpdatedAt { get; set; }
}
