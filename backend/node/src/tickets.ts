import type pg from 'pg'
import { z } from 'zod'
import type { Turn } from './support.ts'

const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/

const EMAIL_ERROR = 'informe um e-mail válido'
const QUESTION_ERROR = 'a pergunta deve ter até 500 caracteres'
const HISTORY_ERROR = 'histórico grande demais'

const turn = z.object({
  question: z.string().max(500, HISTORY_ERROR),
  answer: z.string().max(2000, HISTORY_ERROR)
})

export const ticketRequest = z.object(
  {
    email: z.string(EMAIL_ERROR).trim().max(200, EMAIL_ERROR).regex(EMAIL, EMAIL_ERROR),
    question: z.string(QUESTION_ERROR).trim().min(1, QUESTION_ERROR).max(500, QUESTION_ERROR),
    history: z.array(turn, 'histórico inválido').max(10, HISTORY_ERROR).default([]),
  },
  EMAIL_ERROR
)

const INSERT_SQL = `
  INSERT INTO "Tickets" ("Email", "Question", "Conversation")
  VALUES ($1, $2, $3)
  RETURNING "Id" AS id
`

export class TicketService {
  private readonly pool: pg.Pool

  constructor(pool: pg.Pool) {
    this.pool = pool
  }

  async create(email: string, question: string, history: Turn[]): Promise<number> {
    const values = [email, question, JSON.stringify(history)]
    const result = await this.pool.query<{ id: number }>(INSERT_SQL, values)
    const { id } = result.rows[0]
    console.log(`Chamado ${id} aberto: ${question}`)
    return id
  }
}