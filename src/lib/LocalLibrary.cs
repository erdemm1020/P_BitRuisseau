namespace BitRuisseau.Lib;

public record AudioFile(string Path, string Title, string Artist, int Year, TimeSpan Duration, long Size);

public class LocalLibrary
{
    public List<string> GetMp3Files(string folder)
    {
        EnumerationOptions options = new EnumerationOptions
        {
            MatchCasing = MatchCasing.CaseInsensitive
        };

        try
        {
            return Directory.EnumerateFiles(folder, "*.mp3", options).ToList();
        }
        catch (DirectoryNotFoundException)
        {
            return new List<string>();
        }
    }

    public List<AudioFile> GetContents(string folder)
    {
        List<AudioFile> contents = new List<AudioFile>();

        foreach (string path in GetMp3Files(folder))
        {
            try
            {
                using TagLib.File tagFile = TagLib.File.Create(path);

                string title = string.IsNullOrWhiteSpace(tagFile.Tag.Title)
                    ? System.IO.Path.GetFileNameWithoutExtension(path)
                    : tagFile.Tag.Title;
                string artist = string.IsNullOrWhiteSpace(tagFile.Tag.FirstPerformer)
                    ? "Inconnu"
                    : tagFile.Tag.FirstPerformer;

                contents.Add(new AudioFile(
                    path,
                    title,
                    artist,
                    (int)tagFile.Tag.Year,
                    tagFile.Properties.Duration,
                    new FileInfo(path).Length));
            }
            catch (TagLib.CorruptFileException)
            {
            }
            catch (TagLib.UnsupportedFormatException)
            {
            }
        }

        return contents;
    }
}