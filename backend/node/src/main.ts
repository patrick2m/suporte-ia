import express from 'express'
import type { NextFunction, Request, Response } from 'express'
import pg from 'pg'
import { AiUnavailableError, OllamaService } from './ai.ts'
import { config } from './config.ts'
import { SearchService } from './search.ts'
import { z } from 'zod'
import { SupportService } from './support.ts'
import cors from 'cors'
import { TicketService, ticketRequest } from './tickets.ts'

const pool = new pg.Pool({ connectionString: config.databaseUrl })
pool.on('error', (error) => console.error('Conexão com o banco caiu:', error.message))

const ollama = new OllamaService()
const searchService = new SearchService(pool, ollama)
const supportService = new SupportService(searchService, ollama)
const ticketService = new TicketService(pool)

const turn = z.object({ question: z.string(), answer: z.string() })

const chatRequest = z.object(
  {
    question: z
      .string('informe a pergunta')
      .trim()
      .min(1, 'informe a pergunta')
      .max(500, 'a pergunta deve ter até 500 caracteres'),
    history: z.array(turn, 'historico inválido').default([])
  },
  'informe a pergunta'
)

const app = express()

app.use(cors({ origin: config.frontendOrigin }))
app.use(express.json())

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

app.post('/chat', async (req, res) => {
  const body = chatRequest.safeParse(req.body)
  if (!body.success) {
    res.status(400).json({ detail: body.error.issues[0].message })
    return
  }
  res.json(await supportService.answer(body.data.question, body.data.history
  ))
})

app.post('/chat/stream', async (req, res) => {
  const body = chatRequest.safeParse(req.body)
  if (!body.success) {
    res.status(400).json({ detail: body.error.issues[0].message })
    return
  }

  for await (const event of supportService.stream(body.data.question, body.data.history )) {
    if (res.destroyed) break
    if (!res.headersSent) res.type('text/event-stream')
    res.write(`data: ${JSON.stringify(event)}\n\n`)
  }
  res.end()
})

app.post('/tickets', async (req, res) => {
  const body = ticketRequest.safeParse(req.body)
  if (!body.success) {
    res.status(400).json({ detail: body.error.issues[0].message })
    return
  }
  const { email, question, history } = body.data
  res.status(201).json({ id: await ticketService.create(email, question, history )})
})

app.use((error: unknown, _req: Request, res: Response, next: NextFunction) => {
  const status = (error as { status?: number }).status
  if (status && status < 500) {
    res.status(status).json({ detail: 'requisição inválida' })
    return
  }
  console.error(error)
  if (res.headersSent) {
    next(error)
    return
  }
  if (error instanceof AiUnavailableError) {
    res.status(503).json({ detail: 'serviço de IA indisponível' })
    return
  }
  res.status(500).json({ detail: 'erro interno' })
})

app.listen(config.port, () => {
  console.log(`API em http://localhost:${config.port}`)
})