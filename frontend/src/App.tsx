import { useState, type SubmitEvent } from 'react'
import { askQuestion, type ChatSource } from './api'
import './App.css'

type Message = {
  id: string
  role: 'user' | 'bot'
  text: string
  sources?: ChatSource[]
}

function App() {
  const [messages, setMessages] = useState<Message[]>([])
  const [question, setQuestion] = useState('')
  const [loading, setLoading] = useState(false)

  function addMessages(message: Omit<Message, 'id'>) {
    setMessages((current) => [...current, { ...message, id: crypto.randomUUID() }])
  }

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const text = question.trim()
    if (!text || loading) return

    addMessages({ role: 'user', text })
    setQuestion('')
    setLoading(true)

    try {
      const { answer, sources } = await askQuestion(text)
      addMessages({ role: 'bot', text: answer, sources })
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
          </article>
        ))}

        {loading && <p className="hint">Procurando na documentação...</p>}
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
