const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5269'

export type ChatSource = { source: string; section: string }
type ChatEvent = { text?: string | null; sources?: ChatSource[] | null }

export type ChatTurn = { question: string; answer: string }

export async function streamQuestion(
  question: string,
  history: ChatTurn[],
  onText: (text: string) => void,
): Promise<ChatSource[]> {
  const response = await fetch(`${API_URL}/chat/stream`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ question, history })
  })

  if (!response.ok || !response.body) throw new Error(`A API respondeu ${response.status}`)
  
    const reader = response.body.pipeThrough(new TextDecoderStream()).getReader()
    let buffer = ''

    while (true) {
      const { done, value } = await reader.read()
      if (done) throw new Error('A resposta foi interrompida')
      
      buffer += value
      const events = buffer.split('\n\n')
      buffer = events.pop() ?? ''

      for (const event of events) {
        const data: ChatEvent = JSON.parse(event.slice('data: '.length))
        if (data.text) onText(data.text)
        if (data.sources) return data.sources
      }
    }
}

export async function openTicket(email: string, question: string, history: ChatTurn[]): Promise<number> {
  const response = await fetch(`${API_URL}/tickets`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, question, history }),
  })

  if (!response.ok) throw new Error(`A API respondeu ${response.status}`)
  const ticket: { id: number } = await response.json()
  return ticket.id
}