using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using Music.V1;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using BitRuisseau.Lib;
using Terminal.Gui.Input;

namespace BitRuisseau.Ui;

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

    private bool folderOk;
    private bool hasContents;
    private AudioPlayer player = new AudioPlayer();
    private List<AudioFile> audioFiles = new List<AudioFile>();
    private Label nowPlayingLabel = new Label();
    private string currentTitle = "";

    private Network? network;

    private ListView exploreList = new ListView();
    private ObservableCollection<string> exploreItems = new ObservableCollection<string>();
    private List<PeerInfo> peerList = new List<PeerInfo>();
    private List<Song> remoteSongs = new List<Song>();
    private PeerInfo? openedPeer;
    private string currentFolder = "";

    private PosixSignalRegistration? hangupSignal;
    private PosixSignalRegistration? terminateSignal;

    public MainPage()
    {
        Title = "BitRuisseau";
        BorderStyle = 0;

        lateralBar.X = 0;
        lateralBar.Y = 0;
        lateralBar.Width = BarWidth;
        lateralBar.Height = Dim.Fill(1);

        content.X = Pos.Right(lateralBar);
        content.Y = 0;
        content.Width = Dim.Fill();
        content.Height = Dim.Fill(1);

        folderLabel.X = 0;
        folderLabel.Y = Pos.Bottom(musicTable) + 1;
        folderLabel.Width = Dim.Fill();
        folderLabel.Height = Dim.Auto();
        folderLabel.TextFormatter.WordWrap = true;

        emptyLabel.X = 0;
        emptyLabel.Y = 0;
        emptyLabel.Width = Dim.Fill();
        emptyLabel.Height = Dim.Auto();
        emptyLabel.Text = "Aucune contenu, ajoutez des fichiers audio dans le dossier des musiques";

        Initialized += (sender, e) => LoadStartFolder();

        musicTable.Y = 0;
        musicTable.Height = Dim.Fill(5);
        nowPlayingLabel.X = 0;
        nowPlayingLabel.Y = Pos.AnchorEnd(1);
        nowPlayingLabel.Width = Dim.Fill();
        nowPlayingLabel.Text = "Aucune lecture";

        musicTable.Accepted += (sender, e) => PlaySelected();

        exploreView.X = 0;
        exploreView.Y = 0;
        exploreView.Width = Dim.Fill();
        exploreView.Height = 4;
        exploreList.X = 0;
        exploreList.Y = 4;
        exploreList.Width = Dim.Fill();
        exploreList.Height = Dim.Fill();
        exploreList.SetSource(exploreItems);
        exploreList.Accepted += (sender, e) => OpenSelected();
        exploreList.KeyDown += (sender, key) =>
        {
            if (key == Key.Esc)
            {
                GoBack();
                key.Handled = true;
            }
        };
        ShowExplore();

        hangupSignal = PosixSignalRegistration.Create(PosixSignal.SIGHUP, context => LeaveNetwork());
        terminateSignal = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => LeaveNetwork());
        content.Add(folderLabel, musicTable, emptyLabel, exploreView, exploreList, nowPlayingLabel);

        musicTable.KeyBindings.Remove(Key.P.WithCtrl);

        shortcutBar.Add(new Shortcut(Key.Tab, "Changer de zone", () => AdvanceFocus(NavigationDirection.Forward, TabBehavior.TabGroup)));
        shortcutBar.Add(new Shortcut(Key.CursorDown, "Naviguer", null));
        shortcutBar.Add(new Shortcut(Key.Q.WithCtrl, "Quitter", () => App?.RequestStop()));
        shortcutBar.Add(new Shortcut(Key.Enter, "Lire", null));
        shortcutBar.Add(new Shortcut(Key.P.WithCtrl, "Pause/Reprise", () => TogglePause()));
        shortcutBar.Add(new Shortcut(Key.X.WithCtrl, "Arrêter", () => StopPlayback()));
        shortcutBar.Add(new Shortcut(Key.O.WithCtrl, "Dossier", () => ChangeFolder()));
        shortcutBar.Add(new Shortcut(Key.K.WithCtrl, "Connexion", () => ToggleConnection()));

        Add(lateralBar, content, shortcutBar);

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

        folderLabel.Visible = CurrentTab == 0;
        musicTable.Visible = CurrentTab == 0 && hasContents;
        emptyLabel.Visible = CurrentTab == 0 && folderOk && !hasContents;
        exploreView.Visible = CurrentTab == 1;
        exploreList.Visible = CurrentTab == 1;
        nowPlayingLabel.Visible = CurrentTab == 0;
    }
    private void PlaySelected()
    {
        if (musicTable.Value is null) return;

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

    private void StopPlayback()
    {
        player.Stop();
        nowPlayingLabel.Text = "Aucune lecture";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            player.Dispose();
            LeaveNetwork();
            hangupSignal?.Dispose();
            terminateSignal?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void LeaveNetwork()
    {
        Network? old = network;
        network = null;
        openedPeer = null;
        old?.Dispose();
    }

    private async void ToggleConnection()
    {
        if (network is not null)
        {
            LeaveNetwork();
            ShowExplore();
            return;
        }

        exploreView.Text = "Connexion en cours...";
        Network newNetwork = new Network();
        newNetwork.GetMySongs = () => audioFiles;
        newNetwork.PeersChanged += () => App?.Invoke(() => ShowExplore());

        try
        {
            await newNetwork.ConnectAsync();
            network = newNetwork;
        }
        catch (Exception ex)
        {
            newNetwork.Dispose();
            App?.Invoke(() => exploreView.Text = $"Connexion impossible : {ex.Message}");
            return;
        }

        App?.Invoke(() => ShowExplore());
    }

    private void ShowExplore()
    {
        if (openedPeer is not null) return;

        exploreItems.Clear();
        if (network is null)
        {
            exploreView.Text = "Vous n'êtes pas connecté.\nAppuyez sur Ctrl+K pour vous connecter.";
            return;
        }

        peerList = network.GetOthers();
        foreach (PeerInfo peer in peerList)
        {
            string where = peer.IsThisComputer ? $"{peer.Ip} (cet ordinateur)" : peer.Ip;
            exploreItems.Add($"{peer.Name}  -  {where}  -  {peer.Id}");
        }
        if (peerList.Count > 0) exploreList.SelectedItem = 0;

        string others = peerList.Count == 0
            ? "Aucun autre pair trouvé pour le moment."
            : $"Autres pairs ({peerList.Count}) - Tab puis Entrée pour voir leur librairie :";
        exploreView.Text = $"Connecté (Ctrl+K pour se déconnecter)\nMon nom : {Network.MyName}\nMon peer ID : {network.MyPeerId}\n{others}";
    }

    private void OpenSelected()
    {
        int? index = exploreList.SelectedItem;
        if (index is null || network is null) return;

        if (openedPeer is null) OpenPeer(index.Value);
        else ImportSong(index.Value);
    }

    private async void OpenPeer(int index)
    {
        if (index < 0 || index >= peerList.Count) return;
        PeerInfo peer = peerList[index];

        exploreView.Text = "Demande de la librairie...";
        try
        {
            List<Song> songs = await network!.GetSongsAsync(peer.Id);
            App?.Invoke(() =>
            {
                openedPeer = peer;
                remoteSongs = songs;
                ShowRemoteSongs("");
            });
        }
        catch (Exception)
        {
            App?.Invoke(() => exploreView.Text = "Ce pair est injoignable ou n'a pas répondu");
        }
    }

    private void ShowRemoteSongs(string message)
    {
        exploreItems.Clear();
        foreach (Song song in remoteSongs)
        {
            bool alreadyHere = File.Exists(Path.Combine(currentFolder, Path.GetFileName(song.FileName)));
            exploreItems.Add($"{song.Title} - {song.Artist}" + (alreadyHere ? " [déjà dans ma médiathèque]" : ""));
        }
        if (remoteSongs.Count > 0) exploreList.SelectedItem = 0;

        string title = remoteSongs.Count == 0 ? "Ce pair n'a aucun son" : $"{remoteSongs.Count} son(s) chez {openedPeer!.Name}";
        exploreView.Text = $"{title}\nEntrée pour importer, Échap pour revenir\n{message}";
    }

    private async void ImportSong(int index)
    {
        if (index < 0 || index >= remoteSongs.Count || openedPeer is null) return;
        Song song = remoteSongs[index];
        PeerInfo peer = openedPeer;

        exploreView.Text = $"Import en cours : {song.Title}...";
        try
        {
            await network!.DownloadAsync(peer.Id, song, currentFolder);
            App?.Invoke(() =>
            {
                ShowFolder(currentFolder);
                ShowRemoteSongs($"Import terminé : {song.Title}");
            });
        }
        catch (Exception ex)
        {
            App?.Invoke(() =>
            {
                ShowRemoteSongs("");
                MessageBox.ErrorQuery(App!, "Import impossible", ex.Message, "OK");
            });
        }
    }

    private void GoBack()
    {
        if (openedPeer is null) return;
        openedPeer = null;
        ShowExplore();
    }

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

        string folder = AskFolder() ?? DefaultFolder.DefaultPath;
        Directory.CreateDirectory(folder);
        DefaultFolder.Save(folder);
        ShowFolder(folder);
    }

    private void ChangeFolder()
    {
        string? folder = AskFolder();
        if (folder is null) return;

        DefaultFolder.Save(folder);
        ShowFolder(folder);
    }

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

    private void ShowFolder(string path)
    {
        audioFiles = localLibrary.GetContents(path);
        hasContents = audioFiles.Count > 0;
        folderOk = true;
        currentFolder = path;
        folderLabel.Text = $"Dossier de musique : {path}";

        musicTable.ClearRows();
        foreach (AudioFile audio in audioFiles)
        {
            string year = audio.Year == 0 ? "Inconnu" : audio.Year.ToString();
            musicTable.AddRow(audio.Title, audio.Artist, year, audio.Duration, (int)audio.Size, File.GetCreationTime(audio.Path));
        }

        if (hasContents)
        {
            musicTable.SetSelection(0, 0, false, null);
        }

        ShowTab(CurrentTab);
    }
}
