import { config } from './config.ts'

export interface EmbeddingService {
  embedQuery(text: string): Promise<number[]>
}

export class AiUnavailableError extends Error {}

export class OllamaService implements EmbeddingService {
  async embedQuery(text: string): Promise<number[]> {
    const response = await this.post('/api/embed', {
      model: config.embeddingModel,
      input: [`search_query: ${text}`],
      keep_alive: '30m',
    })
    const data = (await response.json()) as { embeddings: number[] [] }
    const [vector] = data.embeddings
    if (!vector) throw new AiUnavailableError('O Ollama não devolveu o embedding')
    return vector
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