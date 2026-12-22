import express from 'express'
import type { NextFunction, Request, Response } from 'express'
import pg from 'pg'
import { AiUnavailableError, OllamaService } from './ai.ts'
import { config } from './config.ts'
import { SearchService } from './search.ts'

const pool = new pg.Pool({ connectionString: config.databaseUrl })
pool.on('error', (error) => console.error('Conexão com o banco caiu:', error.message))

const ollama = new OllamaService()
const searchService = new SearchService(pool, ollama)

const app = express()

app.get('/health', async (_req, res) => {
  await pool.query('SELECT 1')
  res.json({ status: 'ok' })
})

app.get('/search', async (req, res) => {
  const { q } = req.query
  if (typeof q !== 'string' || !q.trim()) {
    res.status(400).json({ detail: 'informe a pergunta em q' })
    return
  }
  const top = Number(req.query.top ?? 4)
  if (!Number.isInteger(top)) {
    res.status(400).json({ detail: 'top deve ser um número inteiro' })
    return
  }
  res.json(await searchService.search(q, Math.min(Math.max(top, 1), 10)))
})

app.use((error: unknown, _req: Request, res: Response, _next: NextFunction) => {
  console.error(error)
  if (error instanceof AiUnavailableError) {
    res.status(503).json({ detail: 'serviço de IA indisponível' })
    return
  }
  res.status(500).json({ detail: 'erro interno' })
})

app.listen(config.port, () => {
  console.log(`API em http://localhost:${config.port}`)
})