using OpenTrader;
using OpenTrader.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenTrader;

public class CloudSaver<T> : IReceiver<T> where T : CloudObject
{
    public static readonly CloudSaver<T> Instance = new();

    private CloudSaver() { }

    public void ObjectSaved(object sender, RepositoryEventArgs<T> args)
    {
        if (args.Syncing) return;

        var changed = args.Changed;
        string json = changed.Serialise();
        Transaction.Add("update", changed.GetTableName(), changed.Id, changed.Guid, json);
    }

    public void ObjectRemoved(object sender, RepositoryEventArgs<T> args)
    {
        if (args.Syncing) return;

        var changed = args.Changed;
        string json = changed.Serialise();
        Transaction.Add("delete", changed.GetTableName(), changed.Id, changed.Guid,json);
    }
}
