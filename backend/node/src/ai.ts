import { config } from './config.ts'

export interface EmbeddingService {
  embedQuery(text: string): Promise<number[]>
}

export interface ChatService {
  complete(systemPrompt: string, userPrompt: string, schema: object): Promise<unknown>
}

export class AiUnavailableError extends Error {}

export class OllamaService implements EmbeddingService, ChatService {
  async embedQuery(text: string): Promise<number[]> {
    const response = await this.post('/api/embed', {
      model: config.embeddingModel,
      input: [`search_query: ${text}`],
      keep_alive: '30m',
    })
    const data = (await response.json()) as { embeddings: number[][] }
    const [vector] = data.embeddings
    if (!vector) throw new AiUnavailableError('O Ollama não devolveu o embedding')
    return vector
  }

  async complete(systemPrompt: string, userPrompt: string, schema: object): Promise<unknown> {
    const response = await this.post('/api/chat', {
      model: config.chatModel,
      stream: false,
      think: false,
      keep_alive: '30m',
      format: schema,
      options: { temperature: 0, num_predict: 500 },
      messages: [
        { role: 'system', content: systemPrompt },
        { role: 'user', content: userPrompt },
      ],
    })
    const data = (await response.json()) as { message: { content: string }}
    return JSON.parse(data.message.content)
  }

  private async post(path: string, body: object): Promise<Response> {
    let response: Response
    try {
      response = await fetch(config.ollamaBaseUrl + path, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
        signal: AbortSignal.timeout(300_000),
      })
    } catch (error) {
      throw new AiUnavailableError('Não consegui falar com o Ollama', { cause: error })
    }
    if (!response.ok) throw new AiUnavailableError(`O Ollama respondeu ${response.status}`)
     return response
  }
}