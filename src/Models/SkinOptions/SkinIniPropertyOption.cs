namespace OsuSkinMixer.Models;

using static OsuSkinMixer.Statics.Localisation;

/// <summary>Represents an option with the target of a single skin.ini property.</summary>
public class SkinIniPropertyOption : SkinOption
{
    public SkinIniPropertyOption(string section, string property)
    {
        IncludeSkinIniProperty = (section, property);
    }

    public override string Name => Tr($"[skin.ini] {IncludeSkinIniProperty.property}");

    public (string section, string property) IncludeSkinIniProperty { get; set; }

    public override string ToString() => string.Format(Tr("[{0}]\n{1}:"), IncludeSkinIniProperty.section, IncludeSkinIniProperty.property);
}