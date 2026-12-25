package main

import (
	"bytes"
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"net/http"
	"time"
)

type embeddingService interface {
	embedQuery(ctx context.Context, text string) ([]float32, error)
}

var errAIUnavailable = errors.New("serviço de IA indisponível")

type ollamaService struct {
	cfg    config
	client *http.Client
}

func newOllamaService(cfg config) *ollamaService {
	return &ollamaService{cfg: cfg, client: &http.Client{Timeout: 5 * time.Minute}}
}

func (o *ollamaService) post(ctx context.Context, path string, body any) (*http.Response, error) {
	payload, err := json.Marshal(body)
	if err != nil {
		return nil, err
	}

	request, err := http.NewRequestWithContext(ctx, http.MethodPost, o.cfg.ollamaBaseURL+path, bytes.NewReader(payload))
	if err != nil {
		return nil, err
	}
	request.Header.Set("Content-Type", "application/json")

	response, err := o.client.Do(request)
	if err != nil {
		return nil, fmt.Errorf("%w: %v", errAIUnavailable, err)
	}
	if response.StatusCode != http.StatusOK {
		response.Body.Close()
		return nil, fmt.Errorf("%w: o Ollama respondeu %d", errAIUnavailable, response.StatusCode)
	}
	return response, nil
}

func (o *ollamaService) embedQuery(ctx context.Context, text string) ([]float32, error) {
	response, err := o.post(ctx, "/api/embed", map[string]any{
		"model":      o.cfg.embeddingModel,
		"input":      []string{"search_query: " + text},
		"keep_alive": "30m",
	})
	if err != nil {
		return nil, err
	}
	defer response.Body.Close()

	var data struct {
		Embeddings [][]float32 `json:"embeddings"`
	}
	if err := json.NewDecoder(response.Body).Decode(&data); err != nil {
		return nil, fmt.Errorf("%w: resposta inválida: %v", errAIUnavailable, err)
	}
	if len(data.Embeddings) == 0 {
		return nil, fmt.Errorf("%w: o Ollama não devolveu o embedding", errAIUnavailable)
	}
	return data.Embeddings[0], nil
}
