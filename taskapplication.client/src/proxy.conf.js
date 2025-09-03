const { env } = require('process');

const target = env["services__taskapplication-server__https__0"] ?? 'https://localhost:7010';

const PROXY_CONFIG = [
  {
    context: [
      "/weatherforecast",
    ],
    target,
    secure: false,
    changeOrigin: true,
    logLevel: "debug"
  }
]

module.exports = PROXY_CONFIG;
