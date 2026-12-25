package main

import (
	"cmp"
	"errors"
	"os"
)

type config struct {
	port           string
	databaseURL    string
	ollamaBaseURL  string
	embeddingModel string
	chatModel      string
	frontendOrigin string
}

func loadConfig() (config, error) {
	databaseURL := os.Getenv("DATABASE_URL")
	if databaseURL == "" {
		return config{}, errors.New("falta a variável de ambiente DATABASE_URL")
	}

	return config{
		port:           cmp.Or(os.Getenv("PORT"), "4000"),
		databaseURL:    databaseURL,
		ollamaBaseURL:  cmp.Or(os.Getenv("OLLAMA_BASE_URL"), "http://127.0.0.1:11434"),
		embeddingModel: cmp.Or(os.Getenv("EMBEDDING_MODEL"), "nomic-embed-text"),
		chatModel:      cmp.Or(os.Getenv("CHAT_MODEL"), "gemma4:e4b"),
		frontendOrigin: cmp.Or(os.Getenv("FRONTEND_ORIGIN"), "http://localhost:5173"),
	}, nil
}
