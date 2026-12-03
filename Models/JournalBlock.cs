using System;

namespace Daymark.Models;

public enum JournalBlockType
{
    Text,
    Image
}

public class JournalBlock
{
    // Unique identifier for this block.
    public Guid Id { get; set; } = Guid.NewGuid();

    // Whether this block contains text or an image.
    public JournalBlockType Type { get; set; }

    // Used for text blocks.
    public string Text { get; set; } = "";

    // Local image path used for displaying previews.
    public string ImagePath { get; set; } = "";

    // Private image reference in Supabase Storage.
    public string CloudImagePath { get; set; } = "";
}