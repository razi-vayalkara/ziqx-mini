using System;
using System.Runtime.InteropServices;

// All scheduling runs on the widget dispatcher, including Windows event requests.
[System.Runtime.Versioning.SupportedOSPlatform("windows10.0.17763")]
sealed class Resync
{
    DateTime next = DateTime.MaxValue, requested = DateTime.MaxValue;
    DateTime lastReload, lastTick, nextNetworkCheck;
    bool synced, pending;
    public bool Manual { get; private set; }
    bool? internet;
    public bool Offline => internet == false || !adapterAvailable;
    bool adapterAvailable = System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
    DateTime? missingSince;
    public bool NeedsReading => !synced || pending || missingSince.HasValue;

    public bool WarningDue(DateTime now)
    {
        missingSince ??= now;
        return (now - missingSince.Value).TotalSeconds >= 60;
    }
    readonly dynamic network;

    public Resync()
    {
        // Network List Manager also sees internet loss while Wi-Fi stays connected.
        try {
            var type = Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"));
            network = Activator.CreateInstance(type);
        } catch (Exception e) when (e is COMException || e is UnauthorizedAccessException) { }
    }

    public bool CanRefresh(DateTime now) => !Offline && (!pending || now >= lastReload.AddSeconds(6));

    public void RequestNow(DateTime now)
    {
        if (!CanRefresh(now)) return;
        Manual = true;
        requested = now;
        lastReload = default;
    }

    public void Request(DateTime now)
    {
        if (synced && requested == DateTime.MaxValue) requested = now.AddSeconds(2);
    }

    public void ConnectionChanged(bool available, DateTime now)
    {
        adapterAvailable = available;
        nextNetworkCheck = default;
        if (available) Request(now);
    }

    public void Received(DateTime now, bool waiting = false)
    {
        if (!synced || pending) next = now.AddSeconds(waiting ? 15 : 60);
        else if (waiting && next > now.AddSeconds(15)) next = now.AddSeconds(15);
        synced = true;
        pending = false;
        missingSince = null;
    }

    public void Missing(DateTime now) {
        if (synced && !pending && next > now.AddSeconds(30)) next = now.AddSeconds(30);
    }

    public bool Due(DateTime now, bool hidden)
    {
        if (lastTick != default && (now < lastTick || now - lastTick > TimeSpan.FromSeconds(15)))
            Request(now);
        lastTick = now;
        if (network != null && now >= nextNetworkCheck) {
            nextNetworkCheck = now.AddSeconds(5);
            try {
                bool online = network.IsConnectedToInternet;
                if (Offline && online && synced) {
                    next = now;
                    lastReload = default;
                }
                internet = online;
            } catch (Exception e) when (e is COMException || e is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) {
                // Windows availability events and the interval remain active.
                nextNetworkCheck = DateTime.MaxValue;
                internet = null;
            }
        }
        if (Offline || (!Manual && (!hidden || !synced || (now < next && now < requested)))) return false;
        Manual = false;
        if (now >= lastReload && now < lastReload.AddSeconds(10)) {
            requested = pending ? lastReload.AddSeconds(10) : DateTime.MaxValue;
            return false;
        }
        requested = DateTime.MaxValue;
        lastReload = now;
        pending = true;
        next = now.AddSeconds(30); // Retry if the page never returns a valid reading.
        return true;
    }
}
