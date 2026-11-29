namespace OsuSkinMixer.Statics;

using System.IO;
using static OsuSkinMixer.Statics.Localisation;

public static class ExtensionMethods
{
    public static DirectoryInfo CopyDirectory(this DirectoryInfo sourceDir, string destinationDir, bool overwrite = false)
    {
        if (overwrite && Directory.Exists(destinationDir))
            Directory.Delete(destinationDir, true);

        DirectoryInfo[] dirs = sourceDir.GetDirectories();

        Directory.CreateDirectory(destinationDir);

        foreach (FileInfo file in sourceDir.GetFiles())
        {
            string targetFilePath = Path.Combine(destinationDir, file.Name);
            file.CopyTo(targetFilePath, overwrite);
        }

        foreach (DirectoryInfo subDir in dirs)
        {
            string newDestinationDir = Path.Combine(destinationDir, subDir.Name);
            CopyDirectory(subDir, newDestinationDir, overwrite);
        }

        return new DirectoryInfo(destinationDir);
    }

    public static string Humanise(this TimeSpan timespan)
    {
        return timespan.TotalSeconds switch
        {
            < 1 => Tr("Just now"),
            < 60 => string.Format(Tr(timespan.Seconds == 1 ? "{0} second ago" : "{0} seconds ago"), timespan.Seconds),
            < 60 * 60 => string.Format(Tr(timespan.Minutes == 1 ? "{0} minute ago" : "{0} minutes ago"), timespan.Minutes),
            < 60 * 60 * 24 => string.Format(Tr(timespan.Hours == 1 ? "{0} hour ago" : "{0} hours ago"), timespan.Hours),
            < 60 * 60 * 24 * 7 => string.Format(Tr(timespan.Days == 1 ? "{0} day ago" : "{0} days ago"), timespan.Days),
            < 60 * 60 * 24 * 30 => string.Format(Tr(timespan.Days / 7 == 1 ? "{0} week ago" : "{0} weeks ago"), timespan.Days / 7),
            < 60 * 60 * 24 * 365 => string.Format(Tr(timespan.Days / 30 == 1 ? "{0} month ago" : "{0} months ago"), timespan.Days / 30),
            _ => string.Format(Tr(timespan.Days / 365 == 1 ? "{0} year ago" : "{0} years ago"), timespan.Days / 365),
        };
    }
}