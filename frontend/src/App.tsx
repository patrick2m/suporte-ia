import { useState, type SubmitEvent } from 'react'
import { streamQuestion, type ChatSource, type ChatTurn } from './api'
import './App.css'
import { TicketForm } from './TicketForm'

type Message = {
  id: string
  role: 'user' | 'bot'
  text: string
  sources?: ChatSource[]
  ticket?: { question: string; history: ChatTurn[]}
}

function App() {
  const [messages, setMessages] = useState<Message[]>([])
  const [question, setQuestion] = useState('')
  const [loading, setLoading] = useState(false)
  const [history, setHistory] = useState<ChatTurn[]>([])

  function addMessages(message: Omit<Message, 'id'>) {
    setMessages((current) => [...current, { ...message, id: crypto.randomUUID() }])
  }

  function saveMessage(message: Message) {
    setMessages((current) => [...current.filter((m) => m.id !== message.id), message])
  }

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const text = question.trim()
    if (!text || loading) return

    addMessages({ role: 'user', text })
    setQuestion('')
    setLoading(true)

    try {
      const id = crypto.randomUUID()
      let answer = ''
      const sources = await streamQuestion(text, history, (piece) => {
        answer += piece
        saveMessage({ id, role: 'bot', text: answer })
      })
      const ticket = sources.length === 0 ? { question: text, history } : undefined
      saveMessage({ id, role: 'bot', text: answer, sources, ticket })
      setHistory((current) => [...current, { question: text, answer }].slice(-3))
    } catch {
      addMessages({ role: 'bot', text: 'Não consegui falar com o servidor. Tente de novo em instantes.' })
    } finally {
      setLoading(false)
    }
  }

  return (
    <main className="chat">
      <h1>Suporte Fluxa</h1>

      <div className="messages" aria-live="polite">
        {messages.length === 0 && <p className="hint">Pergunte sobre planos, cobrança ou integrações.</p>}

        {messages.map((message) => (
          <article key={message.id} className={`message ${message.role}`}>
            <p>{message.text}</p>
            {message.sources && message.sources.length > 0 && (
              <ul className="sources">
                {message.sources.map((s) => (
                  <li key={`${s.source}-${s.section}`}>{s.source} › {s.section}</li>
                ))}
              </ul>
            )}
            {message.ticket && <TicketForm {...message.ticket} />}
          </article>
        ))}

        {loading && messages.at(-1)?.role === 'user' && <p className="hint">Procurando na documentação...</p>}
      </div>

      <form onSubmit={handleSubmit}>
        <input
          value={question}
          onChange={(event) => setQuestion(event.target.value)}
          placeholder="Digite sua dúvida"
          aria-label="Sua dúvida"
        />
        <button disabled={loading || !question.trim()}>Enviar</button>
      </form>
    </main>
  )
}

export default App
