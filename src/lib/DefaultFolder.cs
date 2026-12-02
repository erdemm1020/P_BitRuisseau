namespace BitRuisseau.Lib;

public static class DefaultFolder
{
    static readonly string Path_ = Path.Combine(AppContext.BaseDirectory, "Musique");
    static readonly string Marker = Path.Combine(AppContext.BaseDirectory, ".initpbitruisseau");

    public static bool TryGetPath(out string path, out string? error)
    {
        path = Path_;
        error = null;

        if (!File.Exists(Marker))
        {
            Directory.CreateDirectory(Path_);
            File.WriteAllText(Marker, "");
            return true;
        }

        if (!Directory.Exists(Path_))
        {
            error = $"Le dossier {Path_} n'existe plus ou n'est pas accessbile, vérifiez qu'il se trouve dans le même repertoire que l'exécutable puis relancez l'application.";
            return false;
        }

        return true;
    }
}