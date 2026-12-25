import assert from 'node:assert/strict'
import { test } from 'node:test'
import { ticketRequest } from '../src/tickets.ts'

const valid = { email: 'ana@exemplo.com', question: 'tem app?' }
const turn = { question: 'e pix?', answer: 'Sim' }

function errorOf(body: unknown): string | undefined {
  return ticketRequest.safeParse(body).error?.issues[0].message
}

for (const email of ['ana@exemplo.com', ' ana@exemplo.com ', 'ana.souza+fluxa@mail.exemplo.com.br']) {
  test(`aceita o e-mail "${email}"`, () => {
    assert.equal(ticketRequest.parse({ ...valid, email }).email, email.trim())
  })
}

for (const email of ['', 'bia.com', 'ana@exemplo', 'ana souza@exemplo.com', 'ana@@exemplo.com', undefined]) {
  test(`recusa o e-mail "${email}"`, () => {
    assert.equal(errorOf({ ...valid, email }), 'informe um e-mail válido')
  })
}

test('limita a pergunta a 500 caracteres', () => {
  assert.equal(errorOf({ ...valid, question: 'a'.repeat(500) }), undefined)
  assert.equal(errorOf({ ...valid, question: 'a'.repeat(501) }), 'a pergunta deve ter até 500 caracteres')
  assert.equal(errorOf({ ...valid, question: '  ' }), 'a pergunta deve ter até 500 caracteres')
})

test('limita o tamanho do histórico', () => {
  assert.equal(errorOf({ ...valid, history: Array(10).fill(turn) }), undefined)
  assert.equal(errorOf({ ...valid, history: Array(11).fill(turn) }), 'histórico grande demais')
  assert.equal(errorOf({ ...valid, history: [{ ...turn, answer: 'a'.repeat(2001) }] }), 'histórico grande demais')
})