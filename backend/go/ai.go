package main

import (
	"bytes"
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"iter"
	"net/http"
	"time"
)

type embeddingService interface {
	embedQuery(ctx context.Context, text string) ([]float32, error)
}

type chatService interface {
	complete(ctx context.Context, systemPrompt, userPrompt string, schema json.RawMessage, reply any) error
	stream(ctx context.Context, systemPrompt, userPrompt string, schema json.RawMessage) iter.Seq2[string, error]
}

type chatReply struct {
	Message struct {
		Content string `json:"content"`
	} `json:"message"`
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

func (o *ollamaService) complete(ctx context.Context, systemPrompt, userPrompt string, schema json.RawMessage, reply any) error {
	response, err := o.post(ctx, "/api/chat", o.chatBody(systemPrompt, userPrompt, schema, false))
	if err != nil {
		return err
	}
	defer response.Body.Close()

	var data chatReply
	if err := json.NewDecoder(response.Body).Decode(&data); err != nil {
		return fmt.Errorf("%w: resposta inválida: %v", errAIUnavailable, err)
	}
	if err := json.Unmarshal([]byte(data.Message.Content), reply); err != nil {
		return fmt.Errorf("o modelo devolveu um JSON inválido: %w", err)
	}
	return nil
}

func (o *ollamaService) stream(ctx context.Context, systemPrompt, userPrompt string, schema json.RawMessage) iter.Seq2[string, error] {
	return func(yield func(string, error) bool) {
		response, err := o.post(ctx, "/api/chat", o.chatBody(systemPrompt, userPrompt, schema, true))
		if err != nil {
			yield("", err)
			return
		}
		defer response.Body.Close()

		decoder := json.NewDecoder(response.Body)
		for {
			var data chatReply
			err := decoder.Decode(&data)
			if err == io.EOF {
				return
			}
			if err != nil {
				yield("", fmt.Errorf("%w: resposta interrompida: %v", errAIUnavailable, err))
				return
			}
			if !yield(data.Message.Content, nil) {
				return
			}
		}
	}
}

func (o *ollamaService) chatBody(systemPrompt, userPrompt string, schema json.RawMessage, stream bool) map[string]any {
	return map[string]any{
		"model":      o.cfg.chatModel,
		"stream":     stream,
		"think":      false,
		"keep_alive": "30m",
		"format":     schema,
		"options":    map[string]any{"temperature": 0, "num_predict": 500},
		"messages": []map[string]string{
			{"role": "system", "content": systemPrompt},
			{"role": "user", "content": userPrompt},
		},
	}
}
