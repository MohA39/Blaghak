const crypt = require("crypto");
const { subtle } = crypt.webcrypto;

const keyCache = {};

module.exports = {
  loadKeys: async () => {
    const jwks = JSON.parse(process.env.SERVER_JWKS); // array of JWKs
    for (const jwk of jwks) {
      const priv = await subtle.importKey("jwk", jwk, "X25519", false, [
        "deriveBits",
      ]);
      keyCache[jwk.kid] = priv;
    }
  },

  getPrivateKey: async (kid) => {
    const key = keyCache[kid];
    if (!key) throw new Error(`No private key found for kid=${kid}`);
    return key;
  },
};
