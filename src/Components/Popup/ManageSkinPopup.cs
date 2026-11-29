namespace OsuSkinMixer.Components;

using System.IO;
using System.IO.Compression;
using OsuSkinMixer.Models;
using OsuSkinMixer.Statics;
using OsuSkinMixer.Utils;

public partial class ManageSkinPopup : Popup
{
    public Action<IEnumerable<OsuSkin>> SkinInfoRequested { get; set; } = OsuData.RequestSkinInfo;

    public ManageSkinOptions Options { get; set; } = ManageSkinOptions.All;

    private OsuSkin[] _skins;

    private QuestionPopup DeleteQuestionPopup;
    private SkinNamePopup SkinNamePopup;
    private LoadingPopup LoadingPopup;
    private Label TitleLabel;
    private Button OpenInOsuButton;
    private Button OpenFolderButton;
    private Button ModifyButton;
    private Button HideButton;
    private Button ExportButton;
    private Button RenameButton;
    private Button DuplicateButton;
    private Button DeleteButton;

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        base._Ready();

        DeleteQuestionPopup = GetNode<QuestionPopup>("%DeleteQuestionPopup");
        SkinNamePopup = GetNode<SkinNamePopup>("%SkinNamePopup");
        LoadingPopup = GetNode<LoadingPopup>("%LoadingPopup");
        TitleLabel = GetNode<Label>("%Title");
        OpenInOsuButton = GetNode<Button>("%OpenInOsuButton");
        OpenFolderButton = GetNode<Button>("%OpenFolderButton");
        ModifyButton = GetNode<Button>("%ModifyButton");
        HideButton = GetNode<Button>("%HideButton");
        ExportButton = GetNode<Button>("%ExportButton");
        RenameButton = GetNode<Button>("%RenameButton");
        DuplicateButton = GetNode<Button>("%DuplicateButton");
        DeleteButton = GetNode<Button>("%DeleteButton");

        DeleteQuestionPopup.ConfirmAction = OnDeleteConfirmed;
        SkinNamePopup.ConfirmAction = OnDuplicateSkinNameConfirmed;
        OpenInOsuButton.Pressed += OnOpenInOsuButtonPressed;
        OpenFolderButton.Pressed += OnOpenFolderButtonPressed;
        ModifyButton.Pressed += OnModifyButtonPressed;
        HideButton.Pressed += OnHideButtonPressed;
        ExportButton.Pressed += OnExportButtonPressed;
        RenameButton.Pressed += OnRenameButtonPressed;
        DuplicateButton.Pressed += OnDuplicateButtonPressed;
        DeleteButton.Pressed += OnDeleteButtonPressed;
    }

    public override void In()
    {
        if (_skins.Length == 0)
            return;

        SetValues();
        base.In();
    }

    public void SetSkin(OsuSkin skin)
    {
        _skins = new OsuSkin[] { skin };
    }

    public void SetSkins(IEnumerable<OsuSkin> skins)
    {
        _skins = skins.ToArray();
    }

    private void SetValues()
    {
        OpenInOsuButton.Visible = (Options & ManageSkinOptions.OpenInOsu) == ManageSkinOptions.OpenInOsu && _skins.Length == 1;
        OpenFolderButton.Visible = (Options & ManageSkinOptions.OpenFolder) == ManageSkinOptions.OpenFolder && _skins.Length <= 4;
        ModifyButton.Visible = (Options & ManageSkinOptions.Modify) == ManageSkinOptions.Modify;
        HideButton.Visible = (Options & ManageSkinOptions.Hide) == ManageSkinOptions.Hide;
        ExportButton.Visible = (Options & ManageSkinOptions.Export) == ManageSkinOptions.Export;
        RenameButton.Visible = (Options & ManageSkinOptions.Rename) == ManageSkinOptions.Rename
            && _skins.Length == 1
            && _skins[0].Directory is not null;
        DuplicateButton.Visible = (Options & ManageSkinOptions.Duplicate) == ManageSkinOptions.Duplicate;
        DeleteButton.Visible = (Options & ManageSkinOptions.Delete) == ManageSkinOptions.Delete;

        if (_skins.Length == 1)
        {
            TitleLabel.Text = _skins[0].Name;
            HideButton.Text = _skins[0].Hidden ? Tr("    Unhide from osu!") : Tr("    Hide from osu!");
            return;
        }

        TitleLabel.Text = string.Format(Tr("{0} skins selected"), _skins.Length);
        HideButton.Text = Tr("    Toggle hidden state");
    }

    public void OnOpenInOsuButtonPressed()
    {
        try
        {
            Tools.TriggerOskImport(_skins[0]);
        }
        catch (Exception ex)
        {
            Settings.PushException(ex);
        }
        finally
        {
            Out();
        }
    }

    public void OnOpenFolderButtonPressed()
    {
        Out();
        foreach (var skin in _skins)
            Tools.ShellOpenFile(skin.Directory.FullName);
    }

    public void OnModifyButtonPressed()
    {
        OsuData.RequestSkinModify(_skins);
        Out();
    }

    public void OnHideButtonPressed()
    {
        Directory.CreateDirectory(Settings.HiddenSkinsFolderPath);

        Task.Run(async () =>
        {
            foreach (var skin in _skins)
            {
                if (skin.Hidden)
                {
                    await new Operation(
                        type: OperationType.Unhide,
                        targetSkin: skin,
                        action: () =>
                        {
                            skin.Directory.MoveTo(Path.Combine(Settings.SkinsFolderPath, skin.Name));
                            skin.Hidden = false;
                        })
                        .RunOperation();
                }
                else
                {
                    await new Operation(
                        type: OperationType.Hide,
                        targetSkin: skin,
                        action: () =>
                        {
                            skin.Directory.MoveTo(Path.Combine(Settings.HiddenSkinsFolderPath, skin.Name));
                            skin.Hidden = true;
                        })
                        .RunOperation();
                }

                OsuData.InvokeSkinModified(skin);
            }
        })
        .ContinueWith(_ => Out());
    }

    public void OnExportButtonPressed()
    {
        string exportFolderPath = Path.Combine(Settings.Content.OsuFolder, "Exports");
        LoadingPopup.In();

        Directory.CreateDirectory(exportFolderPath);

        Task.Run(async () =>
        {
            foreach (var skin in _skins)
            {
                await new Operation(
                    type: OperationType.Export,
                    targetSkin: skin,
                    action: () =>
                    {
                        string destPath = Path.Combine(exportFolderPath, $"{skin.Name}.osk");
                        if (File.Exists(destPath))
                            File.Delete(destPath);

                        ZipFile.CreateFromDirectory(skin.Directory.FullName, destPath);
                        LoadingPopup.Progress += 100.0 / _skins.Length;
                    },
                    undoAction: () =>
                    {
                        if (File.Exists(Path.Combine(exportFolderPath, $"{skin.Name}.osk")))
                            File.Delete(Path.Combine(exportFolderPath, $"{skin.Name}.osk"));
                    })
                    .RunOperation();
            }
        })
        .ContinueWith(_ =>
        {
            LoadingPopup.Out();
            Out();
            Tools.ShellOpenFile(exportFolderPath);
        });
    }

    public void OnDuplicateButtonPressed()
    {
        SkinNamePopup.RejectNameConflicts = false;
        SkinNamePopup.ConfirmAction = OnDuplicateSkinNameConfirmed;

        if (_skins.Length > 1)
        {
            SkinNamePopup.LineEditText = Tr(" (copy)");
            SkinNamePopup.SkinNames = _skins.Select(s => s.Name).ToArray();
            SkinNamePopup.SuffixMode = true;
        }
        else
        {
            SkinNamePopup.LineEditText = string.Format(Tr("{0} (copy)"), _skins[0].Name);
            SkinNamePopup.SkinNames = new string[] { _skins[0].Name };
            SkinNamePopup.SuffixMode = false;
        }

        SkinNamePopup.In();
    }

    public void OnRenameButtonPressed()
    {
        SkinNamePopup.RejectNameConflicts = true;
        SkinNamePopup.ConfirmAction = OnRenameSkinNameConfirmed;
        SkinNamePopup.LineEditText = _skins[0].Name;
        SkinNamePopup.SkinNames = new string[] { _skins[0].Name };
        SkinNamePopup.SuffixMode = false;
        SkinNamePopup.In();
    }

    private void OnRenameSkinNameConfirmed(string newName)
    {
        LoadingPopup.In();
        OsuSkin skin = _skins[0];
        string originalName = skin.Name;

        Operation operation = null;
        operation = new Operation(
            type: OperationType.Other,
            targetSkin: skin,
            action: () =>
            {
                RenameSingleSkin(skin, newName);
                operation.TargetSkinName = skin.Name;
                LoadingPopup.Progress = 100;
            },
            undoAction: () => RenameSingleSkin(skin, originalName));

        operation.RunOperation()
            .ContinueWith(_ =>
            {
                LoadingPopup.Out();
                SkinNamePopup.Out();
                Out();
            });
    }

    private static void RenameSingleSkin(OsuSkin skin, string newName)
    {
        string originalName = skin.Name;
        string sourcePath = skin.Directory.FullName;
        string targetPath = Path.Combine(skin.Directory.Parent.FullName, newName);

        if (OsuData.Skins.Any(s => !ReferenceEquals(s, skin) && string.Equals(s.Name, newName, StringComparison.OrdinalIgnoreCase)) || Directory.Exists(targetPath))
            throw new IOException(Localisation.Tr("A skin with this name already exists."));

        OsuData.RemoveSkin(skin);
        try
        {
            Directory.Move(sourcePath, targetPath);
            skin.Name = newName;
            skin.Directory = new DirectoryInfo(targetPath);
            OsuData.AddSkin(skin);
        }
        catch
        {
            if (!Directory.Exists(sourcePath) && Directory.Exists(targetPath))
                Directory.Move(targetPath, sourcePath);

            skin.Name = originalName;
            skin.Directory = new DirectoryInfo(sourcePath);
            OsuData.AddSkin(skin);
            throw;
        }
    }

    private void OnDuplicateSkinNameConfirmed(string value)
    {
        LoadingPopup.In();
        List<OsuSkin> newSkins = new();

        Task.Run(async () =>
        {
            foreach (OsuSkin skin in _skins)
            {
                OsuSkin newSkin = null;

                await new Operation(
                    type: OperationType.Duplicate,
                    targetSkin: skin,
                    action: () =>
                    {
                        newSkin = DuplicateSingleSkin(skin, SkinNamePopup.SuffixMode ? skin.Name + value : value);
                        newSkins.Add(newSkin);
                        LoadingPopup.Progress += 100.0 / _skins.Length;
                    },
                    undoAction: () =>
                    {
                        if (Directory.Exists(newSkin.Directory.FullName))
                        {
                            newSkin.Directory.Delete(true);
                            OsuData.RemoveSkin(newSkin);
                        }
                    })
                    .RunOperation();
            }

            SkinInfoRequested?.Invoke(newSkins);
        })
        .ContinueWith(_ =>
        {
            LoadingPopup.Out();
            SkinNamePopup.Out();
            Out();
        });
    }

    private static OsuSkin DuplicateSingleSkin(OsuSkin skin, string newSkinName)
    {
        OsuSkin newSkin = new(skin.Directory.CopyDirectory(Path.Combine(Settings.SkinsFolderPath, newSkinName), true));

        foreach (FileInfo file in skin.Directory.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            newSkin.Credits.AddElement(
                skinName: skin.Name,
                skinAuthor: skin.SkinIni?.TryGetPropertyValue("General", "Author"),
                checksum: SkinMachine.GetMd5Hash(file.FullName),
                filename: file.FullName
            );
        }

        OsuData.AddSkin(newSkin);
        return newSkin;
    }

    public void OnDeleteButtonPressed()
    {
        DeleteQuestionPopup.In();
    }

    private void OnDeleteConfirmed()
    {
        LoadingPopup.In();
        Directory.CreateDirectory(Settings.TrashFolderPath);

        Task.Run(async () =>
        {
            foreach (OsuSkin skin in _skins)
            {
                await new Operation(
                    type: OperationType.Delete,
                    targetSkin: skin,
                    action: () =>
                    {
                        string trashPath = Path.Combine(Settings.TrashFolderPath, skin.Directory.Name);

                        if (Directory.Exists(trashPath))
                            Directory.Delete(trashPath, true);

                        skin.Directory.MoveTo(trashPath);
                        OsuData.RemoveSkin(skin);
                        LoadingPopup.Progress += 100.0 / _skins.Length;
                    },
                    undoAction: () =>
                    {
                        if (!Directory.Exists(skin.Directory.FullName))
                            return;

                        string originalPath = Path.Combine(skin.Hidden ? Settings.HiddenSkinsFolderPath : Settings.SkinsFolderPath, skin.Directory.Name);
                        skin.Directory.MoveTo(originalPath);
                        OsuData.AddSkin(skin);
                    })
                    .RunOperation();
            }
        })
        .ContinueWith(_ =>
        {
            LoadingPopup.Out();
            Out();
        });
    }
}
