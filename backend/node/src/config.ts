function required(name: string): string {
  const value = process.env[name]
  if (!value) throw new Error(`Falta a variável de ambiente ${name}`)
  return value
}

export const config = {
  port: Number(process.env.PORT ?? 3000),
  databaseUrl: required('DATABASE_URL'),
  ollamaBaseUrl: process.env.OLLAMA_BASE_URL ?? 'http://127.0.0.1:11434',
  embeddingModel: process.env.EMBEDDING_MODEL ?? 'nomic-embed-text',
  chatModel: process.env.CHAT_MODEL ?? 'gemma4:e4b',
  frontendOrigin: process.env.FRONTEND_ORIGIN ?? 'http://localhost:5173'
}