import { z } from 'zod'
import type { ChatService } from './ai.ts'
import type { Chunk, SearchService } from './search.ts'

export const NOT_FOUND = 'Não encontrei essa informação na documentação.'

const SYSTEM_PROMPT = `Você é o assistente de suporte da Fluxa, um aplicativo de gestão de tarefas.

Regras:
- Responda somente com informações que estão nos trechos da documentação.
- Você pode tirar conclusões diretas do que está escrito. Se um trecho traz uma regra, um
limite ou uma permissão ligada à pergunta, aplique ao caso do cliente e explique.
- Nunca invente preços, prazos, limites ou funcionalidades.
- Responda em português do Brasil, de forma curta e direta.

Responda em JSON:
- "trechos": números dos trechos que respondem à pergunta. Lista vazia se nenhum trata do 
assunto.
- "resposta": a resposta ao cliente, baseada só nesses trechos. Texto vazio se a lista 
estiver vazia.`

const REPLY_SCHEMA = {
  type: 'object',
  properties: {
    trechos: { type: 'array', items: { type: 'integer' } },
    resposta: { type: 'string' },
  },
  required: ['trechos', 'resposta'],
}

const replyParser = z.object({
  trechos: z.array(z.number()),
  resposta: z.string(),
})

const REWRITE_PROMPT = `Você reescreve a última pergunta de um cliente para que ela faça sentido sozinha, sem a conversa.

Regras:
- Troque palavras como "ele", "isso" ou "e o outro" pelo assunto da pergunta mais recente.
- Se a última pergunta já faz sentido sozinha ou muda de assunto, devolva-a sem alterar nada.
- Não responda à pergunta e não acrescente informação.

Responda em JSON, com a pergunta reescrita em "pergunta".`

const REWRITE_SCHEMA = {
  type: 'object',
  properties: { pergunta: { type: 'string' } },
  required: ['pergunta'],
}

const rewriteParser = z.object({ pergunta: z.string() })

const PARTIAL_JSON =
  /^\s*\{\s*"trechos"\s*:\s*\[[\d\s,]*\]\s*,\s*"resposta"\s*:\s*"(?:[^"\\]|\\u[dD][89abAB]..\\u.{4}|\\u(?![dD][89abAB]).{4}|\\[^u])*/

export function parsePartial(text: string): z.infer<typeof replyParser> | null {
  const match = PARTIAL_JSON.exec(text)
  return match ? replyParser.parse(JSON.parse(match[0] + '"}')) : null
}

export type Turn = { question: string; answer: string }
export type ChatEvent = { text: string } | { sources: Source[] }

export type Source = { source: string; section: string }
export type Answer = { answer: string; sources: Source[] }

function buildPrompt(chunks: Chunk[], question: string): string {
  const context = chunks.map((chunk, i) => `[${i + 1}] ${chunk.content}`).join('\n\n')
  return `Trechos da documentação:\n\n${context}\n\nPergunta do cliente: ${question}`
}

function buildSources(numbers: number[], chunks: Chunk[]): Source[] {
  return [...new Set(numbers)]
    .map((n) => chunks[n - 1])
    .filter((chunk) => chunk !== undefined)
    .map(({ source, section }) => ({ source, section }))
}

export class SupportService {
  private readonly search: Pick<SearchService, 'search'>
  private readonly chat: ChatService

  constructor(search: Pick<SearchService, 'search'>, chat: ChatService) {
    this.search = search
    this.chat = chat
  }

  async answer(original: string, history: Turn[]): Promise<Answer> {
    const start = performance.now()
    const question = await this.rewrite(original, history)
    const chunks = await this.search.search(question, 4)
    
    const json = await this.chat.complete(SYSTEM_PROMPT, buildPrompt(chunks, question), REPLY_SCHEMA)
    const reply = replyParser.parse(json)
    const sources = buildSources(reply.trechos, chunks)
    
    console.log(`chat em ${Math.round(performance.now() - start)} ms, ${sources.length} fontes`)

    if (sources.length === 0 || !reply.resposta.trim()) {
      console.warn('Pergunta sem resposta:', question)
      return { answer: NOT_FOUND, sources: [] }
    }
    return { answer: reply.resposta, sources }
  }

  async *stream(original: string, history: Turn[]): AsyncGenerator<ChatEvent> {
    const question = await this.rewrite(original, history)
    const chunks = await this.search.search(question, 4)
    let text = ''
    let sent = 0
    let sources: Source[] = []

    for await (const piece of this.chat.stream(SYSTEM_PROMPT, buildPrompt(chunks, question), REPLY_SCHEMA)) {
      text += piece
      const reply = parsePartial(text)
      if (!reply) continue

      sources = buildSources(reply.trechos, chunks)
      if (sources.length === 0) break

      if (reply.resposta.length > sent) {
        yield { text:  reply.resposta.slice(sent) }
        sent = reply.resposta.length
      }
    }

    if (sent === 0) {
      console.warn('Pergunta sem resposta:', question)
      sources = []
      yield { text: NOT_FOUND }
    }
    yield { sources }
  }

  private async rewrite(question: string, history: Turn[]): Promise<string> {
    if (history.length === 0) return question

    const turns = history
      .slice(-3)
      .map((t) => `Cliente: ${t.question.slice(0, 500)}\nAssistente: ${t.answer.slice(0, 500)}`)
      .join('\n')
    const prompt = `Conversa:\n${turns}\n\nÚltima pergunta: ${question}`

    const json = await this.chat.complete(REWRITE_PROMPT, prompt, REWRITE_SCHEMA)
    const rewritten = rewriteParser.parse(json).pergunta.trim()
    console.log(`Pergunta reescrita: ${question} -> ${rewritten}`)
    return rewritten || question
  }
}