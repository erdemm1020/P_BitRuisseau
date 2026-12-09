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

        folderOk = DefaultFolder.TryGetPath(out string path, out string? error);

        if (folderOk)
        {
            folderLabel.Text = $"contenus audio - Dossier de musics : {path}";

            List<AudioFile> contents = localLibrary.GetContents(path);
            hasContents = contents.Count > 0;

            foreach (AudioFile audio in contents)
            {
                string year = audio.Year == 0 ? "Inconnu" : audio.Year.ToString();
                musicTable.AddRow(audio.Title, audio.Artist, year, audio.Duration, (int)audio.Size, File.GetCreationTime(audio.Path));
            }
        }
        else
        {
            folderLabel.Text = $"Erreur : {error}";
        }

        // le tableau est sous le texte et remplit le reste
        musicTable.Y = 0;
        musicTable.Height = Dim.Fill(4);
        //musicTable.AddRow("Titre 1", "Artiste A", "2020", TimeSpan.FromMinutes(3).Add(TimeSpan.FromSeconds(45)), 1024, DateTime.Now);

        exploreView.Text = "contenu explorateur";
        content.Add(folderLabel, musicTable, emptyLabel, exploreView);

        shortcutBar.Add(new Shortcut(Key.Tab, "Changer de zone", () => AdvanceFocus(NavigationDirection.Forward, TabBehavior.TabGroup)));
        shortcutBar.Add(new Shortcut(Key.CursorDown, "Naviguer", null));
        shortcutBar.Add(new Shortcut(Key.Q.WithCtrl, "Quitter", () => App?.RequestStop()));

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
    }
}