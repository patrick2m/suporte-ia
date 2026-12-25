# Backends

- `dotnet/`: API em .NET 10. Dona do banco (migrations) e da ingestão.
- `python/`: API em FastAPI. Lê o mesmo banco e expõe o mesmo `POST /chat`.
- `node/`: API em Node.js com TypeScript e Express. Lê o mesmo banco e expõe o mesmo contrato.