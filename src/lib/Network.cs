using Microsoft.Extensions.DependencyInjection;
using Multiformats.Address;
using Nethermind.Libp2p;
using Nethermind.Libp2p.Core;
using Nethermind.Libp2p.Core.Discovery;
using Nethermind.Libp2p.Protocols;

namespace BitRuisseau.Lib;

public class Network : IDisposable
{
    private ServiceProvider? provider;
    private ILocalPeer? localPeer;
    private readonly CancellationTokenSource stop = new CancellationTokenSource();
    private bool disposed;

    private readonly Dictionary<string, Multiaddress[]> others = new Dictionary<string, Multiaddress[]>();

    public string MyPeerId { get; private set; } = "";

    public event Action? PeersChanged;

    public async Task ConnectAsync()
    {
        provider = new ServiceCollection().AddLibp2p(builder => builder).BuildServiceProvider();
        localPeer = provider.GetRequiredService<IPeerFactory>().Create();
        await localPeer.StartListenAsync([Multiaddress.Decode("/ip4/0.0.0.0/tcp/0")]);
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
        };

        MDnsDiscoveryProtocol mdns = provider.GetRequiredService<MDnsDiscoveryProtocol>();
        _ = mdns.StartDiscoveryAsync(localPeer.ListenAddresses.ToList(), stop.Token);

        _ = Task.Run(CheckOthersLoop);
    }

    public List<string> GetOthers()
    {
        lock (others) { return others.Keys.ToList(); }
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
                }
                catch (Exception)
                {
                    lock (others) { others.Remove(peer.Key); }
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
