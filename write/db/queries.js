const db = require("./connection");

module.exports = {
  submitReport: async (channel, reportData) => {
    await db
      .query(
        "INSERT INTO intake.submissions (channel, region, version, kid, eph_pub, wrapped_dek, wrap_iv, data_iv, data_ct, files) VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)",
        [
          channel,
          reportData.region,
          reportData.version,
          reportData.kid,
          reportData.eph_pub,
          reportData.wrapped_dek,
          reportData.wrap_iv,
          reportData.data_iv,
          reportData.data_ct,
          JSON.stringify(reportData.files),
        ],
      )
      .catch((e) => {
        console.log(e);
      });
  },
  // Challenges
  storeChallenge: async (token, challengeData) => {
    try {
      await db.query(
        `INSERT INTO challenges (token, data, expires)
         VALUES ($1, $2, $3)
         ON CONFLICT (token) DO UPDATE SET 
           data = EXCLUDED.data,
           expires = EXCLUDED.expires`,
        [token, JSON.stringify(challengeData), challengeData.expires],
      );
    } catch (e) {
      console.error("Error storing challenge:", e);
    }
  },

  readChallenge: async (token) => {
    try {
      const res = await db.query(
        `SELECT data, expires 
         FROM challenges 
         WHERE token = $1 AND expires > $2`,
        [token, Date.now()],
      );

      if (res.rows.length === 0) return null;

      return {
        challenge: JSON.parse(res.rows[0].data),
        expires: res.rows[0].expires,
      };
    } catch (e) {
      console.error("Error reading challenge:", e);
      return null;
    }
  },

  deleteChallenge: async (token) => {
    try {
      await db.query(`DELETE FROM challenges WHERE token = $1`, [token]);
    } catch (e) {
      console.error("Error deleting challenge:", e);
    }
  },

  listExpiredChallenges: async () => {
    try {
      const res = await db.query(
        `SELECT token FROM challenges WHERE expires <= $1`,
        [Date.now()],
      );
      return res.rows.map((row) => row.token);
    } catch (e) {
      console.error("Error listing expired challenges:", e);
      return [];
    }
  },

  // Tokens
  storeToken: async (tokenKey, expires) => {
    try {
      await db.query(
        `INSERT INTO tokens (key, expires)
         VALUES ($1, $2)
         ON CONFLICT (key) DO UPDATE SET 
           expires = EXCLUDED.expires`,
        [tokenKey, expires],
      );
    } catch (e) {
      console.error("Error storing token:", e);
    }
  },

  getToken: async (tokenKey) => {
    try {
      const res = await db.query(
        `SELECT expires 
         FROM tokens 
         WHERE key = $1 AND expires > $2`,
        [tokenKey, Date.now()],
      );

      return res.rows.length > 0 ? res.rows[0].expires : null;
    } catch (e) {
      console.error("Error getting token:", e);
      return null;
    }
  },

  deleteToken: async (tokenKey) => {
    try {
      await db.query(`DELETE FROM tokens WHERE key = $1`, [tokenKey]);
    } catch (e) {
      console.error("Error deleting token:", e);
    }
  },

  listExpiredTokens: async () => {
    try {
      const res = await db.query(`SELECT key FROM tokens WHERE expires <= $1`, [
        Date.now(),
      ]);
      return res.rows.map((row) => row.key);
    } catch (e) {
      console.error("Error listing expired tokens:", e);
      return [];
    }
  },
};
