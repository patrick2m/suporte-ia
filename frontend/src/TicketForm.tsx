import { useState, type SubmitEvent } from 'react';
import { openTicket, type ChatTurn } from './api';

type Props = { question: string; history: ChatTurn[] }

export function TicketForm({ question, history }: Props) {
  const [open, setOpen] = useState(false)
  const [email, setEmail] = useState('')
  const [sending, setSending] = useState(false)
  const [failed, setFailed] = useState(false)
  const [ticketId, setTicketId] = useState<number | null>(null)

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setSending(true)
    setFailed(false)

    try {
      setTicketId(await openTicket(email.trim(), question, history))
    } catch {
      setFailed(true)
    } finally {
      setSending(false)
    }
  }

  if (ticketId) return <p className="ticket">Chamado #{ticketId} aberto. Vamos responder em {email.trim()}</p>

  if (!open) {
    return (
      <button className="ticket" onClick={() => setOpen(true)}>
        Falar com um atendente
      </button>
    )
  }

  return (
    <form className="ticket" onSubmit={handleSubmit}>
      <input
        type="email"
        required
        value={email}
        onChange={(event) => setEmail(event.target.value)}
        placeholder="Seu e-mail"
        aria-label="Seu e-mail"
      />
      <button disabled={sending}>{sending ? 'Enviando...' : 'Abrir chamado'}</button>
      {failed && <p className="error">Não consegui abrir o chamado. Tente de novo.</p>}
    </form>
  )
}