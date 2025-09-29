const Cap = require("@cap.js/server");
const queries = require("../db/queries");

const cap = new Cap({
  storage: {
    challenges: {
      store: queries.storeChallenge,
      read: queries.readChallenge,
      delete: queries.deleteChallenge,
      listExpired: queries.listExpiredChallenges,
    },
    tokens: {
      store: queries.storeToken,
      get: queries.getToken,
      delete: queries.deleteToken,
      listExpired: queries.listExpiredTokens,
    },
  },
});

module.exports = {
  cap,
};
