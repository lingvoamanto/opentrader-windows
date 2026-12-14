using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenTrader;

public class RepositoryEventArgs<T> where T : Data.CloudObject
{
    public T Changed { get; set; }
    public bool Syncing { get; set; } = false;
}

