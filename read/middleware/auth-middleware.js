const crypto = require("crypto");
const db = require("../db/connection");
const queries = require("../db/queries");
// Middleware to verify signature

module.exports = {
  verifyRequest: async (req, res, next) => {
    try {
      if (req.path != "/api/register") {
        const keyId = req.header("key-id");
        const signatureB64 = req.header("signature");
        const timestamp = req.header("timestamp");

        if (!keyId || !signatureB64 || !timestamp) {
          return res.status(401).json({ error: "Missing auth headers" });
        }

        // replay protection: check timestamp freshness
        const ts = new Date(timestamp).getTime();
        console.log("-----------------");
        console.log(ts);
        if (isNaN(ts) || Math.abs(Date.now() - ts) > 2 * 60 * 1000) {
          return res.status(401).json({ error: "Stale or invalid timestamp" });
        }

        // load public key from Postgres
        const { rows } = await db.query(
          "SELECT user_id, public_key FROM user_keys WHERE key_id=$1 AND revoked=false",
          [keyId],
        );
        if (rows.length === 0) {
          console.log("Unknown or revoked key");
          return res.status(401).json({ error: "Unknown or revoked key" });
        }

        console.log(await queries.getUserPermissions(rows[0].user_id));
        if (
          !(await queries.getUserPermissions(rows[0].user_id)).includes(
            "can_access",
          )
        ) {
          return res
            .status(401)
            .json({ error: "User doesn't have can_access permission" });
        }

        const publicKeyDer = rows[0].public_key;
        const publicKey = crypto.createPublicKey({
          key: publicKeyDer,
          format: "der",
          type: "spki",
        });
        // reconstruct the signed data
        const payload = JSON.stringify(req.body || {});

        console.log(timestamp + payload);
        const signedData = Buffer.from(timestamp + payload, "utf8");

        console.log(Buffer.from(signatureB64, "base64").length);
        // verify
        const verify = crypto.createVerify("SHA256");
        verify.update(signedData);
        verify.end();

        //console.log(publicKeyDer)
        const isValid = verify.verify(
          publicKey,
          Buffer.from(signatureB64, "base64"),
        );
        if (!isValid) {
          console.log("INVALID");
          return res.status(401).json({ error: "Invalid signature" });
        }

        // attach user info to req for downstream handlers
        req.UserID = rows[0].user_id;
      }
      next();
    } catch (err) {
      console.error("Auth error:", err);
      res.status(500).json({ error: "Auth check failed" });
    }
  },
};
