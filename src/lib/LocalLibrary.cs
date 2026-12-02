namespace BitRuisseau.Lib;

// un contenu audio (valeurs brutes, le formatage se fait à l'affichage)
public record AudioFile(string Path, string Title, string Artist, int Year, TimeSpan Duration, long Size);

// meiathèque locale : cherche les fichiers audio dans le dossier
public class LocalLibrary
{
    // retourne les chemins des mp3 du dossier, liste vide s'il n'y en a pas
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

    // lit les métadonnées de chaque mp3 du dossier
    public List<AudioFile> GetContents(string folder)
    {
        List<AudioFile> contents = new List<AudioFile>();

        foreach (string path in GetMp3Files(folder))
        {
            try
            {
                // TagLib.File en entier pour ne pas confondre avec System.IO.File
                using TagLib.File tagFile = TagLib.File.Create(path);

                // valeurs par défaut si le tag est vide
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
                // fichier abîmé donc on l'ignore
            }
            catch (TagLib.UnsupportedFormatException)
            {
                // format non géré donc on l'ignore
            }
        }

        return contents;
    }
}