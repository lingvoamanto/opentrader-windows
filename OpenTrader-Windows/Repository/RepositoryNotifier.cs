using OpenTrader.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenTrader;

public class RepositoryNotifier<T> where T : CloudObject

{
    public static readonly RepositoryNotifier<T> Instance = new();

    readonly List<IReceiver<T>> receivers = new();

    private RepositoryNotifier()
    {

    }


    public void Register(IReceiver<T> receiver)
    {
        if (!receivers.Contains(receiver)) { receivers.Add(receiver); }
    }

    public void Deregister(IReceiver<T> receiver)
    {
        if (receivers.Contains(receiver)) { receivers.Remove(receiver); }
    }

    public void NotifySave(object sender, T changed, bool syncing=false)
    {
        RepositoryEventArgs<T> args = new() { Changed = changed, Syncing = syncing };

        foreach (var receiver in receivers)
        {
            if (!ReferenceEquals(sender, receiver))
            {
                receiver.ObjectSaved(sender, args);
            }
        }
    }

    public void NotifyRemove(object sender, T changed, bool syncing=false)
    {
        RepositoryEventArgs<T> args = new() { Changed = changed, Syncing=syncing };

        foreach (var receiver in receivers)
        {
            if (!ReferenceEquals(sender, receiver))
            {
                receiver.ObjectRemoved(sender, args);
            }
        }
    }
}
