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

  async answer(question: string): Promise<Answer> {
    const start = performance.now()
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
}