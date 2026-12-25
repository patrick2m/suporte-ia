import assert from 'node:assert/strict'
import { test } from 'node:test'
import { AiUnavailableError, OllamaService } from '../src/ai.ts'

test('manda os limites e junta as linhas cortadas pela rede', async (t) => {
  const bytes = new TextEncoder().encode(
    ['Olá', ', ação', ' 😀'].map((content) => JSON.stringify({ message: { content } }) + '\n').join(''),
  )
  const byteByByte = new ReadableStream({
    start(controller) {
      for (const byte of bytes) controller.enqueue(Uint8Array.of(byte))
      controller.close()
    },
  })
  const fetchMock = t.mock.method(globalThis, 'fetch', async () => new Response(byteByByte))

  const pieces: string[] = []
  for await (const piece of new OllamaService().stream('sistema', 'pergunta', {})) pieces.push(piece)
  assert.deepEqual(pieces, ['Olá', ', ação', ' 😀'])

  const [, init] = fetchMock.mock.calls[0].arguments
  const body = JSON.parse(String(init?.body))
  assert.deepEqual(body.options, { temperature: 0, num_predict: 500 })
})

test('avisa que a IA está fora do ar', async (t) => {
  const fetchMock = t.mock.method(globalThis, 'fetch', async () => new Response('', { status: 500 }))
  await assert.rejects(new OllamaService().embedQuery('oi'), AiUnavailableError)

  fetchMock.mock.mockImplementation(async () => {
    throw new TypeError('fetch failed')
  })
  await assert.rejects(new OllamaService().embedQuery('oi'), AiUnavailableError)
})
