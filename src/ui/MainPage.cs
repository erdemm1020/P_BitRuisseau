using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using BitRuisseau.Lib;
using Terminal.Gui.Input;

namespace BitRuisseau.Ui;

// main page, a droite de la barre latérale
public class MainPage : Window
{
    private const int BarWidth = 24;

    private LateralBar lateralBar = new LateralBar();
    private FrameView content = new FrameView();

    private Label folderLabel = new Label();
    private LibraryTable musicTable = new LibraryTable();
    private Label exploreView = new Label();

    private LocalLibrary localLibrary = new LocalLibrary();

    private StatusBar shortcutBar = new StatusBar();

    public int CurrentTab { get; private set; }

    private Label emptyLabel = new Label();

    // état de l'affichage, utilisé par ShowTab
    private bool folderOk;
    private bool hasContents;
    private AudioPlayer player = new AudioPlayer();
    private List<AudioFile> audioFiles = new List<AudioFile>();
    private Label nowPlayingLabel = new Label();
    private string currentTitle = "";


    public MainPage()
    {
        Title = "BitRuisseau";
        BorderStyle = 0;

        // config de barre latérale et du contenu
        lateralBar.X = 0;
        lateralBar.Y = 0;
        lateralBar.Width = BarWidth;
        lateralBar.Height = Dim.Fill(1);

        content.X = Pos.Right(lateralBar);
        content.Y = 0;
        content.Width = Dim.Fill();
        content.Height = Dim.Fill(1);

        // dans le constructeur
        folderLabel.X = 0;
        folderLabel.Y = Pos.Bottom(musicTable) + 1;
        folderLabel.Width = Dim.Fill();
        folderLabel.Height = Dim.Auto();
        folderLabel.TextFormatter.WordWrap = true;

        // message affiché à la place du tableau quand il n'y a aucun mp3
        emptyLabel.X = 0;
        emptyLabel.Y = 0;
        emptyLabel.Width = Dim.Fill();
        emptyLabel.Height = Dim.Auto();
        emptyLabel.Text = "Aucune contenu, ajoutez des fichiers audio dans le dossier des musiques";

        Initialized += (sender, e) => LoadStartFolder();

        // le tableau est sous le texte et remplit le reste
        musicTable.Y = 0;
        musicTable.Height = Dim.Fill(5);
        nowPlayingLabel.X = 0;
        nowPlayingLabel.Y = Pos.AnchorEnd(1);
        nowPlayingLabel.Width = Dim.Fill();
        nowPlayingLabel.Text = "Aucune lecture";

        musicTable.Accepted += (sender, e) => PlaySelected();
        //musicTable.AddRow("Titre 1", "Artiste A", "2020", TimeSpan.FromMinutes(3).Add(TimeSpan.FromSeconds(45)), 1024, DateTime.Now);

        exploreView.Text = "contenu explorateur";
        content.Add(folderLabel, musicTable, emptyLabel, exploreView, nowPlayingLabel);

        musicTable.KeyBindings.Remove(Key.P.WithCtrl);

        shortcutBar.Add(new Shortcut(Key.Tab, "Changer de zone", () => AdvanceFocus(NavigationDirection.Forward, TabBehavior.TabGroup)));
        shortcutBar.Add(new Shortcut(Key.CursorDown, "Naviguer", null));
        shortcutBar.Add(new Shortcut(Key.Q.WithCtrl, "Quitter", () => App?.RequestStop()));
        shortcutBar.Add(new Shortcut(Key.Enter, "Lire", null));
        shortcutBar.Add(new Shortcut(Key.P.WithCtrl, "Pause/Reprise", () => TogglePause()));
        shortcutBar.Add(new Shortcut(Key.X.WithCtrl, "Arrêter", () => StopPlayback()));
        shortcutBar.Add(new Shortcut(Key.O.WithCtrl, "Dossier", () => ChangeFolder()));

        Add(lateralBar, content, shortcutBar);

        // affiche l'onglet select quand on change de page dans la barre
        lateralBar.Menu.ValueChanged += (sender, e) => ShowTab(lateralBar.Menu.SelectedItem);

        ShowTab(0);
    }

    // affiche l'onglet demandée
    private void ShowTab(int? tab)
    {
        if (tab == 1)
        {
            CurrentTab = 1;
            content.Title = "Explorer";
        }
        else
        {
            CurrentTab = 0;
            content.Title = "Ma médiathèque";
        }

        // definition de la visibilité des deux affichages
        folderLabel.Visible = CurrentTab == 0;
        musicTable.Visible = CurrentTab == 0 && hasContents;
        emptyLabel.Visible = CurrentTab == 0 && folderOk && !hasContents;
        exploreView.Visible = CurrentTab == 1;
        nowPlayingLabel.Visible = CurrentTab == 0;
    }
    // lance le morceau de la ligne sélectionnée, ou affiche l'erreur si la lecture échoue
    private void PlaySelected()
    {
        // rien de sélectionné dans le tableau
        if (musicTable.Value is null) return;

        // la ligne du tableau correspond à l'index dans audioFiles
        int row = musicTable.Value.SelectedCell.Y;
        if (row < 0 || row >= audioFiles.Count) return;

        AudioFile audio = audioFiles[row];

        if (player.TryPlay(audio.Path, out string? playError))
        {
            currentTitle = $"{audio.Title} - {audio.Artist}";
            nowPlayingLabel.Text = $"En lecture : {currentTitle}";
        }
        else
        {
            MessageBox.ErrorQuery(App!, "Lecture impossible", playError ?? "Erreur inconnue", "OK");
        }
    }

    // met en pause si ça joue, reprend si c'est en pause (sinon ne fait rien)
    private void TogglePause()
    {
        if (player.IsPlaying)
        {
            player.Pause();
            nowPlayingLabel.Text = $"En pause : {currentTitle}";
        }
        else if (player.IsPaused)
        {
            player.Resume();
            nowPlayingLabel.Text = $"En lecture : {currentTitle}";
        }
    }

    // arrête la lecture et remet le texte par défaut
    private void StopPlayback()
    {
        player.Stop();
        nowPlayingLabel.Text = "Aucune lecture";
    }

    // libère le lecteur audio quand la fenêtre est détruite
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            player.Dispose();
        }
        base.Dispose(disposing);
    }

    // au démarrage : reprend le dossier enregistré, sinon demande d'en choisir un
    private void LoadStartFolder()
    {
        string saved = DefaultFolder.Load();

        if (Directory.Exists(saved))
        {
            ShowFolder(saved);
            return;
        }

        if (saved != "")
        {
            MessageBox.ErrorQuery(App!, "Dossier introuvable", saved, "OK");
        }

        // si la fenêtre est fermée sans choix, on prend le dossier Musique
        string folder = AskFolder() ?? DefaultFolder.DefaultPath;
        Directory.CreateDirectory(folder);
        DefaultFolder.Save(folder);
        ShowFolder(folder);
    }

    // Ctrl+O : change de dossier, ne fait rien si on annule
    private void ChangeFolder()
    {
        string? folder = AskFolder();
        if (folder is null) return;

        DefaultFolder.Save(folder);
        ShowFolder(folder);
    }

    // ouvre la fenêtre de choix, retourne null si on la ferme
    private string? AskFolder()
    {
        using OpenDialog dialog = new OpenDialog
        {
            Title = "Choisir le dossier de musique",
            OpenMode = OpenMode.Directory
        };
        App!.Run(dialog);

        return dialog.Canceled ? null : dialog.Path;
    }

    // remplit le tableau avec les mp3 du dossier
    private void ShowFolder(string path)
    {
        audioFiles = localLibrary.GetContents(path);
        hasContents = audioFiles.Count > 0;
        folderOk = true;
        folderLabel.Text = $"Dossier de musique : {path}";

        musicTable.ClearRows();
        foreach (AudioFile audio in audioFiles)
        {
            string year = audio.Year == 0 ? "Inconnu" : audio.Year.ToString();
            musicTable.AddRow(audio.Title, audio.Artist, year, audio.Duration, (int)audio.Size, File.GetCreationTime(audio.Path));
        }

        // sélectionne la première ligne pour pouvoir lancer avec Entrée
        if (hasContents)
        {
            musicTable.SetSelection(0, 0, false, null);
        }

        ShowTab(CurrentTab);
    }
}
