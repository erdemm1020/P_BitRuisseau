namespace BitRuisseau.Lib;

public static class DefaultFolder
{
    public static readonly string DefaultPath = Path.Combine(AppContext.BaseDirectory, "Musique");
    static readonly string SaveFile = Path.Combine(AppContext.BaseDirectory, ".initpbitruisseau");

    public static string Load()
    {
        return File.Exists(SaveFile) ? File.ReadAllText(SaveFile) : "";
    }

    public static void Save(string path)
    {
        File.WriteAllText(SaveFile, path);
    }
}
