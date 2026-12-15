using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenTrader.Data;

public class DataFiles : List<DataFile>, IReceiver<DataFile>
{
    public DataFiles()
    {
        DataFile.Register(this);
    }

    public DataFiles(DataSet? dataset)
    {
        DataSet = dataset;
        DataFile.Register(this);
    }

    public DataSet? DataSet { get; set; } = null;

    new public void Add(DataFile item)
    {
        item.datafiles = this;
        base.Add(item);
    }

    // Call this when the owning data set is removed
    public void Release() => DataFile.Deregister(this);

    public void ObjectSaved(object sender, RepositoryEventArgs<DataFile> args)
    {
        var saved = args.Changed;
        if (DataSet == null || saved.DatasetGuid != DataSet.Guid)
            return;

        System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
        {
            var existing = this.FirstOrDefault(d => d.Guid == saved.Guid);
            if (existing == null)
            {
                saved.Initialise();
                Add(saved);
            }
            else if (!ReferenceEquals(existing, saved))
                existing.CopyFrom(saved);
        });
    }

    public void ObjectRemoved(object sender, RepositoryEventArgs<DataFile> args)
    {
        var guid = args.Changed.Guid;
        System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
            RemoveAll(d => d.Guid == guid));
    }
}