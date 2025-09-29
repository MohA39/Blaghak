require("dotenv").config();
const express = require("express");
const app = express();
const auth = require("./middleware/auth-middleware");

app.use(express.json());
app.use(auth.verifyRequest);

require("./routes/api")(app);
const keys = require("./crypto/keys");
const worker = require("./processing/worker");

keys.loadKeys();
// Middleware

// Start server
const PORT = process.env.PORT || 5000;
app.listen(PORT, () => console.log(`API running on port ${PORT}`));

worker.StartWorker();
