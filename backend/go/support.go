package main

import (
	"cmp"
	"context"
	"encoding/json"
	"fmt"
	"log"
	"regexp"
	"strings"
	"time"
)

const notFound = "Não encontrei essa informação na documentação."

const systemPrompt = `Você é o assistente de suporte da Fluxa, um aplicativo de gestão de tarefas.

Regras:
- Responda somente com informações que estão nos trechos da documentação.
- Você pode tirar conclusões diretas do que está escrito. Se um trecho traz uma regra, um
limite ou uma permissão ligada à pergunta, aplique ao caso do cliente e explique.
- Nunca invente preços, prazos, limites ou funcionalidades.
- Responda em português do Brasil, de forma curta e direta.

Responda em JSON:
- "trechos": números dos trechos que respondem à pergunta. Lista vazia se nenhum trata do 
assunto.
- "resposta": a resposta ao cliente, baseada só nesses trechos. Texto vazio se a lista 
estiver vazia.`

var replySchema = json.RawMessage(`{
	"type": "object",
	"properties": {
		"trechos": {"type": "array", "items": {"type": "integer"}},
		"resposta": {"type": "string"}
	},
	"required": ["trechos", "resposta"]
}`)

const rewritePrompt = `Você reescreve a última pergunta de um cliente para que ela faça sentido sozinha, sem a conversa.

Regras:
- Troque palavras como "ele", "isso" ou "e o outro" pelo assunto da pergunta mais recente.
- Se a última pergunta já faz sentido sozinha ou muda de assunto, devolva-a sem alterar nada.
- Não responda à pergunta e não acrescente informação.

Responda em JSON, com a pergunta reescrita em "pergunta".`

var rewriteSchema = json.RawMessage(`{
	"type": "object",
	"properties": {"pergunta": {"type": "string"}},
	"required": ["pergunta"]
}`)

type turn struct {
	Question string `json:"question"`
	Answer   string `json:"answer"`
}

type modelReply struct {
	Trechos  []int  `json:"trechos"`
	Resposta string `json:"resposta"`
}

type source struct {
	Source  string `json:"source"`
	Section string `json:"section"`
}

type answer struct {
	Answer  string   `json:"answer"`
	Sources []source `json:"sources"`
}

func buildPrompt(chunks []chunk, question string) string {
	var b strings.Builder
	b.WriteString("Trechos da documentação:\n\n")
	for i, c := range chunks {
		fmt.Fprintf(&b, "[%d] %s\n\n", i+1, c.Content)
	}
	b.WriteString("Pergunta do cliente: " + question)
	return b.String()
}

func buildSources(numbers []int, chunks []chunk) []source {
	sources := []source{}
	seen := map[int]bool{}
	for _, n := range numbers {
		if n < 1 || n > len(chunks) || seen[n] {
			continue
		}
		seen[n] = true
		sources = append(sources, source{Source: chunks[n-1].Source, Section: chunks[n-1].Section})
	}
	return sources
}

var partialJSON = regexp.MustCompile(
	`^\s*\{\s*"trechos"\s*:\s*\[[\d\s,]*\]\s*,\s*"resposta"\s*:\s*"` +
		`(?:[^"\\]|\\u[dD][89abAB]..\\u.{4}|\\u[dD][^89abAB]..|\\u[^dD].{3}|\\[^u])*`)

func parsePartial(text string) (modelReply, bool) {
	var reply modelReply
	match := partialJSON.FindString(text)
	if match == "" {
		return reply, false
	}
	err := json.Unmarshal([]byte(match+`"}`), &reply)
	return reply, err == nil
}

func truncate(text string, limit int) string {
	runes := []rune(text)
	return string(runes[:min(len(runes), limit)])
}

type searcher interface {
	search(ctx context.Context, question string, top int) ([]chunk, error)
}

type supportService struct {
	searcher searcher
	chat     chatService
}

func (s *supportService) answer(ctx context.Context, original string, history []turn) (answer, error) {
	start := time.Now()

	question, err := s.rewrite(ctx, original, history)
	if err != nil {
		return answer{}, err
	}
	chunks, err := s.searcher.search(ctx, question, 4)
	if err != nil {
		return answer{}, err
	}

	var reply modelReply
	if err := s.chat.complete(ctx, systemPrompt, buildPrompt(chunks, question), replySchema, &reply); err != nil {
		return answer{}, err
	}
	sources := buildSources(reply.Trechos, chunks)

	log.Printf("chat em %d ms, %d fontes", time.Since(start).Milliseconds(), len(sources))

	if len(sources) == 0 || strings.TrimSpace(reply.Resposta) == "" {
		log.Printf("Pergunta sem resposta: %s", question)
		return answer{Answer: notFound, Sources: []source{}}, nil
	}
	return answer{Answer: reply.Resposta, Sources: sources}, nil
}

func (s *supportService) stream(ctx context.Context, original string, history []turn, send func(event any) error) error {
	question, err := s.rewrite(ctx, original, history)
	if err != nil {
		return err
	}
	chunks, err := s.searcher.search(ctx, question, 4)
	if err != nil {
		return err
	}

	text := ""
	sent := 0
	sources := []source{}

	for piece, err := range s.chat.stream(ctx, systemPrompt, buildPrompt(chunks, question), replySchema) {
		if err != nil {
			return err
		}
		text += piece
		reply, ok := parsePartial(text)
		if !ok {
			continue
		}

		sources = buildSources(reply.Trechos, chunks)
		if len(sources) == 0 {
			break
		}

		if len(reply.Resposta) > sent {
			if err := send(map[string]string{"text": reply.Resposta[sent:]}); err != nil {
				return err
			}
			sent = len(reply.Resposta)
		}
	}

	if sent == 0 {
		log.Printf("Pergunta sem resposta: %s", question)
		sources = []source{}
		if err := send(map[string]string{"text": notFound}); err != nil {
			return err
		}
	}
	return send(map[string][]source{"sources": sources})
}

func (s *supportService) rewrite(ctx context.Context, question string, history []turn) (string, error) {
	if len(history) == 0 {
		return question, nil
	}

	var b strings.Builder
	b.WriteString("Conversa:\n")
	for _, t := range history[max(len(history)-3, 0):] {
		fmt.Fprintf(&b, "Cliente: %s\nAssistente: %s\n", truncate(t.Question, 500), truncate(t.Answer, 500))
	}
	b.WriteString("\nÚltima pergunta: " + question)

	var reply struct {
		Pergunta string `json:"pergunta"`
	}
	if err := s.chat.complete(ctx, rewritePrompt, b.String(), rewriteSchema, &reply); err != nil {
		return "", err
	}
	log.Printf("Pergunta reescrita: %s -> %s", question, reply.Pergunta)
	return cmp.Or(strings.TrimSpace(reply.Pergunta), question), nil
}
