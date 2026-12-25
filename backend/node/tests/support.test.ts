import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { ChatService } from '../src/ai.ts'
import { NOT_FOUND, parsePartial, SupportService } from '../src/support.ts'
import type { Answer, ChatEvent } from '../src/support.ts'

const partialCases = [
  [String.raw`{"trechos": [1, 2], "resposta": "Custa R$ 29 por mês."}`, 'Custa R$ 29 por mês.'],
  [String.raw`{"trechos": [1],"resposta": "Clique em \"Salvar\".\nPronto."}`, 'Clique em "Salvar".\nPronto.'],
  [String.raw`{"trechos": [1],"resposta": "Voc\u00ea pode."}`, 'Você pode.'],
  [String.raw`{"trechos": [1],"resposta": "Pronto \ud83d\ude00!"}`, 'Pronto 😀!'],
]

for (const [json, expected] of partialCases) {
  test(`lê o JSON cortado em qualquer ponto: ${json}`,() => {
    let previous = ''
    for (let cut = 0; cut <= json.length; cut++) {
      const partial = parsePartial(json.slice(0, cut))?.resposta ?? ''
      assert.ok(partial.startsWith(previous))
      assert.ok(expected.startsWith(partial))
      assert.ok(partial.isWellFormed())
      previous = partial
    }
    assert.equal(previous, expected)
  })
}

class FakeSearch {
  question = ''

  async search(question: string) {
    this.question = question
    return [
      { source: 'planos.md', section: 'Time', content: 'R$ 29', distance: 0.1 },
      { source: 'planos.md', section: 'Empresa', content: 'R$ 59', distance: 0.2 }
    ]
  }
}

function fakeChat(trechos: number[], resposta: string): ChatService {
  const reply = { trechos, resposta }
  return {
    async complete(_system, _user, schema) {
      const isRewrite = JSON.stringify(schema).includes('pergunta')
      return isRewrite ? { pergunta: 'Quanto custa o plano Empresa?' } : reply
    },
    async *stream() {
      yield* JSON.stringify(reply)
    },
  }
}

async function collect(events: AsyncIterable<ChatEvent>): Promise<Answer> {
  const result: Answer = { answer: '', sources: [] }
  for await (const event of events) {
    if ('text' in event) result.answer += event.text
    else result.sources = event.sources
  }
  return result
}

const empresa = { source: 'planos.md', section: 'Empresa' }
const answerCases: [string, number[], string, Answer][] = [
  ['cita a fonte usada', [2], 'Custa R$ 59.', { answer: 'Custa R$ 59.', sources: [empresa]}],
  ['ignora fonte repetida ou inexistente', [2, 2, 9], 'Custa R$ 59.', { answer: 'Custa R$ 59.', sources: [empresa]}],
  ['recusa resposta sem fonte', [], 'O telefone é 0800.', { answer: NOT_FOUND, sources: []}],
  ['recusa resposta vazia', [1], '', { answer: NOT_FOUND, sources: [] }],
]

for (const [name, trechos, resposta, expected] of answerCases) {
  test(`${name}, no chat e no streaming`, async () => {
    const service = new SupportService(new FakeSearch(), fakeChat(trechos, resposta))

    assert.deepEqual(await service.answer('quanto custa?', []), expected)
    assert.deepEqual(await collect(service.stream('quanto custa?', [])), expected)
  })
}

test('só reescreve a pergunta quando há histórico, no chat e no streaming', async () => {
  const search = new FakeSearch()
  const service = new SupportService(search, fakeChat([2], 'Custa R$ 59.'))
  const history = [{ question: 'Quanto custa o plano Time?', answer: 'R$ 29.' }]

  for (const run of [
    (h: typeof history) => service.answer('e o Empresa?', h),
    (h: typeof history) => collect(service.stream('e o Empresa?', h)),
  ]) {
    await run([])
    assert.equal(search.question, 'e o Empresa?')

    await run(history)
    assert.equal(search.question, 'Quanto custa o plano Empresa?')
  }
})