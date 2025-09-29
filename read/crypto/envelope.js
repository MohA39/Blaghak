const crypt = require("crypto");
const b64 = require("./base64.js");
const keys = require("./keys.js");

const { subtle } = crypt.webcrypto;

module.exports = {
  unwrapDek: async (ephPubB64u, wrappedDekB64u, wrapIvB64u, kid) => {
    const serverPriv = await keys.getPrivateKey(kid);

    // import eph_pub
    const ephPubRaw = b64.base64UrlToBuf(ephPubB64u);
    const ephPubKey = await subtle.importKey(
      "raw",
      ephPubRaw,
      "X25519",
      false,
      [],
    );
    console.log("Priv: ");
    console.log(serverPriv);
    // derive shared secret
    const sharedSecret = await subtle.deriveBits(
      { name: "X25519", public: ephPubKey },
      serverPriv,
      256,
    );

    // derive KEK (no salt, only info)
    const info = new TextEncoder().encode(
      "envelope-x25519-v1:" + (kid || "nokid"),
    );
    const baseKey = await subtle.importKey("raw", sharedSecret, "HKDF", false, [
      "deriveKey",
    ]);
    const kek = await subtle.deriveKey(
      { name: "HKDF", hash: "SHA-256", salt: new Uint8Array([]), info },
      baseKey,
      { name: "AES-GCM", length: 256 },
      false,
      ["decrypt"],
    );

    // unwrap DEK
    const wrapIv = b64.base64UrlToBuf(wrapIvB64u);
    const wrappedDek = b64.base64UrlToBuf(wrappedDekB64u);
    const rawDek = await subtle.decrypt(
      { name: "AES-GCM", iv: wrapIv },
      kek,
      wrappedDek,
    );

    return subtle.importKey("raw", rawDek, { name: "AES-GCM" }, false, [
      "decrypt",
    ]);
  },

  decryptData: async (dekKey, dataCtB64u, dataIvB64u) => {
    const dataIv = b64.base64UrlToBuf(dataIvB64u);
    const dataCt = b64.base64UrlToBuf(dataCtB64u);
    const plaintextBuf = await subtle.decrypt(
      { name: "AES-GCM", iv: dataIv },
      dekKey,
      dataCt,
    );
    return JSON.parse(b64.bufToUtf8(plaintextBuf));
  },
  decryptRAWDataToB64: async (dekKey, dataCtB64u, dataIvB64u) => {
    const dataIv = b64.base64UrlToBuf(dataIvB64u);
    const dataCt = b64.base64UrlToBuf(dataCtB64u);
    const plaintextBuf = await subtle.decrypt(
      { name: "AES-GCM", iv: dataIv },
      dekKey,
      dataCt,
    );
    return Buffer.from(plaintextBuf).toString("base64");
  },
};
