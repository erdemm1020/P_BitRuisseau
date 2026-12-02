using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using BitRuisseau.Lib;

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

    public int CurrentTab { get; private set; }

    public MainPage()
    {
        Title = "BitRuisseau";

        BorderStyle = 0;

        // config de barre latérale et du contenu
        lateralBar.X = 0;
        lateralBar.Y = 0;
        lateralBar.Width = BarWidth;
        lateralBar.Height = Dim.Fill();

        content.X = Pos.Right(lateralBar);
        content.Y = 0;
        content.Width = Dim.Fill();
        content.Height = Dim.Fill();

        // dans le constructeur
        folderLabel.X = 0;
        folderLabel.Y = Pos.Bottom(musicTable) + 1;
        folderLabel.Width = Dim.Fill();
        folderLabel.Height = Dim.Auto();
        folderLabel.TextFormatter.WordWrap = true;

        if (DefaultFolder.TryGetPath(out string path, out string? error))
        {
            folderLabel.Text = $"contenus audio - Dossier de musics : {path}";
        }
        else
        {
            folderLabel.Text = $"Erreur : {error}";
        }

        // le tableau est sous le texte et remplit le reste
        musicTable.Y = 0;
        musicTable.Height = Dim.Fill(4);
        musicTable.AddRow("Titre 1", "Artiste A", "2020", TimeSpan.FromMinutes(3).Add(TimeSpan.FromSeconds(45)), 1024, DateTime.Now);

        exploreView.Text = "contenu explorateur";
        content.Add(folderLabel, musicTable, exploreView);

        Add(lateralBar, content);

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
        musicTable.Visible = CurrentTab == 0;
        exploreView.Visible = CurrentTab == 1;
    }
}