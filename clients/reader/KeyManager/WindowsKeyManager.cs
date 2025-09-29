using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace reader.KeyManager
{
    public class WindowsKeyManager : IKeyManager
    {
        [SupportedOSPlatform("windows")]
        public ECDsa GetOrCreateKey(string name)
        {
            // If the key exists, simply return it
            if (CngKey.Exists(name)) { return GetKey(name); }
            var creation = new CngKeyCreationParameters 
            {
                Provider = CngProvider.MicrosoftSoftwareKeyStorageProvider,
                ExportPolicy = CngExportPolicies.None, // Don't allow key export
                KeyCreationOptions = CngKeyCreationOptions.OverwriteExistingKey
            };

            using var key = CngKey.Create(CngAlgorithm.ECDsaP256, name, creation);
            return new ECDsaCng(key);

        }

        [SupportedOSPlatform("windows")]
        public ECDsa GetKey(string name)
        {
            return new ECDsaCng(CngKey.Open(name));
        }
    }
}
