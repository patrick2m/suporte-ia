import { config } from './config.ts'

export interface EmbeddingService {
  embedQuery(text: string): Promise<number[]>
}

export interface ChatService {
  complete(systemPrompt: string, userPrompt: string, schema: object): Promise<unknown>
  stream(systemPrompt: string, userPrompt: string, schema: object): AsyncIterable<string>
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
    const body = this.chatBody(systemPrompt, userPrompt, schema, false)
    const response = await this.post('/api/chat', body)
    const data = (await response.json()) as { message: { content: string }}
    return JSON.parse(data.message.content)
  }

  async *stream(systemPrompt: string, userPrompt: string, schema: object): AsyncGenerator<string> {
    const body = this.chatBody(systemPrompt, userPrompt, schema, true)
    const response = await this.post('/api/chat', body)
    if (!response.body) throw new AiUnavailableError('O Ollama respondeu sem corpo')

    let buffer = ''
    for await (const part of response.body.pipeThrough(new TextDecoderStream())) {
      buffer += part
      const lines = buffer.split('\n')
      buffer = lines.pop() ?? ''

      for (const line of lines) {
        const data = JSON.parse(line) as { message: { content: string } }
        yield data.message.content
      }
    }
  }

  private chatBody(systemPrompt: string, userPrompt: string, schema: object, stream: boolean): object {
    return {
      model: config.chatModel,
      stream,
      think: false,
      keep_alive: '30m',
      format: schema,
      options: { temperature: 0, num_predict: 500 },
      messages: [
        { role: 'system', content: systemPrompt },
        { role: 'user', content: userPrompt },
      ],
    }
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