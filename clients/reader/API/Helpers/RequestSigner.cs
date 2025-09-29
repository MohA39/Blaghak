using Flurl.Http;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace reader.API.Helpers
{
    // This class is used to sign HTTP requests
    static class RequestSigner
    {
        private static ECDsa _privateKey;
        private static string _keyId;
        private static string _userId;

        public static void Init(ECDsa privateKey, string keyId, string userId)
        {
            _privateKey = privateKey;
            _keyId = keyId;
            _userId = userId;
        }

        public static IFlurlRequest Sign(this string url, object? body = null)
        {

            var timestamp = DateTime.UtcNow.ToString("o");

            // This is used to fix a bug with arabic-containing bodies. Probably a mismatch between how C# encodes and NodeJS interprets
            var options = new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            // If the body is empty, use an empty body.
            var payload = body != null
                ? System.Text.Json.JsonSerializer.Serialize(body, options)
                : "{}";
            var signedData = Encoding.UTF8.GetBytes(timestamp + payload);

            // Sign with ECDSA private key
            var signatureBytes = _privateKey.SignData(signedData, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
            var signatureB64 = Convert.ToBase64String(signatureBytes);

            // Attach signature headers
            return url.WithHeaders(new
            {
                user_id = _userId,
                key_id = _keyId,
                timestamp,
                signature = signatureB64
            });
        }

    }
}