using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace BitRuisseau.Ui;

public class MainPage : Window
{
    private const int BarWidth = 24;

    private LateralBar lateralBar = new LateralBar();
    private FrameView content = new FrameView();

    private Label libraryView = new Label();
    private Label exploreView = new Label();

    public int CurrentTab { get; private set; }

    public MainPage()
    {
        Title = "BitRuisseau";

        BorderStyle = 0;

        lateralBar.X = 0;
        lateralBar.Y = 0;
        lateralBar.Width = BarWidth;
        lateralBar.Height = Dim.Fill();

        content.X = Pos.Right(lateralBar);
        content.Y = 0;
        content.Width = Dim.Fill();
        content.Height = Dim.Fill();

        libraryView.Text = "contenus audio";
        exploreView.Text = "contenu explorateur";
        content.Add(libraryView, exploreView);

        Add(lateralBar, content);

        lateralBar.Menu.ValueChanged += (sender, e) => ShowTab(lateralBar.Menu.SelectedItem);

        ShowTab(0);
    }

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

        libraryView.Visible = CurrentTab == 0;
        exploreView.Visible = CurrentTab == 1;
    }
}