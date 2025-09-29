require("dotenv").config();
const express = require("express");
const app = express();

// Middleware
app.use(express.json({ limit: "30mb" }));
app.use(express.static("public"));

const apiRoutes = require("./routes/api")(app);

// Start server
const PORT = process.env.PORT;
app.listen(PORT, () => console.log(`API running on port ${PORT}`));

const I2PPORT = process.env.I2PPORT;
app.listen(I2PPORT, () => console.log(`I2P API running on port ${I2PPORT}`));

const TORPORT = process.env.TORPORT;
app.listen(TORPORT, () => console.log(`TOR API running on port ${TORPORT}`));
