# Wizard and UI

## `WizardWindow`

`WizardWindow` is now mostly composition. It owns the package properties, the four
`FolderSelection`s, and the browse/copy dialogs; everything else is delegated.

```mermaid
classDiagram
    class WizardWindow {
        +FolderSelection DestinationFolder
        +FolderText
        +XWingFolderText
        +TieFighterFolderText
        +XWingVsTieFighterFolderText
        +SelectedPackageItems
    }
    class WizardNavigator {
        +Add(page, selection)
        +ShowPage(index)
        +Back()
        +Next()
        +CanLeaveCurrentPage()
    }
    class WizardPageFactory {
        +CreateInfoPage()
        +CreateRichTextPage()
        +CreateDestinationFolderPage()
        +CreateGameFolderPage()
        +CreateRequirementsPage()
        +CreateComponentsPage()
        +CreateReadyPage()
        +BuildPageVisual()
    }
    class FolderSelection {
        +string Text
        +string Error
        +bool CanSelectNextPage
        +TextBox Box
        +TextBlock ErrorBlock
    }
    class ComponentSelectionView {
        +Build(groups)
        +CollectSelectedItems(items)
    }

    WizardWindow --> WizardNavigator
    WizardWindow --> WizardPageFactory
    WizardWindow --> FolderSelection
    WizardWindow --> ComponentSelectionView
    WizardNavigator --> FolderSelection
```

### `FolderSelection`

One `FolderSelection` owns a folder text box, its error message and its "can continue" flag.
The window creates four of them: the destination folder and the three optional game folders
(X-Wing, TIE Fighter, X-Wing vs TIE Fighter).

A selection is constructed with a validator returning `FolderValidation(IsValid, Error)` and
an optional success callback. The destination selection uses the callback to fill in the
game folder defaults and refresh the requirements panel.

The Steam "are you sure?" prompt lives in the window, inside the destination validator.

## MVVM

- View models use `CommunityToolkit.Mvvm` (`[ObservableProperty]`, `[RelayCommand]`,
  `partial void On<Name>Changed`).
- Dialogs go through `MessageService`; services that need prompts take `IDialogs` so they
  are testable.
- `ViewModel.cs` is the `MainWindow` `DataContext`. Keep it as a single view model; splitting
  it would break that binding.

## Compiled bindings

`Directory.Build.props` sets `AvaloniaUseCompiledBindingsByDefault=true`, but
`XwaInstallerManager.csproj` overrides it to `false` and no `.axaml` sets
`x:CompileBindings`. That is deliberate: turning it on surfaces binding typos as build
errors and should be its own change, fixing the fallout it reveals.
