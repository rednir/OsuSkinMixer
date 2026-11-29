namespace OsuSkinMixer.Components;

using OsuSkinMixer.Models;
using OsuSkinMixer.Statics;

public partial class OperationComponent : HBoxContainer
{
    public Action UndoPressed { get; set; }

    public Operation Operation { get; set; }

    private Label DescriptionLabel;
    private Label TimeStartedLabel;
    private Button UndoButton;

    public override void _Ready()
    {
        DescriptionLabel = GetNode<Label>("%DescriptionLabel");
        TimeStartedLabel = GetNode<Label>("%TimeStartedLabel");
        UndoButton = GetNode<Button>("%UndoButton");

        DescriptionLabel.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        TimeStartedLabel.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        DescriptionLabel.Text = Operation.Description;
        TimeStartedLabel.Text = (DateTime.Now - Operation.TimeStarted.GetValueOrDefault()).Humanise();
        UndoButton.Visible = Operation.CanUndo;

        UndoButton.Pressed += OnUndoButtonPressed;
    }

    public override void _Notification(int what)
    {
        base._Notification(what);

        if (what == NotificationTranslationChanged && DescriptionLabel != null && Operation != null)
        {
            DescriptionLabel.Text = Operation.Description;
            TimeStartedLabel.Text = (DateTime.Now - Operation.TimeStarted.GetValueOrDefault()).Humanise();
        }
    }

    private void OnUndoButtonPressed()
    {
        UndoButton.Disabled = true;
        Operation.UndoOperation();
        UndoPressed?.Invoke();
    }
}
