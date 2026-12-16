namespace BitRuisseau.Lib;

public static class DefaultFolder
{
    public static readonly string DefaultPath = Path.Combine(AppContext.BaseDirectory, "Musique");
    static readonly string SaveFile = Path.Combine(AppContext.BaseDirectory, ".initpbitruisseau");

    // lit le dossier enregistré, vide au premier démarrage
    public static string Load()
    {
        return File.Exists(SaveFile) ? File.ReadAllText(SaveFile) : "";
    }

    // enregistre le dossier choisi pour les prochains démarrages
    public static void Save(string path)
    {
        File.WriteAllText(SaveFile, path);
    }
}
