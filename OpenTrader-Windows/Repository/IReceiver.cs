using OpenTrader.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace OpenTrader;

public interface IReceiver<T> where T : CloudObject
{
    void ObjectSaved(object sender, RepositoryEventArgs<T> args);
    void ObjectRemoved(object sender, RepositoryEventArgs<T> args);
}

