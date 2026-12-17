const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5269'

export type ChatSource = { source: string; section: string }
export type ChatAnswer = { answer: string; sources: ChatSource[] }

export async function askQuestion(question: string): Promise<ChatAnswer> {
  const response = await fetch(`${API_URL}/chat`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ question }),
  })

  if (!response.ok) throw new Error(`A API respondeu ${response.status}`)
    return response.json()
}