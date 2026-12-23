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

    private PeerTable peerTable = new PeerTable();
    private RemoteSongTable remoteTable = new RemoteSongTable();
    private Button refreshButton = new Button();
    private string[] exploreLines = new string[4];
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
        exploreView.Width = Dim.Fill(16);
        exploreView.Height = 4;
        refreshButton.Text = "Actualiser";
        refreshButton.X = Pos.AnchorEnd();
        refreshButton.Y = 0;
        refreshButton.Accepted += (sender, e) => RefreshExplore();
        peerTable.Accepted += (sender, e) => OpenPeer();
        remoteTable.Accepted += (sender, e) => ImportSong();
        remoteTable.KeyDown += (sender, key) =>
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
        content.Add(folderLabel, musicTable, emptyLabel, exploreView, peerTable, remoteTable, refreshButton, nowPlayingLabel);

        musicTable.KeyBindings.Remove(Key.P.WithCtrl);

        shortcutBar.Add(new Shortcut(Key.Tab, "Changer de zone", () => AdvanceFocus(NavigationDirection.Forward, TabBehavior.TabGroup)));
        shortcutBar.Add(new Shortcut(Key.CursorDown, "Naviguer", null));
        shortcutBar.Add(new Shortcut(Key.Q.WithCtrl, "Quitter", () => App?.RequestStop()));
        shortcutBar.Add(new Shortcut(Key.Enter, "Lire", null));
        shortcutBar.Add(new Shortcut(Key.P.WithCtrl, "Pause/Reprise", () => TogglePause()));
        shortcutBar.Add(new Shortcut(Key.X.WithCtrl, "Arrêter", () => StopPlayback()));
        shortcutBar.Add(new Shortcut(Key.O.WithCtrl, "Dossier", () => ChangeFolder()));
        shortcutBar.Add(new Shortcut(Key.K.WithCtrl, "Connexion", () => ToggleConnection()));
        shortcutBar.Add(new Shortcut(Key.R.WithCtrl, "Actualiser", () => RefreshExplore()));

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
        UpdateExploreVisibility();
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
            ShowExplore("");
            return;
        }

        SetExploreHeader("Connexion en cours...", "", "", "");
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
            App?.Invoke(() => ShowExplore($"Connexion impossible : {ex.Message}"));
            return;
        }

        App?.Invoke(() => ShowExplore(""));
    }

    private void SetExploreHeader(string line1, string line2, string line3, string message)
    {
        exploreLines[0] = line1;
        exploreLines[1] = line2;
        exploreLines[2] = line3;
        exploreLines[3] = message;
        exploreView.Text = string.Join("\n", exploreLines);
    }

    private void SetExploreMessage(string message)
    {
        exploreLines[3] = message;
        exploreView.Text = string.Join("\n", exploreLines);
    }

    private void UpdateExploreVisibility()
    {
        exploreView.Visible = CurrentTab == 1;
        peerTable.Visible = CurrentTab == 1 && openedPeer is null && peerList.Count > 0;
        remoteTable.Visible = CurrentTab == 1 && openedPeer is not null;
        refreshButton.Visible = CurrentTab == 1 && network is not null && openedPeer is null;
    }

    private void ShowExplore(string? message = null)
    {
        if (openedPeer is not null) return;
        message ??= exploreLines[3] ?? "";

        int row = peerTable.SelectedRow;
        string? selectedId = row < peerList.Count ? peerList[row].Id : null;

        peerTable.ClearRows();
        if (network is null)
        {
            peerList = new List<PeerInfo>();
            SetExploreHeader("○ Non connecté", "Appuyez sur Ctrl+K pour vous connecter et voir les médiathèques des autres.", "", message);
            UpdateExploreVisibility();
            return;
        }

        peerList = network.GetOthers();
        foreach (PeerInfo peer in peerList)
        {
            peerTable.AddRow(peer);
        }
        UpdateExploreVisibility();
        if (peerList.Count > 0)
        {
            int keep = peerList.FindIndex(p => p.Id == selectedId);
            peerTable.SelectRow(keep >= 0 ? keep : 0);
        }

        string others = peerList.Count == 0
            ? "Aucune médiathèque trouvée pour le moment, les pairs apparaissent automatiquement."
            : $"{peerList.Count} médiathèque(s) détectée(s)  ·  Tab puis Entrée : consulter";
        SetExploreHeader(
            $"● Connecté en tant que {Network.MyName}  ·  Ctrl+K : se déconnecter",
            $"Peer ID : {network.MyPeerId}  ·  {network.Transport}",
            others,
            message);
        UpdateExploreVisibility();
    }

    private async void RefreshExplore()
    {
        if (network is null || openedPeer is not null) return;

        SetExploreMessage("Actualisation...");
        await network.RefreshAsync();
        App?.Invoke(() => ShowExplore("Liste actualisée"));
    }

    private async void OpenPeer()
    {
        int row = peerTable.SelectedRow;
        if (row < 0 || row >= peerList.Count || network is null) return;
        PeerInfo peer = peerList[row];

        SetExploreMessage($"Chargement de la médiathèque de {peer.Name}...");
        try
        {
            List<Song> songs = await network.GetSongsAsync(peer.Id);
            App?.Invoke(() =>
            {
                openedPeer = peer;
                remoteSongs = songs;
                ShowRemoteSongs("");
                remoteTable.SetFocus();
            });
        }
        catch (Exception)
        {
            App?.Invoke(() => SetExploreMessage($"La médiathèque de {peer.Name} est injoignable."));
        }
    }

    private void ShowRemoteSongs(string message, int selectRow = 0)
    {
        remoteTable.ClearRows();
        foreach (Song song in remoteSongs)
        {
            bool alreadyHere = File.Exists(Path.Combine(currentFolder, Path.GetFileName(song.FileName)));
            remoteTable.AddRow(song, alreadyHere);
        }
        UpdateExploreVisibility();
        if (remoteSongs.Count > 0) remoteTable.SelectRow(selectRow);

        string count = remoteSongs.Count == 0
            ? "Cette médiathèque ne partage aucun titre."
            : $"{remoteSongs.Count} titre(s) partagé(s)  ·  Entrée : ajouter à ma médiathèque";
        SetExploreHeader(
            "← Échap : retour à l'Explorer",
            $"Médiathèque de {openedPeer!.Name}  ·  {openedPeer.Ip}  ·  en ligne",
            count,
            message);
        UpdateExploreVisibility();
    }

    private async void ImportSong()
    {
        int row = remoteTable.SelectedRow;
        if (row < 0 || row >= remoteSongs.Count || openedPeer is null || network is null) return;
        Song song = remoteSongs[row];
        PeerInfo peer = openedPeer;
        int selectRow = row;

        SetExploreMessage($"Import en cours : {song.Title}...");
        try
        {
            await network.DownloadAsync(peer.Id, song, currentFolder);
            App?.Invoke(() =>
            {
                ShowFolder(currentFolder);
                ShowRemoteSongs($"Import terminé : {song.Title}", selectRow);
            });
        }
        catch (Exception ex)
        {
            App?.Invoke(() =>
            {
                ShowRemoteSongs("", selectRow);
                MessageBox.ErrorQuery(App!, "Import impossible", ex.Message, "OK");
            });
        }
    }

    private void GoBack()
    {
        if (openedPeer is null) return;
        openedPeer = null;
        ShowExplore("");
        peerTable.SetFocus();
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
