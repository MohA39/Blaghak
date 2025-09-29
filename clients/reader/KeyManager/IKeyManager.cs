using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace reader.KeyManager
{
    public interface IKeyManager
    {

        ECDsa GetOrCreateKey(string name);
        ECDsa GetKey(string name);
    }
}
