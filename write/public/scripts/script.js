const { x25519 } = nobleCurves;
const { aes } = nobleCiphers;
const { gcm } = nobleCiphers;

(async () => {
  "use strict";

  // CONFIG
  const PUBLIC_KEY_ENDPOINT = "/api/pubkey";
  const SUBMIT_ENDPOINT = "/api/submit";
  const HKDF_INFO_PREFIX = "envelope-x25519-v1:"; // include kid appended
  const AES_GCM_IV_BYTES = 12; // 96-bit IV

  // UTIL
  function bufToBase64Url(buf) {
    const bytes = new Uint8Array(buf);
    let binary = "";
    const chunk = 0x8000;
    for (let i = 0; i < bytes.length; i += chunk) {
      binary += String.fromCharCode.apply(null, bytes.subarray(i, i + chunk));
    }
    return btoa(binary)
      .replace(/\+/g, "-")
      .replace(/\//g, "_")
      .replace(/=+$/, "");
  }

  function base64UrlToBuf(b64url) {
    const b64 = b64url.replace(/-/g, "+").replace(/_/g, "/");
    const pad = b64.length % 4 ? "=".repeat(4 - (b64.length % 4)) : "";
    return Uint8Array.from(atob(b64 + pad), (c) => c.charCodeAt(0));
  }

  // Import server public key
  async function importServerPublicKeyJwk(jwk) {
    return base64UrlToBuf(jwk.x); // just keep as Uint8Array
  }

  // Generate ephemeral X25519 keypair
  async function generateEphemeralX25519() {
    const key = nobleCurves.x25519.keygen();
    const priv = key.secretKey;
    const pub = key.publicKey;
    return { privateKey: priv, publicKey: pub };
  }

  // Export raw public key
  async function exportRawPublicKey(pk) {
    return pk; // already Uint8Array
  }

  // Derive shared secret
  async function deriveSharedSecret(priv, pub) {
    return x25519.getSharedSecret(priv, pub);
  }

  // HKDF derive AES-GCM key
  async function hkdfDeriveAesKey(sharedSecret, info) {
    const okm = nobleHashes.hkdf(
      nobleHashes.sha256,
      sharedSecret,
      new Uint8Array([]),
      info,
      32,
    ); // 32 bytes = 256 bits
    return okm; // Uint8Array key
  }

  // Generate AES-GCM key
  async function generateAesGcmKey() {
    return nobleHashes.utils.randomBytes(32); // Uint8Array key
  }

  // Export raw key
  async function exportRawKey(key) {
    return key; // Uint8Array
  }

  // AES-GCM encrypt
  async function aesGcmEncrypt(key, pt, iv) {
    const cipher = nobleCiphers.gcm(key, iv);
    return cipher.encrypt(pt); // Uint8Array ciphertext+tag
  }

  function base64UrlToBuf(b64url) {
    const b64 = b64url.replace(/-/g, "+").replace(/_/g, "/");
    const pad = b64.length % 4 ? "=".repeat(4 - (b64.length % 4)) : "";
    return Uint8Array.from(atob(b64 + pad), (c) => c.charCodeAt(0));
  }

  const textEncoder = new TextEncoder();
  function randBytes(len) {
    const u = new Uint8Array(len);
    crypto.getRandomValues(u);
    return u;
  }

  function fileToArrayBuffer(file) {
    return new Promise((resolve, reject) => {
      const fr = new FileReader();
      fr.onload = () => resolve(fr.result);
      fr.onerror = () => reject(fr.error);
      fr.readAsArrayBuffer(file);
    });
  }

  async function fetchServerKey() {
    const res = await fetch(PUBLIC_KEY_ENDPOINT, {
      cache: "no-store",
      credentials: "same-origin",
    });
    if (!res.ok) throw new Error("failed to fetch server public key");
    const j = await res.json();
    if (j.kty === "OKP" && j.crv === "X25519" && j.x) return j;
    if (j.x) return { kty: "OKP", crv: "X25519", x: j.x, kid: j.kid || null };
    throw new Error("server key response format not recognized");
  }

  // Make CAP use local files instead of fetching
  window.CAP_CUSTOM_WASM_URL = new URL(
    "../scripts/cap_wasm.min.js",
    window.location.href,
  ).href;
  document.addEventListener("DOMContentLoaded", () => {
    const widget = document.querySelector("#cap");
    let solved_token;
    widget.addEventListener("solve", function (e) {
      solved_token = e.detail.token;
    });

    const form = document.querySelector("form");
    if (!form) return console.error("form not found");

    form.addEventListener("submit", async (ev) => {
      ev.preventDefault();

      let valid = true;

      // Region
      const region = document.getElementById("region");
      if (!region.value) {
        document.getElementById("regionError").hidden = false;
        valid = false;
      } else document.getElementById("regionError").hidden = true;

      // Content
      const content = document.getElementById("content");
      if (content.value.length < 15 || content.value.length > 2000) {
        document.getElementById("contentError").hidden = false;
        valid = false;
      } else document.getElementById("contentError").hidden = true;

      // Files
      const files = document.getElementById("files").files;
      for (let f of files) {
        if (f.size > 5 * 1024 * 1024) {
          // 5MB limit
          document.getElementById("filesError").hidden = false;
          valid = false;
        }
      }
      if (valid) document.getElementById("filesError").hidden = true;

      if (!valid) return;

      const submitBtn = form.querySelector('button[type="submit"]');
      if (submitBtn) submitBtn.disabled = true;

      try {
        // This defines which fields SHOULDN'T be encrypted
        const CLEAR_FIELDS = ["region"];
        const fd = new FormData(form);
        const filesInput = form.querySelector(
          'input[type="file"][name="files"]',
        );
        const files = filesInput ? Array.from(filesInput.files) : [];

        const clearObj = {};
        const encObj = { _client_ts: new Date().toISOString() };

        // Fields to encrypt
        for (const [k, v] of fd.entries()) {
          if (k === (filesInput && filesInput.name)) continue;
          const target = CLEAR_FIELDS.includes(k) ? clearObj : encObj;
          if (k in target) {
            if (!Array.isArray(target[k])) target[k] = [target[k]];
            target[k].push(v);
          } else {
            target[k] = v;
          }
        }

        const serverKeyJwk = await fetchServerKey();
        const serverKid = serverKeyJwk.kid || null;
        const serverPubKey = await importServerPublicKeyJwk(serverKeyJwk);

        const ephPair = await generateEphemeralX25519();
        const ephPubRaw = await exportRawPublicKey(ephPair.publicKey);

        const sharedSecret = await deriveSharedSecret(
          ephPair.privateKey,
          serverPubKey,
        );
        console.log("SHARED SECRET::");

        const kek = await hkdfDeriveAesKey(
          sharedSecret,
          textEncoder.encode(HKDF_INFO_PREFIX + (serverKid || "nokid")),
        );
        console.log(kek);

        const dekKey = await generateAesGcmKey();
        const rawDek = await exportRawKey(dekKey);

        const wrapIv = randBytes(AES_GCM_IV_BYTES);
        const wrappedDekBuf = await aesGcmEncrypt(kek, rawDek, wrapIv);

        const formPlain = textEncoder.encode(JSON.stringify(encObj));
        const dataIv = randBytes(AES_GCM_IV_BYTES);
        const dataCt = await aesGcmEncrypt(dekKey, formPlain, dataIv);

        const encryptedFiles = [];
        for (const file of files) {
          const fileBuf = new Uint8Array(await fileToArrayBuffer(file));
          const fileIv = randBytes(AES_GCM_IV_BYTES);
          const fileCt = await aesGcmEncrypt(dekKey, fileBuf, fileIv);
          encryptedFiles.push({
            filename: file.name,
            type: file.type || "application/octet-stream",
            size: file.size,
            iv: bufToBase64Url(fileIv.buffer),
            ct: bufToBase64Url(fileCt),
          });
        }

        const payload = {
          version: "envelope-x25519-v1",
          kid: serverKid,
          ...clearObj,
          eph_pub: bufToBase64Url(ephPubRaw),
          wrapped_dek: bufToBase64Url(wrappedDekBuf),
          wrap_iv: bufToBase64Url(wrapIv.buffer),
          data_iv: bufToBase64Url(dataIv.buffer),
          data_ct: bufToBase64Url(dataCt),
          files: encryptedFiles,
          cap_token: solved_token,
        };

        ephPair.publicKey = ephPair.privateKey = null;

        // Submit to API
        const sendRes = await fetch(SUBMIT_ENDPOINT, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify(payload),
          credentials: "same-origin",
        });

        if (!sendRes.ok) {
          const text = await sendRes.text().catch(() => "");
          throw new Error("submit failed: " + sendRes.status + " " + text);
        }

        const rjson = await sendRes.json().catch(() => null);
        alert("Submission sent securely.");
        window.location.href = "/";
      } catch (err) {
        console.error("secure submission failed", err);
        alert("Secure submission failed: " + (err?.message || String(err)));
      } finally {
        if (submitBtn) submitBtn.disabled = false;
      }
    });
  });
})();
