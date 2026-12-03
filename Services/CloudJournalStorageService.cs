using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Daymark.Models;
using Supabase;

namespace Daymark.Services;

public class CloudJournalStorageService
{
    private readonly Supabase.Client _client;

    public CloudJournalStorageService(Supabase.Client client)
    {
        _client = client;
    }

    // Get the currently authenticated user's ID.
    private Guid GetCurrentUserId()
    {
        var user = _client.Auth.CurrentUser;

        if (user == null)
        {
            throw new InvalidOperationException(
                "No user is currently signed in."
            );
        }

        return Guid.Parse(user.Id!);
    }

    // Load the current user's journals, newest first.
    public async Task<List<JournalEntry>> LoadEntriesAsync()
    {
        Guid userId = GetCurrentUserId();

        var response = await _client
            .From<CloudJournalEntry>()
            .Where(entry => entry.UserId == userId)
            .Get();

        return response.Models
            .OrderByDescending(entry => entry.CreatedAt)
            .Select(entry => new JournalEntry
            {
                Id = entry.Id,
                Title = entry.Title,
                Content = entry.Content,
                Blocks = entry.Blocks.Select(block => new JournalBlock
{
    Id = block.Id,
    Type = block.Type,
    Text = block.Text,
    CloudImagePath = block.CloudImagePath,

    ImagePath = string.IsNullOrWhiteSpace(block.CloudImagePath)
        ? block.ImagePath
        : ""
}).ToList(),
                CreatedAt = entry.CreatedAt,
                UpdatedAt = entry.UpdatedAt
            })
            .ToList();
    }

    // Create or update a journal in the cloud.
    public async Task SaveEntryAsync(JournalEntry entry)
    {
        Guid userId = GetCurrentUserId();

        var cloudEntry = new CloudJournalEntry
        {
            Id = entry.Id,
            UserId = userId,
            Title = entry.Title,
            Content = entry.Content,
            Blocks = entry.Blocks.Select(block => new JournalBlock
            {
                Id = block.Id,
                Type = block.Type,
                Text = block.Text,
                CloudImagePath = block.CloudImagePath,

                ImagePath = string.IsNullOrWhiteSpace(block.CloudImagePath)
                ? block.ImagePath
                : ""
            }).ToList(),
            CreatedAt = entry.CreatedAt.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(entry.CreatedAt, DateTimeKind.Utc)
                : entry.CreatedAt.ToUniversalTime(),
            UpdatedAt = DateTime.UtcNow
        };

        await _client
            .From<CloudJournalEntry>()
            .Upsert(cloudEntry);
    }

    // Delete a journal belonging to the current user.
    public async Task DeleteEntryAsync(Guid entryId)
    {
        Guid userId = GetCurrentUserId();

        await _client
            .From<CloudJournalEntry>()
            .Where(entry => entry.Id == entryId)
            .Where(entry => entry.UserId == userId)
            .Delete();
    }
}