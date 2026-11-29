namespace OsuSkinMixer.Components;

using System.IO;
using System.Diagnostics;
using OsuSkinMixer.Statics;

public partial class SettingsPopup : Popup
{
    private Button UpdateButton;
    private OptionButton LanguageOptionButton;
    private CheckButton AutoUpdateButton;
    private CheckButton UseCompactSkinSelectorButton;
    private CheckButton NotifyOnSkinFolderChangeButton;
    private CheckButton DisableHiDpiScalingButton;
    private HSlider VolumeSlider;
    private AudioStreamPlayer VolumeTickSoundPlayer;
    private Button ChangeSkinsFolderButton;
    private Button ReportIssueButton;
    private Button OpenLogsButton;
    private SetupPopup SetupPopup;
    private LoadingPopup UpdateLoadingPopup;

    public override void _Ready()
    {
        base._Ready();

        ConfigFile engineOverrides = new();
        engineOverrides.Load(Settings.EngineOverridesFilePath);

        UpdateButton = GetNode<Button>("%UpdateButton");
        LanguageOptionButton = GetNode<OptionButton>("%LanguageOptionButton");
        AutoUpdateButton = GetNode<CheckButton>("%AutoUpdateButton");
        UseCompactSkinSelectorButton = GetNode<CheckButton>("%UseCompactSkinSelectorButton");
        NotifyOnSkinFolderChangeButton = GetNode<CheckButton>("%NotifyOnSkinFolderChangeButton");
        DisableHiDpiScalingButton = GetNode<CheckButton>("%DisableHiDpiScalingButton");
        VolumeSlider = GetNode<HSlider>("%VolumeSlider");
        VolumeTickSoundPlayer = GetNode<AudioStreamPlayer>("%VolumeTickSoundPlayer");
        ChangeSkinsFolderButton = GetNode<Button>("%ChangeSkinsFolderButton");
        ReportIssueButton = GetNode<Button>("%ReportIssueButton");
        OpenLogsButton = GetNode<Button>("%OpenLogsButton");
        SetupPopup = GetNode<SetupPopup>("%SetupPopup");
        UpdateLoadingPopup = GetNode<LoadingPopup>("%UpdateLoadingPopup");

        AutoUpdateButton.Disabled = OS.GetName() != "Windows";
        AutoUpdateButton.ButtonPressed = Settings.Content.AutoUpdate;

        LanguageOptionButton.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        LanguageOptionButton.GetPopup().AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        LanguageOptionButton.Clear();
        LanguageOptionButton.AddItem(Tr("Auto (System)"), 0);
        LanguageOptionButton.AddItem("简体中文", 1);
        LanguageOptionButton.AddItem("English", 2);
        LanguageOptionButton.Selected = Settings.Content.Language switch
        {
            Localisation.LANG_ZH_CN => 1,
            Localisation.LANG_EN => 2,
            _ => 0,
        };
        LanguageOptionButton.ItemSelected += OnLanguageSelected;

        UseCompactSkinSelectorButton.ButtonPressed = Settings.Content.UseCompactSkinSelector;
        NotifyOnSkinFolderChangeButton.ButtonPressed = Settings.Content.NotifyOnSkinFolderChange;
        DisableHiDpiScalingButton.ButtonPressed = !(bool)engineOverrides.GetValue("display", "window/dpi/allow_hidpi", true);
        VolumeSlider.Value = Settings.Content.Volume;

        UpdateButton.Pressed += UpdateButtonPressed;
        AutoUpdateButton.Pressed += AutoUpdateButtonPressed;
        VolumeSlider.ValueChanged += VolumeSliderValueChanged;
        VolumeSlider.DragEnded += VolumeSliderDragEnded;
        UseCompactSkinSelectorButton.Pressed += UseCompactSkinSelectorButtonPressed;
        NotifyOnSkinFolderChangeButton.Pressed += NotifyOnSkinFolderChangeButtonPressed;
        DisableHiDpiScalingButton.Pressed += DisableHiDpiScalingButtonPressed;
        ChangeSkinsFolderButton.Pressed += SetupPopup.In;
        ReportIssueButton.Pressed += () => OS.ShellOpen($"https://github.com/{Settings.GITHUB_REPO_PATH}/blob/master/FEEDBACK.md");
        OpenLogsButton.Pressed += () => Tools.ShellOpenFile(ProjectSettings.GlobalizePath("user://"));
    }

    public override void _Notification(int what)
    {
        base._Notification(what);

        if (what == NotificationTranslationChanged && LanguageOptionButton != null)
            LanguageOptionButton.SetItemText(0, Tr("Auto (System)"));
    }

    public void ShowUpdateButton()
    {
        UpdateButton.SetDeferred("visible", true);
    }

    private void OnLanguageSelected(long index)
    {
        Settings.Content.Language = index switch
        {
            1 => Localisation.LANG_ZH_CN,
            2 => Localisation.LANG_EN,
            _ => Localisation.LANG_AUTO,
        };
        Settings.Save();
        Localisation.ApplyLocale();
    }

    private void UseCompactSkinSelectorButtonPressed()
    {
        Settings.Content.UseCompactSkinSelector = UseCompactSkinSelectorButton.ButtonPressed;
        Settings.Save();
    }

    private void NotifyOnSkinFolderChangeButtonPressed()
    {
        Settings.Content.NotifyOnSkinFolderChange = NotifyOnSkinFolderChangeButton.ButtonPressed;
        Settings.Save();
    }

    private void DisableHiDpiScalingButtonPressed()
    {
        string path = Settings.EngineOverridesFilePath;
        ConfigFile config = new();

        config.Load(path);
        config.SetValue("display", "window/dpi/allow_hidpi", !DisableHiDpiScalingButton.ButtonPressed);
        Error err = config.Save(path);

        Settings.PushToast(err == Error.Ok ? Tr("Changes will take effect after relaunching the app.") : Tr("Failed to change setting."));
        Out();
    }

    private void AutoUpdateButtonPressed()
    {
        Settings.Content.AutoUpdate = AutoUpdateButton.ButtonPressed;
        Settings.Save();
    }

    private void VolumeSliderValueChanged(double value)
    {
        Settings.Content.Volume = value;
        Settings.Content.VolumeMute = value <= VolumeSlider.MinValue;
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Master"), (float)value);
        AudioServer.SetBusMute(AudioServer.GetBusIndex("Master"), Settings.Content.VolumeMute);

        VolumeTickSoundPlayer.Play();
    }

    private void VolumeSliderDragEnded(bool valueChanged)
    {
        if (!valueChanged)
            return;

        Settings.Save();
    }

    private void UpdateButtonPressed()
    {
        if (!File.Exists(Settings.AutoUpdateInstallerPath))
        {
            OS.ShellOpen($"https://github.com/{Settings.GITHUB_REPO_PATH}/releases/latest");
            return;
        }

        Process.Start(Settings.AutoUpdateInstallerPath, "/silent");
    }
}
