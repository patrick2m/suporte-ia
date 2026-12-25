package main

import (
	"context"
	"encoding/json"

	"github.com/jackc/pgx/v5"
	"github.com/jackc/pgx/v5/pgxpool"
)

type chunk struct {
	Source   string  `json:"source"`
	Section  string  `json:"section"`
	Content  string  `json:"content"`
	Distance float64 `json:"distance"`
}

const searchSQL = `
	SELECT "Source", "Section", "Content", "Embedding" <=> $1::vector AS "Distance"
	FROM "Chunks"
	WHERE "Embedding" IS NOT NULL
	ORDER BY "Distance"
	LIMIT $2
`

type searchService struct {
	pool       *pgxpool.Pool
	embeddings embeddingService
}

func (s *searchService) search(ctx context.Context, question string, top int) ([]chunk, error) {
	embedding, err := s.embeddings.embedQuery(ctx, question)
	if err != nil {
		return nil, err
	}

	vector, err := json.Marshal(embedding)
	if err != nil {
		return nil, err
	}

	rows, err := s.pool.Query(ctx, searchSQL, string(vector), top)
	if err != nil {
		return nil, err
	}
	return pgx.CollectRows(rows, pgx.RowToStructByName[chunk])
}
