namespace Rite.Api.Data;

// The members' message board (Board/BoardEndpoints.cs).

// Account.BoardAccess. Coordinators can always use the board, whatever this says.
public enum BoardAccess
{
    None,
    Requested,
    Member
}

public enum BoardPostState
{
    Visible,
    // By a coordinator: the text is kept, only coordinators see it, and it can be restored
    Removed,
    // By its author: the text is erased
    Deleted
}

public class BoardTopic
{
    public long Id { get; set; }
    public required string Title { get; set; }
}

public class BoardPost
{
    // Always increasing, so it also gives the order and what has been read
    public long Id { get; set; }
    public long TopicId { get; set; }
    public Guid AuthorId { get; set; }

    // The message that started the topic. Removing it hides the whole topic.
    public bool IsOpening { get; set; }

    public required string Text { get; set; }
    public BoardPostState State { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EditedAt { get; set; }
    public Guid? RemovedById { get; set; }
}

public class BoardRead
{
    public Guid AccountId { get; set; }
    public long TopicId { get; set; }
    public long LastReadPostId { get; set; }
}

// Keeps the title and text as they were reported, so editing or deleting the message
// afterwards doesn't hide it from the coordinators.
public class BoardReport
{
    public long Id { get; set; }
    public long PostId { get; set; }
    public long TopicId { get; set; }
    public Guid PostAuthorId { get; set; }
    public required string Title { get; set; }
    public required string Text { get; set; }
    public Guid ReporterId { get; set; }
    public required string Reason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? ResolvedById { get; set; }
}
