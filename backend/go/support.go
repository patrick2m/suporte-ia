package main

import (
	"context"
	"encoding/json"
	"fmt"
	"log"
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

type searcher interface {
	search(ctx context.Context, question string, top int) ([]chunk, error)
}

type supportService struct {
	searcher searcher
	chat     chatService
}

func (s *supportService) answer(ctx context.Context, question string) (answer, error) {
	start := time.Now()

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
