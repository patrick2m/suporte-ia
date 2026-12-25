package main

import (
	"context"
	"encoding/json"
	"iter"
	"reflect"
	"strings"
	"testing"
)

func TestParsePartial(t *testing.T) {
	cases := map[string]string{
		`{"trechos": [1, 2], "resposta": "Custa R$ 29 por mês."}`:        "Custa R$ 29 por mês.",
		`{"trechos": [1], "resposta": "Clique em \"Salvar\".\nPronto."}`: "Clique em \"Salvar\".\nPronto.",
		`{"trechos": [1], "resposta": "Voc\u00ea pode."}`:                "Você pode.",
		`{"trechos": [1], "resposta": "Pronto \ud83d\ude00!"}`:           "Pronto 😀!",
	}

	for text, want := range cases {
		t.Run(want, func(t *testing.T) {
			received, previous := "", ""
			for _, chat := range text {
				received += string(chat)
				reply, _ := parsePartial(received)
				if !strings.HasPrefix(reply.Resposta, previous) || !strings.HasPrefix(want, reply.Resposta) {
					t.Fatalf("em %s veio %q, depois de %q", received, reply.Resposta, previous)
				}
				previous = reply.Resposta
			}
			if previous != want {
				t.Errorf("terminou em %q, esperava %q", previous, want)
			}
		})
	}
}

type fakeSearch struct {
	question string
}

func (f *fakeSearch) search(ctx context.Context, question string, top int) ([]chunk, error) {
	f.question = question
	return []chunk{
		{Source: "planos.md", Section: "Time", Content: "R$ 29"},
		{Source: "planos.md", Section: "Empresa", Content: "R$ 59"},
	}, nil
}

type fakeChat struct {
	reply string
}

func (f fakeChat) complete(ctx context.Context, systemPrompt, userPrompt string, schema json.RawMessage, reply any) error {
	if systemPrompt == rewritePrompt {
		return json.Unmarshal([]byte(`{"pergunta": "Quanto custa o plano Empresa?"}`), reply)
	}
	return json.Unmarshal([]byte(f.reply), reply)
}

func (f fakeChat) stream(ctx context.Context, systemPrompt, userPrompt string, schema json.RawMessage) iter.Seq2[string, error] {
	return func(yield func(string, error) bool) {
		for _, chat := range f.reply {
			if !yield(string(chat), nil) {
				return
			}
		}
	}
}

func collect(s *supportService, question string, history []turn) (answer, error) {
	var result answer
	err := s.stream(context.Background(), question, history, func(event any) error {
		switch e := event.(type) {
		case map[string]string:
			result.Answer += e["text"]
		case map[string][]source:
			result.Sources = e["sources"]
		}
		return nil
	})
	return result, err
}

func TestAnswer(t *testing.T) {
	empresa := answer{Answer: "Custa R$ 59.", Sources: []source{{Source: "planos.md", Section: "Empresa"}}}
	refusal := answer{Answer: notFound, Sources: []source{}}

	cases := []struct {
		name  string
		reply string
		want  answer
	}{
		{"cita a fonte usada", `{"trechos": [2], "resposta": "Custa R$ 59."}`, empresa},
		{"ignora fonte repetida ou inexistente", `{"trechos": [2, 2, 9, 0], "resposta": "Custa R$ 59."}`, empresa},
		{"recusa resposta sem fonte", `{"trechos": [], "resposta": "O telefone é 0800."}`, refusal},
		{"recusa resposta vazia", `{"trechos": [1], "resposta": ""}`, refusal},
	}

	for _, c := range cases {
		t.Run(c.name, func(t *testing.T) {
			s := &supportService{searcher: &fakeSearch{}, chat: fakeChat{c.reply}}

			got, err := s.answer(context.Background(), "quanto custa?", nil)
			if err != nil || !reflect.DeepEqual(got, c.want) {
				t.Errorf("chat: recebi %+v (erro %v), esperava %+v", got, err, c.want)
			}

			got, err = collect(s, "quanto custa?", nil)
			if err != nil || !reflect.DeepEqual(got, c.want) {
				t.Errorf("streaming: recebi %+v (erro %v), esperava %+v", got, err, c.want)
			}
		})
	}
}

func TestRewriteOnlyWithHistory(t *testing.T) {
	search := &fakeSearch{}
	s := &supportService{searcher: search, chat: fakeChat{`{"trechos": [2], "resposta": "Custa R$ 59."}`}}
	history := []turn{{Question: "Quanto custa o plano Time?", Answer: "R$ 29."}}

	run := map[string]func([]turn) error{
		"chat": func(h []turn) error {
			_, err := s.answer(context.Background(), "e o Empresa?", h)
			return err
		},
		"streaming": func(h []turn) error {
			_, err := collect(s, "e o Empresa?", h)
			return err
		},
	}

	for name, ask := range run {
		t.Run(name, func(t *testing.T) {
			if err := ask(nil); err != nil || search.question != "e o Empresa?" {
				t.Errorf("sem histórico, buscou %q (erro %v)", search.question, err)
			}
			if err := ask(history); err != nil || search.question != "Quanto custa o plano Empresa?" {
				t.Errorf("com histórico, buscou %q (erro %v)", search.question, err)
			}
		})
	}
}
