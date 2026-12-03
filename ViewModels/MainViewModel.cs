
using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Daymark.Models;
using Daymark.Services;
using System.Linq;

namespace Daymark.ViewModels;

public enum JournalEditorMode
{
    New,
    Reading,
    Editing
}

public partial class MainViewModel : ViewModelBase
{
    private readonly CloudJournalStorageService _cloudStorageService;
    private readonly ImageStorageService _imageStorageService = new();
    private readonly CloudImageStorageService _cloudImageStorageService;

    private readonly SupabaseService _supabaseService;
    private readonly AuthService _authService;
    
    private readonly List<JournalEntry> _entries = new();

    public ObservableCollection<JournalEntry> JournalEntries { get; } = new();

    // One ordered collection containing BOTH text and image blocks.
    public ObservableCollection<JournalBlockViewModel> EditorBlocks { get; } = new();

    // Working copies of blocks, separate from saved journal entries.
    private readonly List<JournalBlock> _workingBlocks = new();

public MainViewModel()
{
    // Create our shared Supabase service.
    _supabaseService = new SupabaseService(
        SupabaseConfig.ProjectUrl,
        SupabaseConfig.PublishableKey
    );

    // Authentication and cloud storage share the same client.
    _authService = _supabaseService.Auth;

    _cloudStorageService = new CloudJournalStorageService(
        _supabaseService.Client
    );
    _cloudImageStorageService = new CloudImageStorageService(
    _supabaseService.Client
);
}

private async Task LoadCloudEntriesAsync()
{
    var entries = await _cloudStorageService.LoadEntriesAsync();

    foreach (JournalEntry entry in entries)
    {
        if (entry.Blocks == null)
        {
            continue;
        }

        foreach (JournalBlock block in entry.Blocks)
        {
            if (block.Type != JournalBlockType.Image ||
                string.IsNullOrWhiteSpace(block.CloudImagePath))
            {
                continue;
            }

            // Never fall back to an old local path for a cloud image.
            block.ImagePath = "";

            try
            {
                block.ImagePath =
                    await _cloudImageStorageService.DownloadImageAsync(
                        block.CloudImagePath
                    );
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Cloud image download failed: {ex.Message}"
                );
            }
        }
    }

    _entries.Clear();
    _entries.AddRange(entries);

    RefreshLibrary();
}


    // NAVIGATION

    private bool _isWritingEntry;

    public bool IsWritingEntry
    {
        get => _isWritingEntry;
        set
        {
            if (SetProperty(ref _isWritingEntry, value))
            {
                OnPropertyChanged(nameof(IsHomeVisible));
            }
        }
    }

    private bool _isViewingLibrary;

    public bool IsViewingLibrary
    {
        get => _isViewingLibrary;
        set
        {
            if (SetProperty(ref _isViewingLibrary, value))
            {
                OnPropertyChanged(nameof(IsHomeVisible));
            }
        }
    }

   // AUTHENTICATION SCREEN STATE

private bool _isAuthenticated = false;

public bool IsAuthenticated
{
    get => _isAuthenticated;
    private set
    {
        if (SetProperty(ref _isAuthenticated, value))
        {
            OnPropertyChanged(nameof(IsLoginVisible));
            OnPropertyChanged(nameof(IsHomeVisible));
        }
    }
}

public bool IsLoginVisible => !IsAuthenticated;

public bool IsHomeVisible =>
    IsAuthenticated && !IsWritingEntry && !IsViewingLibrary;


// LOGIN AND REGISTRATION FIELDS

private string _authEmail = "";

public string AuthEmail
{
    get => _authEmail;
    set => SetProperty(ref _authEmail, value);
}

private string _authPassword = "";

public string AuthPassword
{
    get => _authPassword;
    set => SetProperty(ref _authPassword, value);
}

private string _authMessage = "";

public string AuthMessage
{
    get => _authMessage;
    set => SetProperty(ref _authMessage, value);
}

    private string _entryTitle = "";

    public string EntryTitle
    {
        get => _entryTitle;
        set => SetProperty(ref _entryTitle, value);
    }

    // Retained for compatibility with older journals.
    private string _entryContent = "";

    public string EntryContent
    {
        get => _entryContent;
        set => SetProperty(ref _entryContent, value);
    }

    // LIBRARY SELECTION

    private JournalEntry? _selectedEntry;

    public JournalEntry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (SetProperty(ref _selectedEntry, value))
            {
                if (value != null && IsViewingLibrary)
                {
                    OpenEntry(value);
                }
            }
        }
    }

    // CURRENTLY OPEN JOURNAL

    private JournalEntry? _currentEntry;

    public JournalEntry? CurrentEntry
    {
        get => _currentEntry;
        private set
        {
            if (SetProperty(ref _currentEntry, value))
            {
                OnPropertyChanged(nameof(IsExistingEntry));
            }
        }
    }

    public bool IsExistingEntry => CurrentEntry != null;

    // EDITOR MODE

    private JournalEditorMode _editorMode = JournalEditorMode.New;

    public JournalEditorMode EditorMode
    {
        get => _editorMode;
        private set
        {
            if (SetProperty(ref _editorMode, value))
            {
                OnPropertyChanged(nameof(IsCreatingEntry));
                OnPropertyChanged(nameof(IsReadingEntry));
                OnPropertyChanged(nameof(IsEditingEntry));
                OnPropertyChanged(nameof(IsEditorReadOnly));
                OnPropertyChanged(nameof(EditorHeading));
                OnPropertyChanged(nameof(CanAddImage));

                UpdateBlockReadOnlyState();
            }
        }
    }

    public bool IsCreatingEntry =>
        EditorMode == JournalEditorMode.New;

    public bool IsReadingEntry =>
        EditorMode == JournalEditorMode.Reading;

    public bool IsEditingEntry =>
        EditorMode == JournalEditorMode.Editing;

    public bool IsEditorReadOnly =>
        EditorMode == JournalEditorMode.Reading;

    // Kept with the existing name for MainWindow.axaml.
    public bool CanAddImage =>
        IsCreatingEntry || IsEditingEntry;

    public string EditorHeading => EditorMode switch
    {
        JournalEditorMode.Reading => "Journal Entry",
        JournalEditorMode.Editing => "Edit Journal Entry",
        _ => "New Journal Entry"
    };

    // DELETE CONFIRMATION

    private bool _isConfirmingDelete;

    public bool IsConfirmingDelete
    {
        get => _isConfirmingDelete;
        set
        {
            if (SetProperty(ref _isConfirmingDelete, value))
            {
                OnPropertyChanged(nameof(IsNotConfirmingDelete));
            }
        }
    }

    public bool IsNotConfirmingDelete => !IsConfirmingDelete;

    // UNIFIED BLOCK HANDLING

    // Dispose image previews before clearing the collection.
    private void ClearEditorBlocks()
    {
        foreach (JournalBlockViewModel block in EditorBlocks)
        {
            block.Dispose();
        }

        EditorBlocks.Clear();
    }

    private void ClearWorkingBlocks()
    {
        ClearEditorBlocks();
        _workingBlocks.Clear();
    }

    private void UpdateBlockReadOnlyState()
    {
        foreach (JournalBlockViewModel block in EditorBlocks)
        {
            block.IsReadOnly = IsEditorReadOnly;
        }
    }

    private static JournalBlock CopyBlock(JournalBlock block)
{
    return new JournalBlock
    {
        Id = block.Id,
        Type = block.Type,
        Text = block.Text,
        ImagePath = block.ImagePath,
        CloudImagePath = block.CloudImagePath
    };
}

    // Load both text and images in their original saved order.
    private void LoadWorkingBlocks(JournalEntry entry)
    {
        ClearWorkingBlocks();

        if (entry.Blocks == null)
        {
            return;
        }

        foreach (JournalBlock savedBlock in entry.Blocks)
        {
            JournalBlock copy = CopyBlock(savedBlock);

            _workingBlocks.Add(copy);

            EditorBlocks.Add(
                new JournalBlockViewModel(
                    copy,
                    IsEditorReadOnly
                )
            );
        }
    }

    // Called by MainWindow after the user selects an image.
    public void AddImageFromPath(string sourcePath)
    {
        if (!CanAddImage || IsConfirmingDelete)
        {
            return;
        }

        // Copy the selected image into Daymark's managed folder.
        string savedPath = _imageStorageService.ImportImage(sourcePath);

        JournalBlock imageBlock = new JournalBlock
        {
            Type = JournalBlockType.Image,
            ImagePath = savedPath
        };

        // Both collections receive the image at the same position.
        _workingBlocks.Add(imageBlock);

        EditorBlocks.Add(
            new JournalBlockViewModel(imageBlock)
        );
    }

    // ADD TEXT BLOCK

    [RelayCommand]
    private void AddTextBlock()
    {
        if (!CanAddImage || IsConfirmingDelete)
        {
            return;
        }

        JournalBlock textBlock = new JournalBlock
        {
            Type = JournalBlockType.Text,
            Text = ""
        };

        _workingBlocks.Add(textBlock);

        EditorBlocks.Add(
            new JournalBlockViewModel(textBlock)
        );
    }

    // Copy the current block content for saving.
    private List<JournalBlock> CopyWorkingBlocks()
    {
        var result = new List<JournalBlock>();

        // Text changes are already synchronized with each Model
        // by JournalBlockViewModel.Text.
        foreach (JournalBlock block in _workingBlocks)
        {
            result.Add(CopyBlock(block));
        }

        return result;
    }

private async Task PrepareImagesForCloudAsync(JournalEntry entry)
{
    foreach (JournalBlock block in entry.Blocks)
    {
        if (block.Type != JournalBlockType.Image)
        {
            continue;
        }

        // Upload images that aren't already stored in the cloud.
        if (string.IsNullOrWhiteSpace(block.CloudImagePath))
        {
            block.CloudImagePath =
                await _cloudImageStorageService.UploadImageAsync(
                    block.ImagePath
                );
        }
    }
}

    // CREATE A NEW JOURNAL

    [RelayCommand]
    private void NewEntry()
    {
        IsConfirmingDelete = false;
        CurrentEntry = null;
        SelectedEntry = null;

        EntryTitle = "";
        EntryContent = "";

        ClearWorkingBlocks();

        EditorMode = JournalEditorMode.New;

        IsViewingLibrary = false;
        IsWritingEntry = true;
    }

    // OPEN LIBRARY

    [RelayCommand]
    private void OpenLibrary()
    {
        IsConfirmingDelete = false;

        SelectedEntry = null;
        CurrentEntry = null;

        ClearWorkingBlocks();

        IsWritingEntry = false;
        IsViewingLibrary = true;
    }

    // OPEN SAVED JOURNAL

    private void OpenEntry(JournalEntry entry)
    {
        IsConfirmingDelete = false;

        CurrentEntry = entry;

        EntryTitle = entry.Title;
        EntryContent = entry.Content;

        // Set reading mode before loading the block controls.
        EditorMode = JournalEditorMode.Reading;

        LoadWorkingBlocks(entry);

        IsViewingLibrary = false;
        IsWritingEntry = true;
    }

    // EDIT EXISTING JOURNAL

    [RelayCommand]
    private void EditEntry()
    {
        if (CurrentEntry == null ||
            EditorMode != JournalEditorMode.Reading ||
            IsConfirmingDelete)
        {
            return;
        }

        EditorMode = JournalEditorMode.Editing;
    }

    // CANCEL EDITING

    [RelayCommand]
    private void CancelEditing()
    {
        if (CurrentEntry == null ||
            EditorMode != JournalEditorMode.Editing)
        {
            return;
        }

        // Restore saved values instead of keeping unsaved edits.
        EntryTitle = CurrentEntry.Title;
        EntryContent = CurrentEntry.Content;

        EditorMode = JournalEditorMode.Reading;

        LoadWorkingBlocks(CurrentEntry);
    }

    // SAVE EXISTING JOURNAL

    
    [RelayCommand]
private async Task SaveChanges()
{
    if (!IsAuthenticated ||
        CurrentEntry == null ||
        EditorMode != JournalEditorMode.Editing)
    {
        return;
    }

    if (string.IsNullOrWhiteSpace(EntryTitle) &&
        string.IsNullOrWhiteSpace(EntryContent) &&
        _workingBlocks.Count == 0)
    {
        return;
    }

    JournalEntry originalEntry = CurrentEntry;

    JournalEntry updatedEntry = new JournalEntry
    {
        Id = originalEntry.Id,
        Title = EntryTitle,
        Content = EntryContent,
        Blocks = CopyWorkingBlocks(),
        CreatedAt = originalEntry.CreatedAt,
        UpdatedAt = DateTime.UtcNow
    };

    try
    {
        await PrepareImagesForCloudAsync(updatedEntry);

        await _cloudStorageService.SaveEntryAsync(updatedEntry);

        originalEntry.Title = updatedEntry.Title;
        originalEntry.Content = updatedEntry.Content;
        originalEntry.Blocks = updatedEntry.Blocks;
        originalEntry.UpdatedAt = updatedEntry.UpdatedAt;

        // Preserve CurrentEntry and avoid replacing the library item.
        EditorMode = JournalEditorMode.Reading;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Cloud update failed: {ex.Message}");
    }
}

    // DELETE CONFIRMATION

    [RelayCommand]
    private void DeleteEntry()
    {
        if (CurrentEntry == null ||
            EditorMode != JournalEditorMode.Reading)
        {
            return;
        }

        IsConfirmingDelete = true;
    }

    [RelayCommand]
    private void CancelDelete()
    {
        IsConfirmingDelete = false;
    }

    
    [RelayCommand]
private async Task ConfirmDelete()
{
    if (!IsAuthenticated ||
        CurrentEntry == null ||
        !IsConfirmingDelete)
    {
        return;
    }

    JournalEntry entryToDelete = CurrentEntry;

    try
    {
        await _cloudStorageService.DeleteEntryAsync(
            entryToDelete.Id
        );

        _entries.Remove(entryToDelete);

        IsConfirmingDelete = false;
        CurrentEntry = null;
        SelectedEntry = null;

        ClearWorkingBlocks();

        RefreshLibrary();

        IsWritingEntry = false;
        IsViewingLibrary = true;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Cloud deletion failed: {ex.Message}");
    }
}

    // LIBRARY REFRESH

   private void RefreshLibrary()
{
    JournalEntries.Clear();

    foreach (JournalEntry entry in
        _entries.OrderByDescending(entry => entry.CreatedAt))
    {
        JournalEntries.Add(entry);
    }
}

    [RelayCommand]
    private void BackToLibrary()
    {
        SelectedEntry = null;

        RefreshLibrary();
        OpenLibrary();
    }

    // RETURN HOME

    [RelayCommand]
    private void GoHome()
    {
        IsConfirmingDelete = false;

        SelectedEntry = null;
        CurrentEntry = null;

        ClearWorkingBlocks();

        IsWritingEntry = false;
        IsViewingLibrary = false;
    }

    // SAVE NEW JOURNAL

    
    [RelayCommand]
private async Task SaveEntry()
{
    if (!IsAuthenticated ||
        EditorMode != JournalEditorMode.New)
    {
        return;
    }

    if (string.IsNullOrWhiteSpace(EntryTitle) &&
        string.IsNullOrWhiteSpace(EntryContent) &&
        _workingBlocks.Count == 0)
    {
        return;
    }

    JournalEntry entry = new JournalEntry
    {
        Title = EntryTitle,
        Content = EntryContent,
        Blocks = CopyWorkingBlocks(),
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    try
    {
        await PrepareImagesForCloudAsync(entry);

        await _cloudStorageService.SaveEntryAsync(entry);

        _entries.Add(entry);

        RefreshLibrary();

        GoHome();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Cloud save failed: {ex.Message}");
    }
}
// AUTHENTICATION COMMANDS


[RelayCommand]
private async Task LoginAsync()
{
    AuthMessage = "";

    if (string.IsNullOrWhiteSpace(AuthEmail) ||
        string.IsNullOrWhiteSpace(AuthPassword))
    {
        AuthMessage = "Please enter your email and password.";
        return;
    }

    try
    {
        await _supabaseService.InitializeAsync();

        bool success = await _authService.SignInAsync(
            AuthEmail.Trim(),
            AuthPassword
        );

        if (!success)
        {
            AuthMessage = "Login failed. Check your email and password.";
            return;
        }

        AuthPassword = "";

        await LoadCloudEntriesAsync();

        IsAuthenticated = true;
        AuthMessage = "";
    }
    catch (Exception ex)
    {
        IsAuthenticated = false;
        _entries.Clear();
        JournalEntries.Clear();

        Console.WriteLine($"Login or cloud loading failed: {ex.Message}");

        AuthMessage = "Unable to sign in or load your journals.";
    }
}

[RelayCommand]
private async Task RegisterAsync()
{
    AuthMessage = "";

    if (string.IsNullOrWhiteSpace(AuthEmail) ||
        string.IsNullOrWhiteSpace(AuthPassword))
    {
        AuthMessage = "Please enter your email and password.";
        return;
    }
    await _supabaseService.InitializeAsync();

    bool success = await _authService.SignUpAsync(
        AuthEmail.Trim(),
        AuthPassword
    );

    if (success)
    {
        AuthPassword = "";
        AuthMessage = "Registration submitted! Check your email for a confirmation link, then log in.";
    }
    else
    {
        AuthMessage = "Registration failed. Please check your details.";
    }
}


[RelayCommand]
private async Task LogoutAsync()
{
    try
    {
        await _authService.SignOutAsync();

        IsAuthenticated = false;

        GoHome();

        _entries.Clear();
        JournalEntries.Clear();

        EntryTitle = "";
        EntryContent = "";

        AuthEmail = "";
        AuthPassword = "";
        AuthMessage = "You have been logged out.";
    }
    catch (Exception ex)
    {
        AuthMessage = $"Logout failed: {ex.Message}";
    }
}
}
