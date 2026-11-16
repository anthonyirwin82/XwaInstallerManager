using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace XwaInstallerLibCore.Controls;

/// <summary>Outcome of validating one folder path.</summary>
public readonly record struct FolderValidation(bool IsValid, string? Error)
{
    public static FolderValidation Valid => new(true, null);

    public static FolderValidation Invalid(string? error) => new(false, error);
}

/// <summary>
/// A folder text box plus its error message and "may continue" flag.
/// </summary>
/// <remarks>
/// The wizard had four byte-for-byte copies of this pattern (destination, X-Wing,
/// TIE Fighter, XvT), differing only in the validator and the error text. The
/// validation callbacks let the window keep its UI concerns — the Steam prompt and
/// the "default game folders" side effects — without repeating the plumbing.
/// </remarks>
public sealed class FolderSelection : ObservableObject
{
    private readonly Func<string, FolderValidation> _validate;
    private readonly Action<string>? _onValid;

    private string? _text;
    private string? _error;
    private bool _canSelectNextPage;

    /// <param name="validate">Validates a non-empty path.</param>
    /// <param name="onValid">
    /// Optional side effect run after a path validates, e.g. filling in the game
    /// folder defaults or refreshing the requirements panel.
    /// </param>
    public FolderSelection(Func<string, FolderValidation> validate, Action<string>? onValid = null)
    {
        _validate = validate;
        _onValid = onValid;
    }

    /// <summary>Set by the window when it creates the page so the box stays in sync.</summary>
    public TextBox? Box
    {
        get;
        set
        {
            field = value;

            if (field is not null)
            {
                field.Text = Text ?? string.Empty;
                field.LostFocus += (_, _) => Text = field.Text;
            }
        }
    }

    public TextBlock? ErrorBlock
    {
        get;
        set
        {
            field = value;

            if (field is not null)
            {
                field.Text = Error ?? string.Empty;
                field.IsVisible = !string.IsNullOrEmpty(Error);
            }
        }
    }

    public string? Text
    {
        get => _text;
        set
        {
            if (value == _text)
            {
                return;
            }

            CanSelectNextPage = false;
            _text = value;
            OnPropertyChanged();

            if (Box is not null && Box.Text != value)
            {
                Box.Text = value ?? string.Empty;
            }

            if (string.IsNullOrEmpty(value))
            {
                Error = string.Empty;
                return;
            }

            FolderValidation validation = _validate(value);
            Error = validation.Error;

            if (validation.IsValid)
            {
                CanSelectNextPage = true;
                _onValid?.Invoke(value);
            }
        }
    }

    public string? Error
    {
        get => _error;
        set
        {
            if (value == _error)
            {
                return;
            }

            _error = value;
            OnPropertyChanged();

            if (ErrorBlock is not null)
            {
                ErrorBlock.Text = value ?? string.Empty;
                ErrorBlock.IsVisible = !string.IsNullOrEmpty(value);
            }
        }
    }

    public bool CanSelectNextPage
    {
        get => _canSelectNextPage;
        private set
        {
            if (value == _canSelectNextPage)
            {
                return;
            }

            _canSelectNextPage = value;
            OnPropertyChanged();
            Changed?.Invoke();
        }
    }

    /// <summary>Raised whenever <see cref="CanSelectNextPage"/> changes.</summary>
    public event Action? Changed;
}
