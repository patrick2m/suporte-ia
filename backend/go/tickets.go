package main

import (
	"context"
	"log"
	"regexp"
	"strings"
	"unicode/utf8"

	"github.com/jackc/pgx/v5/pgxpool"
)

var emailPattern = regexp.MustCompile(`^[^@\s]+@[^@\s]+\.[^@\s]+$`)

type ticketRequest struct {
	Email    string `json:"email"`
	Question string `json:"question"`
	History  []turn `json:"history"`
}

func (t *ticketRequest) validate() string {
	t.Email = strings.TrimSpace(t.Email)
	if utf8.RuneCountInString(t.Email) > 200 || !emailPattern.MatchString(t.Email) {
		return "informe um e-mail válido"
	}

	t.Question = strings.TrimSpace(t.Question)
	if t.Question == "" || utf8.RuneCountInString(t.Question) > 500 {
		return "a pergunta deve ter até 500 caracteres"
	}

	if t.History == nil {
		t.History = []turn{}
	}
	if len(t.History) > 10 {
		return "histórico grande demais"
	}
	for _, item := range t.History {
		if utf8.RuneCountInString(item.Question) > 500 || utf8.RuneCountInString(item.Answer) > 2000 {
			return "histórico grande demais"
		}
	}
	return ""
}

const insertTicketSQL = `
	INSERT INTO "Tickets" ("Email", "Question", "Conversation")
	VALUES ($1, $2, $3)
	RETURNING "Id"
`

type ticketService struct {
	pool *pgxpool.Pool
}

func (s *ticketService) create(ctx context.Context, ticket ticketRequest) (int, error) {
	var id int
	err := s.pool.QueryRow(ctx, insertTicketSQL, ticket.Email, ticket.Question, ticket.History).Scan(&id)
	if err != nil {
		return 0, err
	}
	log.Printf("Chamado %d aberto: %s", id, ticket.Question)
	return id, nil
}
