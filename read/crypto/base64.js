module.exports = {
  base64UrlToBuf: (b64u) => {
    let b64 = b64u.replace(/-/g, "+").replace(/_/g, "/");
    while (b64.length % 4) b64 += "=";
    return Uint8Array.from(atob(b64), (c) => c.charCodeAt(0)).buffer;
  },

  bufToUtf8: (buf) => {
    return new TextDecoder().decode(buf);
  },
};
