const express = require("express");
const router = express.Router();
const db = require("../db/queries");
const cap = require("../captcha/cap").cap;
module.exports = function (app) {
  app.post("/api/submit", async (req, res) => {
    try {
      const { success } = await cap.validateToken(req.body.cap_token);
      if (!success) throw new Error("invalid cap token");

      let channel;
      // Channel finder
      switch (req.socket.localPort.toString()) {
        case process.env.PORT:
          channel = "clearnet";
          break;
        case process.env.I2PPORT:
          channel = "i2p";
          break;
        case process.env.TORPORT:
          channel = "tor";
          break;
      }

      db.submitReport(channel, req.body);
      console.log(JSON.stringify(req.body));
      res.json({ status: "ok" });
    } catch (err) {
      res.status(500).json({ error: "Database error" });
    }
  });

  app.get("/api/pubkey", (req, res) => {
    res.json(JSON.parse(process.env.PUBKEY));
  });

  app.post("/cap/challenge", async (req, res) => {
    console.log();
    try {
      const challenge = await cap.createChallenge();
      res.json(challenge);
    } catch (e) {
      console.error("Error creating challenge:", e);
      res.status(500).json({ error: "internal error" });
    }
  });

  // Redeem a challenge
  app.post("/cap/redeem", async (req, res) => {
    try {
      const { token, solutions } = req.body;
      if (!token || !solutions) {
        return res
          .status(400)
          .json({ success: false, error: "missing fields" });
      }
      const result = await cap.redeemChallenge({ token, solutions });
      res.json(result);
    } catch (e) {
      console.error("Error redeeming challenge:", e);
      res.status(500).json({ error: "internal error" });
    }
  });
};
