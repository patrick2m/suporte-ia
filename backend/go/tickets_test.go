package main

import (
	"slices"
	"strings"
	"testing"
)

func TestTicketEmail(t *testing.T) {
	cases := map[string]bool{
		"ana@exemplo.com":                     true,
		" ana@exemplo.com ":                   true,
		"ana.souza+fluxa@mail.exemplo.com.br": true,
		"":                                    false,
		"bia.com":                             false,
		"ana@exemplo":                         false,
		"ana souza@exemplo.com":               false,
		"ana@@exemplo.com":                    false,
		strings.Repeat("a", 195) + "@b.com":   false,
	}

	for email, valid := range cases {
		t.Run(email, func(t *testing.T) {
			ticket := ticketRequest{Email: email, Question: "tem app?"}
			detail := ticket.validate()

			if valid && (detail != "" || ticket.Email != strings.TrimSpace(email)) {
				t.Errorf("deveria aceitar, mas deu %q com o e-mail %q", detail, ticket.Email)
			}
			if !valid && detail != "informe um e-mail válido" {
				t.Errorf("deveria recusar o e-mail, mas deu %q", detail)
			}
		})
	}
}

func TestTicketLimits(t *testing.T) {
	const badQuestion = "a pergunta deve ter até 500 caracteres"
	const badHistory = "histórico grande demais"
	item := turn{Question: "e pix?", Answer: "Sim"}

	cases := []struct {
		name     string
		question string
		history  []turn
		want     string
	}{
		{"pergunta com 500 acentos", strings.Repeat("ã", 500), nil, ""},
		{"pergunta com 501", strings.Repeat("a", 501), nil, badQuestion},
		{"pergunta em branco", "  ", nil, badQuestion},
		{"10 trocas", "tem app?", slices.Repeat([]turn{item}, 10), ""},
		{"11 trocas", "tem app?", slices.Repeat([]turn{item}, 11), badHistory},
		{"pergunta antiga longa", "tem app?", []turn{{Question: strings.Repeat("a", 501)}}, badHistory},
		{"resposta antiga longa", "tem app?", []turn{{Answer: strings.Repeat("a", 2001)}}, badHistory},
	}

	for _, c := range cases {
		t.Run(c.name, func(t *testing.T) {
			ticket := ticketRequest{Email: "ana@exemplo.com", Question: c.question, History: c.history}
			if got := ticket.validate(); got != c.want {
				t.Errorf("recebi %q, esperava %q", got, c.want)
			}
			if c.want == "" && ticket.History == nil {
				t.Error("o histórico não pode ficar nil: o banco recusa")
			}
		})
	}
}
