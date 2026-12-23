using System.Net.NetworkInformation;
using System.Net.Quic;
using Google.Protobuf;
using Microsoft.Extensions.DependencyInjection;
using Multiformats.Address;
using Music.V1;
using Nethermind.Libp2p;
using Nethermind.Libp2p.Core;
using Nethermind.Libp2p.Core.Dto;
using Nethermind.Libp2p.Core.Discovery;
using Nethermind.Libp2p.Protocols;

namespace BitRuisseau.Lib;

public record PeerInfo(string Id, string Name, int Count, string Ip, bool IsThisComputer);

public class Network : IDisposable
{
    const string ProtocolId = "/bitruisseau/1.0.0";
    public const string MyName = "Erdem";
    const int ChunkSize = 256 * 1024;
    static readonly string KeyFile = Path.Combine(AppContext.BaseDirectory, ".peerkey");

    private ServiceProvider? provider;
    private ILocalPeer? localPeer;
    private readonly CancellationTokenSource stop = new CancellationTokenSource();
    private bool disposed;

    private readonly Dictionary<string, Multiaddress[]> others = new Dictionary<string, Multiaddress[]>();
    private readonly Dictionary<string, string> names = new Dictionary<string, string>();
    private readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    private readonly HashSet<string> loadingNames = new HashSet<string>();

    public Func<List<AudioFile>> GetMySongs = () => new List<AudioFile>();

    public string MyPeerId { get; private set; } = "";

    public string Transport { get; private set; } = "";

    public event Action? PeersChanged;

    public async Task ConnectAsync()
    {
        bool useQuic = QuicConnection.IsSupported;
        Transport = useQuic ? "QUIC (UDP)" : "TCP";

        provider = new ServiceCollection()
            .AddLibp2p(builder =>
            {
                if (useQuic) builder = builder.WithQuic();
                return builder.AddRequestResponseProtocol<Request, Response>(
                    ProtocolId, HandleRequest, maxMessageSize: 1024 * 1024);
            })
            .BuildServiceProvider();

        localPeer = provider.GetRequiredService<IPeerFactory>().Create(LoadOrCreateIdentity());
        string listenAddress = useQuic ? "/ip4/0.0.0.0/udp/0/quic-v1" : "/ip4/0.0.0.0/tcp/0";
        await localPeer.StartListenAsync([Multiaddress.Decode(listenAddress)]);
        MyPeerId = localPeer.Identity.PeerId.ToString();

        IPeerStore store = provider.GetRequiredService<IPeerStore>();
        store.OnNewPeer += addresses =>
        {
            string? id = addresses[0].GetPeerId()?.ToString();
            if (id is null || id == MyPeerId) return;

            lock (others)
            {
                bool isNew = !others.ContainsKey(id);
                others[id] = addresses;
                if (!isNew) return;
            }
            PeersChanged?.Invoke();
            _ = LoadNameAsync(id);
        };

        MDnsDiscoveryProtocol mdns = provider.GetRequiredService<MDnsDiscoveryProtocol>();
        _ = mdns.StartDiscoveryAsync(localPeer.ListenAddresses.ToList(), stop.Token);

        _ = Task.Run(CheckOthersLoop);
    }

    private static Identity LoadOrCreateIdentity()
    {
        if (File.Exists(KeyFile))
        {
            try
            {
                return new Identity(PrivateKey.Parser.ParseFrom(File.ReadAllBytes(KeyFile)));
            }
            catch (Exception)
            {
            }
        }

        Identity identity = new Identity();
        File.WriteAllBytes(KeyFile, identity.PrivateKey!.ToByteArray());
        return identity;
    }

    public List<PeerInfo> GetOthers()
    {
        List<string> myIps = NetworkInterface.GetAllNetworkInterfaces()
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address.ToString())
            .ToList();

        lock (others)
        {
            return others
                .Where(p => names.GetValueOrDefault(p.Key, "") != "")
                .Select(p => MakePeerInfo(p.Key, names[p.Key], counts.GetValueOrDefault(p.Key), p.Value, myIps))
                .ToList();
        }
    }

    private static PeerInfo MakePeerInfo(string id, string name, int count, Multiaddress[] addresses, List<string> myIps)
    {
        List<string> ips = addresses
            .Select(a => a.ToString().Split('/'))
            .Where(parts => parts.Length > 2 && parts[1] == "ip4" && parts[2] != "127.0.0.1")
            .Select(parts => parts[2])
            .Distinct()
            .ToList();

        string ip = ips.FirstOrDefault() ?? "IP inconnue";
        bool isThisComputer = ips.Any(i => myIps.Contains(i));
        return new PeerInfo(id, name, count, ip, isThisComputer);
    }

    private Task<Response> HandleRequest(Request request, ISessionContext context)
    {
        List<AudioFile> mine = GetMySongs();

        if (request.BodyCase == Request.BodyOneofCase.SearchRequest)
        {
            SearchResponse found = new SearchResponse { Name = MyName };
            string query = request.SearchRequest.Query;
            foreach (AudioFile audio in mine)
            {
                if (audio.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || audio.Artist.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    found.Songs.Add(ToSong(audio));
                }
            }
            return Task.FromResult(new Response { SearchResponse = found });
        }

        if (request.BodyCase == Request.BodyOneofCase.MusicRequest)
        {
            MusicResponse part = new MusicResponse { FileName = "", IsLast = true };
            AudioFile? wanted = mine.FirstOrDefault(a => Hash(a.Path) == request.MusicRequest.Song.Hash);
            if (wanted is not null)
            {
                using FileStream file = File.OpenRead(wanted.Path);
                file.Seek((long)request.MusicRequest.ChunkIndex * ChunkSize, SeekOrigin.Begin);
                byte[] buffer = new byte[ChunkSize];
                int read = file.Read(buffer, 0, ChunkSize);

                part.FileName = Path.GetFileName(wanted.Path);
                part.Data = ByteString.CopyFrom(buffer, 0, read);
                part.IsLast = file.Position >= file.Length;
            }
            return Task.FromResult(new Response { MusicResponse = part });
        }

        return Task.FromResult(new Response());
    }

    public async Task<List<Song>> GetSongsAsync(string peerId)
    {
        Request request = new Request { SearchRequest = new SearchRequest { Query = "" } };
        Response answer = await AskAsync(peerId, request);
        if (answer.BodyCase != Response.BodyOneofCase.SearchResponse)
        {
            throw new IOException("Réponse inattendue de ce pair.");
        }
        return answer.SearchResponse.Songs.ToList();
    }

    public async Task DownloadAsync(string peerId, Song song, string folder)
    {
        string fileName = Path.GetFileName(song.FileName);
        if (fileName == "")
        {
            throw new IOException("Ce son n'a pas de nom de fichier.");
        }

        string finalPath = Path.Combine(folder, fileName);
        if (File.Exists(finalPath))
        {
            throw new IOException("Ce son est déjà dans ma médiathèque.");
        }

        string tempPath = finalPath + ".part";
        try
        {
            using (FileStream file = File.Create(tempPath))
            {
                uint index = 0;
                bool isLast = false;
                while (!isLast)
                {
                    Request request = new Request { MusicRequest = new MusicRequest { Song = song, ChunkIndex = index } };
                    Response answer = await AskAsync(peerId, request);
                    MusicResponse? part = answer.MusicResponse;
                    if (part is null || part.FileName == "")
                    {
                        throw new IOException("Le pair n'a pas envoyé le fichier.");
                    }

                    part.Data.WriteTo(file);
                    isLast = part.IsLast;
                    index++;
                }
            }

            if (Hash(tempPath) != song.Hash)
            {
                throw new IOException("Le fichier reçu est corrompu.");
            }
            File.Move(tempPath, finalPath);
        }
        catch
        {
            File.Delete(tempPath);
            throw;
        }
    }

    private async Task<Response> AskAsync(string peerId, Request request)
    {
        Multiaddress[] target;
        lock (others) { target = others[peerId]; }

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        ISession session = await localPeer!.DialAsync(target, timeout.Token);
        return await session.DialAsync<RequestResponseProtocol<Request, Response>, Request, Response>(request, timeout.Token);
    }

    public async Task RefreshAsync()
    {
        List<string> ids;
        lock (others) { ids = others.Keys.ToList(); }
        await Task.WhenAll(ids.Select(LoadNameAsync));
    }

    private async Task LoadNameAsync(string peerId)
    {
        lock (others)
        {
            if (!loadingNames.Add(peerId)) return;
        }

        try
        {
            Request request = new Request { SearchRequest = new SearchRequest { Query = "" } };
            Response answer = await AskAsync(peerId, request);
            if (answer.BodyCase != Response.BodyOneofCase.SearchResponse) return;

            lock (others)
            {
                if (!others.ContainsKey(peerId)) return;
                names[peerId] = answer.SearchResponse.Name;
                counts[peerId] = answer.SearchResponse.Songs.Count;
            }
            PeersChanged?.Invoke();
        }
        catch (Exception)
        {
        }
        finally
        {
            lock (others) { loadingNames.Remove(peerId); }
        }
    }

    private static Song ToSong(AudioFile audio)
    {
        return new Song
        {
            Hash = Hash(audio.Path),
            Title = audio.Title,
            Artist = audio.Artist,
            LengthSecs = (ulong)audio.Duration.TotalSeconds,
            FileName = Path.GetFileName(audio.Path),
            SizeBytes = (ulong)audio.Size
        };
    }

    private static string Hash(string path)
    {
        using FileStream file = File.OpenRead(path);
        using Blake3.Hasher hasher = Blake3.Hasher.New();

        byte[] buffer = new byte[81920];
        int read;
        while ((read = file.Read(buffer, 0, buffer.Length)) > 0)
        {
            hasher.Update(buffer.AsSpan(0, read));
        }
        return hasher.Finalize().ToString();
    }

    private async Task CheckOthersLoop()
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(2000, stop.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            Dictionary<string, Multiaddress[]> copy;
            lock (others) { copy = new Dictionary<string, Multiaddress[]>(others); }

            bool changed = false;
            foreach (KeyValuePair<string, Multiaddress[]> peer in copy)
            {
                try
                {
                    using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(2));
                    await localPeer!.DialAsync(peer.Value, timeout.Token);
                    bool knowsName;
                    lock (others) { knowsName = names.ContainsKey(peer.Key); }
                    if (!knowsName) _ = LoadNameAsync(peer.Key);
                }
                catch (Exception)
                {
                    lock (others)
                    {
                        others.Remove(peer.Key);
                        names.Remove(peer.Key);
                        counts.Remove(peer.Key);
                    }
                    changed = true;
                }
            }

            if (changed && !stop.IsCancellationRequested) PeersChanged?.Invoke();
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        stop.Cancel();
        localPeer?.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(2));
        provider?.Dispose();
    }
}
