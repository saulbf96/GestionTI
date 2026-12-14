const { env } = require('process');

const target = env.ASPNETCORE_HTTPS_PORT ? `https://localhost:${env.ASPNETCORE_HTTPS_PORT}` :
  env.ASPNETCORE_URLS ? env.ASPNETCORE_URLS.split(';')[0] : 'https://localhost:7159';

// Solo desarrollo: Angular (ng serve) reenvía /api a la API de .NET.
// La sesión es una cookie (__Host-GestionTI) que viaja sola; no se necesita nada especial.
const PROXY_CONFIG = [
  {
    context: [
      "/api",
    ],
    target,
    secure: false, // certificado de desarrollo de localhost
  }
]

module.exports = PROXY_CONFIG;
