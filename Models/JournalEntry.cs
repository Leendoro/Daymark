
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Daymark.Models;

public class JournalEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = "";

    public string Content { get; set; } = "";

    // A journal entry is made up of text and image blocks.
    public List<JournalBlock> Blocks { get; set; } = new();

    // Store timestamps in UTC.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Human-readable local timestamps for the interface.
    [JsonIgnore]
    public string CreatedAtDisplay =>
        FormatLocalTime(CreatedAt);

    [JsonIgnore]
    public string UpdatedAtDisplay =>
        FormatLocalTime(UpdatedAt);

    private static string FormatLocalTime(DateTime timestamp)
    {
        if (timestamp.Kind == DateTimeKind.Unspecified)
        {
            timestamp = DateTime.SpecifyKind(
                timestamp,
                DateTimeKind.Utc
            );
        }

        return timestamp.ToLocalTime()
            .ToString("MMMM d, yyyy '·' h:mm tt");
    }
}
